using Microsoft.AspNetCore.Mvc;
using Zumlo.Gateway.Attributes;
using Zumlo.Gateway.Models;
using Zumlo.Gateway.Services;

namespace Zumlo.Gateway.Controllers
{
    [ApiController]
    [Route("sessions")]
    public class SessionsController : ControllerBase
    {
        private readonly SessionService _sessionService;

        public SessionsController(SessionService sessionService)
        {
            _sessionService = sessionService;
        }

        [HttpGet("{id}/summary")]
        [MockAuth]
        public async Task<IActionResult> GetSummary(string id)
        {
            SessionState? session = _sessionService.GetSession(id);
            
            if (session == null)
                return NotFound(new { error = "Session not found" });

            if (session.Summary == null)
            {
                SessionSummary? summary = await _sessionService.LoadSummaryAsync(id);
                if (summary == null)
                {
                    return NotFound(new { error = "Session summary not found" });
                }
                return Ok(summary);
            }

            return Ok(session.Summary);
        }
    }
}