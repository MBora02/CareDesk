using System.Text.Json;

namespace CareDesk.WebUI.Middleware
{
    public class GlobalExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

        public GlobalExceptionHandlingMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionHandlingMiddleware> logger)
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
            catch (Exception ex)
            {
                var traceId = context.TraceIdentifier;

                _logger.LogError(
                    ex,
                    "Beklenmeyen bir hata oluştu! TraceId: {TraceId}, Method: {Method}, Path: {Path}",
                    traceId,
                    context.Request.Method,
                    context.Request.Path);

                if (context.Response.HasStarted)
                {
                    throw;
                }

                bool isApiRequest =
                    context.Request.Path.StartsWithSegments("/api") ||
                    context.Request.Headers.Accept.Any(h =>
                        h is not null && h.Contains("application/json", StringComparison.OrdinalIgnoreCase)) ||
                    string.Equals(
                        context.Request.Headers["X-Requested-With"],
                        "XMLHttpRequest",
                        StringComparison.OrdinalIgnoreCase);

                if (isApiRequest)
                {
                    context.Response.Clear();
                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    context.Response.ContentType = "application/json; charset=utf-8";

                    var errorPayload = new
                    {
                        success = false,
                        message = "Sunucuda beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.",
                        traceId
                    };

                    await context.Response.WriteAsync(JsonSerializer.Serialize(errorPayload));
                }
                else
                {
                    context.Response.Clear();
                    context.Response.Redirect($"/Home/Error?traceId={Uri.EscapeDataString(traceId)}");
                }
            }
        }
    }
}
