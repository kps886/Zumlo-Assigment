using Microsoft.AspNetCore.Mvc;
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
        public IActionResult GetSummary(string id)
        {
            var session = _sessionService.GetSession(id);
            
            if (session == null)
                return NotFound(new { error = "Session not found" });

            if (session.Summary == null)
            {
                var summary = _sessionService.GenerateSummary(id);
                return Ok(summary);
            }

            return Ok(session.Summary);
        }
    }
}