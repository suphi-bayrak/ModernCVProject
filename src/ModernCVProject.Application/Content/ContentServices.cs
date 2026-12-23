using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Content;

public sealed class ProjectService(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    : ContentService<Project, ProjectDto>(db, user, clock)
{
    protected override IQueryable<Project> Source => Db.Projects
        .Include(p => p.Technologies.OrderBy(t => t.SortOrder))
        .Include(p => p.Highlights.OrderBy(h => h.SortOrder))
        .Include(p => p.Metrics.OrderBy(m => m.SortOrder))
        .AsSplitQuery();

    protected override IQueryable<Project> Search(IQueryable<Project> source, string text) =>
        source.Where(p => p.Name.Tr.Contains(text) || p.Name.En.Contains(text) || p.Summary.Tr.Contains(text)
            || p.Technologies.Any(t => t.Name.Contains(text)));

    protected override IQueryable<Project> Filter(IQueryable<Project> source, ListQuery query)
    {
        if (Parse<PublishStatus>(query.Status) is { } status) source = source.Where(p => p.Status == status);
        if (Parse<ProjectCategory>(query.Group) is { } category) source = source.Where(p => p.Category == category);
        return source;
    }

    protected override IOrderedQueryable<Project> Sort(IQueryable<Project> source, string? field, bool desc) => field switch
    {
        "name" => source.By(p => p.Name.Tr, desc),
        "group" => source.By(p => p.Category, desc),
        "date" => source.By(p => p.EndDate, desc),
        "status" => source.By(p => p.Status, desc),
        _ => source.By(p => p.SortOrder, desc),
    };

    protected override string TitleOf(Project entity) => entity.Name.Tr;

    protected override ProjectDto ToDto(Project entity) => entity.ToDto();

    protected override void Apply(ProjectDto dto, Project entity)
    {
        entity.Name = Text(dto.NameTr, dto.NameEn);
        entity.Role = Text(dto.RoleTr, dto.RoleEn);
        entity.Summary = Text(dto.SummaryTr, dto.SummaryEn);
        entity.Category = dto.Category;
        entity.Status = dto.Status;
        entity.IsFeatured = dto.IsFeatured;
        entity.StartDate = dto.StartDate!.Value.FirstOfMonth();
        entity.EndDate = dto.EndDate?.FirstOfMonth();
        entity.Url = Validation.CleanOrNull(dto.Url);
        entity.SortOrder = dto.SortOrder;

        entity.Technologies.Clear();
        entity.Technologies.AddRange(Validation.Clean(dto.Technologies)
            .Select((name, i) => new ProjectTechnology { Name = name, SortOrder = i }));

        var highlightsEn = Validation.Clean(dto.HighlightsEn);
        entity.Highlights.Clear();
        entity.Highlights.AddRange(Validation.Clean(dto.HighlightsTr)
            .Select((tr, i) => new ProjectHighlight { Text = Text(tr, highlightsEn.ElementAtOrDefault(i)), SortOrder = i }));

        var metricsEn = Validation.Clean(dto.MetricsEn).Select(SplitMetric).ToList();
        entity.Metrics.Clear();
        entity.Metrics.AddRange(Validation.Clean(dto.MetricsTr).Select(SplitMetric).Select((tr, i) => new ProjectMetric
        {
            Value = Text(tr.Value, metricsEn.ElementAtOrDefault(i).Value),
            Label = Text(tr.Label, metricsEn.ElementAtOrDefault(i).Label),
            SortOrder = i,
        }));
    }

    private static (string Value, string Label) SplitMetric(string line)
    {
        var parts = line.Split('|', 2);
        return (parts[0], parts.ElementAtOrDefault(1) ?? "");
    }
}

public sealed class ExperienceService(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    : ContentService<Experience, ExperienceDto>(db, user, clock)
{
    protected override IQueryable<Experience> Search(IQueryable<Experience> source, string text) =>
        source.Where(x => x.Title.Tr.Contains(text) || x.Title.En.Contains(text)
            || x.Company.Tr.Contains(text) || x.Description.Tr.Contains(text));

    protected override IQueryable<Experience> Filter(IQueryable<Experience> source, ListQuery query) =>
        Parse<PublishStatus>(query.Status) is { } status ? source.Where(x => x.Status == status) : source;

    protected override IOrderedQueryable<Experience> Sort(IQueryable<Experience> source, string? field, bool desc) => field switch
    {
        "title" => source.By(x => x.Title.Tr, desc),
        "company" => source.By(x => x.Company.Tr, desc),
        "place" => source.By(x => x.Place.Tr, desc),
        "status" => source.By(x => x.Status, desc),
        "date" => source.By(x => x.StartDate, desc),
        _ => source.OrderByDescending(x => x.StartDate),
    };

    protected override string TitleOf(Experience entity) => $"{entity.Title.Tr}, {entity.Company.Tr}";

    protected override ExperienceDto ToDto(Experience entity) => entity.ToDto();

    protected override void Apply(ExperienceDto dto, Experience entity)
    {
        entity.Title = Text(dto.TitleTr, dto.TitleEn);
        entity.Company = Text(dto.CompanyTr, dto.CompanyEn);
        entity.Place = Text(dto.PlaceTr, dto.PlaceEn);
        entity.Description = Text(dto.DescriptionTr, dto.DescriptionEn);
        entity.StartDate = dto.StartDate!.Value.FirstOfMonth();
        entity.EndDate = dto.EndDate?.FirstOfMonth();
        entity.Status = dto.Status;
    }
}

public sealed class SkillGroupService(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    : ContentService<SkillGroup, SkillGroupDto>(db, user, clock)
{
    protected override IQueryable<SkillGroup> Source => Db.SkillGroups.Include(g => g.Skills.OrderBy(s => s.SortOrder));

    protected override IQueryable<SkillGroup> Search(IQueryable<SkillGroup> source, string text) =>
        source.Where(g => g.Name.Tr.Contains(text) || g.Name.En.Contains(text) || g.Skills.Any(s => s.Name.Contains(text)));

    protected override IQueryable<SkillGroup> Filter(IQueryable<SkillGroup> source, ListQuery query) =>
        Parse<SkillLevel>(query.Group) is { } level ? source.Where(g => g.Level == level) : source;

    protected override IOrderedQueryable<SkillGroup> Sort(IQueryable<SkillGroup> source, string? field, bool desc) => field switch
    {
        "name" => source.By(g => g.Name.Tr, desc),
        "skills" => source.By(g => g.Skills.Count, desc),
        "group" => source.By(g => g.Level, desc),
        _ => source.By(g => g.SortOrder, desc),
    };

    protected override string TitleOf(SkillGroup entity) => $"{entity.Name.Tr} yetkinlikleri";

    protected override SkillGroupDto ToDto(SkillGroup entity) => entity.ToDto();

    protected override void Apply(SkillGroupDto dto, SkillGroup entity)
    {
        entity.Name = Text(dto.NameTr, dto.NameEn);
        entity.Level = dto.Level;
        entity.SortOrder = dto.SortOrder;
        entity.Skills.Clear();
        entity.Skills.AddRange(Validation.Clean(dto.Skills).Select((name, i) => new Skill { Name = name, SortOrder = i }));
    }
}

public sealed class EducationService(IAppDbContext db, ICurrentUser user, TimeProvider clock)
    : ContentService<Education, EducationDto>(db, user, clock)
{
    protected override IQueryable<Education> Search(IQueryable<Education> source, string text) =>
        source.Where(x => x.Name.Tr.Contains(text) || x.Name.En.Contains(text) || x.Organization.Tr.Contains(text));

    protected override IQueryable<Education> Filter(IQueryable<Education> source, ListQuery query)
    {
        if (Parse<PublishStatus>(query.Status) is { } status) source = source.Where(x => x.Status == status);
        if (Parse<EducationType>(query.Group) is { } type) source = source.Where(x => x.Type == type);
        return source;
    }

    protected override IOrderedQueryable<Education> Sort(IQueryable<Education> source, string? field, bool desc) => field switch
    {
        "name" => source.By(x => x.Name.Tr, desc),
        "organization" => source.By(x => x.Organization.Tr, desc),
        "year" => source.By(x => x.Year, desc),
        "status" => source.By(x => x.Status, desc),
        _ => source.By(x => x.Type, desc),
    };

    protected override string TitleOf(Education entity) => entity.Name.Tr;

    protected override EducationDto ToDto(Education entity) => entity.ToDto();

    protected override void Apply(EducationDto dto, Education entity)
    {
        entity.Name = Text(dto.NameTr, dto.NameEn);
        entity.Organization = Text(dto.OrganizationTr, dto.OrganizationEn);
        entity.Type = dto.Type;
        entity.Year = dto.Year;
        entity.Url = Validation.CleanOrNull(dto.Url);
        entity.Status = dto.Status;
    }
}
