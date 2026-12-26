using System.Collections.Concurrent;

namespace ModernCVProject.Application.Site;

/// <summary>
/// Yayındaki içeriği bellekte tutar, böylece her sayfa açılışında veritabanına gidilmez. Kaydedilen her değişiklik
/// içeriği yeniden okutur. Veritabanına kısa süre ulaşılamazsa site son bilinen içerikle açılır.
/// </summary>
public sealed class SiteContentCache(TimeProvider clock)
{
    /// <summary>Veritabanı panel dışından değiştirilirse sitede en geç bu süre sonunda görünür.</summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(5);

    /// <summary>Ulaşılamayan veritabanı bu süre boyunca yeniden denenmez, ziyaretçiler beklemez.</summary>
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<Type, Entry> _entries = new();
    private int _version;

    /// <summary>Her türden tek içerik tutulur.</summary>
    public async Task<T> GetAsync<T>(Func<Task<T>> load) where T : class
    {
        var version = Volatile.Read(ref _version);
        var known = _entries.TryGetValue(typeof(T), out var entry) && entry.Version == version ? entry : null;
        if (known is not null && clock.GetUtcNow() - known.LoadedAt < MaxAge) return (T)known.Content;
        try
        {
            var content = await load();
            _entries[typeof(T)] = new Entry(content, version, clock.GetUtcNow()); // okurken bir şey kaydedildiyse sürüm eski kalır ve sıradaki istek yeniden okur
            return content;
        }
        catch (Exception ex) when (known is not null && ex is not OperationCanceledException)
        {
            _entries[typeof(T)] = known with { LoadedAt = clock.GetUtcNow() - MaxAge + RetryAfter };
            return (T)known.Content;
        }
    }

    public void Invalidate() => Interlocked.Increment(ref _version);

    private sealed record Entry(object Content, int Version, DateTimeOffset LoadedAt);
}
