public interface IEmbed
{
    string Key { get; }
    Task<float[]> Embed(string input, CancellationToken ct);
}
public class Local : IEmbed
{
    public string Key => "jina-974fdefe";
    public static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
    { BaseAddress = new("http://127.0.0.1:18662"), Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = 65536 };
    public async Task<float[]> Embed(string input, CancellationToken ct)
    {
        using var response = await Client.PostAsync("/embed", new StringContent(System.Text.Json.JsonSerializer.Serialize(input)), ct);
        return await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<float[]>(ct) ?? throw new InvalidDataException();
    }
}
public class Fixture : IEmbed
{
    public string Key => "fixture";
    public Task<float[]> Embed(string input, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        float[] v = new float[512];
        foreach (var word in input.ToLowerInvariant().Split(' ')) v[Convert.ToInt32(Parser.Hash(word)[..3], 16) % 512]++;
        return Task.FromResult(v);
    }
}
