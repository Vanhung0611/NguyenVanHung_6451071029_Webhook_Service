using Microsoft.Extensions.Logging;
using PAge_API.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PAge_API.Services
{
    public class WebhookService : IWebhookService
    {
        private const string RawEventsTopic = "raw_events";

        private readonly IEventNormalizerService _normalizer;
        private readonly IKafkaProducerService _kafka;
        private readonly ILogger<WebhookService> _logger;
        private readonly string _appSecret;
        private readonly string _verifyToken;

        public WebhookService(
            IEventNormalizerService normalizer,
            IKafkaProducerService kafka,
            IConfiguration config,
            ILogger<WebhookService> logger)
        {
            _normalizer = normalizer;
            _kafka = kafka;
            _logger = logger;
            _appSecret = config["Facebook:AppSecret"] ?? "";
            _verifyToken = config["Facebook:VerifyToken"] ?? "";
        }

        public string? VerifyWebhook(string mode, string verifyToken, string challenge)
        {
            if (mode == "subscribe" && verifyToken == _verifyToken)
            {
                _logger.LogInformation("✅ Webhook verified thành công.");
                return challenge;
            }
            _logger.LogWarning("❌ Webhook verify thất bại.");
            return null;
        }

        public bool VerifySignature(string rawBody, string? signatureHeader)
        {
            if (string.IsNullOrWhiteSpace(signatureHeader) || !signatureHeader.StartsWith("sha256="))
            {
                _logger.LogWarning("❌ Thiếu X-Hub-Signature-256.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(_appSecret)) return false;

            var expectedHash = signatureHeader["sha256=".Length..];
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_appSecret));
            var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody));
            var actualHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(actualHash),
                Encoding.UTF8.GetBytes(expectedHash.ToLowerInvariant())
            );
        }

        public async Task HandleAsync(string rawBody)
        {
            FacebookWebhookPayload? payload;
            try
            {
                payload = JsonSerializer.Deserialize<FacebookWebhookPayload>(rawBody,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Skip
                    });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "❌ Không parse được payload.");
                return;
            }
            if (payload == null) return;

            var events = _normalizer.Normalize(payload, rawBody);
            if (!events.Any()) return;

            foreach (var evt in events)
            {
                _logger.LogInformation(
                    "[{Type}] | Trang: {Page} | Người dùng: {Sender} | Nội dung: {Content}",
                    evt.EventType?.ToUpper(),
                    evt.PageId,
                    evt.SenderName,
                    evt.Content);
            }

            await Task.WhenAll(events.Select(evt =>
                _kafka.PublishAsync(RawEventsTopic, evt.PageId ?? evt.EventId, evt)));

            _logger.LogInformation("✅ Đã publish {Count} event(s) → Kafka '{Topic}'",
                events.Count, RawEventsTopic);
        }
    }
}