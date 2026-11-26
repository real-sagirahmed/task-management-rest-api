using System.ComponentModel.DataAnnotations;
using TaskManagement.API.Helpers;

namespace TaskManagement.API.DTOs.Admin;

public record ChangeUserRoleRequest(
    [Required]
    string Role
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!RoleNames.All.Contains(Role.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"Role must be one of: {string.Join(", ", RoleNames.All)}.",
                [nameof(Role)]);
        }
    }
}
