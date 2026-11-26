using System.Net;
using System.Net.Http.Json;
using TaskManagement.API.DTOs.Admin;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Tasks;

namespace TaskManagement.Tests.Integration;

public class AdminEndpointTests : IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory = new();
    private HttpClient _adminClient = null!;
    private HttpClient _userClient = null!;

    public async Task InitializeAsync()
    {
        await _factory.InitializeAsync();
        _adminClient = _factory.CreateCookieClient();
        _userClient = _factory.CreateCookieClient();

        await CustomWebApplicationFactory.LoginAsync(
            _adminClient,
            CustomWebApplicationFactory.SeedAdminEmail,
            CustomWebApplicationFactory.SeedAdminPassword);
    }

    public async Task DisposeAsync()
    {
        _adminClient.Dispose();
        _userClient.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task AZ02_And_AZ03_EnforceAuthenticationAndAdminRbacOnAllAdminEndpoints()
    {
        using var anonClient = _factory.CreateCookieClient(handleCookies: false);
        var anonRes = await anonClient.GetAsync("/api/admin/users");
        Assert.Equal(HttpStatusCode.Unauthorized, anonRes.StatusCode);

        await CustomWebApplicationFactory.RegisterAndLoginAsync(_userClient, "Regular User", "regular@example.com");

        // BFLA checks: regular User receives 403 Forbidden on every Admin endpoint
        Assert.Equal(HttpStatusCode.Forbidden, (await _userClient.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _userClient.GetAsync("/api/admin/users/some-id")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _userClient.PutAsJsonAsync("/api/admin/users/some-id/role", new ChangeUserRoleRequest("Admin"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _userClient.PatchAsJsonAsync("/api/admin/users/some-id/status", new UpdateUserStatusRequest(false))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _userClient.GetAsync("/api/admin/tasks")).StatusCode);
    }

    [Fact]
    public async Task AZ01_AdminCanListUsersAndInspectTasksAcrossUsers()
    {
        var (userAuth, _, _) = await CustomWebApplicationFactory.RegisterAndLoginAsync(
            _userClient, "Task Owner", "owner@example.com");

        var createTaskRes = await _userClient.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("Owner Task", "Cross-user admin view", 3, null));
        Assert.Equal(HttpStatusCode.Created, createTaskRes.StatusCode);

        var usersPage = await _adminClient.GetFromJsonAsync<PagedResponse<AdminUserResponse>>(
            "/api/admin/users", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(usersPage);
        Assert.Contains(usersPage.Items, u => u.Id == userAuth.User.Id && u.TaskCount == 1);

        var userDetail = await _adminClient.GetFromJsonAsync<AdminUserResponse>(
            $"/api/admin/users/{userAuth.User.Id}", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(userDetail);
        Assert.Equal("owner@example.com", userDetail.Email);

        var tasksPage = await _adminClient.GetFromJsonAsync<PagedResponse<AdminTaskResponse>>(
            "/api/admin/tasks", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(tasksPage);
        Assert.Contains(tasksPage.Items, t => t.UserId == userAuth.User.Id && t.UserEmail == "owner@example.com");
    }

    [Fact]
    public async Task AZ08_AdminCannotChangeOwnRoleOrDeactivateSelf()
    {
        var adminProfile = await _adminClient.GetFromJsonAsync<TaskManagement.API.DTOs.Auth.UserProfileResponse>(
            "/api/auth/me", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(adminProfile);

        var selfDemote = await _adminClient.PutAsJsonAsync(
            $"/api/admin/users/{adminProfile.Id}/role",
            new ChangeUserRoleRequest("User"));
        Assert.Equal(HttpStatusCode.BadRequest, selfDemote.StatusCode);

        var selfDeactivate = await _adminClient.PatchAsJsonAsync(
            $"/api/admin/users/{adminProfile.Id}/status",
            new UpdateUserStatusRequest(false));
        Assert.Equal(HttpStatusCode.BadRequest, selfDeactivate.StatusCode);
    }

    [Fact]
    public async Task DeactivationAndRoleChangeImmediatelyInvalidateExistingTokens()
    {
        using var targetClient = _factory.CreateCookieClient();
        var (userAuth, _, csrfToken) = await CustomWebApplicationFactory.RegisterAndLoginAsync(
            targetClient, "Target User", "target@example.com");

        // Active user can access /api/tasks
        Assert.Equal(HttpStatusCode.OK, (await targetClient.GetAsync("/api/tasks")).StatusCode);

        // Admin deactivates user -> existing Access Token & Refresh Token must be invalidated immediately!
        var deactivate = await _adminClient.PatchAsJsonAsync(
            $"/api/admin/users/{userAuth.User.Id}/status",
            new UpdateUserStatusRequest(false));
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await targetClient.GetAsync("/api/tasks")).StatusCode);

        var refreshReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshReq.Headers.Add("X-XSRF-TOKEN", csrfToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await targetClient.SendAsync(refreshReq)).StatusCode);

        // Admin reactivates user and promotes to Admin -> user logs in again with Admin privileges
        Assert.Equal(HttpStatusCode.NoContent,
            (await _adminClient.PatchAsJsonAsync($"/api/admin/users/{userAuth.User.Id}/status", new UpdateUserStatusRequest(true))).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent,
            (await _adminClient.PutAsJsonAsync($"/api/admin/users/{userAuth.User.Id}/role", new ChangeUserRoleRequest("Admin"))).StatusCode);

        var (promotedAuth, _, _) = await CustomWebApplicationFactory.LoginAsync(targetClient, "target@example.com", "Password123!");
        Assert.Equal("Admin", promotedAuth.User.Role);
        Assert.Equal(HttpStatusCode.OK, (await targetClient.GetAsync("/api/admin/users")).StatusCode);
    }
}
