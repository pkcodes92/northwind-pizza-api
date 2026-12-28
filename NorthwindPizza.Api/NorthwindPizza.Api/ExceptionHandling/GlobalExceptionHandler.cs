// <copyright file="GlobalExceptionHandler.cs" company="NY Tech">
// ©️ 2026. All Rights Reserved.
// </copyright>

using Microsoft.AspNetCore.Diagnostics;
using NorthwindPizza.Api.DTO.Response;

namespace NorthwindPizza.Api.ExceptionHandling;

/// <summary>
/// This class will implement the relevant methods defined in the <see cref="IExceptionHandler"/>.
/// </summary>
/// <param name="logger">The relevant logging mechanism injection.</param>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> logger = logger;

    /// <summary>
    /// This method will be executed on each HTTP request.
    /// </summary>
    /// <param name="httpContext">The relevant HTTP request or response.</param>
    /// <param name="exception">The relevant exception.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// A unit of execution that contains a type of <see cref="ValueTask{TResult}"/> that contains a boolean value.
    /// </returns>
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, message) = exception switch
        {
            ApiException apiException => (apiException.StatusCode, apiException.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred."),
        };

        var traceId = httpContext.TraceIdentifier;

        if (statusCode >= 500)
        {
            this.logger.LogError(
                exception,
                "An unexpected error occurred. TraceId: {TraceId}",
                traceId);
        }
        else
        {
            this.logger.LogWarning(
                "Request failed with status {StatusCode}. TraceId: {TraceId}",
                statusCode,
                traceId);
        }

        var response = new ErrorResponse
        {
            StatusCode = statusCode,
            Message = message,
            TraceId = traceId,
        };

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            response,
            cancellationToken);

        return true;
    }
}
