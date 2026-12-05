using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ProfAlan.Shared.Services;

namespace ProfAlan.Features.Tutorials.Services;

public sealed class GeminiException(string message) : Exception(message);

public sealed record ChatTurn(bool FromUser, string Text);

// Calls Gemini straight from the browser with the student's own API key.
// The key lives only in this browser's storage and is never sent to Supabase.
public sealed class GeminiClient(HttpClient http, BrowserStorage storage)
{
    private const string KeyName = "profalan.gemini.key";
    private const string Endpoint = "https://generativelanguage.googleapis.com/v1beta/models/";
    private static readonly string[] Models = ["gemini-flash-lite-latest", "gemini-flash-latest"];
    private const int HistoryTurns = 6;
    private const int ModelTurnLength = 600;

    private string? key;
    private bool loaded;

    public event Action? KeyChanged;

    public bool Ready => !string.IsNullOrEmpty(key);

    public async Task LoadKeyAsync()
    {
        if (loaded) return;
        loaded = true;
        key = await storage.GetAsync(KeyName);
        KeyChanged?.Invoke();
    }

    public async Task UseKeyAsync(string value)
    {
        key = value.Trim();
        loaded = true;
        await storage.SetAsync(KeyName, key);
        KeyChanged?.Invoke();
    }

    public async Task ForgetKeyAsync()
    {
        key = null;
        await storage.RemoveAsync(KeyName);
        KeyChanged?.Invoke();
    }

    public async Task<string> ChatAsync(IReadOnlyList<ChatTurn> turns, string topic, CancellationToken cancel = default)
    {
        var last = turns.LastOrDefault(t => t.FromUser);
        if (last is null || PromptGuard.LooksLikeInjection(last.Text)) return PromptGuard.Refusal;

        var history = turns.TakeLast(HistoryTurns)
            .Where(t => !t.FromUser || !PromptGuard.LooksLikeInjection(t.Text))
            .Select(t => new
            {
                role = t.FromUser ? "user" : "model",
                parts = new[] { new { text = t.FromUser ? PromptGuard.Seal(t.Text) : PromptGuard.Clean(t.Text, ModelTurnLength) } }
            })
            .ToList();

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = PromptGuard.SystemRules(topic) } } },
            contents = history,
            generationConfig = new { temperature = 0.4, maxOutputTokens = 350 }
        };

        var reply = ReadText(await SendAsync(body, cancel)).Trim();
        return reply.Length == 0 || PromptGuard.Leaks(reply) ? PromptGuard.Refusal : reply;
    }

    private async Task<string> SendAsync(object body, CancellationToken cancel)
    {
        if (!Ready) throw new GeminiException("Add your Gemini API key to use the assistant.");
        GeminiException? failure = null;
        foreach (var model in Models)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{Endpoint}{model}:generateContent") { Content = JsonContent.Create(body) };
            request.Headers.Add("x-goog-api-key", key);
            HttpResponseMessage response;
            try
            {
                response = await http.SendAsync(request, cancel);
            }
            catch (HttpRequestException)
            {
                throw new GeminiException("Could not reach the Gemini API. Check your connection.");
            }

            using (response)
            {
                var text = await response.Content.ReadAsStringAsync(cancel);
                if (response.IsSuccessStatusCode) return text;
                failure = new GeminiException(Describe(response.StatusCode, text));
                // A missing or busy model falls through to the next one; anything else is the key or the request.
                if (response.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.ServiceUnavailable)) throw failure;
            }
        }
        throw failure!;
    }

    private static string ReadText(string response)
    {
        try
        {
            using var doc = JsonDocument.Parse(response);
            return doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException or InvalidOperationException)
        {
            throw new GeminiException("Gemini returned an unexpected answer. Try again.");
        }
    }

    private static string Describe(HttpStatusCode status, string body)
    {
        string? message = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            message = doc.RootElement.GetProperty("error").GetProperty("message").GetString();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
        }

        return status switch
        {
            HttpStatusCode.BadRequest when message?.Contains("API key", StringComparison.OrdinalIgnoreCase) == true => "Gemini did not accept this API key. Check it and enter it again.",
            HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized => "This API key is not allowed to use Gemini. Check it in Google AI Studio.",
            HttpStatusCode.NotFound => "The assistant is not available right now. Try again later.",
            HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout => message ?? "The assistant is busy. Try again in a moment.",
            HttpStatusCode.TooManyRequests => "Your key reached its rate limit. Wait a minute and try again.",
            _ => message ?? $"Gemini returned an error ({(int)status})."
        };
    }
}
