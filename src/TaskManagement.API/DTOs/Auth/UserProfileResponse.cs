namespace TaskManagement.API.DTOs.Auth;

public record UserProfileResponse(
    string Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt
);
