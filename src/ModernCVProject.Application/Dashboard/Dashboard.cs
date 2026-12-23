using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Content;
using ModernCVProject.Application.Messages;
using ModernCVProject.Application.Users;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Dashboard;

public sealed record DayCount(DateOnly Day, int Count);

public sealed record ActivityDto(string Text, DateTime At);

public sealed record DashboardDto(
    int NewMessages, int Messages, int PublishedProjects, int DraftProjects,
    int PublishedExperiences, int Experiences, int Skills, int SkillGroups,
    IReadOnlyList<DayCount> Visits, IReadOnlyList<MessageDto> RecentMessages, IReadOnlyList<ActivityDto> Activity);

public enum SearchArea { Projects, Experiences, SkillGroups, Educations, Messages, Users }

public sealed record SearchHit(SearchArea Area, int Id, string Title);

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SearchHit>> SearchAsync(string text, CancellationToken ct = default);
}

public sealed class DashboardService(
    IAppDbContext db, ICurrentUser user, TimeProvider clock, IMessageService messages,
    ICrudService<ProjectDto> projects, ICrudService<ExperienceDto> experiences,
    ICrudService<SkillGroupDto> skills, ICrudService<EducationDto> educations, IUserService users) : IDashboardService
{
    private const int Days = 30;
    private const int HitsPerArea = 4;

    public async Task<DashboardDto> GetAsync(CancellationToken ct = default)
    {
        user.EnsureCanRead();
        var today = TurkeyTime.Today(clock);
        var first = today.AddDays(1 - Days);
        var counts = await db.VisitDays.AsNoTracking().Where(v => v.Day >= first).ToDictionaryAsync(v => v.Day, v => v.Count, ct);
        var activity = await db.ActivityLogs.AsNoTracking().OrderByDescending(a => a.At).ThenByDescending(a => a.Id).Take(6).ToListAsync(ct);
        var recent = await messages.ListAsync(new ListQuery(PageSize: 4), ct);

        return new DashboardDto(
            await db.Messages.CountAsync(m => m.Status == MessageStatus.New, ct), recent.Total,
            await db.Projects.CountAsync(p => p.Status == PublishStatus.Published, ct),
            await db.Projects.CountAsync(p => p.Status == PublishStatus.Draft, ct),
            await db.Experiences.CountAsync(x => x.Status == PublishStatus.Published, ct),
            await db.Experiences.CountAsync(ct),
            await db.SkillGroups.SelectMany(g => g.Skills).CountAsync(ct),
            await db.SkillGroups.CountAsync(ct),
            [.. Enumerable.Range(0, Days).Select(first.AddDays).Select(d => new DayCount(d, counts.GetValueOrDefault(d)))],
            recent.Items,
            [.. activity.Select(a => new ActivityDto(a.Text, a.At))]);
    }

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string text, CancellationToken ct = default)
    {
        user.EnsureCanRead();
        if (text.Trim().Length < 2) return [];
        var query = new ListQuery(Search: text, PageSize: HitsPerArea);
        var hits = new List<SearchHit>();
        await AddAsync(SearchArea.Projects, projects, x => x.NameTr);
        await AddAsync(SearchArea.Experiences, experiences, x => $"{x.TitleTr}, {x.CompanyTr}");
        await AddAsync(SearchArea.SkillGroups, skills, x => x.NameTr);
        await AddAsync(SearchArea.Educations, educations, x => x.NameTr);
        await AddAsync(SearchArea.Messages, messages, x => $"{x.Name}, {x.Subject}");
        if (user.Role == UserRole.Admin) await AddAsync(SearchArea.Users, users, x => x.Name);
        return hits;

        async Task AddAsync<TDto>(SearchArea area, IListService<TDto> service, Func<TDto, string> title) where TDto : class, IDto =>
            hits.AddRange((await service.ListAsync(query, ct)).Items.Select(x => new SearchHit(area, x.Id, title(x))));
    }
}
