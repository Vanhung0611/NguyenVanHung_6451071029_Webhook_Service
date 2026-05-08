using PAge_API.Models;

namespace PAge_API.Services
{
    /// <summary>
    /// Xử lý toàn bộ luồng Webhook:
    /// 1. Xác thực chữ ký HMAC-SHA256 từ Facebook
    /// 2. Parse payload JSON thành FacebookWebhookPayload
    /// 3. Normalize → NormalizedEvent
    /// 4. Publish vào Kafka topic raw_events
    /// </summary>
    public interface IWebhookService
    {
        /// Xác thực chữ ký X-Hub-Signature-256 do Facebook gửi kèm request.
        /// Trả về true nếu hợp lệ, false nếu bị giả mạo.

        bool VerifySignature(string rawBody, string? signatureHeader);

        /// Xử lý toàn bộ webhook event:
        /// parse → normalize → publish Kafka.
        Task HandleAsync(string rawBody);

        /// Xử lý GET request dùng cho bước verify webhook với Facebook
        /// (Facebook gọi GET /webhook?hub.mode=subscribe&hub.challenge=...&hub.verify_token=...)
        /// Trả về hub.challenge nếu verify_token hợp lệ, null nếu không.
        string? VerifyWebhook(string mode, string verifyToken, string challenge);
    }
}