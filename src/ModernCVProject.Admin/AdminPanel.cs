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

public static class AdminRoutes
{
    public const string Home = "/admin";
    public const string Login = "/admin/giris";
    public const string Logout = "/admin/cikis";
    public const string Setup = "/admin/kurulum";
    public const string Denied = "/admin/erisim-yok";
    public const string Projects = "/admin/projeler";
    public const string Experiences = "/admin/deneyim";
    public const string Skills = "/admin/yetkinlikler";
    public const string Educations = "/admin/egitim";
    public const string Messages = "/admin/mesajlar";
    public const string Users = "/admin/kullanicilar";
    public const string Settings = "/admin/ayarlar";
}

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
            options.ContentSecurityFrameAncestorsPolicy = null); // bütün site için SecurityHeaders ayarlıyor

        // Çerez SameSite=Lax olduğu için başka bir site bu isteği oturumla gönderemez
        app.MapPost(AdminRoutes.Logout, async (ILoginService login) =>
        {
            await login.LogoutAsync();
            return Results.LocalRedirect(AdminRoutes.Login);
        }).DisableAntiforgery();
    }
}
