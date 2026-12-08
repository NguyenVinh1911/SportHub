using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SportHub.Domain.Common;

namespace SportHub.WebApi.Extensions;

/// <summary>
/// Converts domain/application <see cref="Result"/> instances into RFC 9457 ProblemDetails responses.
/// </summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult<TValue>(
        this Result<TValue> result,
        ControllerBase controller,
        int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
        {
            return controller.StatusCode(successStatusCode, result.Value);
        }

        return ToProblemResult(result.Error, controller.HttpContext);
    }

    public static IActionResult ToActionResult(
        this Result result,
        ControllerBase controller,
        int successStatusCode = StatusCodes.Status204NoContent)
    {
        if (result.IsSuccess)
        {
            return controller.StatusCode(successStatusCode);
        }

        return ToProblemResult(result.Error, controller.HttpContext);
    }

    private static ObjectResult ToProblemResult(Error error, HttpContext httpContext)
    {
        (int statusCode, string title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Dữ liệu không hợp lệ"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Chưa xác thực"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Không đủ quyền truy cập"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Không tìm thấy tài nguyên"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Xung đột dữ liệu"),
            _ => (StatusCodes.Status500InternalServerError, "Lỗi xử lý yêu cầu")
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = error.Message,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["code"] = error.Code;
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode
        };
    }
}
