using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Helpers;

namespace TaskManagement.API.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Request {Method} {Path} was canceled by the client.", context.Request.Method, context.Request.Path);
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            logger.LogWarning(exception, "Response already started; cannot write ProblemDetails.");
            return;
        }

        var (statusCode, title, detail) = exception switch
        {
            ApiException apiEx => (apiEx.StatusCode, apiEx.Title, apiEx.Message),
            DbUpdateException dbEx when DbExceptionClassifier.IsConstraintConflict(dbEx) => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "The operation conflicted with an existing record or related data."
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred. Please try again later."
            )
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("Handled {StatusCode} exception on {Method} {Path}: {Message}",
                statusCode, context.Request.Method, context.Request.Path, exception.Message);
        }

        context.Response.Clear();
        await ProblemDetailsWriter.WriteAsync(
            context,
            statusCode,
            title,
            detail,
            context.RequestAborted);
    }
}
