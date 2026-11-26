using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Tasks;

namespace TaskManagement.API.Services.Interfaces;

public interface ITaskService
{
    Task<PagedResponse<TaskSummaryResponse>> GetPagedAsync(
        string userId,
        TaskQueryParameters queryParameters,
        CancellationToken cancellationToken);

    Task<TaskResponse> GetByIdAsync(
        string userId,
        int taskId,
        CancellationToken cancellationToken);

    Task<TaskResponse> CreateAsync(
        string userId,
        CreateTaskRequest request,
        CancellationToken cancellationToken);

    Task UpdateAsync(
        string userId,
        int taskId,
        UpdateTaskRequest request,
        CancellationToken cancellationToken);

    Task<TaskStatusResponse> ChangeStatusAsync(
        string userId,
        int taskId,
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        string userId,
        int taskId,
        CancellationToken cancellationToken);
}
