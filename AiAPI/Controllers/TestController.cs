using AiAPI.Options;
using AiAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AiAPI.Controllers;

[ApiController]
[Route("api/test")]
public sealed class TestController : ControllerBase
{
    private readonly OpenRouterClient _client;
    private readonly OpenRouterOptions _opt;

    public TestController(OpenRouterClient client, IOptions<OpenRouterOptions> opt)
    {
        _client = client;
        _opt = opt.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var result = await _client.ChatAsync(
            _opt.Model,
            "You are a helpful assistant.",
            "Say hello in 5 words.",
            ct);

        return Ok(new { ok = true, result });
    }
}