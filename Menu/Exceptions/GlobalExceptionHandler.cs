using System.Net;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Menu.Exceptions
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            // Log the full exception (stack trace etc.)
            _logger.LogError(exception, "Unhandled exception occurred. TraceId: {TraceId}",
                httpContext.TraceIdentifier);

            // Decide status code based on exception type (customize as needed)
            var statusCode = exception switch
            {
                ArgumentException => StatusCodes.Status400BadRequest,
                KeyNotFoundException => StatusCodes.Status404NotFound,
                UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
                _ => StatusCodes.Status500InternalServerError
            };

            httpContext.Response.StatusCode = statusCode;

            // If it's an API call (Accept: application/json) return JSON ProblemDetails
            var accept = httpContext.Request.Headers.Accept.ToString();
            var wantsJson = accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) ||
                            httpContext.Request.Path.StartsWithSegments("/api");

            if (wantsJson)
            {
                var problem = new ProblemDetails
                {
                    Status = statusCode,
                    Title = statusCode == 500 ? "Something went wrong." : "Request failed.",
                    Detail = statusCode == 500 ? "An unexpected error occurred." : exception.Message,
                    Instance = httpContext.Request.Path
                };

                // Include TraceId for support/debugging
                problem.Extensions["traceId"] = httpContext.TraceIdentifier;

                httpContext.Response.ContentType = "application/problem+json";
                await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
                return true;
            }

            // For MVC pages: redirect to a friendly error page (Home/Error)
            httpContext.Response.Redirect("/Home/Error");
            return true;
        }
    }
}
