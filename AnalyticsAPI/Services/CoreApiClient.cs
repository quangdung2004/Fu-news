namespace AnalyticsApi.Services;

public class CoreApiClient
{
    private readonly IHttpClientFactory _factory;

    public CoreApiClient(IHttpClientFactory factory)
    {
        _factory = factory;
    }

    public async Task<string> GetRawAsync(string path)
    {
        var client = _factory.CreateClient("CoreApi");
        var response = await client.GetAsync(path);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<T> GetAsync<T>(string path)
    {
        var client = _factory.CreateClient("CoreApi");
        var resp = await client.GetAsync(path);
        var raw = await resp.Content.ReadAsStringAsync();

        if (!resp.IsSuccessStatusCode)
            throw new Exception($"Core API error {(int)resp.StatusCode}: {raw}");

        var data = await resp.Content.ReadFromJsonAsync<T>();
        if (data == null) throw new Exception("Core API returned null JSON");
        return data;
    }
}