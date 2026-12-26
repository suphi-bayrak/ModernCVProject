using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ModernCVProject.Application.Site;
using ModernCVProject.Domain;

namespace ModernCVProject.Infrastructure.Data;

/// <summary>Kaydedilen her değişiklikten sonra sitenin bellekteki içeriğini geçersiz sayar. Ziyaret sayacı içerik değildir.</summary>
internal sealed class SiteContentCacheInterceptor(SiteContentCache cache) : SaveChangesInterceptor
{
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Invalidate(eventData.Context);
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Invalidate(eventData.Context);
        return new(result);
    }

    private void Invalidate(DbContext? db)
    {
        if (db?.ChangeTracker.Entries().ToList() is [{ Entity: VisitDay }]) return;
        cache.Invalidate();
    }
}
