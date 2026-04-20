// =============================================================================
// File: dto/response/ODataNewsArticleDto.cs
// Purpose: DTO for deserializing OData response from Core API
//          when using $expand=Category,Tags
// =============================================================================

namespace UI.dto.response
{
    /// <summary>
    /// Maps the OData expanded news article object.
    /// OData returns nested Category/Tag objects instead of flat fields.
    /// </summary>
    public class ODataNewsArticleDto
    {
        public string? NewsArticleId { get; set; }
        public string? NewsTitle { get; set; }
        public string? Headline { get; set; }
        public string? NewsContent { get; set; }
        public string? NewsSource { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public bool? NewsStatus { get; set; }

        // OData $expand=Category returns a nested object
        public ODataCategoryDto? Category { get; set; }

        // OData $expand=Tags returns a nested list
        public List<ODataTagDto>? Tags { get; set; }
    }

    public class ODataCategoryDto
    {
        public short? CategoryId { get; set; }
        public string? CategoryName { get; set; }
    }

    public class ODataTagDto
    {
        public int TagId { get; set; }
        public string? TagName { get; set; }
    }
}
