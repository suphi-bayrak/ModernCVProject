using System.Text.RegularExpressions;
using ModernCVProject.Admin;

namespace ModernCVProject.Web.Infrastructure;

/// <summary>
/// Yönetim panelinin adresi ayar dosyasındaki Admin:Path değeridir. Panel yalnızca bu adreste açılır,
/// başka adreslerden istenirse site sıradan "sayfa bulunamadı" yanıtını verir.
/// </summary>
internal static partial class PanelAddress
{
    private const int MinLength = 12;
    private static readonly string[] Reserved = ["api", "en", "ar", "cv", "css", "js", "assets", "hata", "durum", "gizlilik", "openapi", "_blazor", "_framework"];

    [GeneratedRegex("^[A-Za-z0-9_-]+$")]
    private static partial Regex Segment();

    /// <summary>Panel adresiyle gelen isteği panele yönlendirir. Yönlendirme (UseRouting) öncesinde çalışmalıdır.</summary>
    public static void UsePanelAddress(this WebApplication app)
    {
        if (Read(app) is not { } address) return;
        app.Use((context, next) =>
        {
            if (!context.Request.Path.StartsWithSegments(address, out var rest)) return next(context);
            context.Request.PathBase += address;
            context.Request.Path = rest;
            context.Items[typeof(PanelAddress)] = true;
            if (rest.HasValue && rest != "/") return next(context);
            context.Response.Redirect($"{context.Request.PathBase}/{AdminRoutes.Home}");
            return Task.CompletedTask;
        });
    }

    /// <summary>Panel uçlarını panel adresi dışından gelen isteklere kapatır. UseRouting sonrasında çalışmalıdır.</summary>
    public static void UsePanelGuard(this WebApplication app) => app.Use((context, next) =>
    {
        if (context.IsPanel() || context.GetEndpoint()?.Metadata.GetMetadata<PanelEndpointAttribute>() is null) return next(context);
        context.SetEndpoint(null);
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    });

    public static bool IsPanel(this HttpContext context) => context.Items.ContainsKey(typeof(PanelAddress));

    private static PathString? Read(WebApplication app)
    {
        var value = app.Configuration["Admin:Path"]?.Trim().Trim('/') ?? "";
        var problem = value.Length == 0 ? "yazılmamış"
            : !Segment().IsMatch(value) ? "yalnızca harf, rakam, tire ve alt çizgi içerebilir"
            : Reserved.Contains(value, StringComparer.OrdinalIgnoreCase) ? "sitenin kullandığı bir adresle aynı"
            : value.Length < MinLength && !app.Environment.IsDevelopment() ? $"en az {MinLength} karakter olmalı"
            : null;
        if (problem is null) return "/" + value;
        LogClosed(app.Logger, problem);
        return null;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Yönetim paneli kapalı: ayar dosyasındaki Admin:Path değeri {Problem}")]
    private static partial void LogClosed(ILogger logger, string problem);
}
