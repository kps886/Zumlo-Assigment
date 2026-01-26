using Microsoft.AspNetCore.Mvc;
using Zumlo.Gateway.Models;
using Zumlo.Gateway.Services;

namespace Zumlo.Gateway.Controllers
{
    [ApiController]
    public class InsightsController : ControllerBase
    {
        private readonly InsightsService _insightsService;

        public InsightsController(InsightsService insightsService)
        {
            _insightsService = insightsService;
        }

        [HttpPost("/signals/device")]
        public IActionResult PostDeviceSignal([FromBody] DeviceSignal signal)
        {
            _insightsService.AddDeviceSignal(signal);
            return Ok(new { message = "Device signal received" });
        }

        [HttpPost("/signals/mood")]
        public IActionResult PostMoodSignal([FromBody] MoodSignal signal)
        {
            _insightsService.AddMoodSignal(signal);
            return Ok(new { message = "Mood signal received" });
        }

        [HttpGet("/insights/daily")]
        public IActionResult GetDailyInsight([FromQuery] DateTime date)
        {
            if (date == default) date = DateTime.Today;
            DailyInsight insight = _insightsService.GenerateInsight(date);
            return Ok(insight);
        }

        [HttpPost("/signals/chat-summary")]
        public IActionResult PostChatSummary([FromBody] SessionSummary summary)
        {
            _insightsService.AddChatSummary(summary);
            return Ok(new { message = "Chat summary received" });
        }
    }
}