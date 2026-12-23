using System.Text;
using ModernCVProject.Web.Pages;

namespace ModernCVProject.Web.Infrastructure;

internal static class SeoEndpoints
{
    public static void MapSeo(this IEndpointRouteBuilder app)
    {
        var baseUrl = (app.ServiceProvider.GetRequiredService<IConfiguration>()["Site:BaseUrl"] ?? "").TrimEnd('/');
        app.MapGet("/robots.txt", () => Results.Text(
            $"User-agent: *\nDisallow: /api\n\nSitemap: {baseUrl}/sitemap.xml\n", "text/plain", Encoding.UTF8));

        var pages = string.Join('\n', Group(t => t.Path).Concat(Group(t => t.PrivacyPath)));
        app.MapGet("/sitemap.xml", () => Results.Text(
            $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:xhtml="http://www.w3.org/1999/xhtml">
            {pages}
            </urlset>
            """, "application/xml", Encoding.UTF8));

        // Aynı sayfanın bütün dilleri birbirini gösterir
        IEnumerable<string> Group(Func<SiteTexts, string> path)
        {
            var alternates = string.Concat(SiteTexts.Every.Select(t => $"""<xhtml:link rel="alternate" hreflang="{t.Language}" href="{baseUrl}{path(t)}"/>"""));
            return SiteTexts.Every.Select(t => $"<url><loc>{baseUrl}{path(t)}</loc>{alternates}</url>");
        }
    }
}
