using System.Text.Json.Serialization;

namespace PAge_API.Models
{
    /// <summary>
    /// Schema chuẩn cho mọi event sau khi normalize (comment, message, reaction...)
    /// </summary>
    public class NormalizedEvent
    {
        [JsonPropertyName("event_id")]
        public string EventId { get; set; } = Guid.NewGuid().ToString();

        [JsonPropertyName("event_type")]
        public string EventType { get; set; } = string.Empty; // "comment" | "message" | "reaction" | "post"

        [JsonPropertyName("page_id")]
        public string? PageId { get; set; }

        [JsonPropertyName("sender_id")]
        public string? SenderId { get; set; }

        [JsonPropertyName("sender_name")]
        public string? SenderName { get; set; }

        [JsonPropertyName("recipient_id")]
        public string? RecipientId { get; set; }

        [JsonPropertyName("post_id")]
        public string? PostId { get; set; }

        [JsonPropertyName("comment_id")]
        public string? CommentId { get; set; }

        [JsonPropertyName("message_id")]
        public string? MessageId { get; set; }

        [JsonPropertyName("content")]
        public string? Content { get; set; } // Nội dung bình luận / tin nhắn

        [JsonPropertyName("attachment_url")]
        public string? AttachmentUrl { get; set; }

        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        [JsonPropertyName("received_at")]
        public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;


        [JsonPropertyName("raw_payload")]
        public string? RawPayload { get; set; } // JSON gốc từ Facebook để debug
    }

    // ─── Facebook Webhook Payload Models ───────────────────────────────────────

    public class FacebookWebhookPayload
    {
        [JsonPropertyName("object")]
        public string? Object { get; set; } // "page" | "instagram"

        [JsonPropertyName("entry")]
        public List<FacebookEntry>? Entry { get; set; }
    }

    public class FacebookEntry
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; } // Page ID

        [JsonPropertyName("time")]
        public long Time { get; set; }

        [JsonPropertyName("changes")]
        public List<FacebookChange>? Changes { get; set; } // Feed events (comment, post...)

        [JsonPropertyName("messaging")]
        public List<FacebookMessaging>? Messaging { get; set; } // Messenger events
    }

    // Feed change (comment, reaction, post)
    public class FacebookChange
    {
        [JsonPropertyName("value")]
        public FacebookChangeValue? Value { get; set; }

        [JsonPropertyName("field")]
        public string? Field { get; set; } // "feed" | "mention" ...
    }

    public class FacebookChangeValue
    {
        [JsonPropertyName("item")]
        public string? Item { get; set; }

        [JsonPropertyName("verb")]
        public string? Verb { get; set; }

        [JsonPropertyName("comment_id")]
        public string? CommentId { get; set; }

        [JsonPropertyName("post_id")]
        public string? PostId { get; set; }

        [JsonPropertyName("sender_id")]
        public string? SenderId { get; set; }

        [JsonPropertyName("sender_name")]
        public string? SenderName { get; set; }

        // ← THÊM field này
        [JsonPropertyName("from")]
        public FacebookUser? From { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("created_time")]
        public long CreatedTime { get; set; }
    }

    // Messenger messaging event
    public class FacebookMessaging
    {
        [JsonPropertyName("sender")]
        public FacebookUser? Sender { get; set; }

        [JsonPropertyName("recipient")]
        public FacebookUser? Recipient { get; set; }

        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }

        [JsonPropertyName("message")]
        public FacebookMessage? Message { get; set; }
    }

    public class FacebookUser
    {
        [JsonPropertyName("name")]  // ← THÊM dòng này
        public string? Name { get; set; }
        [JsonPropertyName("id")]
        public string? Id { get; set; }
    }

    public class FacebookMessage
    {
        [JsonPropertyName("mid")]
        public string? Mid { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("attachments")]
        public List<FacebookAttachment>? Attachments { get; set; }
    }

    public class FacebookAttachment
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("payload")]
        public FacebookAttachmentPayload? Payload { get; set; }
    }

    public class FacebookAttachmentPayload
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }
}