namespace ProfAlan.Features.Auth.Services;

public static class ReturnUrls
{
    /// <summary>Only follows relative, in-app return URLs; anything else lands on Quizzes.</summary>
    public static string Safe(string? url) =>
        string.IsNullOrWhiteSpace(url) || url.Contains("://") || url.StartsWith("//") || url.StartsWith("login") || url.StartsWith("register")
            ? "quizzes"
            : url;
}
