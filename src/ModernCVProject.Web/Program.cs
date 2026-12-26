using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using ModernCVProject.Admin;
using ModernCVProject.Admin.Components;
using ModernCVProject.Application;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Users;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure;
using ModernCVProject.Infrastructure.Data;
using ModernCVProject.Web.Api;
using ModernCVProject.Web.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logging) => logging
    .ReadFrom.Configuration(context.Configuration)
    .WriteTo.Console(formatProvider: System.Globalization.CultureInfo.InvariantCulture)
    .WriteTo.File(Path.Combine(context.HostingEnvironment.ContentRootPath, "App_Data", "logs", "site-.log"),
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, fileSizeLimitBytes: 5_000_000,
        formatProvider: System.Globalization.CultureInfo.InvariantCulture));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAdminPanel();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "ModernCV.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.Cookie.Path = "/";
    options.LoginPath = "/" + AdminRoutes.Login;
    options.AccessDeniedPath = "/" + AdminRoutes.Denied;
    options.ReturnUrlParameter = "returnUrl";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context => RedirectOrStatus(context, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context =>
    {
        // İki adımlı girişten önce açılmış bir oturum: erişim hatası yerine yeniden giriş istenir
        if (!context.HttpContext.User.HasClaim(TwoFactorClaim.Type, TwoFactorClaim.Value))
            context.RedirectUri = $"{context.Request.PathBase}/{AdminRoutes.Login}";
        return RedirectOrStatus(context, StatusCodes.Status403Forbidden);
    };
});
builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireClaim(TwoFactorClaim.Type, TwoFactorClaim.Value).Build())
    .AddPolicy(AdminPolicies.AdminOnly, policy => policy.RequireClaim(TwoFactorClaim.Type, TwoFactorClaim.Value).RequireRole(nameof(UserRole.Admin)));

builder.Services.AddRazorPages(options =>
{
    // Önceki statik sitenin adresleri. Yönlendirme değil: IIS'in varsayılan belgesiyle döngüye girmesin.
    options.Conventions.AddPageRoute("/Index", "/index.html");
    options.Conventions.AddPageRoute("/Index", "/{lang:regex(^(en|ar)$)}/index.html");
    options.Conventions.AddPageRoute("/Privacy", "/{lang:regex(^(en|ar)$)}/privacy");
});
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddRateLimits();
if (builder.Environment.IsDevelopment()) builder.Services.AddOpenApi();
builder.Services.AddSingleton<VisitTracker>();
builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(180));

var app = builder.Build();

var database = Task.Run(() => DatabaseInitializer.InitializeAsync(app.Services)); // aşağıdaki hazırlıkla aynı anda

app.UsePublicScheme();
app.UsePanelAddress();
app.UseSerilogRequestLogging();
app.UseExceptionHandler("/hata");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseSecurityHeaders();
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"),
    site => site.UseStatusCodePagesWithReExecute("/durum/{0}"));
app.UseRouting();
app.UsePanelGuard();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use((context, next) =>
{
    context.RequestServices.GetRequiredService<CurrentUser>().Set(context.User);
    return next(context);
});
app.UseAntiforgery();

app.MapStaticAssets().ShortCircuit();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapSeo();
app.MapApi();
app.MapRazorPages().WithStaticAssets();
app.MapAdminPanel();

try
{
    LogStarting(app.Logger, Environment.Is64BitProcess ? 64 : 32, app.Environment.EnvironmentName);
    await database;
}
catch (Exception ex)
{
    LogDatabaseFailed(app.Logger, ex); // IIS yalnızca "500.30" gösterir, nedeni günlükte dursun
    throw;
}
app.Run();

static Task RedirectOrStatus(RedirectContext<CookieAuthenticationOptions> context, int status)
{
    if (context.Request.Path.StartsWithSegments("/api")) context.Response.StatusCode = status;
    else context.Response.Redirect(context.RedirectUri);
    return Task.CompletedTask;
}

/// <summary>Entegrasyon testleri uygulamayı bu tür üzerinden başlatır.</summary>
public partial class Program
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Uygulama açılıyor: {Bits} bit, ortam {Environment}")]
    private static partial void LogStarting(Microsoft.Extensions.Logging.ILogger logger, int bits, string environment);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Uygulama açılamadı: veritabanı hazırlanamadı. appsettings.Production.json dosyasındaki bağlantı cümlesini denetleyin")]
    private static partial void LogDatabaseFailed(Microsoft.Extensions.Logging.ILogger logger, Exception exception);
}
