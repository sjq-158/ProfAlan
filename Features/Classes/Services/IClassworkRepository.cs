using ProfAlan.Features.Classes.Models;

namespace ProfAlan.Features.Classes.Services;

public interface IClassworkRepository
{
    Task<IReadOnlyList<ClassActivity>> ActivitiesAsync(Guid classId);
    Task<ClassActivity> SaveActivityAsync(ClassActivity activity);

    Task DeleteActivityAsync(Guid activityId);

    Task<IReadOnlyList<ClassQuestion>> QuestionsAsync(Guid classId);

    Task<ClassQuestion?> QuestionAsync(Guid questionId);
    Task<ClassQuestion> SaveQuestionAsync(ClassQuestion question);
    Task DeleteQuestionAsync(Guid questionId);

    Task<string> AnswerKeyAsync(Guid questionId);
    Task SaveAnswerKeyAsync(Guid questionId, string text);

    Task<IReadOnlyList<ClassAnswer>> AnswersAsync(Guid classId);

    Task<ClassAnswer> SubmitAsync(Guid questionId, string answer);

    Task<ClassAnswer> CheckAsync(Guid answerId, AnswerCheck check);
}

public sealed class ClassworkException(string message) : Exception(message);
