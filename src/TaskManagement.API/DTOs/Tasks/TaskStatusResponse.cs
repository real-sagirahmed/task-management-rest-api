using TaskManagement.API.Enums;

namespace TaskManagement.API.DTOs.Tasks;

public record TaskStatusResponse(
    int Id,
    TaskItemStatus Status,
    DateTime? UpdatedAt
);
