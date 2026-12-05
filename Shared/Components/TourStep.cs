namespace ProfAlan.Shared.Components;

public sealed record TourStep(string? Target, string Title, string Body, string? Task = null, Func<bool>? Done = null);
