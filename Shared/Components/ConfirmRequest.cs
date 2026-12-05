namespace ProfAlan.Shared.Components;

/// <summary>A question for <see cref="ConfirmDialog"/>: what is asked, the confirm button's label and what runs on confirm.</summary>
public sealed record ConfirmRequest(string Title, string Message, string Action, Func<Task> Run, bool Danger = true)
{
    public ConfirmRequest(string title, string message, string action, Action run, bool danger = true)
        : this(title, message, action, () => { run(); return Task.CompletedTask; }, danger)
    {
    }
}
