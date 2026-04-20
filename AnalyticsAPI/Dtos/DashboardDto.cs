namespace AnalyticsApi.Dtos
{
    public class ReportResponseDto
    {
        public List<GroupedStatDto> ByCategory { get; set; } = new();
        public List<GroupedStatDto> ByAuthor { get; set; } = new();
        public int TotalActive { get; set; }
        public int TotalInactive { get; set; }
    }

    public class GroupedStatDto
    {
        public string Key { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}