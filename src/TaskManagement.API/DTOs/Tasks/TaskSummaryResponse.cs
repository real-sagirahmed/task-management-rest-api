using TaskManagement.API.Enums;

namespace TaskManagement.API.DTOs.Tasks;

public record TaskSummaryResponse(
    int Id,
    string Title,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateTime? DueDate,
    DateTime CreatedAt
);
