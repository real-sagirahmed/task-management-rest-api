using System.ComponentModel.DataAnnotations;
using TaskManagement.API.Enums;

namespace TaskManagement.API.DTOs.Tasks;

public record ChangeTaskStatusRequest(
    [Required]
    TaskItemStatus Status
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Status))
        {
            yield return new ValidationResult(
                "Status must be a valid TaskItemStatus value (Pending, InProgress, Completed, Cancelled).",
                [nameof(Status)]);
        }
    }
}
