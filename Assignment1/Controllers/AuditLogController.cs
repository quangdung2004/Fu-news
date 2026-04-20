using Assignment1.dto;
using Assignment1.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assignment1.Controllers
{
    [ApiController]
    [Route("api/auditlog")]
    [Authorize(Roles = "Admin")]
    public class AuditLogController : ControllerBase
    {
        private readonly IAuditLogService _service;

        public AuditLogController(IAuditLogService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> Get(
            string? entity,
            short? userId,
            DateTime? from,
            DateTime? to,
            int page = 1,
            int pageSize = 20)
        {
            var data = await _service.GetAsync(entity, userId, from, to, page, pageSize);

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "OK",
                Data = data
            });
        }
    }

}
