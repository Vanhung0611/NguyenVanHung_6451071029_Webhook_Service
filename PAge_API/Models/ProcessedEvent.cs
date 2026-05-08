using System.Text.Json.Serialization;

namespace PAge_API.Models
{
    public enum SpamLevel { None, Mild, Severe, Bot }
    public enum Intent { Unknown, AskPrice, Complain, Praise, Spam, Other }
    public enum Sentiment { Positive, Negative, Neutral }
    public enum EventStatus { Received, Processing, Processed, Replied, Failed }

    public class ProcessedEvent
    {
        [JsonPropertyName("event_id")]
        public string EventId { get; set; } = string.Empty;

        [JsonPropertyName("original_event")]
        public NormalizedEvent? OriginalEvent { get; set; }

        [JsonPropertyName("spam_level")]
        public SpamLevel SpamLevel { get; set; } = SpamLevel.None;

        [JsonPropertyName("intent")]
        public Intent Intent { get; set; } = Intent.Unknown;

        [JsonPropertyName("sentiment")]
        public Sentiment Sentiment { get; set; } = Sentiment.Neutral;

        [JsonPropertyName("status")]
        public EventStatus Status { get; set; } = EventStatus.Received;

        [JsonPropertyName("action_taken")]
        public string? ActionTaken { get; set; }

        [JsonPropertyName("processed_at")]
        public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("error")]
        public string? Error { get; set; }
    }

    public class AiAnalysisResult
    {
        [JsonPropertyName("intent")]
        public string Intent { get; set; } = "unknown";

        [JsonPropertyName("sentiment")]
        public string Sentiment { get; set; } = "neutral";

        [JsonPropertyName("is_spam")]
        public bool IsSpam { get; set; }

        [JsonPropertyName("spam_reason")]
        public string? SpamReason { get; set; }

        [JsonPropertyName("confidence")]
        public double Confidence { get; set; }
    }
}