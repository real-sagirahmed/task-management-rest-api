namespace TaskManagement.API.DTOs.Auth;

public record AuthResponse(
    string AccessToken,
    string TokenType,
    int ExpiresIn,
    UserSummaryDto User
);
