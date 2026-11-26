namespace TaskManagement.API.DTOs.Auth;

public record RegisterResponse(
    string Message,
    UserSummaryDto User
);
