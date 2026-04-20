namespace AiAPI.Options
{
    public sealed class OpenRouterOptions
    {
        public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1";
        public string Model { get; set; } = "openai/gpt-4o-mini";
    }
}
