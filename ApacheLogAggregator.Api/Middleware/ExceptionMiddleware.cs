using System.Net;
using System.Text.Json;

namespace ApacheLogAggregator.Api.Middleware;
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _log;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> log)
    {
        _next = next;
        _log = log;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Необработанное исключение");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        context.Response.ContentType = "application/json";

        var (status, code) = ex switch
        {
            ArgumentException => (400, "INVALID_ARGUMENT"),
            DirectoryNotFoundException or FileNotFoundException => (404, "NOT_FOUND"),
            UnauthorizedAccessException => (401, "UNAUTHORIZED"),
            Microsoft.EntityFrameworkCore.DbUpdateException => (409, "DB_ERROR"),
            _ => (500, "INTERNAL_ERROR")
        };

        context.Response.StatusCode = status;

        var response = new
        {
            success = false,
            error = new
            {
                code,
                message = ex.Message
            }
        };

        var json = JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(json);
    }
}