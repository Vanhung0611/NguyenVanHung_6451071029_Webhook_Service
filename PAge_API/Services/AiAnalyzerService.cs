using PAge_API.Models;
using System.Text;
using System.Text.Json;

namespace PAge_API.Services
{
   

    public class AiAnalyzerService : IAiAnalyzerService
    {
        private readonly HttpClient _http;
        private readonly ILogger<AiAnalyzerService> _logger;
        private readonly string _apiKey;

        public AiAnalyzerService(HttpClient http, IConfiguration config, ILogger<AiAnalyzerService> logger)
        {
            _http = http;
            _logger = logger;
            _apiKey = config["Groq:ApiKey"] ?? "";
        }

        public async Task<AiAnalysisResult> AnalyzeAsync(string content)
        {
            var prompt = $$"""
             Phân tích comment Facebook sau và trả về JSON (KHÔNG kèm markdown, KHÔNG giải thích):
             {
               "intent": "ask_price|complain|praise|spam|other",
               "sentiment": "positive|negative|neutral",
               "is_spam": true/false,
               "spam_reason": "lý do nếu là spam, null nếu không",
               "confidence": 0.0-1.0
             }
             Comment: "{{content}}"
             """;


            var requestBody = new
            {
                model = "llama-3.1-8b-instant",
                max_tokens = 300,
                messages = new[] { new { role = "user", content = prompt } }
            };

            var request = new HttpRequestMessage(HttpMethod.Post,
                "https://api.groq.com/openai/v1/chat/completions");
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = new StringContent(
                JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            var response = await _http.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();
            _logger.LogInformation("Groq raw response: {Body}", responseBody);

            try
            {
                var doc = JsonDocument.Parse(responseBody);

                if (doc.RootElement.TryGetProperty("error", out var error))
                {
                    _logger.LogError("❌ Groq API error: {Error}", error.ToString());
                    return new AiAnalysisResult { Intent = "other", Sentiment = "neutral" };
                }

                var text = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? "{}";

                text = text.Replace("```json", "").Replace("```", "").Trim();
                _logger.LogInformation("Groq parsed text: {Text}", text);

                return JsonSerializer.Deserialize<AiAnalysisResult>(text,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new AiAnalysisResult { Intent = "other", Sentiment = "neutral" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Parse Groq response thất bại. Body: {Body}", responseBody);
                return new AiAnalysisResult { Intent = "other", Sentiment = "neutral" };
            }
        }
    }
}