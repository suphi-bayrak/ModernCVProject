using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModernCVProject.Application.Assistant;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Users;
using ModernCVProject.Infrastructure.Data;
using ModernCVProject.Infrastructure.Identity;
using ModernCVProject.Infrastructure.Mail;

namespace ModernCVProject.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Hosting'deki sunucu SQL Server 2014. Bu düzey, EF Core'un orada olmayan komutları
    /// (OPENJSON, STRING_AGG gibi) üretmesini engeller. Sunucu yükseltilmeden değiştirmeyin.
    /// </summary>
    private const int SqlServer2014 = 120;

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>((sp, options) => options.UseSqlServer(
            sp.GetRequiredService<IConfiguration>().GetConnectionString("Default"),
            sql => sql.UseCompatibilityLevel(SqlServer2014))
            .AddInterceptors(sp.GetRequiredService<SiteContentCacheInterceptor>()));
        services.AddSingleton<SiteContentCacheInterceptor>();
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddDataProtection().SetApplicationName("ModernCVProject").PersistKeysToDbContext<AppDbContext>();

        services.AddIdentity<AppUser, IdentityRole<int>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = PasswordRules.MinLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.SignIn.RequireConfirmedAccount = true; // AppUserConfirmation: hesap etkin mi
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddClaimsPrincipalFactory<AppClaimsFactory>()
            .AddDefaultTokenProviders();
        services.AddScoped<IUserConfirmation<AppUser>, AppUserConfirmation>();
        services.AddScoped<AuthenticationStateProvider, AdminAuthenticationStateProvider>();
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));

        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ISetupService, SetupService>();
        services.AddScoped<ILoginService, LoginService>();
        services.AddScoped<ISecurityService, SecurityService>();

        services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
        services.Configure<NotificationOptions>(configuration.GetSection("Notifications"));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.Configure<RecaptchaOptions>(configuration.GetSection("Recaptcha"));
        services.AddHttpClient(Recaptcha.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddSingleton<IHumanCheck, Recaptcha>();
        services.Configure<AssistantOptions>(configuration.GetSection("Assistant"));
        services.AddHttpClient(ClaudeProvider.HttpClientName);
        services.AddSingleton<IAiProvider, ClaudeProvider>();
        services.AddSingleton<IConversationSeal, ConversationSeal>();
        services.AddSingleton<MessageNotifier>();
        services.AddSingleton<IMessageNotifier>(sp => sp.GetRequiredService<MessageNotifier>());
        services.AddHostedService(sp => sp.GetRequiredService<MessageNotifier>());
        return services;
    }
}
