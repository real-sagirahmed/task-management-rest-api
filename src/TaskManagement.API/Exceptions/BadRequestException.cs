namespace TaskManagement.API.Exceptions;

public sealed class BadRequestException(string message)
    : ApiException(StatusCodes.Status400BadRequest, "Bad Request", message);
