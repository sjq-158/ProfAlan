using ProfAlan.Features.Auth.Models;

namespace ProfAlan.Features.Auth.Services;

public interface IAuthGateway
{
    bool IsDemo { get; }
    Task<AuthOutcome> SignInAsync(string email, string password);
    Task<AuthOutcome> SignUpAsync(string email, string password, string displayName, UserRole role);
    Task<UserSession?> RefreshAsync(UserSession session);
    Task SignOutAsync(UserSession session);

    Task<UserSession?> SessionFromRedirectAsync(string accessToken, string refreshToken, int expiresIn);

    bool SendsResetEmail { get; }

    Task<string?> SendPasswordResetAsync(string email);

    Task<string?> UpdatePasswordAsync(UserSession session, string newPassword);

    Task<string?> ResetPasswordDirectlyAsync(string email, string newPassword);
}
