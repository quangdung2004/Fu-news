using AnalyticsApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AnalyticsApi.Controllers
{
    [ApiController]
    [Route("api/analytics")]
    public class AnalyticsController : ControllerBase
    {
        private readonly AnalyticsService _service;

        public AnalyticsController(AnalyticsService service)
        {
            _service = service;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> Dashboard([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            var data = await _service.GetDashboardAsync(from, to);
            return Ok(new { success = true, data });
        }
    }
}