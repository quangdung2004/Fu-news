using AiAPI.Dtos;
using AiAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace AiAPI.Controllers;

[ApiController]
[Route("api/ai")]
public class AiController : ControllerBase
{
    private readonly AiTagService _svc;
    private readonly LearningCacheService _cache;

    public AiController(AiTagService svc, LearningCacheService cache)
    {
        _svc = svc;
        _cache = cache;
    }

    [HttpPost("suggest-tags")]
    public async Task<ActionResult<ApiResponse<List<SuggestedTag>>>> SuggestTags(
        [FromBody] SuggestTagsRequest req,
        CancellationToken ct)
    {
        var response = new ApiResponse<List<SuggestedTag>>();

        if (string.IsNullOrWhiteSpace(req.Content))
        {
            response.Success = false;
            response.Message = "Content is required";
            response.Errors = "Content cannot be empty";
            return BadRequest(response);
        }

        var tags = await _svc.SuggestAsync(req.Content, ct);

        response.Success = true;
        response.Message = "Suggest tags success";
        response.Data = tags;

        return Ok(response);
    }

    public class LearnRequest
    {
        public List<string> SelectedTags { get; set; } = new();
    }

    [HttpPost("learn")]
    public ActionResult<ApiResponse<object>> Learn([FromBody] LearnRequest req)
    {
        var response = new ApiResponse<object>();

        if (req.SelectedTags == null || req.SelectedTags.Count == 0)
        {
            response.Success = false;
            response.Message = "SelectedTags is required";
            response.Errors = "SelectedTags cannot be empty";
            return BadRequest(response);
        }

        _cache.Learn(req.SelectedTags);

        response.Success = true;
        response.Message = "Learn success";

        return Ok(response);
    }
}