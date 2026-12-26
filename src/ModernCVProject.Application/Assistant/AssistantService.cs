using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Site;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Assistant;

public sealed record AskRequest(string? Question, string? Language, string? State);

/// <param name="State">Şifreli sohbet geçmişi, sonraki soruyla geri gönderilir.</param>
public sealed record AskResponse(string Text, IReadOnlyList<string> See, bool Write, string State);

public interface IAssistantService
{
    /// <summary>Sohbet penceresindeki hazır sorular. Asistan kapalıysa veya API anahtarı yoksa null.</summary>
    Task<IReadOnlyList<string>?> GetSuggestionsAsync(string language, CancellationToken ct = default);

    Task<AskResponse> AskAsync(AskRequest request, CancellationToken ct = default);
}

public sealed class AssistantService(
    IAppDbContext db, IAiProvider ai, ICvKnowledge knowledge, IConversationSeal seal, TimeProvider clock, SiteContentCache cache,
    IMessageNotifier notifier) : IAssistantService
{
    public const int MaxQuestionLength = 500;
    /// <summary>Yapay zekâya gönderilen önceki soru sayısı. Uzun sohbetlerde maliyeti sınırlar.</summary>
    private const int RememberedTurns = 4;
    private const int MaxAnswerTokens = 2500;
    /// <summary>Geçmişte tutulan yanıtın uzunluğu. Geçmiş her soruyla geri geldiği için sınırlıdır.</summary>
    private const int RememberedLength = 2000;

    public async Task<IReadOnlyList<string>?> GetSuggestionsAsync(string language, CancellationToken ct = default)
    {
        if (!ai.IsConfigured) return null;
        var suggestions = await cache.GetAsync(async () => new Suggestions(await db.AssistantSettings.AnyAsync(s => s.IsEnabled, ct)
            ? await db.AssistantQuestions.AsNoTracking().OrderBy(q => q.SortOrder).ToListAsync(ct)
            : null));
        return suggestions.Questions?.Select(q => SiteLanguages.Pick(language, q.Text.Tr, q.Text.En, q.Text.Ar)).ToList();
    }

    /// <summary>Asistan kapalıysa soru listesi null'dır.</summary>
    private sealed record Suggestions(List<AssistantQuestion>? Questions);

    public async Task<AskResponse> AskAsync(AskRequest request, CancellationToken ct = default)
    {
        var question = Validation.Clean(request.Question);
        if (question.Length is 0 or > MaxQuestionLength)
            throw new ValidationFailedException("Question", $"Soru 1 ile {MaxQuestionLength} karakter arasında olmalı.");
        var language = SiteLanguages.OrDefault(request.Language);
        var settings = await db.AssistantSettings.AsNoTracking().SingleOrDefaultAsync(ct);
        if (settings is not { IsEnabled: true } || !ai.IsConfigured) throw new NotFoundException("Asistan kapalı.");

        var today = TurkeyTime.Today(clock);
        await ReserveAsync(today, settings, ct);

        question = PersonalData.Mask(question);
        var turns = seal.Open(request.State);
        var instructions = AssistantPrompt.Build(settings, language, await knowledge.GetAsync(language, settings.Knowledge, ct), today);
        AiMessage[] messages =
        [
            .. turns.TakeLast(RememberedTurns).SelectMany(t => (AiMessage[])[new(true, t.Question), new(false, t.Answer)]),
            new(true, question),
        ];

        AiReply reply;
        try
        {
            reply = await ai.ReplyAsync(new AiRequest(instructions, messages, MaxAnswerTokens), ct);
        }
        catch (AssistantUnavailableException)
        {
            await db.AssistantUsageDays.Where(u => u.Day == today)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Failed, u => u.Failed + 1), CancellationToken.None);
            Notify(null);
            throw;
        }
        catch (OperationCanceledException)
        {
            Notify(null); // ziyaretçi yanıtı beklemeden ayrıldı
            throw;
        }

        var answer = AnswerText.Reveals(reply.Text,
            AssistantPrompt.OrDefault(settings.Prompt, AssistantPrompt.DefaultPrompt),
            AssistantPrompt.OrDefault(settings.Rules, AssistantPrompt.DefaultRules), AssistantPrompt.FixedRules)
            ? AnswerText.NotFound(language)
            : AnswerText.Parse(reply.Text, language);
        Notify(answer.Text);

        // Ziyaretçi sayfadan ayrılsa da harcanan token sayılır
        var unanswered = answer.Write ? 1 : 0;
        await db.AssistantUsageDays.Where(u => u.Day == today).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.Unanswered, u => u.Unanswered + unanswered)
            .SetProperty(u => u.InputTokens, u => u.InputTokens + reply.InputTokens)
            .SetProperty(u => u.OutputTokens, u => u.OutputTokens + reply.OutputTokens), CancellationToken.None);

        return new AskResponse(answer.Text, answer.See, answer.Write,
            seal.Seal([.. turns.TakeLast(RememberedTurns - 1), new ConversationTurn(question, answer.Text[..Math.Min(answer.Text.Length, RememberedLength)])]));

        void Notify(string? text) =>
            notifier.QuestionAsked(new NewQuestionNotice(question, text, language, clock.GetUtcNow().UtcDateTime));
    }

    /// <summary>Soruyu yapay zekâya gitmeden önce sayar. Aynı anda gelen sorular günlük sınırı aşamaz.</summary>
    private async Task ReserveAsync(DateOnly today, AssistantSettings settings, CancellationToken ct)
    {
        var month = new DateOnly(today.Year, today.Month, 1);
        var tokens = await db.AssistantUsageDays.Where(u => u.Day >= month).SumAsync(u => u.InputTokens + u.OutputTokens, ct);
        if (tokens >= settings.MonthlyTokenLimit) throw LimitReached();
        if (await CountAsync() > 0) return;
        if (settings.DailyQuestionLimit < 1 || await db.AssistantUsageDays.AnyAsync(u => u.Day == today, ct)) throw LimitReached();
        try
        {
            db.AssistantUsageDays.Add(new AssistantUsageDay { Day = today, Questions = 1 });
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (await CountAsync() == 0) throw LimitReached(); // günün ilk satırını aynı anda başka bir soru ekledi
        }

        Task<int> CountAsync() => db.AssistantUsageDays.Where(u => u.Day == today && u.Questions < settings.DailyQuestionLimit)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Questions, u => u.Questions + 1), ct);

        static AssistantUnavailableException LimitReached() => new("Asistanın kullanım sınırı doldu.", limitReached: true);
    }
}
