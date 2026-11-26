using System.ComponentModel.DataAnnotations;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Enums;

namespace TaskManagement.API.DTOs.Admin;

public sealed class AdminTaskQueryParameters : IValidatableObject
{
    [StringLength(450)]
    public string? UserId { get; set; }

    public TaskItemStatus? Status { get; set; }

    public TaskPriority? Priority { get; set; }

    [StringLength(200)]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, TaskQueryParameters.MaxPageSize)]
    public int PageSize { get; set; } = 10;

    public string SortBy { get; set; } = "createdAt";

    public string SortOrder { get; set; } = "desc";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status.HasValue && !Enum.IsDefined(Status.Value))
        {
            yield return new ValidationResult(
                "Status filter must be a valid TaskItemStatus value.",
                [nameof(Status)]);
        }

        if (Priority.HasValue && !Enum.IsDefined(Priority.Value))
        {
            yield return new ValidationResult(
                "Priority filter must be a valid TaskPriority value.",
                [nameof(Priority)]);
        }

        if (!TaskQueryParameters.AllowedSortFields.Contains(SortBy, StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"SortBy must be one of: {string.Join(", ", TaskQueryParameters.AllowedSortFields)}.",
                [nameof(SortBy)]);
        }

        if (!TaskQueryParameters.AllowedSortOrders.Contains(SortOrder, StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"SortOrder must be one of: {string.Join(", ", TaskQueryParameters.AllowedSortOrders)}.",
                [nameof(SortOrder)]);
        }
    }
}
