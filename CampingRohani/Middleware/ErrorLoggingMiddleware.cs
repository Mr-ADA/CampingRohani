using CampingRohani.Helper;

namespace CampingRohani.Middleware
{
    /// <summary>
    /// Middleware to log all unhandled exceptions
    /// </summary>
    public class ErrorLoggingMiddleware
    {
        private readonly RequestDelegate _next;

        public ErrorLoggingMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                ClsHelper.LogError(ex, $"Unhandled exception in request: {context.Request.Path}");
                throw;
            }
        }
    }
}