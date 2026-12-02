namespace ProfAlan.Features.Classes.Models;

/// <summary>One student's points in a class: what the teacher has awarded so far out of what was possible.</summary>
public sealed record StudentStanding(
    int Rank,
    string StudentId,
    string StudentName,
    int Earned,
    int Possible,
    int Checked,
    int Correct,
    int Awaiting,
    int Missing)
{
    public double Percent => Possible == 0 ? 0 : 100.0 * Earned / Possible;
}

/// <summary>The class performance summary the teacher sees.</summary>
public sealed record ClassSummary(
    IReadOnlyList<StudentStanding> Standings,
    int PossiblePoints,
    double AveragePercent,
    double MedianPercent,
    int AwaitingCheck)
{
    public StudentStanding? Highest => Standings.Count == 0 ? null : Standings[0];
    public StudentStanding? Lowest => Standings.Count == 0 ? null : Standings[^1];
}
