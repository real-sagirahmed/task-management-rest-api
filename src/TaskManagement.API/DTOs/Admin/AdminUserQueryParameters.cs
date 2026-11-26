using System.ComponentModel.DataAnnotations;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Helpers;

namespace TaskManagement.API.DTOs.Admin;

public sealed class AdminUserQueryParameters : IValidatableObject
{
    public bool? IsActive { get; set; }

    public string? Role { get; set; }

    [StringLength(200)]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, TaskQueryParameters.MaxPageSize)]
    public int PageSize { get; set; } = 10;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Role)
            && !RoleNames.All.Contains(Role.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"Role filter must be one of: {string.Join(", ", RoleNames.All)}.",
                [nameof(Role)]);
        }
    }
}
