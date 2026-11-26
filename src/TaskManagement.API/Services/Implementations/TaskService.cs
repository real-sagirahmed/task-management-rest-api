using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Enums;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Helpers;
using TaskManagement.API.Models;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services.Implementations;

public sealed class TaskService(ApplicationDbContext dbContext) : ITaskService
{
    // ARCHITECTURAL INTENT: State transitions strictly follow Section 7.3 (Pending -> InProgress|Cancelled,
    // InProgress -> Completed|Cancelled). Completed and Cancelled are terminal states (BR-13).
    private static readonly IReadOnlyDictionary<TaskItemStatus, TaskItemStatus[]> AllowedTransitions =
        new Dictionary<TaskItemStatus, TaskItemStatus[]>
        {
            [TaskItemStatus.Pending] = [TaskItemStatus.InProgress, TaskItemStatus.Cancelled],
            [TaskItemStatus.InProgress] = [TaskItemStatus.Completed, TaskItemStatus.Cancelled],
            [TaskItemStatus.Completed] = [],
            [TaskItemStatus.Cancelled] = []
        };

    public async Task<PagedResponse<TaskSummaryResponse>> GetPagedAsync(
        string userId,
        TaskQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Tasks
            .AsNoTracking()
            .Where(t => t.UserId == userId);

        query = TaskQueryBuilder.ApplyFilters(
            query,
            queryParameters.Status,
            queryParameters.Priority,
            queryParameters.Search);

        query = TaskQueryBuilder.ApplySorting(
            query,
            queryParameters.SortBy,
            queryParameters.SortOrder);

        return await TaskQueryBuilder.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            t => new TaskSummaryResponse(
                t.Id,
                t.Title,
                t.Status,
                t.Priority,
                t.DueDate,
                t.CreatedAt),
            cancellationToken);
    }

    public async Task<TaskResponse> GetByIdAsync(
        string userId,
        int taskId,
        CancellationToken cancellationToken)
    {
        // ARCHITECTURAL INTENT: Always scope by JWT UserId and return 404 (not 403) when absent
        // so users cannot probe whether another user's task ID exists (BOLA/IDOR protection).
        var task = await dbContext.Tasks
            .AsNoTracking()
            .Where(t => t.Id == taskId && t.UserId == userId)
            .Select(t => new TaskResponse(
                t.Id,
                t.Title,
                t.Description,
                t.Status,
                t.Priority,
                t.DueDate,
                t.CreatedAt,
                t.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        if (task is null)
        {
            throw new NotFoundException($"Task with ID {taskId} was not found.");
        }

        return task;
    }

    public async Task<TaskResponse> CreateAsync(
        string userId,
        CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedTitle = NormalizeTitle(request.Title);
        var normalizedDescription = NormalizeDescription(request.Description);

        var entity = new TaskItem
        {
            Title = normalizedTitle,
            Description = normalizedDescription,
            Status = TaskItemStatus.Pending,
            Priority = (TaskPriority)request.Priority,
            DueDate = request.DueDate,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null,
            UserId = userId
        };

        dbContext.Tasks.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new TaskResponse(
            entity.Id,
            entity.Title,
            entity.Description,
            entity.Status,
            entity.Priority,
            entity.DueDate,
            entity.CreatedAt,
            entity.UpdatedAt);
    }

    public async Task UpdateAsync(
        string userId,
        int taskId,
        UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var task = await FindOwnedTaskOrThrowAsync(userId, taskId, cancellationToken);

        task.Title = NormalizeTitle(request.Title);
        task.Description = NormalizeDescription(request.Description);
        task.Priority = (TaskPriority)request.Priority;
        task.DueDate = request.DueDate;
        task.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TaskStatusResponse> ChangeStatusAsync(
        string userId,
        int taskId,
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var task = await FindOwnedTaskOrThrowAsync(userId, taskId, cancellationToken);

        if (!AllowedTransitions.TryGetValue(task.Status, out var allowedNext)
            || !allowedNext.Contains(request.Status))
        {
            throw new ConflictException(
                $"Cannot transition task status from '{task.Status}' to '{request.Status}'.");
        }

        task.Status = request.Status;
        task.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new TaskStatusResponse(task.Id, task.Status, task.UpdatedAt);
    }

    public async Task DeleteAsync(
        string userId,
        int taskId,
        CancellationToken cancellationToken)
    {
        var task = await FindOwnedTaskOrThrowAsync(userId, taskId, cancellationToken);

        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<TaskItem> FindOwnedTaskOrThrowAsync(
        string userId,
        int taskId,
        CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.UserId == userId, cancellationToken);

        if (task is null)
        {
            throw new NotFoundException($"Task with ID {taskId} was not found.");
        }

        return task;
    }

    private static string NormalizeTitle(string title)
    {
        var trimmed = title.Trim();
        if (trimmed.Length < 3)
        {
            throw new BadRequestException("Title must contain at least 3 non-whitespace characters.");
        }

        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
        => string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
