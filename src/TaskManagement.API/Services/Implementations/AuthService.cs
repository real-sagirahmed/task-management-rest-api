using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskManagement.API.Configuration;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs.Auth;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Helpers;
using TaskManagement.API.Models;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services.Implementations;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    IJwtTokenService jwtTokenService,
    IOptions<JwtOptions> jwtOptions,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                throw new ConflictException("An account with this email already exists.");
            }

            var message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            throw new BadRequestException(message);
        }

        // ARCHITECTURAL INTENT: Public registration always assigns the standard User role (BR-02, BR-03).
        // Admin accounts must only be created via secure bootstrap configuration or an authorized Admin endpoint.
        var roleResult = await userManager.AddToRoleAsync(user, RoleNames.User);
        if (!roleResult.Succeeded)
        {
            var message = string.Join(" ", roleResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign default User role: {message}");
        }

        await transaction.CommitAsync(cancellationToken);

        return new RegisterResponse(
            "Registration successful.",
            new UserSummaryDto(user.Id, user.FullName, user.Email!, RoleNames.User));
    }

    public async Task<AuthSessionResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);

        // ARCHITECTURAL INTENT: Verify password before checking IsActive so unauthenticated attackers
        // cannot enumerate active vs inactive vs non-existent emails from status code differences.
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("Your account is inactive. Please contact an administrator.");
        }

        var role = await ResolvePrimaryRoleAsync(user);
        var accessToken = jwtTokenService.CreateAccessToken(user, role);
        var rawRefreshToken = jwtTokenService.GenerateRefreshToken();
        var csrfToken = jwtTokenService.GenerateCsrfToken();

        var utcNow = DateTime.UtcNow;
        var refreshExpiresAt = utcNow.AddDays(_jwtOptions.RefreshTokenExpirationDays);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            FamilyId = Guid.NewGuid(),
            TokenHash = jwtTokenService.HashToken(rawRefreshToken),
            CreatedAt = utcNow,
            ExpiresAt = refreshExpiresAt
        };

        dbContext.RefreshTokens.Add(refreshTokenEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new AuthResponse(
            accessToken.AccessToken,
            "Bearer",
            accessToken.ExpiresInSeconds,
            new UserSummaryDto(user.Id, user.FullName, user.Email!, role));

        return new AuthSessionResult(response, rawRefreshToken, refreshExpiresAt, csrfToken);
    }

    public async Task<AuthSessionResult> RefreshAsync(string rawRefreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new UnauthorizedException("Refresh token is missing.");
        }

        var tokenHash = jwtTokenService.HashToken(rawRefreshToken);
        var storedToken = await dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        var utcNow = DateTime.UtcNow;

        if (storedToken.IsRevoked)
        {
            await RevokeFamilyTokensAsync(storedToken.FamilyId, utcNow, "TokenReuseDetected", cancellationToken);
            logger.LogWarning(
                "Potential refresh token reuse detected for UserId {UserId}, FamilyId {FamilyId}. Revoked token family.",
                storedToken.UserId,
                storedToken.FamilyId);
            throw new UnauthorizedException("Refresh token has been revoked. Please log in again.");
        }

        if (storedToken.IsExpired(utcNow))
        {
            throw new UnauthorizedException("Refresh token has expired. Please log in again.");
        }

        if (!storedToken.User.IsActive)
        {
            await RevokeFamilyTokensAsync(storedToken.FamilyId, utcNow, "AccountInactive", cancellationToken);
            throw new ForbiddenException("Your account is inactive. Please contact an administrator.");
        }

        var newRawRefreshToken = jwtTokenService.GenerateRefreshToken();
        var newTokenHash = jwtTokenService.HashToken(newRawRefreshToken);
        var newCsrfToken = jwtTokenService.GenerateCsrfToken();
        var refreshExpiresAt = utcNow.AddDays(_jwtOptions.RefreshTokenExpirationDays);

        storedToken.RevokedAt = utcNow;
        storedToken.ReplacedByTokenHash = newTokenHash;
        storedToken.RevokedReason = "Rotated";

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = storedToken.UserId,
            FamilyId = storedToken.FamilyId,
            TokenHash = newTokenHash,
            CreatedAt = utcNow,
            ExpiresAt = refreshExpiresAt
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        var role = await ResolvePrimaryRoleAsync(storedToken.User);
        var accessToken = jwtTokenService.CreateAccessToken(storedToken.User, role);

        var response = new AuthResponse(
            accessToken.AccessToken,
            "Bearer",
            accessToken.ExpiresInSeconds,
            new UserSummaryDto(
                storedToken.User.Id,
                storedToken.User.FullName,
                storedToken.User.Email!,
                role));

        return new AuthSessionResult(response, newRawRefreshToken, refreshExpiresAt, newCsrfToken);
    }

    public async Task LogoutAsync(string rawRefreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new UnauthorizedException("Refresh token is missing.");
        }

        var tokenHash = jwtTokenService.HashToken(rawRefreshToken);
        var storedToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        if (storedToken.IsRevoked)
        {
            throw new UnauthorizedException("Refresh token is already revoked.");
        }

        await RevokeFamilyTokensAsync(storedToken.FamilyId, DateTime.UtcNow, "Logout", cancellationToken);
    }

    public async Task<UserProfileResponse> GetProfileAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("User account not found.");
        }

        var role = await ResolvePrimaryRoleAsync(user);

        return new UserProfileResponse(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            role,
            user.IsActive,
            user.CreatedAt);
    }

    private async Task<string> ResolvePrimaryRoleAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return roles.Contains(RoleNames.Admin, StringComparer.OrdinalIgnoreCase)
            ? RoleNames.Admin
            : roles.FirstOrDefault() ?? RoleNames.User;
    }

    private async Task RevokeFamilyTokensAsync(
        Guid familyId,
        DateTime utcNow,
        string reason,
        CancellationToken cancellationToken)
    {
        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.FamilyId == familyId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        if (activeTokens.Count == 0)
        {
            return;
        }

        foreach (var token in activeTokens)
        {
            token.RevokedAt = utcNow;
            token.RevokedReason = reason;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
