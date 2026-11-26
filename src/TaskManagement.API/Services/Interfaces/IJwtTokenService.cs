using TaskManagement.API.Models;

namespace TaskManagement.API.Services.Interfaces;

public sealed record JwtAccessTokenResult(string AccessToken, int ExpiresInSeconds);

public interface IJwtTokenService
{
    JwtAccessTokenResult CreateAccessToken(ApplicationUser user, string role);

    string GenerateRefreshToken();

    string GenerateCsrfToken();

    string HashToken(string rawToken);
}

