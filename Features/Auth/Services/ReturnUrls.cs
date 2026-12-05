namespace ProfAlan.Features.Auth.Services;

public static class ReturnUrls
{
    public static string Safe(string? url) =>
        string.IsNullOrWhiteSpace(url) || url.Contains("://") || url.StartsWith("//") || url.StartsWith("login") || url.StartsWith("register")
            ? "classes"
            : url;
}
