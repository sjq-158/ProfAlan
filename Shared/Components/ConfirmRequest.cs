namespace ProfAlan.Shared.Components;

public sealed record ConfirmRequest(string Title, string Message, string Action, Func<Task> Run, bool Danger = true)
{
    public ConfirmRequest(string title, string message, string action, Action run, bool danger = true)
        : this(title, message, action, () => { run(); return Task.CompletedTask; }, danger)
    {
    }
}
