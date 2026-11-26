namespace TaskManagement.API.Exceptions;

public sealed class UnauthorizedException(string message)
    : ApiException(StatusCodes.Status401Unauthorized, "Unauthorized", message);
