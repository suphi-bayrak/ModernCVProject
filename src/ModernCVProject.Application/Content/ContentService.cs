using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Content;

/// <summary>Bütün içerik listelerinin ortak davranışı: yetki, sayfalama, silme, geri alma ve işlem kaydı.</summary>
public abstract class ContentListService<TEntity, TDto>(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    : IListService<TDto>, IRestorable
    where TEntity : ContentEntity
    where TDto : class, IDto
{
    private static readonly TimeSpan UndoWindow = TimeSpan.FromDays(1);

    protected IAppDbContext Db => db;
    protected ICurrentUser User => user;
    protected DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Kaydı ilişkili satırlarıyla getiren sorgu.</summary>
    protected virtual IQueryable<TEntity> Source => db.Set<TEntity>();
    protected abstract IQueryable<TEntity> Search(IQueryable<TEntity> source, string text);
    protected abstract IQueryable<TEntity> Filter(IQueryable<TEntity> source, ListQuery query);
    protected abstract IOrderedQueryable<TEntity> Sort(IQueryable<TEntity> source, string? field, bool desc);
    protected abstract TDto ToDto(TEntity entity);
    protected abstract string TitleOf(TEntity entity);

    public async Task<PagedResult<TDto>> ListAsync(ListQuery query, CancellationToken ct = default)
    {
        user.EnsureCanRead();
        var source = Filter(Source.AsNoTracking(), query);
        if (!string.IsNullOrWhiteSpace(query.Search)) source = Search(source, query.Search.Trim());

        var size = Math.Clamp(query.PageSize, 1, ListQuery.MaxPageSize);
        var total = await source.CountAsync(ct);
        var page = Math.Clamp(query.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
        var items = await Sort(source, query.Sort, query.Desc).ThenBy(x => x.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<TDto>([.. items.Select(ToDto)], total, page, size);
    }

    public async Task<TDto> GetAsync(int id, CancellationToken ct = default)
    {
        user.EnsureCanRead();
        return ToDto(await FindAsync(id, ct));
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        user.EnsureCanWrite();
        var entity = await FindAsync(id, ct);
        entity.DeletedAt = Now;
        Log($"{TitleOf(entity)} silindi");
        await db.SaveChangesAsync(ct);
        await OnChangedAsync();

        // Geri alma süresi geçmiş kayıtları kalıcı olarak temizle
        var limit = Now - UndoWindow;
        await db.Set<TEntity>().IgnoreQueryFilters().Where(x => x.DeletedAt < limit).ExecuteDeleteAsync(ct);
    }

    public async Task RestoreAsync(int id, CancellationToken ct = default)
    {
        user.EnsureCanWrite();
        var entity = await Source.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt != null, ct)
            ?? throw new NotFoundException();
        entity.DeletedAt = null;
        Log($"{TitleOf(entity)} geri alındı");
        await db.SaveChangesAsync(ct);
        await OnChangedAsync();
    }

    protected virtual Task OnChangedAsync() => Task.CompletedTask;

    protected async Task<TEntity> FindAsync(int id, CancellationToken ct) =>
        await Source.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException();

    protected void Log(string text) =>
        db.ActivityLogs.Add(new ActivityLog { At = Now, UserId = user.Id, Text = text.Length > 300 ? text[..300] : text });

    protected static T? Parse<T>(string? value) where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) ? parsed : null;
}

/// <summary>Formla eklenen ve düzenlenen içerik.</summary>
public abstract class ContentService<TEntity, TDto>(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    : ContentListService<TEntity, TDto>(db, user, clock), ICrudService<TDto>
    where TEntity : ContentEntity, new()
    where TDto : class, IDto
{
    protected abstract void Apply(TDto dto, TEntity entity);

    public async Task<TDto> CreateAsync(TDto dto, CancellationToken ct = default)
    {
        User.EnsureCanWrite();
        Validation.Ensure(dto);
        var entity = new TEntity { CreatedAt = Now, UpdatedAt = Now };
        Apply(dto, entity);
        Db.Set<TEntity>().Add(entity);
        Log($"{TitleOf(entity)} eklendi");
        await Db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<TDto> UpdateAsync(int id, TDto dto, CancellationToken ct = default)
    {
        User.EnsureCanWrite();
        Validation.Ensure(dto);
        var entity = await FindAsync(id, ct);
        Apply(dto, entity);
        entity.UpdatedAt = Now;
        Log($"{TitleOf(entity)} güncellendi");
        await Db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    protected static LocalizedText Text(string? tr, string? en) =>
        new() { Tr = Validation.Clean(tr), En = Validation.Clean(en) };
}

internal static class SortExtensions
{
    public static IOrderedQueryable<T> By<T, TKey>(
        this IQueryable<T> source, System.Linq.Expressions.Expression<Func<T, TKey>> key, bool desc) =>
        desc ? source.OrderByDescending(key) : source.OrderBy(key);
}
