using ProfAlan.Features.Auth.Models;

namespace ProfAlan.Features.Auth.Services;

public interface IAuthGateway
{
    bool IsDemo { get; }
    Task<AuthOutcome> SignInAsync(string email, string password);
    Task<AuthOutcome> SignUpAsync(string email, string password, string displayName, UserRole role);
    Task<UserSession?> RefreshAsync(UserSession session);
    Task SignOutAsync(UserSession session);

    /// <summary>Builds a session from the tokens Supabase appends to an email confirmation or recovery redirect.</summary>
    Task<UserSession?> SessionFromRedirectAsync(string accessToken, string refreshToken, int expiresIn);

    /// <summary>
    /// True when a reset link is emailed. Demo accounts live in this browser and have no email,
    /// so their password is reset directly with <see cref="ResetPasswordDirectlyAsync"/>.
    /// </summary>
    bool SendsResetEmail { get; }

    /// <summary>Emails a link that opens /reset-password. Returns an error message, or null when the request was accepted.</summary>
    Task<string?> SendPasswordResetAsync(string email);

    /// <summary>Sets a new password for the signed-in user, as after following a reset link. Returns an error message or null.</summary>
    Task<string?> UpdatePasswordAsync(UserSession session, string newPassword);

    /// <summary>Demo mode only: sets a new password for the account with this email. Returns an error message or null.</summary>
    Task<string?> ResetPasswordDirectlyAsync(string email, string newPassword);
}
