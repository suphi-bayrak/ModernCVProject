using Microsoft.AspNetCore.Mvc.RazorPages;
using ModernCVProject.Application.Assistant;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Site;
using ModernCVProject.Domain;

namespace ModernCVProject.Web.Pages;

/// <summary>
/// KVKK aydınlatma metni. Metin uygulamanın gerçekte yaptığını anlatır: formda, asistanda, saklamada
/// veya e-posta gönderiminde bir şey değişirse _PrivacyTr, _PrivacyEn ve _PrivacyAr da değişmelidir.
/// </summary>
public sealed class PrivacyModel(ISiteService site, IEmailSender email, IHumanCheck humanCheck, IAssistantService assistant,
    IAiProvider ai, IConfiguration configuration) : PageModel
{
    public SiteTexts T { get; private set; } = SiteTexts.For("tr");
    public string BaseUrl { get; } = (configuration["Site:BaseUrl"] ?? "").TrimEnd('/');
    public string ContactEmail { get; private set; } = "";
    public (string First, string Last) Slogan { get; private set; }

    /// <summary>Mesajların bir kopyası site sahibine e-postayla gidiyor mu?</summary>
    public bool IsEmailed => email.IsConfigured;

    /// <summary>Gmail'in sunucuları yurt dışında olduğu için bu durumda yurt dışına aktarım da yazılır.</summary>
    public bool UsesGmail => IsEmailed && (IsGmail(ContactEmail) || IsGmail(configuration["Smtp:Host"]) || IsGmail(NotifyEmail));

    /// <summary>Bildirimler Microsoft'un e-posta hizmetine geliyorsa yurt dışına aktarım yazılır.</summary>
    public bool UsesOutlook => IsEmailed && IsOutlook(NotifyEmail ?? ContactEmail);

    /// <summary>Bildirimlerin gittiği adres. Sayfada gösterilmez.</summary>
    private string? NotifyEmail => configuration["Notifications:Email"] is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <summary>İletişim formunda Google reCAPTCHA açık mı?</summary>
    public bool UsesCaptcha => humanCheck.SiteKey is not null;

    /// <summary>Sohbet asistanı açık mı?</summary>
    public bool UsesAssistant { get; private set; }

    /// <summary>Asistana sorulan soruların gittiği firma.</summary>
    public string AssistantCompany => ai.Company;

    public async Task OnGetAsync(string? lang, CancellationToken ct)
    {
        T = SiteTexts.For(lang);
        var settings = (await site.GetContentAsync(ct)).Settings;
        ContactEmail = settings.Email;
        UsesAssistant = await assistant.GetSuggestionsAsync(T.Language, ct) is not null;
        Slogan = IndexModel.SplitSlogan(SiteLanguages.Pick(T.Language, settings.SloganTr, settings.SloganEn, settings.SloganAr));
    }

    private static bool IsGmail(string? value) =>
        value is not null && (value.EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith("googlemail.com", StringComparison.OrdinalIgnoreCase));

    private static bool IsOutlook(string value) => value[(value.LastIndexOf('@') + 1)..].Split('.')[0].ToLowerInvariant()
        is "hotmail" or "outlook" or "live" or "msn";
}
