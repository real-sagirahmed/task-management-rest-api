using System.ComponentModel.DataAnnotations;

namespace TaskManagement.API.DTOs.Admin;

// ARCHITECTURAL INTENT: Nullable bool? with [Required] prevents omitted JSON properties from
// silently defaulting to false and unintentionally deactivating a user account.
public record UpdateUserStatusRequest(
    [Required]
    bool? IsActive
);
