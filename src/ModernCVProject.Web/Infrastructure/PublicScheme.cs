namespace ModernCVProject.Web.Infrastructure;

/// <summary>
/// Barındırmada TLS sunucunun önünde biter ve uygulama istekleri http olarak görür. O zaman yönlendirmeler
/// http adresine gider, Chrome da giriş formundan sonraki böyle bir yönlendirmeyi (form-action 'self') engeller.
/// </summary>
internal static class PublicScheme
{
    /// <summary>
    /// Site:BaseUrl https ise sitenin kendi adresine (www dâhil) gelen istekleri https sayar.
    /// Yerelde localhost bu adresle eşleşmediği için http çalışmayı sürdürür. Diğer ara katmanlardan önce çalışmalıdır.
    /// </summary>
    public static void UsePublicScheme(this WebApplication app)
    {
        if (!Uri.TryCreate(app.Configuration["Site:BaseUrl"], UriKind.Absolute, out var site) || site.Scheme != Uri.UriSchemeHttps) return;
        app.Use((context, next) =>
        {
            var host = context.Request.Host.Host;
            if (host.Equals(site.Host, StringComparison.OrdinalIgnoreCase) || host.Equals("www." + site.Host, StringComparison.OrdinalIgnoreCase))
                context.Request.Scheme = Uri.UriSchemeHttps;
            return next(context);
        });
    }
}
