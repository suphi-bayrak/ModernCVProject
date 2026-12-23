using Microsoft.AspNetCore.Http;

namespace ModernCVProject.Admin.Components.Shared;

internal static class PanelReturn
{
    /// <summary>Girişten sonra gidilecek sayfa. Panel dışındaki adresler yok sayılır.</summary>
    public static string Safe(HttpContext context, string? returnUrl) =>
        returnUrl?.StartsWith(context.Request.PathBase + "/", StringComparison.OrdinalIgnoreCase) == true && !returnUrl.Contains('\\')
            ? returnUrl : AdminRoutes.Home;
}
