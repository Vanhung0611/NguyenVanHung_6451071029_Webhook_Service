using PAge_API.Models;
using System.Text.RegularExpressions;

namespace PAge_API.Services
{
    public interface ISpamDetectorService
    {
        SpamLevel Detect(string? content, string senderId);
        void RecordSpam(string senderId);
        bool IsBlacklisted(string senderId);
    }

    public class SpamDetectorService : ISpamDetectorService
    {
        // Track số lần spam trong 24h: senderId -> list<DateTime>
        private static readonly Dictionary<string, List<DateTime>> _spamHistory = new();
        private static readonly HashSet<string> _blacklist = new();
        private static readonly object _lock = new();

        private static readonly string[] HarmfulPatterns =
        {
            @"https?://\S+\.(ru|xyz|tk|ml|cf)\b",  // link độc hại
            @"(free\s*money|click\s*here|win\s*prize)",
            @"(t\.me|telegram\.me)/",               // telegram scam
        };

        private static readonly string[] SpamPatterns =
        {
            @"https?://\S+",                         // bất kỳ link nào
            @"(\b\w+\b)(\s+\1){2,}",               // lặp từ 3+ lần
        };

        public SpamLevel Detect(string? content, string senderId)
        {
            if (string.IsNullOrWhiteSpace(content)) return SpamLevel.None;

            lock (_lock)
            {
                if (_blacklist.Contains(senderId)) return SpamLevel.Bot;
            }

            // Kiểm tra link/nội dung độc hại → Severe
            foreach (var pattern in HarmfulPatterns)
            {
                if (Regex.IsMatch(content, pattern, RegexOptions.IgnoreCase))
                    return SpamLevel.Severe;
            }

            // Kiểm tra spam nhẹ (link thường, lặp nội dung)
            foreach (var pattern in SpamPatterns)
            {
                if (Regex.IsMatch(content, pattern, RegexOptions.IgnoreCase))
                    return SpamLevel.Mild;
            }

            // Kiểm tra lặp spam 3+ lần trong 24h
            lock (_lock)
            {
                if (_spamHistory.TryGetValue(senderId, out var history))
                {
                    var recent = history.Where(t => t > DateTime.UtcNow.AddHours(-24)).ToList();
                    if (recent.Count >= 3) return SpamLevel.Severe;
                }
            }

            return SpamLevel.None;
        }

        public void RecordSpam(string senderId)
        {
            lock (_lock)
            {
                if (!_spamHistory.ContainsKey(senderId))
                    _spamHistory[senderId] = new List<DateTime>();

                _spamHistory[senderId].Add(DateTime.UtcNow);

                // Nếu spam 3+ lần → blacklist
                var recent = _spamHistory[senderId]
                    .Where(t => t > DateTime.UtcNow.AddHours(-24)).ToList();
                if (recent.Count >= 3)
                    _blacklist.Add(senderId);
            }
        }

        public bool IsBlacklisted(string senderId)
        {
            lock (_lock) { return _blacklist.Contains(senderId); }
        }
    }
}