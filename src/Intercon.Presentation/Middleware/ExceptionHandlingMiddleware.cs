using Intercon.Application.CustomExceptions;
using Intercon.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception? exception)
        {
            var exceptionDetails = GetExceptionDetails(exception);

            var problemDetails = new ProblemDetails
            {
                Status = exceptionDetails.Status,
                Type = exceptionDetails.Type,
                Title = exceptionDetails.Title,
                Detail = exceptionDetails.Detail,
            };

            if (exceptionDetails.Errors is not null)
            {
                problemDetails.Extensions["errors"] = exceptionDetails.Errors;
            }

            if (exception is not ValidationException)
            {
                _logger.LogError(exception, "Exception occurred: {Message}", exception.Message);
            }
            else
            {
                _logger.LogError("Exception occurred: {Message}\n {problemDetails}", exception.Message, Newtonsoft.Json.JsonConvert.SerializeObject(problemDetails.Extensions["errors"]));
            }


            context.Response.StatusCode = (int)problemDetails.Status;

            await context.Response.WriteAsJsonAsync(problemDetails);
        }
    }

    private static ExceptionDetails GetExceptionDetails(Exception? exception)
    {
        return exception switch
        {
            ValidationException validationException => new ExceptionDetails(
                StatusCodes.Status400BadRequest,
                "ValidationFailure",
                "Validation error",
                "One or more validation errors has occurred",
                validationException.Errors),
            ForbiddenException => Simple(StatusCodes.Status403Forbidden, "Forbidden", exception),
            ConflictException => Simple(StatusCodes.Status409Conflict, "Conflict", exception),
            AccountSuspendedException => Simple(StatusCodes.Status403Forbidden, "AccountSuspended", exception),
            ServiceUnavailableException => Simple(StatusCodes.Status503ServiceUnavailable, "ServiceUnavailable", exception),
            NotFoundException => Simple(StatusCodes.Status404NotFound, "NotFound", exception),
            #if DEBUG
            _ => new ExceptionDetails(
                StatusCodes.Status500InternalServerError,
                "ServerError",
                "Server error",
                "An unexpected error has occurred",
                GetAllInheritExceptionsMessages(exception))
            #else
            _ => new ExceptionDetails(
                StatusCodes.Status500InternalServerError,
                "ServerError",
                "Server error",
                "An unexpected error has occured",
                null)
            #endif
        };
    }

    private static ExceptionDetails Simple(int status, string title, Exception exception) =>
        new(status, title, title, exception.Message, new object[] { new ValidationError(string.Empty, exception.Message) });

    #if DEBUG
    private static IEnumerable<object> GetAllInheritExceptionsMessages(Exception? exception)
    {
        var messages = new List<object>();

        while (exception != null)
        {
            messages.Add(exception.Message);
            exception = exception.InnerException;
        }

        return messages;
    }
    #endif
}
