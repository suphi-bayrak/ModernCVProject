using System.Text.RegularExpressions;
using ModernCVProject.Domain;

namespace ModernCVProject.Web.Infrastructure;

/// <summary>
/// Arapça metnin içindeki C#, .NET, 20,000+ gibi parçaların işaretleri yer değiştirmesin diye
/// bu parçaları görünmeyen yön işaretleri (LRI, PDI) arasına alır.
/// </summary>
internal static partial class Bidi
{
    public static string For(string language, string text)
    {
        if (language != SiteLanguages.Arabic || text.Length == 0) return text;
        return ArabicLetter().IsMatch(text) ? LatinPart().Replace(text, "\u2066$&\u2069") : $"\u2066{text}\u2069";
    }

    [GeneratedRegex(@"\p{IsArabic}")]
    private static partial Regex ArabicLetter();

    [GeneratedRegex(@"\.?[A-Za-z\u00C0-\u024F](?:[A-Za-z0-9\u00C0-\u024F#+&/.’' -]*[A-Za-z0-9\u00C0-\u024F#+])?|\d[\d.,]*\+")]
    private static partial Regex LatinPart();
}
