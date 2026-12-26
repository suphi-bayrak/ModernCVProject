using System.Security.Cryptography;
using System.Text;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Site;

namespace ModernCVProject.Web.Infrastructure;

/// <summary>
/// Her ziyaretçiyi günde bir kez sayar. IP adresi saklanmaz: yalnızca bellekte, her gün değişen
/// rastgele bir anahtarla özetlenir ve gün bitince silinir.
/// </summary>
internal sealed partial class VisitTracker(TimeProvider clock, IServiceScopeFactory scopes, ILogger<VisitTracker> logger)
{
    private const int MaxVisitorsInMemory = 100_000;
    private static readonly string[] Bots =
        ["bot", "crawl", "spider", "slurp", "preview", "monitor", "curl", "wget", "python", "headless", "lighthouse", "facebookexternalhit"];

    private readonly Lock _lock = new();
    private readonly HashSet<string> _seen = [];
    private byte[] _salt = [];
    private DateOnly _day;

    /// <summary>Kaydı arka planda yapar: veritabanı yavaşsa ziyaretçi sayacı beklemez.</summary>
    public void Track(HttpContext context)
    {
        var agent = context.Request.Headers.UserAgent.ToString();
        if (context.User.Identity?.IsAuthenticated == true || agent.Length == 0
            || Bots.Any(b => agent.Contains(b, StringComparison.OrdinalIgnoreCase))) return;

        var today = TurkeyTime.Today(clock);
        if (IsNew(today, $"{context.Connection.RemoteIpAddress}|{agent}")) _ = Task.Run(() => RecordAsync(today));
    }

    private async Task RecordAsync(DateOnly today)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISiteService>().RecordVisitAsync(today);
        }
        catch (Exception ex)
        {
            LogFailed(logger, ex); // sayaç hatası siteyi durdurmaz
        }
    }

    private bool IsNew(DateOnly today, string visitor)
    {
        lock (_lock)
        {
            if (_day != today)
            {
                _day = today;
                _salt = RandomNumberGenerator.GetBytes(32);
                _seen.Clear();
            }
            return _seen.Count < MaxVisitorsInMemory
                && _seen.Add(Convert.ToBase64String(HMACSHA256.HashData(_salt, Encoding.UTF8.GetBytes(visitor))));
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ziyaret kaydedilemedi")]
    private static partial void LogFailed(ILogger logger, Exception ex);
}
