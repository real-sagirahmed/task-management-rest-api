namespace TaskManagement.API.Exceptions;

public sealed class ForbiddenException(string message)
    : ApiException(StatusCodes.Status403Forbidden, "Forbidden", message);
