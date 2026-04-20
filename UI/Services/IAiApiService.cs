// =============================================================================
// File: Services/IAiApiService.cs
// Purpose: Interface for AI API service (suggest-tags, learn).
// =============================================================================

namespace UI.Services
{
    /// <summary>
    /// Abstracts calls to the AI API for tag suggestions and learning.
    /// </summary>
    public interface IAiApiService
    {
        /// <summary>
        /// Calls POST /api/ai/suggest-tags with article content.
        /// Returns list of suggested tags with confidence scores.
        /// </summary>
        Task<AiSuggestTagsResult> SuggestTagsAsync(string content, HttpContext httpContext);

        /// <summary>
        /// Calls POST /api/ai/learn with selected tags (best-effort, non-blocking).
        /// </summary>
        Task<bool> LearnTagsAsync(List<string> selectedTags, HttpContext httpContext);
    }

    // ── DTOs for AI API responses ──

    public class SuggestedTagDto
    {
        public string Tag { get; set; } = string.Empty;
        public double Confidence { get; set; }
    }

    public class AiSuggestTagsResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public List<SuggestedTagDto> Tags { get; set; } = new();
    }
}
