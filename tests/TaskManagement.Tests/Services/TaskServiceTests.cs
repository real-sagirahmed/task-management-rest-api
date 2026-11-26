using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Enums;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Services.Implementations;
using TaskManagement.Tests.TestHelpers;

namespace TaskManagement.Tests.Services;

public class TaskServiceTests
{
    private static async Task SeedUsersAsync(SqliteDbContextScope scope)
    {
        scope.Context.Users.AddRange(
            new ApplicationUser { Id = "user-a", UserName = "a@test.local", Email = "a@test.local", FullName = "User A", CreatedAt = DateTime.UtcNow },
            new ApplicationUser { Id = "user-b", UserName = "b@test.local", Email = "b@test.local", FullName = "User B", CreatedAt = DateTime.UtcNow });
        await scope.Context.SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAsync_AssignsPendingStatusServerUserIdAndTrimsText()
    {
        await using var scope = await SqliteDbContextScope.CreateAsync();
        await SeedUsersAsync(scope);
        var service = new TaskService(scope.Context);

        var created = await service.CreateAsync(
            "user-a",
            new CreateTaskRequest("  Build JWT Auth  ", "  Implement bearer validation  ", 3, null),
            CancellationToken.None);

        Assert.Equal("Build JWT Auth", created.Title);
        Assert.Equal("Implement bearer validation", created.Description);
        Assert.Equal(TaskItemStatus.Pending, created.Status);
        Assert.Equal(TaskPriority.High, created.Priority);
        Assert.Null(created.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_RejectsWhitespaceTitleBelowMinimumLength()
    {
        await using var scope = await SqliteDbContextScope.CreateAsync();
        await SeedUsersAsync(scope);
        var service = new TaskService(scope.Context);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateAsync("user-a", new CreateTaskRequest("  ab  ", null, 2, null), CancellationToken.None));
    }

    [Fact]
    public async Task ChangeStatusAsync_EnforcesWorkflowTransitionsAndRejectsCompletedRevert()
    {
        await using var scope = await SqliteDbContextScope.CreateAsync();
        await SeedUsersAsync(scope);
        var service = new TaskService(scope.Context);

        var created = await service.CreateAsync(
            "user-a",
            new CreateTaskRequest("Workflow Task", null, 2, null),
            CancellationToken.None);

        // Skipping InProgress from Pending is forbidden per Section 7.3
        await Assert.ThrowsAsync<ConflictException>(() =>
            service.ChangeStatusAsync("user-a", created.Id, new ChangeTaskStatusRequest(TaskItemStatus.Completed), CancellationToken.None));

        var inProgress = await service.ChangeStatusAsync(
            "user-a",
            created.Id,
            new ChangeTaskStatusRequest(TaskItemStatus.InProgress),
            CancellationToken.None);
        Assert.Equal(TaskItemStatus.InProgress, inProgress.Status);
        Assert.NotNull(inProgress.UpdatedAt);

        var completed = await service.ChangeStatusAsync(
            "user-a",
            created.Id,
            new ChangeTaskStatusRequest(TaskItemStatus.Completed),
            CancellationToken.None);
        Assert.Equal(TaskItemStatus.Completed, completed.Status);

        // Completed -> Pending is strictly prohibited (BR-13)
        await Assert.ThrowsAsync<ConflictException>(() =>
            service.ChangeStatusAsync("user-a", created.Id, new ChangeTaskStatusRequest(TaskItemStatus.Pending), CancellationToken.None));
    }

    [Fact]
    public async Task OwnershipChecks_ThrowNotFoundWhenUserAccessesAnotherUsersTask()
    {
        await using var scope = await SqliteDbContextScope.CreateAsync();
        await SeedUsersAsync(scope);
        var service = new TaskService(scope.Context);

        var taskB = await service.CreateAsync(
            "user-b",
            new CreateTaskRequest("User B Private Task", null, 4, null),
            CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetByIdAsync("user-a", taskB.Id, CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync("user-a", taskB.Id, new UpdateTaskRequest("Hijack", null, 1, null), CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.ChangeStatusAsync("user-a", taskB.Id, new ChangeTaskStatusRequest(TaskItemStatus.InProgress), CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.DeleteAsync("user-a", taskB.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetPagedAsync_FiltersSortsPaginatesAndIsolatesByUser()
    {
        await using var scope = await SqliteDbContextScope.CreateAsync();
        await SeedUsersAsync(scope);
        var service = new TaskService(scope.Context);

        var t1 = await service.CreateAsync("user-a", new CreateTaskRequest("Alpha API", "Auth task", 1, DateTime.UtcNow.AddDays(3)), CancellationToken.None);
        var t2 = await service.CreateAsync("user-a", new CreateTaskRequest("Beta API", "Urgent SQL", 4, DateTime.UtcNow.AddDays(1)), CancellationToken.None);
        await service.CreateAsync("user-a", new CreateTaskRequest("Gamma Docs", "Readme", 2, null), CancellationToken.None);
        await service.CreateAsync("user-b", new CreateTaskRequest("User B API", "Should never appear", 4, DateTime.UtcNow), CancellationToken.None);

        await service.ChangeStatusAsync("user-a", t2.Id, new ChangeTaskStatusRequest(TaskItemStatus.InProgress), CancellationToken.None);

        var page = await service.GetPagedAsync("user-a", new TaskQueryParameters
        {
            Search = "API",
            SortBy = "dueDate",
            SortOrder = "asc",
            PageNumber = 1,
            PageSize = 10
        }, CancellationToken.None);

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(1, page.TotalPages);
        Assert.Equal([t2.Id, t1.Id], page.Items.Select(i => i.Id).ToArray());

        var filteredStatus = await service.GetPagedAsync("user-a", new TaskQueryParameters
        {
            Status = TaskItemStatus.InProgress
        }, CancellationToken.None);

        Assert.Single(filteredStatus.Items);
        Assert.Equal(t2.Id, filteredStatus.Items[0].Id);
    }
}
