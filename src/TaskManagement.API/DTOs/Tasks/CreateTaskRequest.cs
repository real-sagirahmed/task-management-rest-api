using System.ComponentModel.DataAnnotations;

namespace TaskManagement.API.DTOs.Tasks;

public record CreateTaskRequest(
    [Required]
    [StringLength(200, MinimumLength = 3)]
    string Title,

    [StringLength(2000)]
    string? Description,

    [Range(1, 4)]
    int Priority,

    DateTime? DueDate
);
