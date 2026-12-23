namespace ModernCVProject.Application.Assistant;

public sealed record AiMessage(bool IsVisitor, string Text);

/// <summary>Yapay zekâya giden istek. Ziyaretçinin IP adresi ve kimliği burada yer almaz.</summary>
public sealed record AiRequest(string Instructions, IReadOnlyList<AiMessage> Messages, int MaxTokens);

/// <summary>Text boşsa model yanıt vermeyi reddetmiştir.</summary>
public sealed record AiReply(string Text, int InputTokens, int OutputTokens);

/// <summary>
/// Yapay zekâ hizmeti. Uygulamanın geri kalanı hangi firmanın kullanıldığını bilmez:
/// yeni bir firma için bu arayüzü uygulayan bir sınıf yazmak yeterlidir.
/// </summary>
public interface IAiProvider
{
    /// <summary>API anahtarı yazılı mı?</summary>
    bool IsConfigured { get; }

    string Model { get; }

    /// <summary>Hizmeti veren firma, aydınlatma metninde görünür.</summary>
    string Company { get; }

    /// <summary>Hizmete ulaşılamazsa veya süre dolarsa <see cref="Common.AssistantUnavailableException"/> verir.</summary>
    Task<AiReply> ReplyAsync(AiRequest request, CancellationToken ct = default);
}

/// <summary>Sohbetin önceki soruları ve yanıtları.</summary>
public sealed record ConversationTurn(string Question, string Answer);

/// <summary>
/// Sohbet geçmişi sunucuda saklanmaz. Şifrelenip ziyaretçinin sekmesine verilir ve sonraki soruyla geri gelir.
/// Şifreli olduğu için ziyaretçi, asistanın söylemediği bir yanıtı geçmişe ekleyemez.
/// </summary>
public interface IConversationSeal
{
    string Seal(IReadOnlyList<ConversationTurn> turns);

    /// <summary>Bozuk veya süresi dolmuş geçmiş boş sayılır.</summary>
    IReadOnlyList<ConversationTurn> Open(string? sealedTurns);
}
