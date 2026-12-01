using ProfAlan.Shared.Services;

namespace ProfAlan.Features.Tutorials.Services;

/// <summary>Remembers, in this browser, the last tutorial opened, which topics were completed and the answers given in each check.</summary>
public sealed class TutorialProgress(BrowserStorage storage)
{
    private const string LastKey = "profalan.tutorials.last";
    private const string DoneKey = "profalan.tutorials.done";
    private const string AnswersKey = "profalan.tutorials.answers";

    public async Task<string?> LastOpenedAsync() => await storage.GetAsync(LastKey);

    public ValueTask MarkOpenedAsync(string slug) => storage.SetAsync(LastKey, slug);

    public async Task<IReadOnlySet<string>> CompletedAsync() =>
        (await storage.GetJsonAsync<HashSet<string>>(DoneKey)) ?? [];

    public async Task MarkCompletedAsync(string slug)
    {
        var done = (await storage.GetJsonAsync<HashSet<string>>(DoneKey)) ?? [];
        if (done.Add(slug)) await storage.SetJsonAsync(DoneKey, done);
    }

    /// <summary>The option picked for each question of a topic's check; null where it has not been answered yet.</summary>
    public async Task<int?[]> AnswersAsync(string slug, int count)
    {
        var all = (await storage.GetJsonAsync<Dictionary<string, int?[]>>(AnswersKey)) ?? [];
        return all.TryGetValue(slug, out var picks) && picks.Length == count ? picks : new int?[count];
    }

    public async Task SaveAnswersAsync(string slug, int?[] picks)
    {
        var all = (await storage.GetJsonAsync<Dictionary<string, int?[]>>(AnswersKey)) ?? [];
        all[slug] = picks;
        await storage.SetJsonAsync(AnswersKey, all);
    }
}
