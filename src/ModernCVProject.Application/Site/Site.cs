using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Content;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Site;

public sealed class SettingsDto
{
    [Required(ErrorMessage = "Unvan ve şehir gerekli."), StringLength(200, ErrorMessage = Rules.TooLong)] public string RoleTr { get; set; } = "";
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? RoleEn { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? RoleAr { get; set; }
    [Required(ErrorMessage = "Ana başlık gerekli."), StringLength(200, ErrorMessage = Rules.TooLong)] public string HeadlineTr { get; set; } = "";
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? HeadlineEn { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? HeadlineAr { get; set; }
    [Required(ErrorMessage = "Giriş metni gerekli."), StringLength(500, ErrorMessage = Rules.TooLong)] public string LeadTr { get; set; } = "";
    [StringLength(500, ErrorMessage = Rules.TooLong)] public string? LeadEn { get; set; }
    [StringLength(500, ErrorMessage = Rules.TooLong)] public string? LeadAr { get; set; }
    [Required(ErrorMessage = "Logo yazısı gerekli."), StringLength(40, ErrorMessage = Rules.TooLong)] public string SloganTr { get; set; } = "";
    [StringLength(40, ErrorMessage = Rules.TooLong)] public string? SloganEn { get; set; }
    [StringLength(40, ErrorMessage = Rules.TooLong)] public string? SloganAr { get; set; }
    [StringLength(120, ErrorMessage = Rules.TooLong)] public string? MottoTr { get; set; }
    [StringLength(120, ErrorMessage = Rules.TooLong)] public string? MottoEn { get; set; }
    [StringLength(120, ErrorMessage = Rules.TooLong)] public string? MottoAr { get; set; }
    [Required(ErrorMessage = "E-posta gerekli."), MailAddress, StringLength(254, ErrorMessage = Rules.TooLong)] public string Email { get; set; } = "";
    [StringLength(30, ErrorMessage = Rules.TooLong)] public string? Phone { get; set; }
    [WebUrl, StringLength(500, ErrorMessage = Rules.TooLong)] public string? LinkedInUrl { get; set; }
    [WebUrl, StringLength(500, ErrorMessage = Rules.TooLong)] public string? GitHubUrl { get; set; }
    public bool ShowPhone { get; set; }
    public bool ShowOpenToWork { get; set; }
    public bool ShowScene { get; set; }
    public bool ShowContactForm { get; set; }
}

/// <summary>Sitede görünen her şey. Taslaklar ve gizli telefon burada yer almaz.</summary>
public sealed record SiteContent(
    SettingsDto Settings,
    IReadOnlyList<ProjectDto> Projects,
    IReadOnlyList<ExperienceDto> Experiences,
    IReadOnlyList<SkillGroupDto> SkillGroups,
    IReadOnlyList<EducationDto> Educations);

public interface ISiteService
{
    Task<SiteContent> GetContentAsync(CancellationToken ct = default);
    Task<SettingsDto> GetSettingsAsync(CancellationToken ct = default);
    /// <summary>Logo yazısı. Giriş yapmamış ziyaretçi de görebilir.</summary>
    Task<string> GetSloganAsync(CancellationToken ct = default);
    Task UpdateSettingsAsync(SettingsDto dto, CancellationToken ct = default);
    Task RecordVisitAsync(DateOnly day, CancellationToken ct = default);
}

public sealed class SiteService(IAppDbContext db, ICurrentUser user, TimeProvider clock, SiteContentCache cache) : ISiteService
{
    public Task<SiteContent> GetContentAsync(CancellationToken ct = default) => cache.GetAsync(() => ReadContentAsync(ct));

    private async Task<SiteContent> ReadContentAsync(CancellationToken ct)
    {
        var settings = ToDto(await LoadAsync(track: false, ct));
        if (!settings.ShowPhone) settings.Phone = null;

        var projects = await db.Projects.AsNoTracking().AsSplitQuery()
            .Include(p => p.Technologies.OrderBy(t => t.SortOrder))
            .Include(p => p.Highlights.OrderBy(h => h.SortOrder))
            .Include(p => p.Metrics.OrderBy(m => m.SortOrder))
            .Where(p => p.Status == PublishStatus.Published)
            .OrderByDescending(p => p.IsFeatured).ThenBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(ct);
        var experiences = await db.Experiences.AsNoTracking().Where(x => x.Status == PublishStatus.Published)
            .OrderByDescending(x => x.StartDate).ThenBy(x => x.Id).ToListAsync(ct);
        var skills = await db.SkillGroups.AsNoTracking().Include(g => g.Skills.OrderBy(s => s.SortOrder))
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Id).ToListAsync(ct);
        var educations = await db.Educations.AsNoTracking().Where(x => x.Status == PublishStatus.Published)
            .OrderBy(x => x.Id).ToListAsync(ct);

        return new SiteContent(settings,
            [.. projects.Select(p => p.ToDto())], [.. experiences.Select(x => x.ToDto())],
            [.. skills.Select(g => g.ToDto())], [.. educations.Select(x => x.ToDto())]);
    }

    public async Task<SettingsDto> GetSettingsAsync(CancellationToken ct = default)
    {
        user.EnsureAdmin();
        return ToDto(await LoadAsync(track: false, ct));
    }

    public async Task<string> GetSloganAsync(CancellationToken ct = default) =>
        await db.SiteSettings.Select(s => s.Slogan.Tr).SingleOrDefaultAsync(ct) ?? "";

    public async Task UpdateSettingsAsync(SettingsDto dto, CancellationToken ct = default)
    {
        user.EnsureAdmin();
        Validation.Ensure(dto);
        var s = await LoadAsync(track: true, ct);
        s.Role = LocalizedText.Of(dto.RoleTr, dto.RoleEn, dto.RoleAr);
        s.Headline = LocalizedText.Of(dto.HeadlineTr, dto.HeadlineEn, dto.HeadlineAr);
        s.Lead = LocalizedText.Of(dto.LeadTr, dto.LeadEn, dto.LeadAr);
        s.Slogan = LocalizedText.Of(dto.SloganTr, dto.SloganEn, dto.SloganAr);
        s.Motto = LocalizedText.Of(dto.MottoTr, dto.MottoEn, dto.MottoAr);
        s.Email = dto.Email.Trim();
        s.Phone = Validation.CleanOrNull(dto.Phone);
        s.LinkedInUrl = Validation.CleanOrNull(dto.LinkedInUrl);
        s.GitHubUrl = Validation.CleanOrNull(dto.GitHubUrl);
        s.ShowPhone = dto.ShowPhone;
        s.ShowOpenToWork = dto.ShowOpenToWork;
        s.ShowScene = dto.ShowScene;
        s.ShowContactForm = dto.ShowContactForm;
        s.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        db.ActivityLogs.Add(new ActivityLog { At = s.UpdatedAt, UserId = user.Id, Text = "Site ayarları güncellendi" });
        await db.SaveChangesAsync(ct);
    }

    public async Task RecordVisitAsync(DateOnly day, CancellationToken ct = default)
    {
        if (await IncrementAsync() > 0) return;
        try
        {
            db.VisitDays.Add(new VisitDay { Day = day, Count = 1 });
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            await IncrementAsync(); // günün ilk satırını aynı anda başka bir istek ekledi
        }

        Task<int> IncrementAsync() => db.VisitDays.Where(v => v.Day == day)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.Count, v => v.Count + 1), ct);
    }

    private async Task<SiteSettings> LoadAsync(bool track, CancellationToken ct)
    {
        var source = track ? db.SiteSettings : db.SiteSettings.AsNoTracking();
        return await source.SingleOrDefaultAsync(ct) ?? throw new InvalidOperationException("Site ayarları bulunamadı.");
    }

    private static SettingsDto ToDto(SiteSettings s) => new()
    {
        RoleTr = s.Role.Tr, RoleEn = s.Role.En, RoleAr = s.Role.Ar, HeadlineTr = s.Headline.Tr, HeadlineEn = s.Headline.En, HeadlineAr = s.Headline.Ar,
        LeadTr = s.Lead.Tr, LeadEn = s.Lead.En, LeadAr = s.Lead.Ar, SloganTr = s.Slogan.Tr, SloganEn = s.Slogan.En, SloganAr = s.Slogan.Ar,
        MottoTr = s.Motto.Tr, MottoEn = s.Motto.En, MottoAr = s.Motto.Ar, Email = s.Email, Phone = s.Phone,
        LinkedInUrl = s.LinkedInUrl, GitHubUrl = s.GitHubUrl, ShowPhone = s.ShowPhone,
        ShowOpenToWork = s.ShowOpenToWork, ShowScene = s.ShowScene, ShowContactForm = s.ShowContactForm,
    };
}
