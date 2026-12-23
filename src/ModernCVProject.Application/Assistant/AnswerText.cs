using System.Text.RegularExpressions;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Assistant;

/// <summary>Ziyaretçiye giden yanıt.</summary>
/// <param name="Text">Paragraflar, "- " listeleri ve **kalın** yazı.</param>
/// <param name="See">Yanıtın dayandığı site bölümleri.</param>
/// <param name="Write">Yanıt yok, "Mesaj gönder" düğmesi gösterilir.</param>
public sealed record AnswerText(string Text, IReadOnlyList<string> See, bool Write)
{
    /// <summary>Yapay zekânın işaretlerini sabit cümlelere ve bağlantılara çevirir, biçimi sadeleştirir.</summary>
    public static AnswerText Parse(string raw, string language)
    {
        var see = SectionMark.Matches(raw).SelectMany(m => m.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries))
            .Where(Sections.Contains).Distinct().Take(2).ToList();
        var write = false;
        var text = SectionMark.Replace(raw, "");
        text = FixedMark.Replace(text, mark =>
        {
            write = true;
            var target = mark.Groups[2].Success ? mark.Groups[2].Value.ToLowerInvariant() : language;
            var sentence = (mark.Groups[1].Value.ToUpperInvariant() == "KISISEL" ? Personal : Unknown)[target];
            return $"\n{sentence}\n";
        });
        text = UnknownMark.Replace(text, "");
        text = Heading.Replace(text, "");
        text = Bullet.Replace(text, "- ");
        text = Link.Replace(text, "$1").Replace("`", "");
        text = BlankLines.Replace(text.ReplaceLineEndings("\n"), "\n\n").Trim();
        return text.Length == 0 ? NotFound(language) : new AnswerText(text, write && see.Count == 0 ? [] : see, write);
    }

    public static AnswerText NotFound(string language) => new(Unknown[language], [], true);

    /// <summary>Talimatların bir satırı yanıtta aynen geçiyorsa yanıt gösterilmez.</summary>
    public static bool Reveals(string answer, params IEnumerable<string> instructions)
    {
        var plain = Plain(answer);
        return instructions.SelectMany(text => text.Split(['\n', '.'])).Select(Plain).Any(line => line.Length >= 40 && plain.Contains(line, StringComparison.Ordinal));
    }

    private static string Plain(string text) => NotLetter.Replace(text, " ").Trim().ToLowerInvariant();

    private static readonly HashSet<string> Sections = ["deneyim", "projeler", "yetkinlikler", "iletisim"];

    /// <summary>Türkçesi Suphi Bayrak'ın verdiği cümledir, değiştirilmemelidir.</summary>
    private static readonly Dictionary<string, string> Unknown = new()
    {
        [SiteLanguages.Turkish] = "Bu konu hakkında mevcut profesyonel bilgi kaynaklarımda doğrulanmış bir bilgi bulunmuyor. Bu nedenle yanlış veya yanıltıcı bilgi vermek istemem.",
        [SiteLanguages.English] = "My professional sources hold no verified information on this topic, so I don’t want to give you a wrong or misleading answer.",
        [SiteLanguages.Arabic] = "لا تتوفر في مصادري المهنية الحالية معلومات موثّقة حول هذا الموضوع، لذلك لا أريد أن أقدّم معلومات خاطئة أو مضللة.",
    };

    private static readonly Dictionary<string, string> Personal = new()
    {
        [SiteLanguages.Turkish] = "Kişisel bilgileri paylaşmıyorum. Profesyonel deneyimi, yetkinlikleri ve projeleri hakkındaki soruları yanıtlayabilirim.",
        [SiteLanguages.English] = "I don’t share personal details. I can answer questions about his professional experience, skills and projects.",
        [SiteLanguages.Arabic] = "لا أشارك المعلومات الشخصية. يمكنني الإجابة عن الأسئلة المتعلقة بخبرته المهنية ومهاراته ومشاريعه.",
    };

    private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
    private static readonly Regex SectionMark = new(@"\[\[\s*BOLUM\s*:([^\]]*)\]\]", Options);
    private static readonly Regex FixedMark = new(@"\[\[\s*(BILGI_YOK|KISISEL)\s*(?::\s*(tr|en|ar)\s*)?\]\]", Options);
    private static readonly Regex UnknownMark = new(@"\[\[[^\]]*\]\]", Options);
    private static readonly Regex Heading = new(@"^\s*#{1,6}\s+", Options | RegexOptions.Multiline);
    private static readonly Regex Bullet = new(@"^\s*[*•-]\s+", Options | RegexOptions.Multiline);
    private static readonly Regex Link = new(@"\[([^\]]+)\]\([^)]*\)", Options);
    private static readonly Regex BlankLines = new(@"[ \t]*\n(?:[ \t]*\n)+", Options);
    private static readonly Regex NotLetter = new(@"[^\p{L}\p{N}]+", Options);
}
