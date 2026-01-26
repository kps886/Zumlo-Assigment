using System.Net;
using System.Text.Json;
using Zumlo.Gateway.Models;

namespace Zumlo.Gateway.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
                _logger.LogError(ex, "An unhandled exception occurred during request processing.");

                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            ErrorPayload response = new ErrorPayload
            {
                Code = "INTERNAL_SERVER_ERROR",
                Message = "An unexpected error occurred. Please try again later." 
            };

            string json = JsonSerializer.Serialize(response);
            return context.Response.WriteAsync(json);
        }
    }
}