using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Common;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Extensions;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
[Produces("application/json")]
public sealed class TasksController(ITaskService taskService) : ControllerBase
{
    /// <summary>
    /// Retrieves a paginated, filtered, and sorted list of tasks owned by the authenticated user.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<TaskSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<TaskSummaryResponse>>> GetAll(
        [FromQuery] TaskQueryParameters queryParameters,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var result = await taskService.GetPagedAsync(userId, queryParameters, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Retrieves a single task owned by the authenticated user by its identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var task = await taskService.GetByIdAsync(userId, id, cancellationToken);
        return Ok(task);
    }

    /// <summary>
    /// Creates a new task owned by the authenticated user with initial status <c>Pending</c>.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TaskResponse>> Create(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var created = await taskService.CreateAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Updates title, description, priority, and due date for a task owned by the authenticated user.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        await taskService.UpdateAsync(userId, id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Transitions the status of an owned task according to workflow rules.
    /// </summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(TaskStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskStatusResponse>> ChangeStatus(
        int id,
        [FromBody] ChangeTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var response = await taskService.ChangeStatusAsync(userId, id, request, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Deletes a task owned by the authenticated user.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        await taskService.DeleteAsync(userId, id, cancellationToken);
        return NoContent();
    }
}

