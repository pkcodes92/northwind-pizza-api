using Microsoft.AspNetCore.Diagnostics;
using NorthwindPizza.Api.DTO.Response;

namespace NorthwindPizza.Api.ExceptionHandling
{
    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> logger = logger;

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, message) = exception switch
            {
                NotFoundException => (StatusCodes.Status404NotFound, exception.Message),
                BadRequestException => (StatusCodes.Status400BadRequest, exception.Message),
                ConflictException => (StatusCodes.Status409Conflict, exception.Message),
                UnprocessableException => (StatusCodes.Status422UnprocessableEntity, exception.Message),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred."),
            };

            if (statusCode >= 500)
            {
                this.logger.LogError(
                    exception,
                    "An unexpected error occurred. TraceId: {TraceId}",
                    httpContext.TraceIdentifier);
            }
            else
            {
                this.logger.LogWarning(
                    "Request failed with the status: {StatusCode}: {Message}",
                    statusCode,
                    message);
            }

            var response = new ErrorResponse
            {
                StatusCode = statusCode,
                Message = message,
            };

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(
                response,
                cancellationToken);

            return true;
        }
    }
}
