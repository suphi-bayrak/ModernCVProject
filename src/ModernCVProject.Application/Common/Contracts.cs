using Microsoft.EntityFrameworkCore;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Common;

public interface IAppDbContext
{
    DbSet<Project> Projects { get; }
    DbSet<Experience> Experiences { get; }
    DbSet<SkillGroup> SkillGroups { get; }
    DbSet<Education> Educations { get; }
    DbSet<Message> Messages { get; }
    DbSet<SiteSettings> SiteSettings { get; }
    DbSet<ActivityLog> ActivityLogs { get; }
    DbSet<VisitDay> VisitDays { get; }
    DbSet<AssistantSettings> AssistantSettings { get; }
    DbSet<AssistantQuestion> AssistantQuestions { get; }
    DbSet<AssistantUsageDay> AssistantUsageDays { get; }
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IDto
{
    int Id { get; set; }
}

/// <summary>Bir tablonun isteği. Status ve Group değerleri, listenin kendi enum adlarıdır.</summary>
public sealed record ListQuery(
    string? Search = null, string? Status = null, string? Group = null,
    string? Sort = null, bool Desc = false, int Page = 1, int PageSize = 6)
{
    public const int MaxPageSize = 100;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int PageCount => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
}

public interface IListService<TDto> where TDto : class, IDto
{
    Task<PagedResult<TDto>> ListAsync(ListQuery query, CancellationToken ct = default);
    Task<TDto> GetAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface ICrudService<TDto> : IListService<TDto> where TDto : class, IDto
{
    Task<TDto> CreateAsync(TDto dto, CancellationToken ct = default);
    Task<TDto> UpdateAsync(int id, TDto dto, CancellationToken ct = default);
}

/// <summary>Silinen kaydı kısa bir süre geri alabilen servisler.</summary>
public interface IRestorable
{
    Task RestoreAsync(int id, CancellationToken ct = default);
}

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string to, string subject, string body, string? replyTo = null, CancellationToken ct = default);
}

/// <summary>Formu dolduranın robot olmadığını doğrular.</summary>
public interface IHumanCheck
{
    /// <summary>Sayfadaki kutunun anahtarı. Doğrulama kapalıysa null.</summary>
    string? SiteKey { get; }

    /// <summary>Doğrulama açıksa ve yanıt geçerli değilse hata verir.</summary>
    Task EnsureHumanAsync(string? token, CancellationToken ct = default);
}

public sealed record NewMessageNotice(string Name, string Email, string Subject, string Body);

/// <param name="Answer">Asistan yanıt veremediyse null.</param>
public sealed record NewQuestionNotice(string Question, string? Answer, string Language, DateTime AskedAt);

/// <summary>
/// Yeni mesajı açık panellere, yeni mesajı ve asistana sorulan soruyu ayarlıysa e-postayla site sahibine duyurur.
/// Ziyaretçiyi bekletmez.
/// </summary>
public interface IMessageNotifier
{
    event Action? Changed;
    void MessageArrived(NewMessageNotice notice);
    void QuestionAsked(NewQuestionNotice notice);
    void MessagesChanged();
}
