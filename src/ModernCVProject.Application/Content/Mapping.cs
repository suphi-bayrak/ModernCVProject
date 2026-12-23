using ModernCVProject.Domain;

namespace ModernCVProject.Application.Content;

internal static class Mapping
{
    public static DateOnly FirstOfMonth(this DateOnly date) => new(date.Year, date.Month, 1);

    public static ProjectDto ToDto(this Project p) => new()
    {
        Id = p.Id,
        NameTr = p.Name.Tr, NameEn = p.Name.En,
        RoleTr = p.Role.Tr, RoleEn = p.Role.En,
        SummaryTr = p.Summary.Tr, SummaryEn = p.Summary.En,
        Category = p.Category, Status = p.Status, IsFeatured = p.IsFeatured,
        StartDate = p.StartDate, EndDate = p.EndDate, Url = p.Url, SortOrder = p.SortOrder,
        Technologies = [.. p.Technologies.Select(t => t.Name)],
        HighlightsTr = [.. p.Highlights.Select(h => h.Text.Tr)],
        HighlightsEn = [.. p.Highlights.Select(h => h.Text.En).Where(x => x != "")],
        MetricsTr = [.. p.Metrics.Select(m => $"{m.Value.Tr} | {m.Label.Tr}")],
        MetricsEn = [.. p.Metrics.Where(m => m.Value.En != "").Select(m => $"{m.Value.En} | {m.Label.En}")],
    };

    public static ExperienceDto ToDto(this Experience x) => new()
    {
        Id = x.Id,
        TitleTr = x.Title.Tr, TitleEn = x.Title.En,
        CompanyTr = x.Company.Tr, CompanyEn = x.Company.En,
        PlaceTr = x.Place.Tr, PlaceEn = x.Place.En,
        DescriptionTr = x.Description.Tr, DescriptionEn = x.Description.En,
        StartDate = x.StartDate, EndDate = x.EndDate, Status = x.Status,
    };

    public static SkillGroupDto ToDto(this SkillGroup g) => new()
    {
        Id = g.Id, NameTr = g.Name.Tr, NameEn = g.Name.En, Level = g.Level, SortOrder = g.SortOrder,
        Skills = [.. g.Skills.Select(s => s.Name)],
    };

    public static EducationDto ToDto(this Education x) => new()
    {
        Id = x.Id, NameTr = x.Name.Tr, NameEn = x.Name.En,
        OrganizationTr = x.Organization.Tr, OrganizationEn = x.Organization.En,
        Type = x.Type, Year = x.Year, Url = x.Url, Status = x.Status,
    };
}
