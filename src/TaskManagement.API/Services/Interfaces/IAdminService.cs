using TaskManagement.API.DTOs.Admin;
using TaskManagement.API.DTOs.Common;

namespace TaskManagement.API.Services.Interfaces;

public interface IAdminService
{
    Task<PagedResponse<AdminUserResponse>> GetUsersAsync(
        AdminUserQueryParameters queryParameters,
        CancellationToken cancellationToken);

    Task<AdminUserResponse> GetUserByIdAsync(
        string targetUserId,
        CancellationToken cancellationToken);

    Task ChangeUserRoleAsync(
        string currentAdminId,
        string targetUserId,
        ChangeUserRoleRequest request,
        CancellationToken cancellationToken);

    Task UpdateUserStatusAsync(
        string currentAdminId,
        string targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken);

    Task<PagedResponse<AdminTaskResponse>> GetAllTasksAsync(
        AdminTaskQueryParameters queryParameters,
        CancellationToken cancellationToken);
}
