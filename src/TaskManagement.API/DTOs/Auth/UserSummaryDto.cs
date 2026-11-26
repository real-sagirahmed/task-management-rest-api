namespace TaskManagement.API.DTOs.Auth;

public record UserSummaryDto(
    string Id,
    string FullName,
    string Email,
    string Role
);
