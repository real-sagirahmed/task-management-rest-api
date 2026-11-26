using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using TaskManagement.API.DTOs.Admin;
using TaskManagement.API.DTOs.Auth;
using TaskManagement.API.Models;

namespace TaskManagement.Tests.Integration;

public class AuthEndpointTests : IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory = new();
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _factory.InitializeAsync();
        _client = _factory.CreateCookieClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task AT01_And_AZ09_RegisterForcesUserRoleAndIgnoresMassAssignment()
    {
        // AZ-09: Even if JSON attempts to inject "role": "Admin", server assigns "User".
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Sagir Ahmed",
            email = "sagir.user@example.com",
            password = "StrongPassword123!",
            confirmPassword = "StrongPassword123!",
            role = "Admin"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>(CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(body);
        Assert.Equal("User", body.User.Role);
        Assert.Equal("sagir.user@example.com", body.User.Email);

        var rawJson = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("StrongPassword123!", rawJson);
        Assert.DoesNotContain("passwordHash", rawJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AT02_To_AT05_RegistrationValidationAndDuplicateEmail()
    {
        // First valid registration
        var ok = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("First User", "dup@example.com", "Password123!", "Password123!"));
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);

        // AT-02: Duplicate email -> 409 Conflict
        var dup = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Second User", "dup@example.com", "Password123!", "Password123!"));
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        // AT-03: Invalid email -> 400
        var invalidEmail = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Bad Email", "not-an-email", "Password123!", "Password123!"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidEmail.StatusCode);

        // AT-04: Weak password -> 400
        var weakPassword = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Weak Pass", "weak@example.com", "alllowercase", "alllowercase"));
        Assert.Equal(HttpStatusCode.BadRequest, weakPassword.StatusCode);

        // AT-05: Password mismatch -> 400
        var mismatch = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Mismatch Pass", "mismatch@example.com", "Password123!", "Different123!"));
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);
    }

    [Fact]
    public async Task AT06_To_AT08_LoginAntiEnumerationAndInactiveAccountChecks()
    {
        var (auth, _, _) = await CustomWebApplicationFactory.RegisterAndLoginAsync(
            _client, "Active User", "active@example.com");

        // Verify /api/auth/me works with valid Bearer token
        var meRes = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var profile = await meRes.Content.ReadFromJsonAsync<UserProfileResponse>(CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(auth.User.Id, profile.Id);
        Assert.True(profile.IsActive);

        // AT-07: Wrong password & non-existent email return identical generic 401
        using var anonClient = _factory.CreateCookieClient(handleCookies: false);
        var wrongPass = await anonClient.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("active@example.com", "WrongPassword123!"));
        var missingEmail = await anonClient.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("nobody@example.com", "WrongPassword123!"));

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPass.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, missingEmail.StatusCode);

        var wrongProblem = await wrongPass.Content.ReadFromJsonAsync<ProblemDetails>();
        var missingProblem = await missingEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(missingProblem!.Detail, wrongProblem!.Detail);

        // Deactivate user as Admin
        using var adminClient = _factory.CreateCookieClient();
        await CustomWebApplicationFactory.LoginAsync(adminClient, CustomWebApplicationFactory.SeedAdminEmail, CustomWebApplicationFactory.SeedAdminPassword);
        var deactivate = await adminClient.PatchAsJsonAsync($"/api/admin/users/{auth.User.Id}/status", new UpdateUserStatusRequest(false));
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);

        // Inactive user with WRONG password must still return 401 (never reveal inactive state before password check)
        var inactiveWrongPass = await anonClient.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("active@example.com", "WrongPassword123!"));
        Assert.Equal(HttpStatusCode.Unauthorized, inactiveWrongPass.StatusCode);

        // AT-08: Inactive user with VALID password returns 403 Forbidden
        var inactiveValidPass = await anonClient.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("active@example.com", "Password123!"));
        Assert.Equal(HttpStatusCode.Forbidden, inactiveValidPass.StatusCode);
    }

    [Fact]
    public async Task AT09_And_AT10_MissingInvalidAndExpiredAccessTokensReturn401ProblemDetails()
    {
        // AT-09: Missing token
        var missingRes = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, missingRes.StatusCode);
        Assert.Equal("application/problem+json", missingRes.Content.Headers.ContentType?.MediaType);

        // Invalid token
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.valid.jwt");
        var invalidRes = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, invalidRes.StatusCode);

        // AT-10: Expired token for an actual user
        var (auth, _, _) = await CustomWebApplicationFactory.RegisterAndLoginAsync(
            _client, "Expiry User", "expiry@example.com");

        string stamp;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(auth.User.Id);
            stamp = user!.SecurityStamp!;
        }

        var expiredJwt = CustomWebApplicationFactory.CreateExpiredAccessToken(
            auth.User.Id, "expiry@example.com", "User", stamp);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredJwt);

        var expiredRes = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, expiredRes.StatusCode);
    }

    [Fact]
    public async Task AT11_To_AT14_RefreshRotationTokenReuseFamilyRevocationCsrfAndLogout()
    {
        using var rawClient = _factory.CreateCookieClient(handleCookies: false);
        var (loginAuth, refresh1, csrf1) = await CustomWebApplicationFactory.RegisterAndLoginAsync(
            rawClient, "Rotation User", "rotate@example.com");

        // AT-13: No cookies at all -> 401
        var noCookieRefresh = await rawClient.PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.Unauthorized, noCookieRefresh.StatusCode);

        // CSRF Check: Refresh cookie present without X-XSRF-TOKEN header -> 403 Forbidden
        var missingCsrfReq = BuildCookiePost("/api/auth/refresh", refresh1, csrf1, headerCsrf: null);
        var missingCsrfRes = await rawClient.SendAsync(missingCsrfReq);
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrfRes.StatusCode);

        // CSRF Check: Mismatched X-XSRF-TOKEN header -> 403 Forbidden
        var badCsrfReq = BuildCookiePost("/api/auth/refresh", refresh1, csrf1, headerCsrf: "forged-csrf-token");
        var badCsrfRes = await rawClient.SendAsync(badCsrfReq);
        Assert.Equal(HttpStatusCode.Forbidden, badCsrfRes.StatusCode);

        // AT-11: Valid refresh rotates tokens -> 200 OK
        var validRefreshReq = BuildCookiePost("/api/auth/refresh", refresh1, csrf1, csrf1);
        var validRefreshRes = await rawClient.SendAsync(validRefreshReq);
        Assert.Equal(HttpStatusCode.OK, validRefreshRes.StatusCode);

        var refreshedAuth = await validRefreshRes.Content.ReadFromJsonAsync<AuthResponse>(CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(refreshedAuth);
        Assert.Equal(loginAuth.User.Id, refreshedAuth.User.Id);

        var refresh2 = CustomWebApplicationFactory.ExtractCookieValue(validRefreshRes, "refreshToken")!;
        var csrf2 = CustomWebApplicationFactory.ExtractCookieValue(validRefreshRes, "XSRF-TOKEN")!;
        Assert.NotEqual(refresh1, refresh2);

        // AT-12 + Security: Replay ALREADY-ROTATED refresh1 -> 401 AND revokes entire token family!
        var replayReq = BuildCookiePost("/api/auth/refresh", refresh1, csrf1, csrf1);
        var replayRes = await rawClient.SendAsync(replayReq);
        Assert.Equal(HttpStatusCode.Unauthorized, replayRes.StatusCode);

        // Even the legitimate latest token refresh2 in the compromised family MUST now fail with 401!
        var compromisedFamilyReq = BuildCookiePost("/api/auth/refresh", refresh2, csrf2, csrf2);
        var compromisedFamilyRes = await rawClient.SendAsync(compromisedFamilyReq);
        Assert.Equal(HttpStatusCode.Unauthorized, compromisedFamilyRes.StatusCode);

        // New login starts a fresh token family -> Logout (AT-14) revokes it
        var (_, refresh3, csrf3) = await CustomWebApplicationFactory.LoginAsync(rawClient, "rotate@example.com", "Password123!");
        var logoutReq = BuildCookiePost("/api/auth/logout", refresh3, csrf3, csrf3);
        var logoutRes = await rawClient.SendAsync(logoutReq);
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        // Refresh after logout -> 401
        var afterLogoutReq = BuildCookiePost("/api/auth/refresh", refresh3, csrf3, csrf3);
        var afterLogoutRes = await rawClient.SendAsync(afterLogoutReq);
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogoutRes.StatusCode);
    }

    [Fact]
    public async Task Login_WhenRateLimitExceeded_Returns429ProblemDetails()
    {
        await using var limitedFactory = new CustomWebApplicationFactory(authPermitLimit: 3);
        await limitedFactory.InitializeAsync();
        using var client = limitedFactory.CreateCookieClient(handleCookies: false);

        for (var i = 0; i < 3; i++)
        {
            var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("x@example.com", "WrongPass123!"));
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }

        var throttled = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("x@example.com", "WrongPass123!"));
        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
        Assert.Equal("application/problem+json", throttled.Content.Headers.ContentType?.MediaType);
    }

    private static HttpRequestMessage BuildCookiePost(
        string url,
        string refreshTokenCookie,
        string csrfCookie,
        string? headerCsrf)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Cookie", $"refreshToken={refreshTokenCookie}; XSRF-TOKEN={csrfCookie}");
        if (headerCsrf is not null)
        {
            request.Headers.Add("X-XSRF-TOKEN", headerCsrf);
        }

        return request;
    }
}
