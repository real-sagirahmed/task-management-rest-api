using System.ComponentModel.DataAnnotations;

namespace TaskManagement.API.DTOs.Auth;

public record RegisterRequest(
    [Required]
    [StringLength(100, MinimumLength = 2)]
    string FullName,

    [Required]
    [EmailAddress]
    [StringLength(256)]
    string Email,

    [Required]
    [MinLength(8)]
    [StringLength(128)]
    string Password,

    [Required]
    string ConfirmPassword
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
        {
            yield return new ValidationResult(
                "Password and ConfirmPassword do not match.",
                [nameof(ConfirmPassword)]);
        }
    }
}
