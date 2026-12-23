using System.ComponentModel.DataAnnotations;
using ModernCVProject.Application.Common;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Content;

internal static class Rules
{
    public const string TooLong = "En fazla {1} karakter yazın.";

    public static IEnumerable<ValidationResult> Dates(DateOnly? start, DateOnly? end)
    {
        if (start is { } s && end is { } e && e < s)
            yield return new ValidationResult("Bitiş, başlangıçtan önce olamaz.", ["EndDate"]);
    }

    /// <summary>Çeviri listesi boş bırakılabilir. Doluysa satırları Türkçesiyle eşleşmeli.</summary>
    public static IEnumerable<ValidationResult> SameLines(List<string> tr, List<string> translation, string field)
    {
        if (translation.Count > 0 && translation.Count != tr.Count)
            yield return new ValidationResult($"Türkçe listede {tr.Count}, burada {translation.Count} satır var. Sayılar aynı olmalı.", [field]);
    }
}

public sealed class ProjectDto : IDto, IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Proje adı gerekli."), StringLength(150, ErrorMessage = Rules.TooLong)]
    public string NameTr { get; set; } = "";
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? NameEn { get; set; }
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? NameAr { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? RoleTr { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? RoleEn { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? RoleAr { get; set; }
    [Required(ErrorMessage = "Kısa açıklama gerekli."), StringLength(1000, ErrorMessage = Rules.TooLong)]
    public string SummaryTr { get; set; } = "";
    [StringLength(1000, ErrorMessage = Rules.TooLong)] public string? SummaryEn { get; set; }
    [StringLength(1000, ErrorMessage = Rules.TooLong)] public string? SummaryAr { get; set; }

    [EnumDataType(typeof(ProjectCategory), ErrorMessage = "Geçersiz grup.")] public ProjectCategory Category { get; set; }
    [EnumDataType(typeof(PublishStatus), ErrorMessage = "Geçersiz durum.")] public PublishStatus Status { get; set; }
    public bool IsFeatured { get; set; }
    [Required(ErrorMessage = "Başlangıç gerekli.")] public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [WebUrl, StringLength(500, ErrorMessage = Rules.TooLong)] public string? Url { get; set; }
    [Range(1, 9999, ErrorMessage = "Sıra 1 ile 9999 arasında olmalı.")] public int SortOrder { get; set; } = 1;

    [ListLimits(30, 60)] public List<string> Technologies { get; set; } = [];
    [ListLimits(20, 300)] public List<string> HighlightsTr { get; set; } = [];
    [ListLimits(20, 300)] public List<string> HighlightsEn { get; set; } = [];
    [ListLimits(20, 300)] public List<string> HighlightsAr { get; set; } = [];

    /// <summary>Her satır "değer | etiket" biçimindedir, örneğin "20.000+ | kayıtlı kullanıcı".</summary>
    [ListLimits(3, 100)] public List<string> MetricsTr { get; set; } = [];
    [ListLimits(3, 100)] public List<string> MetricsEn { get; set; } = [];
    [ListLimits(3, 100)] public List<string> MetricsAr { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext context) =>
    [
        .. Rules.Dates(StartDate, EndDate),
        .. Rules.SameLines(HighlightsTr, HighlightsEn, nameof(HighlightsEn)),
        .. Rules.SameLines(HighlightsTr, HighlightsAr, nameof(HighlightsAr)),
        .. Rules.SameLines(MetricsTr, MetricsEn, nameof(MetricsEn)),
        .. Rules.SameLines(MetricsTr, MetricsAr, nameof(MetricsAr)),
        .. Metric(MetricsTr, nameof(MetricsTr)),
        .. Metric(MetricsEn, nameof(MetricsEn)),
        .. Metric(MetricsAr, nameof(MetricsAr)),
    ];

    private static IEnumerable<ValidationResult> Metric(List<string> lines, string field)
    {
        if (lines.Any(l => l.Split('|') is not [var value, var label] || value.Trim() == "" || label.Trim() == ""))
            yield return new ValidationResult("Her satırı “değer | etiket” biçiminde yazın.", [field]);
    }
}

public sealed class ExperienceDto : IDto, IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Unvan gerekli."), StringLength(150, ErrorMessage = Rules.TooLong)]
    public string TitleTr { get; set; } = "";
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? TitleEn { get; set; }
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? TitleAr { get; set; }
    [Required(ErrorMessage = "Şirket gerekli."), StringLength(150, ErrorMessage = Rules.TooLong)]
    public string CompanyTr { get; set; } = "";
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? CompanyEn { get; set; }
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? CompanyAr { get; set; }
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? PlaceTr { get; set; }
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? PlaceEn { get; set; }
    [StringLength(150, ErrorMessage = Rules.TooLong)] public string? PlaceAr { get; set; }
    [Required(ErrorMessage = "Açıklama gerekli."), StringLength(1000, ErrorMessage = Rules.TooLong)]
    public string DescriptionTr { get; set; } = "";
    [StringLength(1000, ErrorMessage = Rules.TooLong)] public string? DescriptionEn { get; set; }
    [StringLength(1000, ErrorMessage = Rules.TooLong)] public string? DescriptionAr { get; set; }

    [Required(ErrorMessage = "Başlangıç gerekli.")] public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [EnumDataType(typeof(PublishStatus), ErrorMessage = "Geçersiz durum.")] public PublishStatus Status { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context) => Rules.Dates(StartDate, EndDate);
}

public sealed class SkillGroupDto : IDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Grup adı gerekli."), StringLength(100, ErrorMessage = Rules.TooLong)]
    public string NameTr { get; set; } = "";
    [StringLength(100, ErrorMessage = Rules.TooLong)] public string? NameEn { get; set; }
    [StringLength(100, ErrorMessage = Rules.TooLong)] public string? NameAr { get; set; }
    [NotEmptyList(ErrorMessage = "En az bir yetkinlik yazın."), ListLimits(40, 60)]
    public List<string> Skills { get; set; } = [];
    [EnumDataType(typeof(SkillLevel), ErrorMessage = "Geçersiz düzey.")] public SkillLevel Level { get; set; }
    [Range(1, 9999, ErrorMessage = "Sıra 1 ile 9999 arasında olmalı.")] public int SortOrder { get; set; } = 1;
}

public sealed class EducationDto : IDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad gerekli."), StringLength(200, ErrorMessage = Rules.TooLong)]
    public string NameTr { get; set; } = "";
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? NameEn { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? NameAr { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? OrganizationTr { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? OrganizationEn { get; set; }
    [StringLength(200, ErrorMessage = Rules.TooLong)] public string? OrganizationAr { get; set; }
    [EnumDataType(typeof(EducationType), ErrorMessage = "Geçersiz tür.")] public EducationType Type { get; set; }
    [Range(1950, 2100, ErrorMessage = "Yıl 1950 ile 2100 arasında olmalı.")] public int? Year { get; set; }
    [WebUrl, StringLength(500, ErrorMessage = Rules.TooLong)] public string? Url { get; set; }
    [EnumDataType(typeof(PublishStatus), ErrorMessage = "Geçersiz durum.")] public PublishStatus Status { get; set; }
}
