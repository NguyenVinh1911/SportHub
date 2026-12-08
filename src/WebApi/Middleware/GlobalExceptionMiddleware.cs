using System.Diagnostics;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Common.Security;
using SportHub.Domain.Exceptions;

namespace SportHub.WebApi.Middleware;

/// <summary>
/// Translates unhandled exceptions into RFC 9457 ProblemDetails without leaking internals.
/// </summary>
public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        string traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        ProblemDetails problem = exception switch
        {
            ValidationException validationException => CreateValidationProblem(validationException, context, traceId),
            UnauthorizedAccessException unauthorizedException => CreateProblem(
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                unauthorizedException.Message,
                "auth.unauthorized",
                context,
                traceId),
            ForbiddenAccessException forbiddenException => CreateProblem(
                StatusCodes.Status403Forbidden,
                "Không đủ quyền truy cập",
                forbiddenException.Message,
                "auth.forbidden",
                context,
                traceId),
            DomainException domainException => CreateProblem(
                StatusCodes.Status400BadRequest,
                "Vi phạm quy tắc nghiệp vụ",
                domainException.Message,
                domainException.Code,
                context,
                traceId),
            _ => LogAndCreateServerProblem(exception, context, traceId)
        };

        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        if (problem is ValidationProblemDetails validationProblem)
        {
            await context.Response.WriteAsJsonAsync(validationProblem, context.RequestAborted);
        }
        else
        {
            await context.Response.WriteAsJsonAsync(problem, context.RequestAborted);
        }
    }

    private ProblemDetails LogAndCreateServerProblem(
        Exception exception,
        HttpContext context,
        string traceId)
    {
        logger.LogError(exception, "Unhandled exception for {Path} (TraceId: {TraceId})", context.Request.Path, traceId);

        return CreateProblem(
            StatusCodes.Status500InternalServerError,
            "Lỗi hệ thống",
            "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.",
            "server.unexpected_error",
            context,
            traceId);
    }

    private static ValidationProblemDetails CreateValidationProblem(
        ValidationException exception,
        HttpContext context,
        string traceId)
    {
        Dictionary<string, string[]> errors = exception.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Dữ liệu không hợp lệ",
            Detail = "Vui lòng kiểm tra lại các trường thông tin.",
            Instance = context.Request.Path
        };

        problem.Extensions["code"] = "validation.failed";
        problem.Extensions["traceId"] = traceId;

        return problem;
    }

    private static ProblemDetails CreateProblem(
        int statusCode,
        string title,
        string detail,
        string code,
        HttpContext context,
        string traceId)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = traceId;
        return problem;
    }

    private static string ToCamelCase(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName) || char.IsLower(propertyName[0]))
        {
            return propertyName;
        }

        return char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
    }
}
