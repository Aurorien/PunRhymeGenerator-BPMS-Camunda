using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PunRhyme.Core.Llm;

public sealed record GeminiSettings(string ApiKey, IReadOnlyList<string> Models);

public sealed class GeminiException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

/// <summary>
/// Calls Gemini's generateContent REST endpoint and parses the JSON answer.
/// Each model has its own free-tier quota, so when one is used up, busy or gone, the next is tried.
/// </summary>
public sealed class GeminiClient(HttpClient http, GeminiSettings settings)
{
    public static readonly IReadOnlyList<string> DefaultModels =
        ["gemini-2.5-flash-lite", "gemini-3.5-flash-lite", "gemini-3.1-flash-lite", "gemini-2.5-flash"];

    private static readonly HttpStatusCode[] TryNextModel =
        [HttpStatusCode.TooManyRequests, HttpStatusCode.ServiceUnavailable, HttpStatusCode.NotFound];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<T> GenerateJsonAsync<T>(string prompt, double temperature, CancellationToken ct = default)
    {
        GeminiException? lastError = null;
        foreach (var model in settings.Models)
        {
            try
            {
                var text = await GenerateAsync(model, prompt, temperature, ct);
                return JsonSerializer.Deserialize<T>(text, Json)
                    ?? throw new GeminiException(HttpStatusCode.BadGateway, $"{model} returned empty JSON");
            }
            catch (GeminiException e) when (TryNextModel.Contains(e.Status))
            {
                lastError = e;
            }
        }
        throw lastError ?? new GeminiException(HttpStatusCode.InternalServerError, "No Gemini models configured");
    }

    private async Task<string> GenerateAsync(string model, string prompt, double temperature, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent")
        {
            Content = JsonContent.Create(new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } },
                generationConfig = new { temperature, candidateCount = 1, responseMimeType = "application/json" },
            }),
        };
        request.Headers.Add("x-goog-api-key", settings.ApiKey);

        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new GeminiException(response.StatusCode, $"{model} failed with {(int)response.StatusCode}: {Truncate(body)}");
        }

        var text = JsonNode.Parse(body)?["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.GetValue<string>();
        return string.IsNullOrWhiteSpace(text)
            ? throw new GeminiException(HttpStatusCode.BadGateway, $"{model} gave no text: {Truncate(body)}")
            : text;
    }

    private static string Truncate(string s) => s.Length <= 300 ? s : s[..300] + "…";
}
