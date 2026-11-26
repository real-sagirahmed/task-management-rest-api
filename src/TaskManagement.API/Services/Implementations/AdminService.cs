using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs.Admin;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Helpers;
using TaskManagement.API.Models;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services.Implementations;

public sealed class AdminService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext) : IAdminService
{
    public async Task<PagedResponse<AdminUserResponse>> GetUsersAsync(
        AdminUserQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Users.AsNoTracking();

        if (queryParameters.IsActive.HasValue)
        {
            query = query.Where(u => u.IsActive == queryParameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Role))
        {
            var normalizedRole = queryParameters.Role.Trim().ToUpperInvariant();
            query = query.Where(u => dbContext.UserRoles
                .Where(ur => ur.UserId == u.Id)
                .Join(dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.NormalizedName)
                .Any(rn => rn == normalizedRole));
        }

        if (!string.IsNullOrWhiteSpace(queryParameters.Search))
        {
            var term = queryParameters.Search.Trim().ToLower();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        query = query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id);

        return await TaskQueryBuilder.ToPagedResponseAsync(
            query,
            queryParameters.PageNumber,
            queryParameters.PageSize,
            u => new AdminUserResponse(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                dbContext.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .FirstOrDefault() ?? RoleNames.User,
                u.IsActive,
                u.CreatedAt,
                u.Tasks.Count),
            cancellationToken);
    }

    public async Task<AdminUserResponse> GetUserByIdAsync(
        string targetUserId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == targetUserId)
            .Select(u => new AdminUserResponse(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                dbContext.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .FirstOrDefault() ?? RoleNames.User,
                u.IsActive,
                u.CreatedAt,
                u.Tasks.Count))
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            throw new NotFoundException($"User with ID '{targetUserId}' was not found.");
        }

        return user;
    }

    public async Task ChangeUserRoleAsync(
        string currentAdminId,
        string targetUserId,
        ChangeUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (string.Equals(currentAdminId, targetUserId, StringComparison.Ordinal))
        {
            throw new BadRequestException("Administrators cannot change their own role.");
        }

        var canonicalRole = RoleNames.All.FirstOrDefault(r =>
            string.Equals(r, request.Role.Trim(), StringComparison.OrdinalIgnoreCase));

        if (canonicalRole is null)
        {
            throw new BadRequestException($"Role must be one of: {string.Join(", ", RoleNames.All)}.");
        }

        var targetUser = await userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            throw new NotFoundException($"User with ID '{targetUserId}' was not found.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var currentRoles = await userManager.GetRolesAsync(targetUser);
        if (currentRoles.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(targetUser, currentRoles);
            if (!removeResult.Succeeded)
            {
                var errors = string.Join(" ", removeResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to remove existing user roles: {errors}");
            }
        }

        var addResult = await userManager.AddToRoleAsync(targetUser, canonicalRole);
        if (!addResult.Succeeded)
        {
            var errors = string.Join(" ", addResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign role '{canonicalRole}': {errors}");
        }

        // Rotate SecurityStamp and revoke active refresh tokens so stale role claims cannot persist.
        await userManager.UpdateSecurityStampAsync(targetUser);
        await RevokeUserRefreshTokensAsync(targetUser.Id, "RoleChanged", cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UpdateUserStatusAsync(
        string currentAdminId,
        string targetUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (string.Equals(currentAdminId, targetUserId, StringComparison.Ordinal))
        {
            throw new BadRequestException("Administrators cannot change their own account active status.");
        }

        var targetUser = await userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            throw new NotFoundException($"User with ID '{targetUserId}' was not found.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        targetUser.IsActive = request.IsActive!.Value;
        var updateResult = await userManager.UpdateAsync(targetUser);
        if (!updateResult.Succeeded)
        {
            var errors = string.Join(" ", updateResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to update user status: {errors}");
        }

        if (!targetUser.IsActive)
        {
            await userManager.UpdateSecurityStampAsync(targetUser);
            await RevokeUserRefreshTokensAsync(targetUser.Id, "AccountDeactivated", cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PagedResponse<AdminTaskResponse>> GetAllTasksAsync(
        AdminTaskQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Tasks.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(queryParameters.UserId))
        {
            var targetUserId = queryParameters.UserId.Trim();
            query = query.Where(t => t.UserId == targetUserId);
        }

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
            t => new AdminTaskResponse(
                t.Id,
                t.Title,
                t.Description,
                t.Status,
                t.Priority,
                t.DueDate,
                t.CreatedAt,
                t.UpdatedAt,
                t.UserId,
                t.User.FullName,
                t.User.Email ?? string.Empty),
            cancellationToken);
    }

    private async Task RevokeUserRefreshTokensAsync(
        string userId,
        string reason,
        CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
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
