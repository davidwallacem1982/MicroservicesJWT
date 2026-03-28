using System.Net;
using System.Text.Json;
using AuthService.Domain.Exceptions;

namespace AuthService.API.Middlewares;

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
            _logger.LogError(ex, "Exceção não tratada: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, code, message) = exception switch
        {
            UserNotFoundException e        => (HttpStatusCode.NotFound,           e.Code, e.Message),
            UserAlreadyExistsException e   => (HttpStatusCode.Conflict,           e.Code, e.Message),
            InvalidCredentialsException e  => (HttpStatusCode.Unauthorized,       e.Code, e.Message),
            InvalidTokenException e        => (HttpStatusCode.Unauthorized,       e.Code, e.Message),
            TokenRevokedException e        => (HttpStatusCode.Unauthorized,       e.Code, e.Message),
            UserInactiveException e        => (HttpStatusCode.Forbidden,          e.Code, e.Message),
            DomainException e              => (HttpStatusCode.BadRequest,         e.Code, e.Message),
            _                              => (HttpStatusCode.InternalServerError, "INTERNAL_ERROR", exception.ToString())
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var result = JsonSerializer.Serialize(new
        {
            code,
            message,
            timestamp = DateTime.UtcNow
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        await context.Response.WriteAsync(result);
    }
}
