using ProfAlan.Features.Quizzes.Models;

namespace ProfAlan.Features.Quizzes.Services;

/// <summary>XP, streak and completed levels, all derived from a student's submissions.</summary>
public sealed record LearnerStats(int Xp, int StreakDays, IReadOnlySet<Guid> Completed)
{
    public const int XpPerPassedCase = 2;
    public const int XpPerfectBonus = 10;

    public static LearnerStats From(IEnumerable<Submission> submissions, DateOnly today)
    {
        var list = submissions.ToList();
        var best = list.GroupBy(s => s.QuizId).Select(g => g.MaxBy(s => s.Passed * 1.0 / Math.Max(1, s.Total))!).ToList();

        var xp = best.Sum(s => s.Passed * XpPerPassedCase + (s.IsPerfect ? XpPerfectBonus : 0));
        var completed = best.Where(s => s.IsPerfect).Select(s => s.QuizId).ToHashSet();
        return new LearnerStats(xp, Streak(list.Select(s => DateOnly.FromDateTime(s.CreatedAt.ToLocalTime().DateTime)), today), completed);
    }

    /// <summary>Consecutive days with at least one submission, ending today or, if nothing yet today, yesterday.</summary>
    public static int Streak(IEnumerable<DateOnly> activeDays, DateOnly today)
    {
        var days = activeDays.ToHashSet();
        var day = days.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (days.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }
}
