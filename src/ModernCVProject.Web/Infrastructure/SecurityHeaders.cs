using ModernCVProject.Application.Common;

namespace ModernCVProject.Web.Infrastructure;

internal static class SecurityHeaders
{
    private static readonly string Policy = Build();

    /// <summary>İletişim formundaki reCAPTCHA kutusu için Google'ın istediği adresler. Panelde kullanılmaz.</summary>
    private static readonly string PolicyWithCaptcha = Build(
        script: " https://www.recaptcha.net/recaptcha/ https://www.google.com/recaptcha/ https://www.gstatic.com/recaptcha/",
        frame: "; frame-src https://www.recaptcha.net/recaptcha/ https://www.google.com/recaptcha/ https://recaptcha.google.com/recaptcha/",
        connect: " https://www.recaptcha.net/recaptcha/ https://www.google.com/recaptcha/");

    private static string Build(string script = "", string frame = "", string connect = "") =>
        $"default-src 'self'; script-src 'self'{script}; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; " +
        $"connect-src 'self'{connect}{frame}; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        var headers = context.Response.Headers;
        var usesCaptcha = !context.IsPanel() && context.RequestServices.GetRequiredService<IHumanCheck>().SiteKey is not null;
        headers.ContentSecurityPolicy = usesCaptcha ? PolicyWithCaptcha : Policy;
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = context.IsPanel() ? "same-origin" : "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        if (context.IsPanel() || context.Request.Path.StartsWithSegments("/api"))
        {
            headers["X-Robots-Tag"] = "noindex";
            headers.CacheControl = "no-store";
        }
        return next();
    });
}
