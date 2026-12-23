using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ModernCVProject.Application.Common;

namespace ModernCVProject.Web.Infrastructure;

/// <summary>Bütün API hatalarını tek biçimde (ProblemDetails) döndürür. İç ayrıntılar yanıta yazılmaz, günlüğe gider.</summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // Bu noktada istek yolu hata sayfasına çevrilmiştir, özgün yol özellikten okunur
        var path = new PathString(context.Features.Get<IExceptionHandlerPathFeature>()?.Path);
        if (!path.StartsWithSegments("/api")) return false;

        var (status, title) = exception switch
        {
            ValidationFailedException => (StatusCodes.Status400BadRequest, exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, exception.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, exception.Message),
            OperationFailedException => (StatusCodes.Status409Conflict, exception.Message),
            AssistantUnavailableException => (StatusCodes.Status503ServiceUnavailable, exception.Message),
            BadHttpRequestException bad => (bad.StatusCode, "İstek okunamadı."),
            _ => (StatusCodes.Status500InternalServerError, "Beklenmeyen bir hata oluştu."),
        };
        var details = exception is ValidationFailedException validation
            ? new HttpValidationProblemDetails(validation.Errors.ToDictionary(e => e.Key, e => e.Value))
            : new ProblemDetails();
        if (exception is AssistantUnavailableException unavailable) details.Extensions["limitReached"] = unavailable.LimitReached;
        details.Status = status;
        details.Title = title;
        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = details, Exception = exception });
    }
}
