using ModernCVProject.Application.Site;

namespace ModernCVProject.Tests;

public sealed class SiteContentCacheTests
{
    private readonly ManualClock _clock = new();
    private int _reads;

    [Fact]
    public async Task Icerik_bir_kez_okunur_kayittan_ve_sureden_sonra_yenilenir()
    {
        var cache = new SiteContentCache(_clock);
        var first = await cache.GetAsync(Read);
        Assert.Same(first, await cache.GetAsync(Read));

        cache.Invalidate();
        var second = await cache.GetAsync(Read);
        Assert.NotSame(first, second);

        _clock.Now += TimeSpan.FromMinutes(6);
        Assert.NotSame(second, await cache.GetAsync(Read));
        Assert.Equal(3, _reads);
    }

    [Fact]
    public async Task Okurken_kaydedilen_degisiklik_kaybolmaz()
    {
        var cache = new SiteContentCache(_clock);
        await cache.GetAsync(() => { cache.Invalidate(); return Read(); });
        await cache.GetAsync(Read);
        Assert.Equal(2, _reads);
    }

    [Fact]
    public async Task Veritabanina_ulasilamazsa_son_icerik_gosterilir_ama_kayittan_sonra_eskisi_gosterilmez()
    {
        var cache = new SiteContentCache(_clock);
        await Assert.ThrowsAsync<InvalidOperationException>(() => cache.GetAsync(Fail));

        var content = await cache.GetAsync(Read);
        _clock.Now += TimeSpan.FromHours(1);
        Assert.Same(content, await cache.GetAsync(Fail));
        Assert.Same(content, await cache.GetAsync(Read)); // hemen yeniden denenmez
        _clock.Now += TimeSpan.FromSeconds(31);
        Assert.NotSame(content, await cache.GetAsync(Read));

        cache.Invalidate(); // panelden gizlenen bir bilgi eski içerikle geri gelmesin
        await Assert.ThrowsAsync<InvalidOperationException>(() => cache.GetAsync(Fail));
    }

    private Task<SiteContent> Read()
    {
        _reads++;
        return Task.FromResult(new SiteContent(new SettingsDto(), [], [], [], []));
    }

    private static Task<SiteContent> Fail() => throw new InvalidOperationException("bağlantı yok");

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
