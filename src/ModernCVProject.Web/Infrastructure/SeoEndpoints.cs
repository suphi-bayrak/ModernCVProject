using System.Text;

namespace ModernCVProject.Web.Infrastructure;

internal static class SeoEndpoints
{
    public static void MapSeo(this IEndpointRouteBuilder app)
    {
        var baseUrl = (app.ServiceProvider.GetRequiredService<IConfiguration>()["Site:BaseUrl"] ?? "").TrimEnd('/');
        app.MapGet("/robots.txt", () => Results.Text(
            $"User-agent: *\nDisallow: /api\n\nSitemap: {baseUrl}/sitemap.xml\n", "text/plain", Encoding.UTF8));

        var alternates = $"""<xhtml:link rel="alternate" hreflang="tr" href="{baseUrl}/"/><xhtml:link rel="alternate" hreflang="en" href="{baseUrl}/en/"/>""";
        app.MapGet("/sitemap.xml", () => Results.Text(
            $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:xhtml="http://www.w3.org/1999/xhtml">
            <url><loc>{baseUrl}/</loc>{alternates}</url>
            <url><loc>{baseUrl}/en/</loc>{alternates}</url>
            <url><loc>{baseUrl}/gizlilik</loc></url>
            <url><loc>{baseUrl}/en/privacy</loc></url>
            </urlset>
            """, "application/xml", Encoding.UTF8));
    }
}
