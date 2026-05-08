using Microsoft.AspNetCore.Mvc;
using PAge_API.Services;

namespace PAge_API.Controllers
{
    [ApiController]
    [Route("webhook")]
    public class WebhookController : ControllerBase
    {
        private readonly IWebhookService _webhookService;
        private readonly ILogger<WebhookController> _logger;

        public WebhookController(IWebhookService webhookService, ILogger<WebhookController> logger)
        {
            _webhookService = webhookService;
            _logger         = logger;
        }

        // GET /webhook  →  Facebook verify subscription
        [HttpGet]
        public IActionResult Verify(
            [FromQuery(Name = "hub.mode")]         string? mode,
            [FromQuery(Name = "hub.verify_token")] string? verifyToken,
            [FromQuery(Name = "hub.challenge")]    string? challenge)
        {
            if (string.IsNullOrWhiteSpace(mode) || string.IsNullOrWhiteSpace(verifyToken) || string.IsNullOrWhiteSpace(challenge))
                return BadRequest("Thiếu tham số hub.*");

            var result = _webhookService.VerifyWebhook(mode, verifyToken, challenge);
            return result == null ? Forbid() : Ok(result);
        }

        // POST /webhook  →  Nhận event từ Facebook (comment / message / reaction)
        // POST /webhook  →  Nhận event từ Facebook (comment / message / reaction)
        [HttpPost]
        [Consumes("application/json")]
        public async Task<IActionResult> Receive([FromBody] System.Text.Json.JsonDocument payload)
        {
            var rawBody = payload.RootElement.GetRawText();

            _ = Task.Run(async () =>
            {
                try { await _webhookService.HandleAsync(rawBody); }
                catch (Exception ex) { _logger.LogError(ex, "Lỗi xử lý webhook nền."); }
            });
            return Ok(new { status = "EVENT_RECEIVED" });
        }

        // GET /webhook/health
        [HttpGet("health")]
        public IActionResult Health() => Ok(new { status = "ok", service = "webhook-service", time = DateTime.UtcNow });
    }
}