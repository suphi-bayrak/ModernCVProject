using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Content;
using ModernCVProject.Application.Site;
using ModernCVProject.Domain;
using ModernCVProject.Web.Infrastructure;

namespace ModernCVProject.Web.Pages;

public sealed class IndexModel(ISiteService site, IServiceProvider services, IConfiguration configuration, TimeProvider clock, IHumanCheck humanCheck) : PageModel
{
    /// <summary>İngilizce harfler Türkçe metinde okunur kalsın diye yalnızca HTML için riskli karakterler kaçırılır.</summary>
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    public SiteTexts T { get; private set; } = SiteTexts.For("tr");
    public SiteContent Data { get; private set; } = null!;
    public SettingsDto Settings => Data.Settings;
    public string BaseUrl { get; } = (configuration["Site:BaseUrl"] ?? "").TrimEnd('/');
    /// <summary>reCAPTCHA kapalıysa null, kutu gösterilmez.</summary>
    public string? CaptchaKey => humanCheck.SiteKey;
    public string ScriptTexts => JsonSerializer.Serialize(T.Script, Json);

    public string PersonJson => JsonSerializer.Serialize(new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org", ["@type"] = "Person", ["name"] = "Suphi Bayrak", ["jobTitle"] = "Senior Software Engineer",
        ["url"] = BaseUrl + "/", ["image"] = BaseUrl + "/assets/suphi-bayrak.jpg",
        ["sameAs"] = new[] { Settings.LinkedInUrl, Settings.GitHubUrl }.Where(x => !string.IsNullOrEmpty(x)).ToArray(),
    }, Json);

    public IEnumerable<ProjectCategory> Categories => Data.Projects.Select(p => p.Category).Distinct().Order();

    public async Task OnGetAsync(string? lang, CancellationToken ct)
    {
        T = SiteTexts.For(lang);
        Data = await site.GetContentAsync(ct);
        await services.GetRequiredService<VisitTracker>().TrackAsync(HttpContext, site);
    }

    /// <summary>Sayfanın dilindeki metin. Çevirisi yoksa <see cref="SiteLanguages.Pick"/> sırasıyla diğer diller.</summary>
    public string Pick(string? tr, string? en, string? ar) => Bidi.For(T.Language, SiteLanguages.Pick(T.Language, tr, en, ar));

    public IReadOnlyList<string> Pick(List<string> tr, List<string> en, List<string> ar) =>
        [.. (T.Language switch
        {
            SiteLanguages.Arabic when ar.Count > 0 => ar,
            SiteLanguages.Arabic or SiteLanguages.English when en.Count > 0 => en,
            _ => tr,
        }).Select(line => Bidi.For(T.Language, line))];

    public string Period(DateOnly? start, DateOnly? end) => $"{Month(start)} – {(end is null ? T.Present : Month(end))}";

    public (string First, string Last) Slogan => SplitSlogan(SiteLanguages.Pick(T.Language, Settings.SloganTr, Settings.SloganEn, Settings.SloganAr));

    /// <summary>Logoda son kelime kalın yazılır.</summary>
    public static (string First, string Last) SplitSlogan(string slogan)
    {
        var words = slogan.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return (string.Join(' ', words[..^1]), words[^1]);
    }

    /// <summary>Deneyim çubuğunun zaman çizgisindeki yeri.</summary>
    public string BarStyle(ExperienceDto x)
    {
        var today = TurkeyTime.Today(clock);
        double from = Data.Experiences.Min(e => e.StartDate!.Value.Year);
        var to = Data.Experiences.Select(e => End(e.EndDate)).Append(Start(today)).Max() + 0.02;
        var left = (Start(x.StartDate!.Value) - from) / (to - from);
        var width = (End(x.EndDate) - Start(x.StartDate.Value)) / (to - from);
        return string.Create(CultureInfo.InvariantCulture, $"inset-inline-start:{left:P1};width:{Math.Max(width, 0.01):P1}").Replace(" ", "");

        static double Start(DateOnly d) => d.Year + (d.Month - 1) / 12.0;
        double End(DateOnly? d) => Start(d ?? today) + 1 / 12.0;
    }

    private static string Month(DateOnly? date) => date?.ToString("MM'/'yyyy", CultureInfo.InvariantCulture) ?? "";
}
