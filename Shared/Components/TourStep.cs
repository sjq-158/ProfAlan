namespace ProfAlan.Shared.Components;

/// <summary>
/// One stop on a guided tour. <paramref name="Target"/> is a CSS selector for the element to
/// spotlight (null for a centred welcome card). When <paramref name="Task"/> is set the step asks
/// the reader to do something, and <paramref name="Done"/> reports when they have.
/// </summary>
public sealed record TourStep(string? Target, string Title, string Body, string? Task = null, Func<bool>? Done = null);
