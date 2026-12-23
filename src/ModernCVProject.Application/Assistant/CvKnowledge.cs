using System.Globalization;
using System.Text;
using ModernCVProject.Application.Content;
using ModernCVProject.Application.Site;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Assistant;

public interface ICvKnowledge
{
    /// <summary>Asistanın kullanabileceği bütün bilgi: sitede yayınlanan içerik ve paneldeki ek CV bilgileri.</summary>
    Task<string> GetAsync(string language, string additional, CancellationToken ct = default);
}

/// <summary>
/// Bilgi her soruda yayındaki içerikten hazırlanır, bu yüzden panelde yapılan değişiklik hemen geçerli olur.
/// Taslaklar, telefon ve e-posta adresi bilgiye girmez. Bu sınıf içeriği yalnızca okur.
/// </summary>
public sealed class CvKnowledge(ISiteService site) : ICvKnowledge
{
    public async Task<string> GetAsync(string language, string additional, CancellationToken ct = default)
    {
        var data = await site.GetContentAsync(ct);
        var s = data.Settings;
        var text = new StringBuilder();
        string Pick(string? tr, string? en, string? ar) => SiteLanguages.Pick(language, tr, en, ar);

        Line("## Kişi");
        Line("Ad: Suphi Bayrak");
        Line($"Unvan: {Pick(s.RoleTr, s.RoleEn, s.RoleAr)}");
        Line($"Özet: {Pick(s.LeadTr, s.LeadEn, s.LeadAr)}");
        if (s.ShowOpenToWork) Line("Yeni pozisyonlara açık.");
        if (!string.IsNullOrEmpty(s.LinkedInUrl)) Line($"LinkedIn: {s.LinkedInUrl}");
        if (!string.IsNullOrEmpty(s.GitHubUrl)) Line($"GitHub: {s.GitHubUrl}");

        Line("\n## İş deneyimi (yeniden eskiye)");
        foreach (var x in data.Experiences)
        {
            Line($"- {Pick(x.TitleTr, x.TitleEn, x.TitleAr)}, {Pick(x.CompanyTr, x.CompanyEn, x.CompanyAr)}, {Pick(x.PlaceTr, x.PlaceEn, x.PlaceAr)} ({Period(x.StartDate, x.EndDate)}{Length(x.StartDate, x.EndDate)})");
            Line($"  {Pick(x.DescriptionTr, x.DescriptionEn, x.DescriptionAr)}");
        }

        Line("\n## Projeler");
        foreach (var p in data.Projects)
        {
            Line($"- {Pick(p.NameTr, p.NameEn, p.NameAr)} ({Period(p.StartDate, p.EndDate)}). {Pick(p.RoleTr, p.RoleEn, p.RoleAr)}");
            Line($"  {Pick(p.SummaryTr, p.SummaryEn, p.SummaryAr)}");
            List(p.HighlightsTr, p.HighlightsEn, p.HighlightsAr);
            List(p.MetricsTr, p.MetricsEn, p.MetricsAr);
            if (p.Technologies.Count > 0) Line($"  Teknolojiler: {string.Join(", ", p.Technologies)}");
            if (!string.IsNullOrEmpty(p.Url)) Line($"  Adres: {p.Url}");
        }

        Line("\n## Yetkinlikler");
        foreach (var g in data.SkillGroups)
            Line($"- {Pick(g.NameTr, g.NameEn, g.NameAr)} ({(g.Level == SkillLevel.Familiar ? "yalnızca bilgi düzeyinde, iş ortamında kullanılmadı" : "iş deneyimi var")}): {string.Join(", ", g.Skills)}");

        Line("\n## Eğitim, sertifikalar ve diller");
        foreach (var e in data.Educations)
            Line($"- {Pick(e.NameTr, e.NameEn, e.NameAr)}, {Pick(e.OrganizationTr, e.OrganizationEn, e.OrganizationAr)}{(e.Year is { } year ? $", {year}" : "")}");

        if (!string.IsNullOrWhiteSpace(additional)) Line("\n## Ek CV bilgileri\n" + additional.Trim());
        return text.ToString();

        void Line(string line) => text.Append(line).Append('\n');

        void List(List<string> tr, List<string> en, List<string> ar)
        {
            var lines = language switch
            {
                SiteLanguages.Arabic when ar.Count > 0 => ar,
                SiteLanguages.Arabic or SiteLanguages.English when en.Count > 0 => en,
                _ => tr,
            };
            foreach (var line in lines) Line($"  - {line.Replace(" | ", " ")}");
        }
    }

    private static string Period(DateOnly? start, DateOnly? end) => $"{Month(start)} – {(end is null ? "devam ediyor" : Month(end))}";

    private static string Month(DateOnly? date) => date?.ToString("MM'/'yyyy", CultureInfo.InvariantCulture) ?? "";

    /// <summary>Süreyi model hesaplamasın diye hazır yazılır. İlk ve son ay dahildir.</summary>
    private static string Length(DateOnly? start, DateOnly? end)
    {
        if (start is not { } from || end is not { } to) return "";
        var months = (to.Year - from.Year) * 12 + to.Month - from.Month + 1;
        var parts = new[] { months >= 12 ? $"{months / 12} yıl" : "", months % 12 > 0 ? $"{months % 12} ay" : "" };
        return ", yaklaşık " + string.Join(' ', parts.Where(p => p != ""));
    }
}
