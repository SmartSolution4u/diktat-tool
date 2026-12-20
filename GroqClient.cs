using System.Net.Http.Headers;
using System.Text.Json;

namespace DiktatTool;

public class GroqClient
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly string _apiKey;
    private readonly string _model;

    public GroqClient(string apiKey, string? model = null)
    {
        _apiKey = apiKey;
        _model  = string.IsNullOrWhiteSpace(model) ? "whisper-large-v3-turbo" : model;
    }

    public async Task<string> TranscribeAsync(string wavPath)
    {
        var bytes = await File.ReadAllBytesAsync(wavPath);

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(file, "file", "audio.wav");
        form.Add(new StringContent(_model), "model");
        form.Add(new StringContent("de"), "language");

        var req = new HttpRequestMessage(HttpMethod.Post,
            "https://api.groq.com/openai/v1/audio/transcriptions") { Content = form };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

        var resp = await _http.SendAsync(req);
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Groq {(int)resp.StatusCode}: {await resp.Content.ReadAsStringAsync()}");

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("text").GetString()?.Trim() ?? "";
    }
}
