using TaskManagement.API.DTOs.Auth;

namespace TaskManagement.API.Services.Interfaces;

public sealed record AuthSessionResult(
    AuthResponse Response,
    string RawRefreshToken,
    DateTime RefreshTokenExpiresAt,
    string CsrfToken
);

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<AuthSessionResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<AuthSessionResult> RefreshAsync(string rawRefreshToken, CancellationToken cancellationToken);

    Task LogoutAsync(string rawRefreshToken, CancellationToken cancellationToken);

    Task<UserProfileResponse> GetProfileAsync(string userId, CancellationToken cancellationToken);
}
