using PAge_API.Models;
using System.Text.Json;

namespace PAge_API.Services
{
    public class EventNormalizerService : IEventNormalizerService
    {
        private readonly ILogger<EventNormalizerService> _logger;

        public EventNormalizerService(ILogger<EventNormalizerService> logger)
        {
            _logger = logger;
        }

        public List<NormalizedEvent> Normalize(FacebookWebhookPayload payload, string rawJson)
        {
            var results = new List<NormalizedEvent>();
            if (payload?.Entry == null || !payload.Entry.Any()) return results;

            foreach (var entry in payload.Entry)
            {
                string pageId = entry.Id ?? "unknown";

                if (entry.Changes != null)
                    foreach (var change in entry.Changes)
                    {
                        var n = NormalizeFeedChange(pageId, change, rawJson);
                        if (n != null) results.Add(n);
                    }

                if (entry.Messaging != null)
                    foreach (var messaging in entry.Messaging)
                    {
                        var n = NormalizeMessaging(pageId, messaging, rawJson);
                        if (n != null) results.Add(n);
                    }
            }

            _logger.LogInformation("Normalized {Count} event(s)", results.Count);
            return results;
        }

        private NormalizedEvent? NormalizeFeedChange(string pageId, FacebookChange change, string rawJson)
        {
            var val = change.Value;
            if (val == null || val.Verb != "add") return null;

            string eventType = val.Item switch
            {
                "comment" => "comment",
                "post" => "post",
                "reaction" => "reaction",
                _ => val.Item ?? "unknown"
            };

            return new NormalizedEvent
            {
                EventId = Guid.NewGuid().ToString(),
                EventType = eventType,
                PageId = pageId,
                PostId = val.PostId,
                CommentId = val.CommentId,
                SenderId = val.SenderId ?? val.From?.Id,
                SenderName = val.SenderName ?? val.From?.Name,
                Content = val.Message,
                Timestamp = val.CreatedTime > 0 ? val.CreatedTime * 1000 : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ReceivedAt = DateTime.UtcNow,
                RawPayload = null
            };
        }

        private NormalizedEvent? NormalizeMessaging(string pageId, FacebookMessaging messaging, string rawJson)
        {
            if (messaging.Message == null) return null;
            string? attachmentUrl = messaging.Message.Attachments?.FirstOrDefault()?.Payload?.Url;

            return new NormalizedEvent
            {
                EventId = Guid.NewGuid().ToString(),
                EventType = "message",
                PageId = pageId,
                SenderId = messaging.Sender?.Id,
                RecipientId = messaging.Recipient?.Id,
                MessageId = messaging.Message.Mid,
                Content = messaging.Message.Text,
                AttachmentUrl = attachmentUrl,
                Timestamp = messaging.Timestamp > 0 ? messaging.Timestamp : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ReceivedAt = DateTime.UtcNow,
                RawPayload = rawJson
            };
        }
    }
}