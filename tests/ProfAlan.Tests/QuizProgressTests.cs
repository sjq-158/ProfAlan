using ProfAlan.Features.Quizzes.Models;
using ProfAlan.Features.Quizzes.Services;

namespace ProfAlan.Tests;

public class QuizProgressTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    [Fact]
    public void Streak_counts_consecutive_days_ending_today_or_yesterday()
    {
        Assert.Equal(3, LearnerStats.Streak([Today, Today.AddDays(-1), Today.AddDays(-2), Today.AddDays(-5)], Today));
        Assert.Equal(2, LearnerStats.Streak([Today.AddDays(-1), Today.AddDays(-2)], Today));
        Assert.Equal(0, LearnerStats.Streak([Today.AddDays(-2)], Today));
    }

    [Fact]
    public void Xp_and_completion_use_the_best_attempt_per_quiz()
    {
        var quiz = Guid.NewGuid();
        var other = Guid.NewGuid();
        var at = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
        var stats = LearnerStats.From(
        [
            new Submission(Guid.NewGuid(), quiz, "s", "S", "", 3, 5, at),
            new Submission(Guid.NewGuid(), quiz, "s", "S", "", 5, 5, at),
            new Submission(Guid.NewGuid(), other, "s", "S", "", 1, 4, at)
        ], Today);

        Assert.Equal(5 * LearnerStats.XpPerPassedCase + LearnerStats.XpPerfectBonus + 1 * LearnerStats.XpPerPassedCase, stats.Xp);
        Assert.Equal([quiz], stats.Completed);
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
}
