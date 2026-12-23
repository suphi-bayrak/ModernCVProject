using System.Text.RegularExpressions;

namespace ModernCVProject.Application.Assistant;

/// <summary>Ziyaretçinin sorusuna yazdığı kişisel bilgileri, soru yapay zekâ hizmetine gitmeden önce gizler.</summary>
public static partial class PersonalData
{
    private const string Hidden = "[gizlendi]";

    public static string Mask(string text) =>
        LongNumber().Replace(Phone().Replace(Iban().Replace(Email().Replace(text, Hidden), Hidden), Hidden), Hidden);

    [GeneratedRegex(@"[^\s@<>]+@[^\s@<>]+\.[^\s@<>]+")]
    private static partial Regex Email();

    [GeneratedRegex(@"\b[A-Z]{2}\d{2}(?:\s?[A-Z0-9]{4}){3,7}(?:\s?[A-Z0-9]{1,3})?\b", RegexOptions.IgnoreCase)]
    private static partial Regex Iban();

    /// <summary>+, 0, parantez veya 5 ile başlayan, 10 ile 15 haneli numaralar. "2022-2025" gibi yıllar numara sayılmaz.</summary>
    [GeneratedRegex(@"(?<!\d)(?:\+|\(|0|5)(?:[\s().-]*\d){9,14}(?!\d)")]
    private static partial Regex Phone();

    /// <summary>T.C. kimlik ve kart numarası gibi en az 11 haneli sayılar.</summary>
    [GeneratedRegex(@"(?<!\d)\d(?:[ -]?\d){10,}(?!\d)")]
    private static partial Regex LongNumber();
}
