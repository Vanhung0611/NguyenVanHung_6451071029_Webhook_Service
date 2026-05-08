using System.Text;
using System.Text.Json;

namespace PAge_API.Services
{
    public interface IFacebookActionService
    {
        Task HideCommentAsync(string commentId);
        Task ReplyCommentAsync(string commentId, string message);
    }

    public class FacebookActionService : IFacebookActionService
    {
        private readonly HttpClient _http;
        private readonly ILogger<FacebookActionService> _logger;
        private readonly string _pageToken;

        public FacebookActionService(HttpClient http, IConfiguration config,
            ILogger<FacebookActionService> logger)
        {
            _http = http;
            _logger = logger;
            _pageToken = config["Facebook:PageAccessToken"] ?? "";
        }

        public async Task HideCommentAsync(string commentId)
        {
            var url = $"https://graph.facebook.com/v19.0/{commentId}";
            var body = new { is_hidden = true, access_token = _pageToken };
            var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await _http.PostAsync(url, content);
            _logger.LogInformation("🙈 Hide comment {Id} → {Status}", commentId, response.StatusCode);
        }

        public async Task ReplyCommentAsync(string commentId, string message)
        {
            var url = $"https://graph.facebook.com/v19.0/{commentId}/comments";
            var body = new { message, access_token = _pageToken };
            var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await _http.PostAsync(url, content);
            var responseBody = await response.Content.ReadAsStringAsync(); // Thêm dòng này
            _logger.LogInformation("Reply comment {Id} → {Status} | Body: {Body}",
                commentId, response.StatusCode, responseBody); // Log thêm responseBody
        }
    }
}