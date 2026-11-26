using TaskManagement.API.Enums;

namespace TaskManagement.API.DTOs.Admin;

public record AdminTaskResponse(
    int Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string UserId,
    string UserFullName,
    string UserEmail
);
