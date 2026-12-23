using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Content;
using ModernCVProject.Application.Dashboard;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Assistant;

public sealed class AssistantSettingsDto : IValidatableObject
{
    public bool IsEnabled { get; set; }
    [EnumDataType(typeof(AnswerLanguage), ErrorMessage = "Geçersiz dil seçimi.")] public AnswerLanguage AnswerLanguage { get; set; }
    [StringLength(4000, ErrorMessage = Rules.TooLong)] public string? Prompt { get; set; }
    [StringLength(4000, ErrorMessage = Rules.TooLong)] public string? BehaviorRules { get; set; }
    [StringLength(30_000, ErrorMessage = Rules.TooLong)] public string? Knowledge { get; set; }
    [Range(1, 10_000, ErrorMessage = "1 ile 10.000 arasında olmalı.")] public int DailyQuestionLimit { get; set; }
    [Range(10_000, 1_000_000_000, ErrorMessage = "10.000 ile 1 milyar arasında olmalı.")] public int MonthlyTokenLimit { get; set; }
    [ListLimits(12, 200)] public List<string> QuestionsTr { get; set; } = [];
    [ListLimits(12, 200)] public List<string> QuestionsEn { get; set; } = [];
    [ListLimits(12, 200)] public List<string> QuestionsAr { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext context) =>
    [
        .. Rules.SameLines(QuestionsTr, QuestionsEn, nameof(QuestionsEn)),
        .. Rules.SameLines(QuestionsTr, QuestionsAr, nameof(QuestionsAr)),
    ];
}

public sealed record AssistantUsageDto(
    bool IsConfigured, string Company, string Model,
    int QuestionsToday, int Questions, int Unanswered, int Failed, long InputTokens, long OutputTokens, long TokensThisMonth,
    IReadOnlyList<DayCount> Days);

public interface IAssistantAdminService
{
    Task<AssistantSettingsDto> GetSettingsAsync(CancellationToken ct = default);
    Task UpdateSettingsAsync(AssistantSettingsDto dto, CancellationToken ct = default);
    /// <summary>Son 30 günün kullanımı.</summary>
    Task<AssistantUsageDto> GetUsageAsync(CancellationToken ct = default);
}

public sealed class AssistantAdminService(IAppDbContext db, ICurrentUser user, IAiProvider ai, TimeProvider clock) : IAssistantAdminService
{
    private const int Days = 30;

    public async Task<AssistantSettingsDto> GetSettingsAsync(CancellationToken ct = default)
    {
        user.EnsureAdmin();
        var s = await db.AssistantSettings.AsNoTracking().SingleAsync(ct);
        var questions = await db.AssistantQuestions.AsNoTracking().OrderBy(q => q.SortOrder).ToListAsync(ct);
        return new AssistantSettingsDto
        {
            IsEnabled = s.IsEnabled, AnswerLanguage = s.AnswerLanguage, Knowledge = s.Knowledge,
            Prompt = AssistantPrompt.OrDefault(s.Prompt, AssistantPrompt.DefaultPrompt),
            BehaviorRules = AssistantPrompt.OrDefault(s.Rules, AssistantPrompt.DefaultRules),
            DailyQuestionLimit = s.DailyQuestionLimit, MonthlyTokenLimit = s.MonthlyTokenLimit,
            QuestionsTr = [.. questions.Select(q => q.Text.Tr)],
            QuestionsEn = Translation(q => q.Text.En), QuestionsAr = Translation(q => q.Text.Ar),
        };

        List<string> Translation(Func<AssistantQuestion, string> text) =>
            questions.Any(q => text(q) == "") ? [] : [.. questions.Select(text)];
    }

    public async Task UpdateSettingsAsync(AssistantSettingsDto dto, CancellationToken ct = default)
    {
        user.EnsureAdmin();
        dto.QuestionsTr = Validation.Clean(dto.QuestionsTr);
        dto.QuestionsEn = Validation.Clean(dto.QuestionsEn);
        dto.QuestionsAr = Validation.Clean(dto.QuestionsAr);
        Validation.Ensure(dto);
        var s = await db.AssistantSettings.SingleAsync(ct);
        s.IsEnabled = dto.IsEnabled;
        s.AnswerLanguage = dto.AnswerLanguage;
        s.Prompt = AssistantPrompt.ToStored(dto.Prompt, AssistantPrompt.DefaultPrompt);
        s.Rules = AssistantPrompt.ToStored(dto.BehaviorRules, AssistantPrompt.DefaultRules);
        s.Knowledge = Validation.Clean(dto.Knowledge).ReplaceLineEndings("\n");
        s.DailyQuestionLimit = dto.DailyQuestionLimit;
        s.MonthlyTokenLimit = dto.MonthlyTokenLimit;
        s.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        db.AssistantQuestions.RemoveRange(await db.AssistantQuestions.ToListAsync(ct));
        db.AssistantQuestions.AddRange(dto.QuestionsTr.Select((text, i) => new AssistantQuestion
        {
            Text = LocalizedText.Of(text, dto.QuestionsEn.ElementAtOrDefault(i), dto.QuestionsAr.ElementAtOrDefault(i)), SortOrder = i,
        }));
        db.ActivityLogs.Add(new ActivityLog { At = s.UpdatedAt, UserId = user.Id, Text = "AI asistan ayarları güncellendi" });
        await db.SaveChangesAsync(ct);
    }

    public async Task<AssistantUsageDto> GetUsageAsync(CancellationToken ct = default)
    {
        user.EnsureAdmin();
        var today = TurkeyTime.Today(clock);
        var first = today.AddDays(1 - Days);
        var month = new DateOnly(today.Year, today.Month, 1);
        // Ayın 31. gününde ayın ilk günü 30 günlük aralığın dışında kalır
        var from = first < month ? first : month;
        var all = await db.AssistantUsageDays.AsNoTracking().Where(u => u.Day >= from).ToListAsync(ct);
        var days = all.Where(u => u.Day >= first).ToDictionary(u => u.Day);
        return new AssistantUsageDto(
            ai.IsConfigured, ai.Company, ai.Model,
            days.GetValueOrDefault(today)?.Questions ?? 0,
            days.Values.Sum(u => u.Questions), days.Values.Sum(u => u.Unanswered), days.Values.Sum(u => u.Failed),
            days.Values.Sum(u => u.InputTokens), days.Values.Sum(u => u.OutputTokens),
            all.Where(u => u.Day >= month).Sum(u => u.InputTokens + u.OutputTokens),
            [.. Enumerable.Range(0, Days).Select(first.AddDays).Select(d => new DayCount(d, days.GetValueOrDefault(d)?.Questions ?? 0))]);
    }
}
