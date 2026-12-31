using System.Net;
using System.Text.Json;
using Business.DTOs;
using Business.Exceptions;
using FluentValidation;

namespace API.Middleware;

/// <summary>
/// Tüm API isteklerinde oluşan istisnaları yakalayıp standart JSON hata yanıtına dönüştüren ara yazılım.
/// </summary>
public class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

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
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors) = exception switch
        {
            ValidationException validationEx => (
                (int)HttpStatusCode.BadRequest,
                "Doğrulama hatası oluştu.",
                validationEx.Errors
                    .GroupBy(e => string.IsNullOrWhiteSpace(e.PropertyName) ? "genel" : e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray())
            ),
            BadRequestException badRequestEx => (
                (int)HttpStatusCode.BadRequest,
                badRequestEx.Message,
                (Dictionary<string, string[]>?)null
            ),
            UnauthorizedException unauthorizedEx => (
                (int)HttpStatusCode.Unauthorized,
                unauthorizedEx.Message,
                (Dictionary<string, string[]>?)null
            ),
            ForbiddenException forbiddenEx => (
                (int)HttpStatusCode.Forbidden,
                forbiddenEx.Message,
                (Dictionary<string, string[]>?)null
            ),
            NotFoundException notFoundEx => (
                (int)HttpStatusCode.NotFound,
                notFoundEx.Message,
                (Dictionary<string, string[]>?)null
            ),
            ConflictException conflictEx => (
                (int)HttpStatusCode.Conflict,
                conflictEx.Message,
                (Dictionary<string, string[]>?)null
            ),
            _ => (
                (int)HttpStatusCode.InternalServerError,
                "Sunucu tarafında beklenmeyen bir hata oluştu.",
                (Dictionary<string, string[]>?)null
            )
        };

        if (statusCode == (int)HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "İşlenmeyen sunucu hatası: {Message}", exception.Message);
        }
        else
        {
            _logger.LogWarning("İstek hatası ({StatusCode}): {Message}", statusCode, message);
        }

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var payload = new ApiErrorDto
        {
            StatusCode = statusCode,
            Message = message,
            Errors = errors
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
