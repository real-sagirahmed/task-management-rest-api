using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaskManagement.API.DTOs.Auth;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Extensions;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(
    IAuthService authService,
    IHostEnvironment hostEnvironment) : ControllerBase
{
    public const string RefreshTokenCookieName = "refreshToken";
    public const string CsrfCookieName = "XSRF-TOKEN";
    public const string CsrfHeaderName = "X-XSRF-TOKEN";

    /// <summary>
    /// Registers a new user account with the default <c>User</c> role.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    /// <summary>
    /// Authenticates a user and issues a short-lived JWT Access Token plus HttpOnly Refresh Token and CSRF cookies.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var session = await authService.LoginAsync(request, cancellationToken);
        SetAuthCookies(session.RawRefreshToken, session.RefreshTokenExpiresAt, session.CsrfToken);
        return Ok(session.Response);
    }

    /// <summary>
    /// Rotates the active Refresh Token cookie and issues a new JWT Access Token. Requires matching X-XSRF-TOKEN header.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        var rawRefreshToken = ExtractAndValidateCookieSession();

        try
        {
            var session = await authService.RefreshAsync(rawRefreshToken, cancellationToken);
            SetAuthCookies(session.RawRefreshToken, session.RefreshTokenExpiresAt, session.CsrfToken);
            return Ok(session.Response);
        }
        catch (ApiException ex) when (ex.StatusCode is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
        {
            ClearAuthCookies();
            throw;
        }
    }

    /// <summary>
    /// Revokes the active Refresh Token family and clears authentication cookies. Requires matching X-XSRF-TOKEN header.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var rawRefreshToken = ExtractAndValidateCookieSession();

        try
        {
            await authService.LogoutAsync(rawRefreshToken, cancellationToken);
            ClearAuthCookies();
            return NoContent();
        }
        catch (UnauthorizedException)
        {
            ClearAuthCookies();
            throw;
        }
    }

    /// <summary>
    /// Returns the authenticated user's profile information.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileResponse>> Me(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var profile = await authService.GetProfileAsync(userId, cancellationToken);
        return Ok(profile);
    }

    private string ExtractAndValidateCookieSession()
    {
        var hasRefreshCookie = Request.Cookies.TryGetValue(RefreshTokenCookieName, out var rawRefreshToken)
                               && !string.IsNullOrWhiteSpace(rawRefreshToken);
        var hasCsrfCookie = Request.Cookies.TryGetValue(CsrfCookieName, out var csrfCookie)
                            && !string.IsNullOrWhiteSpace(csrfCookie);

        if (!hasRefreshCookie && !hasCsrfCookie)
        {
            throw new UnauthorizedException("Refresh token cookie is missing.");
        }

        if (!hasCsrfCookie
            || !Request.Headers.TryGetValue(CsrfHeaderName, out var csrfHeaderValues)
            || string.IsNullOrWhiteSpace(csrfHeaderValues.ToString())
            || !FixedTimeEquals(csrfCookie!, csrfHeaderValues.ToString()))
        {
            throw new ForbiddenException("CSRF token validation failed.");
        }

        if (!hasRefreshCookie)
        {
            throw new UnauthorizedException("Refresh token cookie is missing.");
        }

        return rawRefreshToken!;
    }

    private static bool FixedTimeEquals(string expected, string actual)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        return expectedBytes.Length == actualBytes.Length
               && CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private void SetAuthCookies(string rawRefreshToken, DateTime expiresAt, string csrfToken)
    {
        var isSecure = Request.IsHttps || !hostEnvironment.IsDevelopment();

        Response.Cookies.Append(RefreshTokenCookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            Expires = new DateTimeOffset(expiresAt)
        });

        Response.Cookies.Append(CsrfCookieName, csrfToken, new CookieOptions
        {
            HttpOnly = false,
            Secure = isSecure,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = new DateTimeOffset(expiresAt)
        });
    }

    private void ClearAuthCookies()
    {
        var isSecure = Request.IsHttps || !hostEnvironment.IsDevelopment();

        Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth"
        });

        Response.Cookies.Delete(CsrfCookieName, new CookieOptions
        {
            HttpOnly = false,
            Secure = isSecure,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });
    }
}
