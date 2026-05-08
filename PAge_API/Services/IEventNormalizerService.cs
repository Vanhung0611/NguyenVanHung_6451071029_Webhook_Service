using PAge_API.Models;

namespace PAge_API.Services
{
 
    /// Normalize payload Facebook Webhook thành NormalizedEvent schema chuẩn
    /// để Core Service xử lý thống nhất dù là comment hay message.
    public interface IEventNormalizerService
    {
        /// Nhận FacebookWebhookPayload thô, trả về danh sách NormalizedEvent
        /// (1 payload có thể chứa nhiều entry / nhiều event)
        List<NormalizedEvent> Normalize(FacebookWebhookPayload payload, string rawJson);
    }
}