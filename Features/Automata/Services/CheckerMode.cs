using ProfAlan.Shared.Services;

namespace ProfAlan.Features.Automata.Services;

/// <summary>
/// Whether the checkers re-check on every edit (the default) or only when Check now is pressed.
/// One setting for every checker, remembered in this browser.
/// </summary>
public sealed class CheckerMode(BrowserStorage storage)
{
    private const string Key = "profalan.checker.auto";
    private bool loaded;

    public bool Auto { get; private set; } = true;

    public event Action? Changed;

    public async Task LoadAsync()
    {
        if (loaded) return;
        loaded = true;
        Auto = await storage.GetAsync(Key) != "off";
        Changed?.Invoke();
    }

    public async Task SetAutoAsync(bool auto)
    {
        Auto = auto;
        await storage.SetAsync(Key, auto ? "on" : "off");
        Changed?.Invoke();
    }
}
