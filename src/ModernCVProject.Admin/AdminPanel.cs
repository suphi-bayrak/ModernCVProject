using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ModernCVProject.Admin.Components;
using ModernCVProject.Admin.Ui;
using ModernCVProject.Application.Users;

namespace ModernCVProject.Admin;

public static class AdminPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string LoginRateLimit = "login";
}

/// <summary>
/// Panel sayfaları, panel adresine göreli. Adresin kendisi (Admin:Path) yalnızca ayar dosyasındadır.
/// </summary>
public static class AdminRoutes
{
    public const string Home = "genel";
    public const string Login = "giris";
    public const string Logout = "cikis";
    public const string Code = "dogrulama";
    public const string CodeSetup = "iki-adim-kurulumu";
    public const string Setup = "kurulum";
    public const string Denied = "erisim-yok";
    public const string Projects = "projeler";
    public const string Experiences = "deneyim";
    public const string Skills = "yetkinlikler";
    public const string Educations = "egitim";
    public const string Messages = "mesajlar";
    public const string Assistant = "asistan";
    public const string Users = "kullanicilar";
    public const string Settings = "ayarlar";
}

/// <summary>Panel uçlarını işaretler. İşaretli uçlar yalnızca panel adresi üzerinden açılır.</summary>
public sealed class PanelEndpointAttribute : Attribute;

public static class AdminPanel
{
    public static IServiceCollection AddAdminPanel(this IServiceCollection services)
    {
        services.AddRazorComponents().AddInteractiveServerComponents();
        services.AddCascadingAuthenticationState();
        services.AddScoped<AdminOperations>();
        services.AddScoped<UiService>();
        services.AddScoped<BrowserUi>();
        return services;
    }

    public static void MapAdminPanel(this IEndpointRouteBuilder app)
    {
        app.MapRazorComponents<App>().AddInteractiveServerRenderMode(options =>
            options.ContentSecurityFrameAncestorsPolicy = null) // bütün site için SecurityHeaders ayarlıyor
            .WithMetadata(new PanelEndpointAttribute());

        // Çerez SameSite=Lax olduğu için başka bir site bu isteği oturumla gönderemez
        app.MapPost("/" + AdminRoutes.Logout, async (ILoginService login, HttpContext context) =>
        {
            await login.LogoutAsync();
            return Results.LocalRedirect($"{context.Request.PathBase}/{AdminRoutes.Login}");
        }).DisableAntiforgery().WithMetadata(new PanelEndpointAttribute());
    }
}
