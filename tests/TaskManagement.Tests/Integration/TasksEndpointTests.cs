using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Enums;

namespace TaskManagement.Tests.Integration;

public class TasksEndpointTests : IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory = new();
    private HttpClient _userAClient = null!;
    private HttpClient _userBClient = null!;

    public async Task InitializeAsync()
    {
        await _factory.InitializeAsync();
        _userAClient = _factory.CreateCookieClient();
        _userBClient = _factory.CreateCookieClient();

        await CustomWebApplicationFactory.RegisterAndLoginAsync(_userAClient, "User Alpha", "user.a@example.com");
        await CustomWebApplicationFactory.RegisterAndLoginAsync(_userBClient, "User Beta", "user.b@example.com");
    }

    public async Task DisposeAsync()
    {
        _userAClient.Dispose();
        _userBClient.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task TC01_To_TC09_TaskCrudLifecycleAndStatusTransitions()
    {
        // TC-01: Create valid task -> 201 Created
        var createRes = await _userAClient.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(
            "Learn ASP.NET Core",
            "Study JWT authentication and authorization.",
            3,
            DateTime.UtcNow.AddDays(5)));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        Assert.NotNull(createRes.Headers.Location);

        var created = await createRes.Content.ReadFromJsonAsync<TaskResponse>(CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(created);
        Assert.Equal(TaskItemStatus.Pending, created.Status);
        Assert.Equal(TaskPriority.High, created.Priority);

        // TC-02: Missing Title -> 400 Validation Error
        var invalidCreate = await _userAClient.PostAsJsonAsync("/api/tasks", new { description = "Missing title", priority = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);

        // TC-03: Get own tasks returns TaskSummaryResponse (without Description)
        var listRes = await _userAClient.GetAsync("/api/tasks");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var rawListJson = await listRes.Content.ReadAsStringAsync();
        using (var doc = JsonDocument.Parse(rawListJson))
        {
            var first = doc.RootElement.GetProperty("items")[0];
            Assert.False(first.TryGetProperty("description", out _));
        }

        // TC-04: Get non-existing task -> 404 Not Found
        var missingRes = await _userAClient.GetAsync("/api/tasks/99999");
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);

        // TC-05: Update own task -> 204 No Content
        var updateRes = await _userAClient.PutAsJsonAsync($"/api/tasks/{created.Id}", new UpdateTaskRequest(
            "Master ASP.NET Core",
            "Completed JWT authentication module.",
            4,
            DateTime.UtcNow.AddDays(7)));
        Assert.Equal(HttpStatusCode.NoContent, updateRes.StatusCode);

        var updatedGet = await _userAClient.GetFromJsonAsync<TaskResponse>(
            $"/api/tasks/{created.Id}", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(updatedGet);
        Assert.Equal("Master ASP.NET Core", updatedGet.Title);
        Assert.Equal(TaskPriority.Critical, updatedGet.Priority);
        Assert.Equal(TaskItemStatus.Pending, updatedGet.Status);
        Assert.NotNull(updatedGet.UpdatedAt);

        // TC-08: Invalid status string or integer -> 400 Bad Request
        var invalidStringStatus = await _userAClient.PatchAsync(
            $"/api/tasks/{created.Id}/status",
            new StringContent("""{"status":"Bogus"}""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidStringStatus.StatusCode);

        var invalidNumericStatus = await _userAClient.PatchAsync(
            $"/api/tasks/{created.Id}/status",
            new StringContent("""{"status":2}""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidNumericStatus.StatusCode);

        // TC-09: Invalid transition Pending -> Completed directly -> 409 Conflict
        var skipTransition = await _userAClient.PatchAsJsonAsync(
            $"/api/tasks/{created.Id}/status",
            new { status = "Completed" });
        Assert.Equal(HttpStatusCode.Conflict, skipTransition.StatusCode);

        // TC-07: Valid transition Pending -> InProgress -> Completed -> 200 OK
        var toInProgress = await _userAClient.PatchAsJsonAsync(
            $"/api/tasks/{created.Id}/status",
            new { status = "InProgress" });
        Assert.Equal(HttpStatusCode.OK, toInProgress.StatusCode);

        var toCompleted = await _userAClient.PatchAsJsonAsync(
            $"/api/tasks/{created.Id}/status",
            new { status = "Completed" });
        Assert.Equal(HttpStatusCode.OK, toCompleted.StatusCode);

        // TC-09: Completed -> Pending revert -> 409 Conflict (BR-13)
        var revertAttempt = await _userAClient.PatchAsJsonAsync(
            $"/api/tasks/{created.Id}/status",
            new { status = "Pending" });
        Assert.Equal(HttpStatusCode.Conflict, revertAttempt.StatusCode);

        // TC-06: Delete own task -> 204 No Content, then 404
        var deleteRes = await _userAClient.DeleteAsync($"/api/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var afterDelete = await _userAClient.GetAsync($"/api/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task TC10_To_TC12_FilteringSortingAndPagination()
    {
        var t1 = await CreateTaskAsync(_userAClient, "Alpha Task", 1, DateTime.UtcNow.AddDays(5));
        var t2 = await CreateTaskAsync(_userAClient, "Beta Task", 3, DateTime.UtcNow.AddDays(2));
        var t3 = await CreateTaskAsync(_userAClient, "Gamma Task", 3, DateTime.UtcNow.AddDays(1));

        await _userAClient.PatchAsJsonAsync($"/api/tasks/{t2.Id}/status", new { status = "InProgress" });

        // TC-10 & TC-11: Filter by status & priority
        var filtered = await _userAClient.GetFromJsonAsync<PagedResponse<TaskSummaryResponse>>(
            "/api/tasks?status=InProgress&priority=High",
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(filtered);
        Assert.Single(filtered.Items);
        Assert.Equal(t2.Id, filtered.Items[0].Id);

        // TC-12: Pagination + sorting by dueDate asc
        var page1 = await _userAClient.GetFromJsonAsync<PagedResponse<TaskSummaryResponse>>(
            "/api/tasks?pageNumber=1&pageSize=2&sortBy=dueDate&sortOrder=asc",
            CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(page1);
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal([t3.Id, t2.Id], page1.Items.Select(x => x.Id).ToArray());

        // Invalid query params return 400
        var invalidPageSize = await _userAClient.GetAsync("/api/tasks?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPageSize.StatusCode);
    }

    [Fact]
    public async Task AZ04_To_AZ07_TwoUserOwnershipSecurityTestPreventsBolaIdor()
    {
        var taskA = await CreateTaskAsync(_userAClient, "User A Secret Task", 2, null);
        var taskB = await CreateTaskAsync(_userBClient, "User B Secret Task", 4, null);

        // User A accessing User B's task ID must always get 404 Not Found
        var getOther = await _userAClient.GetAsync($"/api/tasks/{taskB.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getOther.StatusCode);

        var putOther = await _userAClient.PutAsJsonAsync($"/api/tasks/{taskB.Id}",
            new UpdateTaskRequest("Tampered Title", null, 1, null));
        Assert.Equal(HttpStatusCode.NotFound, putOther.StatusCode);

        var patchOther = await _userAClient.PatchAsJsonAsync($"/api/tasks/{taskB.Id}/status",
            new { status = "Cancelled" });
        Assert.Equal(HttpStatusCode.NotFound, patchOther.StatusCode);

        var deleteOther = await _userAClient.DeleteAsync($"/api/tasks/{taskB.Id}");
        Assert.Equal(HttpStatusCode.NotFound, deleteOther.StatusCode);

        // User A's list contains only User A's task
        var listA = await _userAClient.GetFromJsonAsync<PagedResponse<TaskSummaryResponse>>(
            "/api/tasks", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(listA);
        Assert.All(listA.Items, item => Assert.Equal(taskA.Id, item.Id));

        // Confirm User B's task remained completely untouched
        var confirmB = await _userBClient.GetFromJsonAsync<TaskResponse>(
            $"/api/tasks/{taskB.Id}", CustomWebApplicationFactory.TestJsonOptions);
        Assert.NotNull(confirmB);
        Assert.Equal("User B Secret Task", confirmB.Title);
        Assert.Equal(TaskItemStatus.Pending, confirmB.Status);
    }

    private static async Task<TaskResponse> CreateTaskAsync(HttpClient client, string title, int priority, DateTime? dueDate)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(title, null, priority, dueDate));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(CustomWebApplicationFactory.TestJsonOptions))!;
    }
}
