using ProfAlan.Features.Classes.Models;

namespace ProfAlan.Features.Classes.Services;

/// <summary>A class's activities and their questions, the teacher's answer keys, and the students' answers.</summary>
public interface IClassworkRepository
{
    Task<IReadOnlyList<ClassActivity>> ActivitiesAsync(Guid classId);
    Task<ClassActivity> SaveActivityAsync(ClassActivity activity);

    /// <summary>Deletes the activity with its questions and their answers.</summary>
    Task DeleteActivityAsync(Guid activityId);

    /// <summary>The teacher sees every question; a student sees only published ones.</summary>
    Task<IReadOnlyList<ClassQuestion>> QuestionsAsync(Guid classId);

    Task<ClassQuestion?> QuestionAsync(Guid questionId);
    Task<ClassQuestion> SaveQuestionAsync(ClassQuestion question);
    Task DeleteQuestionAsync(Guid questionId);

    /// <summary>The teacher's private answer key, or an empty string.</summary>
    Task<string> AnswerKeyAsync(Guid questionId);
    Task SaveAnswerKeyAsync(Guid questionId, string text);

    /// <summary>The teacher sees every answer in the class; a student sees only their own.</summary>
    Task<IReadOnlyList<ClassAnswer>> AnswersAsync(Guid classId);

    /// <summary>Saves the student's answer, replacing an earlier one until the teacher checks it.</summary>
    Task<ClassAnswer> SubmitAsync(Guid questionId, string answer);

    /// <summary>The teacher marks an answer correct or incorrect and awards points.</summary>
    Task<ClassAnswer> CheckAsync(Guid answerId, AnswerCheck check);
}

public sealed class ClassworkException(string message) : Exception(message);
