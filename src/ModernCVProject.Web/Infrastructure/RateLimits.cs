using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using ModernCVProject.Admin;

namespace ModernCVProject.Web.Infrastructure;

internal static class RateLimits
{
    public const string Contact = "contact";
    public const string Assistant = "assistant";

    public static IServiceCollection AddRateLimits(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(Contact, context => PerAddress(context, permits: 5, TimeSpan.FromMinutes(10)));
        options.AddPolicy(Assistant, context => PerAddress(context, permits: 15, TimeSpan.FromMinutes(10)));
        options.AddPolicy(AdminPolicies.LoginRateLimit, context => HttpMethods.IsPost(context.Request.Method)
            ? PerAddress(context, permits: 20, TimeSpan.FromMinutes(1))
            : RateLimitPartition.GetNoLimiter("")); // sayfayı açmak deneme sayılmaz
    });

    private static RateLimitPartition<string> PerAddress(HttpContext context, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window });
}
