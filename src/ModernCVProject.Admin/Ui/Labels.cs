using System.Globalization;
using ModernCVProject.Application.Common;
using ModernCVProject.Domain;

namespace ModernCVProject.Admin.Ui;

/// <summary>Panelde görünen Türkçe adlar, rozet renkleri ve tarih biçimleri.</summary>
public static class Labels
{
    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Of(Enum value) => value switch
    {
        PublishStatus.Published => "Yayında",
        PublishStatus.Draft => "Taslak",
        ProjectCategory.Enterprise => "Kurumsal",
        ProjectCategory.ECommerce => "E-ticaret",
        ProjectCategory.Healthcare => "Sağlık",
        ProjectCategory.Personal => "Kişisel",
        SkillLevel.Experienced => "İş deneyimi",
        SkillLevel.Familiar => "Bilgi düzeyinde",
        EducationType.Degree => "Eğitim",
        EducationType.Certificate => "Sertifika",
        EducationType.Language => "Dil",
        MessageStatus.New => "Yeni",
        MessageStatus.Read => "Okundu",
        MessageStatus.Replied => "Yanıtlandı",
        AnswerLanguage.Page => "Sayfanın dili",
        AnswerLanguage.Question => "Sorunun yazıldığı dil",
        UserRole.Admin => "Yönetici",
        UserRole.Editor => "Editör",
        UserRole.Viewer => "İzleyici",
        _ => value.ToString(),
    };

    public static string BadgeClass(Enum value) => value switch
    {
        PublishStatus.Published => "yayinda",
        PublishStatus.Draft => "taslak",
        SkillLevel.Experienced => "is",
        MessageStatus.New => "yeni",
        MessageStatus.Replied => "yanitlandi",
        _ => "",
    };

    public static string Month(DateOnly? date) => date?.ToString("MM'/'yyyy", CultureInfo.InvariantCulture) ?? "";

    public static string Period(DateOnly? start, DateOnly? end) => $"{Month(start)} – {(end is null ? "devam ediyor" : Month(end))}";

    public static string Time(DateTime? utc) => utc is null ? "Henüz yok" : TurkeyTime.FromUtc(utc.Value).ToString("d MMM HH:mm", Turkish);

    public static string Capital(string text) => text[..1].ToUpper(Turkish) + text[1..];

    public static string Number(long value) => value.ToString("N0", Turkish);

    public static string Day(DateOnly day) => day.ToString("d MMM", Turkish);
}
