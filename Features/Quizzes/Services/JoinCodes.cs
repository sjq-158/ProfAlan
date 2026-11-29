using System.Security.Cryptography;

namespace ProfAlan.Features.Quizzes.Services;

/// <summary>Six-character class codes without look-alike characters such as 0/O and 1/I.</summary>
public static class JoinCodes
{
    private const string Characters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public const int Length = 6;

    public static string New() => new(Enumerable.Range(0, Length).Select(_ => Characters[RandomNumberGenerator.GetInt32(Characters.Length)]).ToArray());

    public static string Normalize(string? code) => new((code ?? "").Trim().ToUpperInvariant().Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());

    public static bool IsWellFormed(string? code)
    {
        var normalized = Normalize(code);
        return normalized.Length == Length && normalized.All(Characters.Contains);
    }
}
