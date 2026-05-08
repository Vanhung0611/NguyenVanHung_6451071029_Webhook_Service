using Confluent.Kafka;
using PAge_API.Models;
using System.Text.Json;

namespace PAge_API.Services
{
    public class CoreProcessingService : BackgroundService
    {
        private const string Topic = "raw_events";
        private const string GroupId = "core-processing-group";

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<CoreProcessingService> _logger;
        private readonly string _bootstrapServers;
        private readonly string _pageId; // ✅ Thêm để check tránh reply loop

        public CoreProcessingService(IServiceScopeFactory scopeFactory,
            IConfiguration config, ILogger<CoreProcessingService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _bootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092";
            _pageId = config["Facebook:PageId"] ?? ""; // ✅ Thêm
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Yield ngay để ASP.NET Core hoàn thành startup bind port
            await Task.Yield();

            _logger.LogInformation("🚀 CoreProcessingService bắt đầu consume '{Topic}'", Topic);

            var consumerConfig = new ConsumerConfig
            {
                BootstrapServers = _bootstrapServers,
                GroupId = GroupId,
                AutoOffsetReset = AutoOffsetReset.Latest,
                EnableAutoCommit = false,
                MaxPollIntervalMs = 300000,
            };

            using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
            consumer.Subscribe(Topic);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Chạy blocking Consume trên thread pool, không block startup thread
                    var result = await Task.Run(() =>
                        consumer.Consume(TimeSpan.FromSeconds(1)), stoppingToken);

                    if (result == null) continue;

                    _logger.LogInformation("📥 Nhận event từ Kafka | Offset: {Offset}", result.Offset);
                    await ProcessMessageAsync(result.Message.Value);
                    consumer.Commit(result);
                }
                catch (OperationCanceledException) { break; }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "❌ Lỗi consume Kafka");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Lỗi xử lý event");
                }
            }

            consumer.Close();
        }

        private async Task ProcessMessageAsync(string json)
        {
            NormalizedEvent? evt;
            try
            {
                evt = JsonSerializer.Deserialize<NormalizedEvent>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { _logger.LogError("❌ Không parse được event JSON"); return; }

            if (evt == null) return;

            // ✅ Bỏ qua nếu comment do chính Page tạo ra (tránh reply loop vô tận)
            if (!string.IsNullOrEmpty(_pageId) && evt.SenderId == _pageId)
            {
                _logger.LogInformation("⏭️ Bỏ qua event từ chính Page {PageId} | CommentId: {CommentId}",
                    _pageId, evt.CommentId);
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            var spam = scope.ServiceProvider.GetRequiredService<ISpamDetectorService>();
            var ai = scope.ServiceProvider.GetRequiredService<IAiAnalyzerService>();
            var fb = scope.ServiceProvider.GetRequiredService<IFacebookActionService>();
            var kafka = scope.ServiceProvider.GetRequiredService<IKafkaProducerService>();

            var processed = new ProcessedEvent
            {
                EventId = evt.EventId,
                OriginalEvent = evt,
                Status = EventStatus.Processing
            };

            try
            {
                var content = evt.Content ?? "";
                var senderId = evt.SenderId ?? "";

                // ── 1. Spam Detection ──────────────────────────────────────
                var spamLevel = spam.Detect(content, senderId);
                processed.SpamLevel = spamLevel;

                if (spamLevel == SpamLevel.Severe || spamLevel == SpamLevel.Bot)
                {
                    // Ẩn comment ngay + đẩy sang hàng chờ review
                    if (!string.IsNullOrEmpty(evt.CommentId))
                        await fb.HideCommentAsync(evt.CommentId);

                    spam.RecordSpam(senderId);
                    processed.ActionTaken = "hidden_pending_review";
                    processed.Status = EventStatus.Processed;

                    _logger.LogWarning("🚫 Spam SEVERE | Ẩn comment {Id}", evt.CommentId);
                    await PublishProcessedAsync(kafka, processed);
                    return;
                }

                if (spamLevel == SpamLevel.Mild)
                {
                    if (!string.IsNullOrEmpty(evt.CommentId))
                        await fb.HideCommentAsync(evt.CommentId);

                    spam.RecordSpam(senderId);
                    processed.ActionTaken = "hidden_mild_spam";
                    processed.Status = EventStatus.Processed;

                    _logger.LogWarning("⚠️ Spam MILD | Ẩn comment {Id}", evt.CommentId);
                    await PublishProcessedAsync(kafka, processed);
                    return;
                }

                // ── 2. AI Analysis ─────────────────────────────────────────
                AiAnalysisResult? aiResult = null;
                if (!string.IsNullOrWhiteSpace(content))
                {
                    aiResult = await ai.AnalyzeAsync(content);
                    processed.Intent = aiResult.Intent switch
                    {
                        "ask_price" => Intent.AskPrice,
                        "complain" => Intent.Complain,
                        "praise" => Intent.Praise,
                        "spam" => Intent.Spam,
                        _ => Intent.Other
                    };
                    processed.Sentiment = aiResult.Sentiment switch
                    {
                        "positive" => Sentiment.Positive,
                        "negative" => Sentiment.Negative,
                        _ => Sentiment.Neutral
                    };
                }

                // ── 3. Auto Action dựa trên AI ─────────────────────────────
                if (aiResult?.IsSpam == true)
                {
                    if (!string.IsNullOrEmpty(evt.CommentId))
                        await fb.HideCommentAsync(evt.CommentId);
                    spam.RecordSpam(senderId);
                    processed.ActionTaken = "hidden_by_ai";
                }
                else if (processed.Intent == Intent.AskPrice && !string.IsNullOrEmpty(evt.CommentId))
                {
                    await fb.ReplyCommentAsync(evt.CommentId,
                        "Cảm ơn bạn đã quan tâm! Inbox page để được tư vấn giá nhé 😊");
                    processed.ActionTaken = "auto_replied_price";
                }
                else if (processed.Intent == Intent.Complain && !string.IsNullOrEmpty(evt.CommentId))
                {
                    await fb.ReplyCommentAsync(evt.CommentId,
                        "Chúng tôi rất tiếc về trải nghiệm của bạn. Inbox để được hỗ trợ ngay nhé!");
                    processed.ActionTaken = "auto_replied_complain";
                }
                else if (processed.Intent == Intent.Praise && !string.IsNullOrEmpty(evt.CommentId))
                {
                    await fb.ReplyCommentAsync(evt.CommentId, "Cảm ơn bạn rất nhiều! ❤️");
                    processed.ActionTaken = "auto_replied_praise";
                }
                else
                {
                    processed.ActionTaken = "no_action";
                }

                processed.Status = EventStatus.Processed;
                _logger.LogInformation("✅ Xử lý xong | Intent: {Intent} | Action: {Action}",
                    processed.Intent, processed.ActionTaken);
            }
            catch (Exception ex)
            {
                processed.Status = EventStatus.Failed;
                processed.Error = ex.Message;
                _logger.LogError(ex, "❌ Lỗi pipeline xử lý event {Id}", evt.EventId);
            }

            await PublishProcessedAsync(kafka, processed);
        }

        private async Task PublishProcessedAsync(IKafkaProducerService kafka, ProcessedEvent processed)
        {
            try
            {
                await kafka.PublishAsync("processed_events", processed.EventId, processed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi publish processed_events");
            }
        }
    }
}