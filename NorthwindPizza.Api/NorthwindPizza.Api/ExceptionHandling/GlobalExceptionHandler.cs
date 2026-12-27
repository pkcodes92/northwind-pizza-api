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
}
