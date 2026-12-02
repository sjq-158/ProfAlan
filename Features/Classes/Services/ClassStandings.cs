using ProfAlan.Features.Classes.Models;

namespace ProfAlan.Features.Classes.Services;

/// <summary>
/// Ranks students by the points the teacher has awarded on published questions. Students with
/// equal points share a rank (1, 2, 2, 4), and answers not checked yet count as zero for now.
/// </summary>
public static class ClassStandings
{
    public static ClassSummary Summarize(IEnumerable<ClassMember> members, IEnumerable<ClassQuestion> questions, IEnumerable<ClassAnswer> answers)
    {
        var published = questions.Where(q => q.IsPublished).ToList();
        var possible = published.Sum(q => q.Points);
        var publishedIds = published.Select(q => q.Id).ToHashSet();
        var relevant = answers.Where(a => publishedIds.Contains(a.QuestionId)).ToList();

        var rows = members.Select(m =>
            {
                var mine = relevant.Where(a => a.StudentId == m.StudentId).ToList();
                var graded = mine.Where(a => a.IsChecked).ToList();
                return new StudentStanding(0, m.StudentId, m.StudentName,
                    graded.Sum(a => a.PointsAwarded ?? 0), possible, graded.Count, graded.Count(a => a.IsCorrect == true),
                    mine.Count(a => !a.IsChecked), published.Count - mine.Count);
            })
            .OrderByDescending(s => s.Earned)
            .ThenBy(s => s.StudentName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var ranked = new List<StudentStanding>();
        for (var i = 0; i < rows.Count; i++)
        {
            var rank = i > 0 && rows[i].Earned == rows[i - 1].Earned ? ranked[i - 1].Rank : i + 1;
            ranked.Add(rows[i] with { Rank = rank });
        }

        var percents = ranked.Select(s => s.Percent).OrderBy(p => p).ToList();
        var median = percents.Count == 0 ? 0
            : percents.Count % 2 == 1 ? percents[percents.Count / 2]
            : (percents[percents.Count / 2 - 1] + percents[percents.Count / 2]) / 2;
        var enrolled = ranked.Select(s => s.StudentId).ToHashSet();
        return new ClassSummary(ranked, possible, percents.Count == 0 ? 0 : percents.Average(), median,
            relevant.Count(a => !a.IsChecked && enrolled.Contains(a.StudentId)));
    }
}
