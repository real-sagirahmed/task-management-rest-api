using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Admin;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.Extensions;
using TaskManagement.API.Helpers;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Authorize(Roles = RoleNames.Admin)]
[Route("api/admin")]
[Produces("application/json")]
public sealed class AdminController(IAdminService adminService) : ControllerBase
{
    /// <summary>
    /// Retrieves a paginated list of all registered user accounts (Admin only).
    /// </summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(PagedResponse<AdminUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<AdminUserResponse>>> GetUsers(
        [FromQuery] AdminUserQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var users = await adminService.GetUsersAsync(queryParameters, cancellationToken);
        return Ok(users);
    }

    /// <summary>
    /// Retrieves a specific user account by identifier (Admin only).
    /// </summary>
    [HttpGet("users/{id}")]
    [ProducesResponseType(typeof(AdminUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminUserResponse>> GetUserById(
        string id,
        CancellationToken cancellationToken)
    {
        var user = await adminService.GetUserByIdAsync(id, cancellationToken);
        return Ok(user);
    }

    /// <summary>
    /// Updates a user's assigned role and invalidates active sessions (Admin only).
    /// </summary>
    [HttpPut("users/{id}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeUserRole(
        string id,
        [FromBody] ChangeUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        var currentAdminId = User.GetRequiredUserId();
        await adminService.ChangeUserRoleAsync(currentAdminId, id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Activates or deactivates a user account and revokes active tokens on deactivation (Admin only).
    /// </summary>
    [HttpPatch("users/{id}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        string id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        var currentAdminId = User.GetRequiredUserId();
        await adminService.UpdateUserStatusAsync(currentAdminId, id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Retrieves a paginated view of tasks across all users (Admin only).
    /// </summary>
    [HttpGet("tasks")]
    [ProducesResponseType(typeof(PagedResponse<AdminTaskResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<AdminTaskResponse>>> GetAllTasks(
        [FromQuery] AdminTaskQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var tasks = await adminService.GetAllTasksAsync(queryParameters, cancellationToken);
        return Ok(tasks);
    }
}
