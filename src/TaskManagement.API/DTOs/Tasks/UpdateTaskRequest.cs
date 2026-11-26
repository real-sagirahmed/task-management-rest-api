using System.ComponentModel.DataAnnotations;

namespace TaskManagement.API.DTOs.Tasks;

// ARCHITECTURAL INTENT: UpdateTaskRequest intentionally excludes Status so all state transitions
// flow exclusively through PATCH /api/tasks/{id}/status and its state-machine rules (BR-13).
public record UpdateTaskRequest(
    [Required]
    [StringLength(200, MinimumLength = 3)]
    string Title,

    [StringLength(2000)]
    string? Description,

    [Range(1, 4)]
    int Priority,

    DateTime? DueDate
);
