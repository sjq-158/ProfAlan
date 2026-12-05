using System.Text.Json.Serialization;
using ProfAlan.Domain.Problems;
using ProfAlan.Features.Classes.Models;
using ProfAlan.Shared.Supabase;

namespace ProfAlan.Features.Classes.Services;

/// <summary>
/// Row level security decides what each user may read. Students submit through submit_answer and
/// teachers check through check_answer, so points can only be set by the class teacher.
/// </summary>
public sealed class SupabaseClassworkRepository(SupabaseRest db) : IClassworkRepository
{
    private const string QuestionColumns = "id,class_id,activity_id,position,title,prompt,answer_kind,alphabet,points,sample_id,is_published,created_at";

    private const string ActivityColumns = "id,class_id,position,title,instructions,created_at";

    private sealed record ActivityRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("class_id")] Guid ClassId,
        [property: JsonPropertyName("position")] int Position,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("instructions")] string Instructions,
        [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);

    private sealed record ActivityWrite(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("class_id")] Guid ClassId,
        [property: JsonPropertyName("position")] int Position,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("instructions")] string Instructions,
        [property: JsonPropertyName("updated_at")] DateTimeOffset UpdatedAt);

    private sealed record QuestionRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("class_id")] Guid ClassId,
        [property: JsonPropertyName("activity_id")] Guid? ActivityId,
        [property: JsonPropertyName("position")] int Position,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("prompt")] string Prompt,
        [property: JsonPropertyName("answer_kind")] string AnswerKind,
        [property: JsonPropertyName("alphabet")] string Alphabet,
        [property: JsonPropertyName("points")] int Points,
        [property: JsonPropertyName("sample_id")] string? SampleId,
        [property: JsonPropertyName("is_published")] bool IsPublished,
        [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);

    private sealed record QuestionWrite(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("class_id")] Guid ClassId,
        [property: JsonPropertyName("activity_id")] Guid? ActivityId,
        [property: JsonPropertyName("position")] int Position,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("prompt")] string Prompt,
        [property: JsonPropertyName("answer_kind")] string AnswerKind,
        [property: JsonPropertyName("alphabet")] string Alphabet,
        [property: JsonPropertyName("points")] int Points,
        [property: JsonPropertyName("sample_id")] string? SampleId,
        [property: JsonPropertyName("is_published")] bool IsPublished,
        [property: JsonPropertyName("updated_at")] DateTimeOffset UpdatedAt);

    private sealed record KeyRow(
        [property: JsonPropertyName("question_id")] Guid QuestionId,
        [property: JsonPropertyName("key_text")] string KeyText);

    private sealed record AnswerRow(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("question_id")] Guid QuestionId,
        [property: JsonPropertyName("class_id")] Guid ClassId,
        [property: JsonPropertyName("student_id")] string StudentId,
        [property: JsonPropertyName("student_name")] string StudentName,
        [property: JsonPropertyName("answer")] string Answer,
        [property: JsonPropertyName("submitted_at")] DateTimeOffset SubmittedAt,
        [property: JsonPropertyName("is_correct")] bool? IsCorrect,
        [property: JsonPropertyName("points_awarded")] int? PointsAwarded,
        [property: JsonPropertyName("feedback")] string Feedback,
        [property: JsonPropertyName("checked_at")] DateTimeOffset? CheckedAt);

    public async Task<IReadOnlyList<ClassActivity>> ActivitiesAsync(Guid classId)
    {
        var rows = await db.SelectAsync<ActivityRow>($"class_activities?select={ActivityColumns}&class_id=eq.{classId}&order=position,created_at");
        return rows.Select(r => new ClassActivity
        {
            Id = r.Id, ClassId = r.ClassId, Position = r.Position, Title = r.Title, Instructions = r.Instructions, CreatedAt = r.CreatedAt
        }).ToList();
    }

    public async Task<ClassActivity> SaveActivityAsync(ClassActivity a)
    {
        var r = await db.UpsertAsync<ActivityRow>($"class_activities?select={ActivityColumns}",
            new ActivityWrite(a.Id, a.ClassId, a.Position, a.Title.Trim(), a.Instructions.Trim(), DateTimeOffset.UtcNow));
        return new ClassActivity { Id = r.Id, ClassId = r.ClassId, Position = r.Position, Title = r.Title, Instructions = r.Instructions, CreatedAt = r.CreatedAt };
    }

    public Task DeleteActivityAsync(Guid activityId) => db.DeleteAsync($"class_activities?id=eq.{activityId}");

    public async Task<IReadOnlyList<ClassQuestion>> QuestionsAsync(Guid classId)
    {
        var rows = await db.SelectAsync<QuestionRow>($"class_questions?select={QuestionColumns}&class_id=eq.{classId}&order=position,created_at");
        return rows.Select(ToModel).ToList();
    }

    public async Task<ClassQuestion?> QuestionAsync(Guid questionId)
    {
        var rows = await db.SelectAsync<QuestionRow>($"class_questions?select={QuestionColumns}&id=eq.{questionId}");
        return rows.Count == 0 ? null : ToModel(rows[0]);
    }

    public async Task<ClassQuestion> SaveQuestionAsync(ClassQuestion q)
    {
        var row = await db.UpsertAsync<QuestionRow>($"class_questions?select={QuestionColumns}", new QuestionWrite(
            q.Id, q.ClassId, q.ActivityId, q.Position, q.Title.Trim(), q.Prompt.Trim(), KindName(q.AnswerKind), q.Alphabet, q.Points, q.SampleId, q.IsPublished, DateTimeOffset.UtcNow));
        return ToModel(row);
    }

    public Task DeleteQuestionAsync(Guid questionId) => db.DeleteAsync($"class_questions?id=eq.{questionId}");

    public async Task<string> AnswerKeyAsync(Guid questionId)
    {
        var rows = await db.SelectAsync<KeyRow>($"class_answer_keys?select=question_id,key_text&question_id=eq.{questionId}");
        return rows.Count == 0 ? "" : rows[0].KeyText;
    }

    public async Task SaveAnswerKeyAsync(Guid questionId, string text) =>
        await db.UpsertAsync<KeyRow>("class_answer_keys?select=question_id,key_text", new KeyRow(questionId, text.Trim()));

    public async Task<IReadOnlyList<ClassAnswer>> AnswersAsync(Guid classId)
    {
        var rows = await db.SelectAsync<AnswerRow>($"class_answers?select=*&class_id=eq.{classId}&order=submitted_at.desc");
        return rows.Select(ToModel).ToList();
    }

    public async Task<ClassAnswer> SubmitAsync(Guid questionId, string answer)
    {
        var rows = await Call(() => db.RpcAsync<AnswerRow>("submit_answer", new { p_question_id = questionId, p_answer = answer }));
        return rows.Count > 0 ? ToModel(rows[0]) : throw new ClassworkException("The answer was not saved. Try again.");
    }

    public async Task<ClassAnswer> CheckAsync(Guid answerId, AnswerCheck check)
    {
        var rows = await Call(() => db.RpcAsync<AnswerRow>("check_answer",
            new { p_answer_id = answerId, p_correct = check.IsCorrect, p_points = check.Points, p_feedback = check.Feedback }));
        return rows.Count > 0 ? ToModel(rows[0]) : throw new ClassworkException("The check was not saved. Try again.");
    }

    private static async Task<List<T>> Call<T>(Func<Task<List<T>>> request)
    {
        try
        {
            return await request();
        }
        catch (SupabaseException ex)
        {
            throw new ClassworkException(ex.Message);
        }
    }

    public static string KindName(AnswerKind kind) => kind switch
    {
        AnswerKind.RegularGrammar => "regular_grammar",
        _ => kind.ToString().ToLowerInvariant()
    };

    public static AnswerKind ParseKind(string name) =>
        Enum.TryParse<AnswerKind>(name.Replace("_", ""), ignoreCase: true, out var kind) ? kind : AnswerKind.Text;

    private static ClassQuestion ToModel(QuestionRow r) => new()
    {
        Id = r.Id,
        ClassId = r.ClassId,
        ActivityId = r.ActivityId,
        Position = r.Position,
        Title = r.Title,
        Prompt = r.Prompt,
        AnswerKind = ParseKind(r.AnswerKind),
        Alphabet = r.Alphabet,
        Points = r.Points,
        SampleId = r.SampleId,
        IsPublished = r.IsPublished,
        CreatedAt = r.CreatedAt
    };

    private static ClassAnswer ToModel(AnswerRow r) => new()
    {
        Id = r.Id,
        QuestionId = r.QuestionId,
        ClassId = r.ClassId,
        StudentId = r.StudentId,
        StudentName = r.StudentName,
        Answer = r.Answer,
        SubmittedAt = r.SubmittedAt,
        IsCorrect = r.IsCorrect,
        PointsAwarded = r.PointsAwarded,
        Feedback = r.Feedback,
        CheckedAt = r.CheckedAt
    };
}
