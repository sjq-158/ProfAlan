using ProfAlan.Features.Auth.Services;
using ProfAlan.Features.Classes.Models;
using ProfAlan.Shared.Services;

namespace ProfAlan.Features.Classes.Services;

/// <summary>
/// Browser-only classwork for demo mode, shared by every demo account in this browser so a
/// teacher account and a student account can try the whole flow. It applies the same rules as
/// the database: only published questions for students, and no changes after checking.
/// </summary>
public sealed class DemoClassworkRepository(BrowserStorage storage, AuthSession auth, IClassroomRepository classes) : IClassworkRepository
{
    private const string ActivitiesKey = "profalan.demo.class-activities";
    private const string QuestionsKey = "profalan.demo.class-questions";
    private const string KeysKey = "profalan.demo.answer-keys";
    private const string AnswersKey = "profalan.demo.class-answers";

    public async Task<IReadOnlyList<ClassActivity>> ActivitiesAsync(Guid classId) =>
        (await LoadAsync<ClassActivity>(ActivitiesKey)).Where(a => a.ClassId == classId).OrderBy(a => a.Position).ThenBy(a => a.CreatedAt).ToList();

    public async Task<ClassActivity> SaveActivityAsync(ClassActivity activity)
    {
        if (!await IsTeacherAsync(activity.ClassId)) throw new ClassworkException("Only the class teacher can add activities.");
        var all = await LoadAsync<ClassActivity>(ActivitiesKey);
        all.RemoveAll(a => a.Id == activity.Id);
        all.Add(activity);
        await storage.SetJsonAsync(ActivitiesKey, all);
        return activity;
    }

    public async Task DeleteActivityAsync(Guid activityId)
    {
        var all = await LoadAsync<ClassActivity>(ActivitiesKey);
        all.RemoveAll(a => a.Id == activityId);
        await storage.SetJsonAsync(ActivitiesKey, all);
        foreach (var q in (await LoadAsync<ClassQuestion>(QuestionsKey)).Where(q => q.ActivityId == activityId)) await DeleteQuestionAsync(q.Id);
    }

    public async Task<IReadOnlyList<ClassQuestion>> QuestionsAsync(Guid classId)
    {
        var teaching = await IsTeacherAsync(classId);
        return (await LoadAsync<ClassQuestion>(QuestionsKey))
            .Where(q => q.ClassId == classId && (teaching || q.IsPublished))
            .OrderBy(q => q.Position).ThenBy(q => q.CreatedAt)
            .ToList();
    }

    public async Task<ClassQuestion?> QuestionAsync(Guid questionId)
    {
        var question = (await LoadAsync<ClassQuestion>(QuestionsKey)).FirstOrDefault(q => q.Id == questionId);
        if (question is null) return null;
        return question.IsPublished || await IsTeacherAsync(question.ClassId) ? question : null;
    }

    public async Task<ClassQuestion> SaveQuestionAsync(ClassQuestion question)
    {
        if (!await IsTeacherAsync(question.ClassId)) throw new ClassworkException("Only the class teacher can add questions.");
        if (!(await ActivitiesAsync(question.ClassId)).Any(a => a.Id == question.ActivityId)) throw new ClassworkException("Choose an activity for the question.");
        var all = await LoadAsync<ClassQuestion>(QuestionsKey);
        all.RemoveAll(q => q.Id == question.Id);
        all.Add(question);
        await storage.SetJsonAsync(QuestionsKey, all);
        return question;
    }

    public async Task DeleteQuestionAsync(Guid questionId)
    {
        var all = await LoadAsync<ClassQuestion>(QuestionsKey);
        all.RemoveAll(q => q.Id == questionId);
        await storage.SetJsonAsync(QuestionsKey, all);
        var answers = await LoadAsync<ClassAnswer>(AnswersKey);
        answers.RemoveAll(a => a.QuestionId == questionId);
        await storage.SetJsonAsync(AnswersKey, answers);
    }

    public async Task<string> AnswerKeyAsync(Guid questionId) =>
        (await LoadAsync<AnswerKey>(KeysKey)).FirstOrDefault(k => k.QuestionId == questionId)?.Text ?? "";

    public async Task SaveAnswerKeyAsync(Guid questionId, string text)
    {
        var keys = await LoadAsync<AnswerKey>(KeysKey);
        keys.RemoveAll(k => k.QuestionId == questionId);
        keys.Add(new AnswerKey(questionId, text.Trim()));
        await storage.SetJsonAsync(KeysKey, keys);
    }

    public async Task<IReadOnlyList<ClassAnswer>> AnswersAsync(Guid classId)
    {
        var teaching = await IsTeacherAsync(classId);
        return (await LoadAsync<ClassAnswer>(AnswersKey))
            .Where(a => a.ClassId == classId && (teaching || a.StudentId == auth.Current?.UserId))
            .OrderByDescending(a => a.SubmittedAt)
            .ToList();
    }

    public async Task<ClassAnswer> SubmitAsync(Guid questionId, string answer)
    {
        if (auth.Current is not { } me) throw new ClassworkException("Sign in to answer.");
        var question = await QuestionAsync(questionId);
        if (question is null || !question.IsPublished) throw new ClassworkException("This question is not open to you.");

        var all = await LoadAsync<ClassAnswer>(AnswersKey);
        var mine = all.FirstOrDefault(a => a.QuestionId == questionId && a.StudentId == me.UserId);
        if (mine?.IsChecked == true) throw new ClassworkException("Your teacher already checked this answer, so it can no longer be changed.");

        mine ??= new ClassAnswer { QuestionId = questionId, ClassId = question.ClassId, StudentId = me.UserId, StudentName = me.DisplayName };
        all.Remove(mine);
        mine.Answer = answer;
        mine.SubmittedAt = DateTimeOffset.UtcNow;
        all.Add(mine);
        await storage.SetJsonAsync(AnswersKey, all);
        return mine;
    }

    public async Task<ClassAnswer> CheckAsync(Guid answerId, AnswerCheck check)
    {
        var all = await LoadAsync<ClassAnswer>(AnswersKey);
        var answer = all.FirstOrDefault(a => a.Id == answerId) ?? throw new ClassworkException("That answer no longer exists.");
        if (!await IsTeacherAsync(answer.ClassId)) throw new ClassworkException("Only the class teacher can check this answer.");
        var question = (await LoadAsync<ClassQuestion>(QuestionsKey)).First(q => q.Id == answer.QuestionId);
        if (check.Points < 0 || check.Points > question.Points) throw new ClassworkException($"Points must be between 0 and {question.Points}.");

        answer.IsCorrect = check.IsCorrect;
        answer.PointsAwarded = check.Points;
        answer.Feedback = check.Feedback.Trim();
        answer.CheckedAt = DateTimeOffset.UtcNow;
        await storage.SetJsonAsync(AnswersKey, all);
        return answer;
    }

    private async Task<bool> IsTeacherAsync(Guid classId) =>
        (await classes.MyClassesAsync()).Any(c => c.Id == classId && c.InstructorId == auth.Current?.UserId);

    private async Task<List<T>> LoadAsync<T>(string key) => await storage.GetJsonAsync<List<T>>(key) ?? [];
}
