using ModernCVProject.Domain;

namespace ModernCVProject.Application.Content;

internal static class Mapping
{
    public static DateOnly FirstOfMonth(this DateOnly date) => new(date.Year, date.Month, 1);

    public static ProjectDto ToDto(this Project p) => new()
    {
        Id = p.Id,
        NameTr = p.Name.Tr, NameEn = p.Name.En, NameAr = p.Name.Ar,
        RoleTr = p.Role.Tr, RoleEn = p.Role.En, RoleAr = p.Role.Ar,
        SummaryTr = p.Summary.Tr, SummaryEn = p.Summary.En, SummaryAr = p.Summary.Ar,
        Category = p.Category, Status = p.Status, IsFeatured = p.IsFeatured,
        StartDate = p.StartDate, EndDate = p.EndDate, Url = p.Url, SortOrder = p.SortOrder,
        Technologies = [.. p.Technologies.Select(t => t.Name)],
        HighlightsTr = [.. p.Highlights.Select(h => h.Text.Tr)],
        HighlightsEn = [.. p.Highlights.Select(h => h.Text.En).Where(x => x != "")],
        HighlightsAr = [.. p.Highlights.Select(h => h.Text.Ar).Where(x => x != "")],
        MetricsTr = [.. p.Metrics.Select(m => $"{m.Value.Tr} | {m.Label.Tr}")],
        MetricsEn = [.. p.Metrics.Where(m => m.Value.En != "").Select(m => $"{m.Value.En} | {m.Label.En}")],
        MetricsAr = [.. p.Metrics.Where(m => m.Value.Ar != "").Select(m => $"{m.Value.Ar} | {m.Label.Ar}")],
    };

    public static ExperienceDto ToDto(this Experience x) => new()
    {
        Id = x.Id,
        TitleTr = x.Title.Tr, TitleEn = x.Title.En, TitleAr = x.Title.Ar,
        CompanyTr = x.Company.Tr, CompanyEn = x.Company.En, CompanyAr = x.Company.Ar,
        PlaceTr = x.Place.Tr, PlaceEn = x.Place.En, PlaceAr = x.Place.Ar,
        DescriptionTr = x.Description.Tr, DescriptionEn = x.Description.En, DescriptionAr = x.Description.Ar,
        StartDate = x.StartDate, EndDate = x.EndDate, Status = x.Status,
    };

    public static SkillGroupDto ToDto(this SkillGroup g) => new()
    {
        Id = g.Id, NameTr = g.Name.Tr, NameEn = g.Name.En, NameAr = g.Name.Ar, Level = g.Level, SortOrder = g.SortOrder,
        Skills = [.. g.Skills.Select(s => s.Name)],
    };

    public static EducationDto ToDto(this Education x) => new()
    {
        Id = x.Id, NameTr = x.Name.Tr, NameEn = x.Name.En, NameAr = x.Name.Ar,
        OrganizationTr = x.Organization.Tr, OrganizationEn = x.Organization.En, OrganizationAr = x.Organization.Ar,
        Type = x.Type, Year = x.Year, Url = x.Url, Status = x.Status,
    };
}
