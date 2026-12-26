using System.Net;
using System.Text.Json;
using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;

namespace FoodBridge.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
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
        var (statusCode, payload) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                new { Success = false, Message = validationEx.Message, validationEx.Errors } as object),
            ArgumentException argEx => (
                HttpStatusCode.BadRequest,
                ApiResponse<object>.Fail(argEx.Message)),
            UnauthorizedException unauthEx => (
                HttpStatusCode.Unauthorized,
                ApiResponse<object>.Fail(unauthEx.Message)),
            ForbiddenException forbiddenEx => (
                HttpStatusCode.Forbidden,
                ApiResponse<object>.Fail(forbiddenEx.Message)),
            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                ApiResponse<object>.Fail(notFoundEx.Message)),
            ConflictException conflictEx => (
                HttpStatusCode.Conflict,
                ApiResponse<object>.Fail(conflictEx.Message)),
            DomainException domainEx => (
                HttpStatusCode.BadRequest,
                ApiResponse<object>.Fail(domainEx.Message)),
            _ => (
                HttpStatusCode.InternalServerError,
                ApiResponse<object>.Fail("An unexpected error occurred."))
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception occurred.");

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var json = JsonSerializer.Serialize(payload);
        await context.Response.WriteAsync(json);
    }
}
