namespace ModernCVProject.Domain;

/// <summary>Sitenin dilleri. Türkçe varsayılandır.</summary>
public static class SiteLanguages
{
    public const string Turkish = "tr";
    public const string English = "en";
    public const string Arabic = "ar";

    public static readonly IReadOnlyList<string> All = [Turkish, English, Arabic];

    public static string OrDefault(string? language) => All.FirstOrDefault(x => x == language) ?? Turkish;

    /// <summary>Çeviri eksikse gösterilecek metin. Arapçası yoksa İngilizcesi, o da yoksa Türkçesi.</summary>
    public static string Pick(string language, string? tr, string? en, string? ar) => language switch
    {
        Arabic when !string.IsNullOrEmpty(ar) => ar,
        Arabic or English when !string.IsNullOrEmpty(en) => en,
        _ => tr ?? "",
    };
}

/// <summary>Türkçe, İngilizce ve Arapça metin. Türkçe esas alınır, çeviriler boş kalabilir.</summary>
public sealed class LocalizedText
{
    public string Tr { get; set; } = "";
    public string En { get; set; } = "";
    public string Ar { get; set; } = "";

    public static LocalizedText Of(string? tr, string? en, string? ar) =>
        new() { Tr = tr?.Trim() ?? "", En = en?.Trim() ?? "", Ar = ar?.Trim() ?? "" };
}

/// <summary>
/// Panelden yönetilen içerik. Silinen kayıt önce işaretlenir ki silme geri alınabilsin,
/// süresi dolunca kalıcı olarak temizlenir.
/// </summary>
public abstract class ContentEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public sealed class Project : ContentEntity
{
    public LocalizedText Name { get; set; } = new();
    public LocalizedText Role { get; set; } = new();
    public LocalizedText Summary { get; set; } = new();
    public ProjectCategory Category { get; set; }
    public PublishStatus Status { get; set; }
    public bool IsFeatured { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Url { get; set; }
    public int SortOrder { get; set; }
    public List<ProjectTechnology> Technologies { get; set; } = [];
    public List<ProjectHighlight> Highlights { get; set; } = [];
    public List<ProjectMetric> Metrics { get; set; } = [];
}

public sealed class ProjectTechnology
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
}

public sealed class ProjectHighlight
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public LocalizedText Text { get; set; } = new();
    public int SortOrder { get; set; }
}

public sealed class ProjectMetric
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public LocalizedText Value { get; set; } = new();
    public LocalizedText Label { get; set; } = new();
    public int SortOrder { get; set; }
}

public sealed class Experience : ContentEntity
{
    public LocalizedText Title { get; set; } = new();
    public LocalizedText Company { get; set; } = new();
    public LocalizedText Place { get; set; } = new();
    public LocalizedText Description { get; set; } = new();
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public PublishStatus Status { get; set; }
}

public sealed class SkillGroup : ContentEntity
{
    public LocalizedText Name { get; set; } = new();
    public SkillLevel Level { get; set; }
    public int SortOrder { get; set; }
    public List<Skill> Skills { get; set; } = [];
}

public sealed class Skill
{
    public int Id { get; set; }
    public int SkillGroupId { get; set; }
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
}

public sealed class Education : ContentEntity
{
    public LocalizedText Name { get; set; } = new();
    public LocalizedText Organization { get; set; } = new();
    public EducationType Type { get; set; }
    public int? Year { get; set; }
    public string? Url { get; set; }
    public PublishStatus Status { get; set; }
}

public sealed class Message : ContentEntity
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public string Language { get; set; } = "tr";
    public MessageStatus Status { get; set; }
    public List<MessageReply> Replies { get; set; } = [];
}

public sealed class MessageReply
{
    public int Id { get; set; }
    public int MessageId { get; set; }
    public int? UserId { get; set; }
    public string Body { get; set; } = "";
    public DateTime SentAt { get; set; }
    /// <summary>false: SMTP ayarlı olmadığı için yanıt yalnızca kaydedildi.</summary>
    public bool IsEmailed { get; set; }
}

/// <summary>Tek satırlık tablo, Id her zaman 1'dir.</summary>
public sealed class SiteSettings
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;
    public LocalizedText Role { get; set; } = new();
    public LocalizedText Headline { get; set; } = new();
    public LocalizedText Lead { get; set; } = new();
    public LocalizedText Slogan { get; set; } = new();
    public LocalizedText Motto { get; set; } = new();
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? GitHubUrl { get; set; }
    public bool ShowPhone { get; set; }
    public bool ShowOpenToWork { get; set; }
    public bool ShowScene { get; set; }
    public bool ShowContactForm { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class ActivityLog
{
    public int Id { get; set; }
    public DateTime At { get; set; }
    public int? UserId { get; set; }
    public string Text { get; set; } = "";
}

/// <summary>Günlük ziyaret sayısı. Ziyaretçiye ait hiçbir bilgi saklanmaz.</summary>
public sealed class VisitDay
{
    public DateOnly Day { get; set; }
    public int Count { get; set; }
}

/// <summary>AI Career Assistant ayarları. Tek satırlık tablo, Id her zaman 1'dir.</summary>
public sealed class AssistantSettings
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;
    public bool IsEnabled { get; set; }
    public AnswerLanguage AnswerLanguage { get; set; }
    /// <summary>Boşsa uygulamadaki varsayılan metin kullanılır.</summary>
    public string Prompt { get; set; } = "";
    /// <summary>Boşsa uygulamadaki varsayılan kurallar kullanılır.</summary>
    public string Rules { get; set; } = "";
    /// <summary>Sitede yayınlanan içeriğe ek, onaylı CV bilgileri.</summary>
    public string Knowledge { get; set; } = "";
    public int DailyQuestionLimit { get; set; }
    public int MonthlyTokenLimit { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Sohbet penceresinde tıklanabilen hazır soru.</summary>
public sealed class AssistantQuestion
{
    public int Id { get; set; }
    public LocalizedText Text { get; set; } = new();
    public int SortOrder { get; set; }
}

/// <summary>Asistanın günlük kullanımı. Soruların ve yanıtların metni saklanmaz.</summary>
public sealed class AssistantUsageDay
{
    public DateOnly Day { get; set; }
    public int Questions { get; set; }
    /// <summary>Onaylı bilgide karşılığı bulunmayan sorular.</summary>
    public int Unanswered { get; set; }
    /// <summary>Yapay zekâ hizmetinden yanıt alınamayan sorular.</summary>
    public int Failed { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }
}
