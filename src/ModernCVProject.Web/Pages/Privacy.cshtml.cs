using Microsoft.AspNetCore.Mvc.RazorPages;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Site;

namespace ModernCVProject.Web.Pages;

/// <summary>
/// KVKK aydınlatma metni. Metin uygulamanın gerçekte yaptığını anlatır: formda, saklamada veya
/// e-posta gönderiminde bir şey değişirse _PrivacyTr ve _PrivacyEn de değişmelidir.
/// </summary>
public sealed class PrivacyModel(ISiteService site, IEmailSender email, IHumanCheck humanCheck, IConfiguration configuration) : PageModel
{
    public SiteTexts T { get; private set; } = SiteTexts.For("tr");
    public string BaseUrl { get; } = (configuration["Site:BaseUrl"] ?? "").TrimEnd('/');
    public string ContactEmail { get; private set; } = "";
    public (string First, string Last) Slogan { get; private set; }

    /// <summary>Mesajların bir kopyası site sahibine e-postayla gidiyor mu?</summary>
    public bool IsEmailed => email.IsConfigured;

    /// <summary>Gmail'in sunucuları yurt dışında olduğu için bu durumda yurt dışına aktarım da yazılır.</summary>
    public bool UsesGmail => IsEmailed && (IsGmail(ContactEmail) || IsGmail(configuration["Smtp:Host"]));

    /// <summary>İletişim formunda Google reCAPTCHA açık mı?</summary>
    public bool UsesCaptcha => humanCheck.SiteKey is not null;

    public async Task OnGetAsync(string? lang, CancellationToken ct)
    {
        T = SiteTexts.For(lang ?? "tr");
        var settings = (await site.GetContentAsync(ct)).Settings;
        ContactEmail = settings.Email;
        Slogan = IndexModel.SplitSlogan(T.Language == "en" && settings.SloganEn is { Length: > 0 } en ? en : settings.SloganTr);
    }

    private static bool IsGmail(string? value) =>
        value is not null && (value.EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith("googlemail.com", StringComparison.OrdinalIgnoreCase));
}
