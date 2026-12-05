using ProfAlan.Features.Classes.Models;
using ProfAlan.Features.Classes.Services;

namespace ProfAlan.Tests;

public class ClassStandingsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);

    private static ClassAnswer Answer(ClassQuestion q, string student, int? points, bool? correct = null) => new()
    {
        QuestionId = q.Id,
        ClassId = q.ClassId,
        StudentId = student,
        StudentName = student,
        IsCorrect = points is null ? null : correct ?? points == q.Points,
        PointsAwarded = points,
        CheckedAt = points is null ? null : At
    };

    [Fact]
    public void Ranks_by_awarded_points_and_finds_highest_and_lowest()
    {
        var q1 = new ClassQuestion { Points = 10, IsPublished = true };
        var q2 = new ClassQuestion { Points = 20, IsPublished = true };
        var draft = new ClassQuestion { Points = 50, IsPublished = false };
        ClassMember[] members = [new("ana", "Ana", At), new("ben", "Ben", At), new("cy", "Cy", At), new("dee", "Dee", At)];

        var summary = ClassStandings.Summarize(members, [q1, q2, draft],
        [
            Answer(q1, "ana", 10), Answer(q2, "ana", 15, correct: false),
            Answer(q1, "ben", 10), Answer(q2, "ben", 15, correct: false),
            Answer(q1, "cy", 5, correct: false), Answer(q2, "cy", null),
            Answer(draft, "dee", 50)
        ]);

        Assert.Equal(30, summary.PossiblePoints);
        Assert.Equal(["Ana", "Ben", "Cy", "Dee"], summary.Standings.Select(s => s.StudentName));
        Assert.Equal([1, 1, 3, 4], summary.Standings.Select(s => s.Rank));
        Assert.Equal("Ana", summary.Highest!.StudentName);
        Assert.Equal("Dee", summary.Lowest!.StudentName);
        Assert.Equal(0, summary.Lowest.Earned);
        Assert.Equal(2, summary.Lowest.Missing);
        Assert.Equal(1, summary.AwaitingCheck);

        var cy = summary.Standings.Single(s => s.StudentId == "cy");
        Assert.Equal((5, 1, 0, 1, 0), (cy.Earned, cy.Checked, cy.Correct, cy.Awaiting, cy.Missing));
        Assert.Equal((25.0 + 25 + 5) / 30 * 100 / 4, summary.AveragePercent, 6);
    }

    [Fact]
    public void An_empty_class_has_no_highest_or_lowest()
    {
        var summary = ClassStandings.Summarize([], [], []);
        Assert.Null(summary.Highest);
        Assert.Null(summary.Lowest);
        Assert.Equal(0, summary.AveragePercent);
    }

    [Fact]
    public void Join_codes_are_six_unambiguous_characters()
    {
        var code = JoinCodes.New();
        Assert.True(JoinCodes.IsWellFormed(code));
        Assert.DoesNotContain(code, c => c is '0' or 'O' or '1' or 'I');
        Assert.Equal("ABCDEF", JoinCodes.Normalize(" abc-def "));
        Assert.False(JoinCodes.IsWellFormed("ABC10O"));
    }

    [Fact]
    public void An_activity_closes_once_its_deadline_passes()
    {
        Assert.False(new ClassActivity().IsClosed);
        Assert.False(new ClassActivity { DueAt = DateTimeOffset.UtcNow.AddHours(1) }.IsClosed);
        Assert.True(new ClassActivity { DueAt = DateTimeOffset.UtcNow.AddMinutes(-1) }.IsClosed);
    }
}
