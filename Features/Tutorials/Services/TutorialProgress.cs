using ProfAlan.Shared.Services;

namespace ProfAlan.Features.Tutorials.Services;

/// <summary>Remembers, in this browser, the last tutorial opened and which topic checks were passed.</summary>
public sealed class TutorialProgress(BrowserStorage storage)
{
    private const string LastKey = "profalan.tutorials.last";
    private const string DoneKey = "profalan.tutorials.done";

    public async Task<string?> LastOpenedAsync() => await storage.GetAsync(LastKey);

    public ValueTask MarkOpenedAsync(string slug) => storage.SetAsync(LastKey, slug);

    public async Task<IReadOnlySet<string>> CompletedAsync() =>
        (await storage.GetJsonAsync<HashSet<string>>(DoneKey)) ?? [];

    public async Task MarkCompletedAsync(string slug)
    {
        var done = (await storage.GetJsonAsync<HashSet<string>>(DoneKey)) ?? [];
        if (done.Add(slug)) await storage.SetJsonAsync(DoneKey, done);
    }
}
