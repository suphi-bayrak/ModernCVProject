using System.Security.Cryptography;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModernCVProject.Application.Assistant;
using ModernCVProject.Application.Common;

namespace ModernCVProject.Infrastructure;

public sealed class AssistantOptions
{
    /// <summary>Yalnızca sunucuda kalan gizli anahtar. Boşsa asistan sitede görünmez.</summary>
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "claude-haiku-5-5";
    public int TimeoutSeconds { get; set; } = 30;
}

/// <summary>Anthropic'in Claude API'si. Başka bir firmaya geçmek için IAiProvider arayüzünü uygulayan yeni bir sınıf yazın.</summary>
internal sealed partial class ClaudeProvider : IAiProvider
{
    public const string HttpClientName = "claude";

    private readonly IHttpClientFactory _http;
    private readonly ILogger<ClaudeProvider> _logger;
    private readonly string _apiKey;
    private readonly TimeSpan _timeout;

    public ClaudeProvider(IHttpClientFactory http, IOptions<AssistantOptions> options, ILogger<ClaudeProvider> logger)
    {
        (_http, _logger, _apiKey) = (http, logger, options.Value.ApiKey?.Trim() ?? "");
        Model = options.Value.Model.Trim();
        _timeout = TimeSpan.FromSeconds(Math.Clamp(options.Value.TimeoutSeconds, 5, 120));
    }

    public bool IsConfigured => _apiKey.Length > 0;
    public string Model { get; }
    public string Company => "Anthropic";

    public async Task<AiReply> ReplyAsync(AiRequest request, CancellationToken ct = default)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(_timeout);
        try
        {
            var client = new AnthropicClient { ApiKey = _apiKey, HttpClient = _http.CreateClient(HttpClientName), MaxRetries = 1 };
            var message = await client.Messages.Create(new MessageCreateParams
            {
                Model = Model,
                MaxTokens = request.MaxTokens,
                OutputConfig = new OutputConfig { Effort = Effort.Low },
                // Talimat ve CV bilgisi her soruda aynı: önbellekten okununca maliyeti düşer
                System = new List<TextBlockParam> { new() { Text = request.Instructions, CacheControl = new CacheControlEphemeral() } },
                Messages = [.. request.Messages.Select(m => (MessageParam)(m.IsVisitor ? new UserMessageParam { Content = m.Text } : new AssistantMessageParam { Content = m.Text }))],
            }, deadline.Token);

            var text = message.StopReason == StopReason.Refusal ? "" : string.Concat(message.Content.Select(b => b.Value).OfType<TextBlock>().Select(b => b.Text));
            if (text.Length == 0) LogEmpty(_logger, message.StopReason?.Raw());
            var input = message.Usage.InputTokens + (message.Usage.CacheReadInputTokens ?? 0) + (message.Usage.CacheCreationInputTokens ?? 0);
            return new AiReply(text, (int)input, (int)message.Usage.OutputTokens);
        }
        catch (AnthropicApiException ex)
        {
            // Hizmetin yanıt gövdesi günlüğe yazılmaz, soruyu içerebilir
            LogRejected(_logger, (int)ex.StatusCode, ex.RequestID);
            throw Unavailable();
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogUnreachable(_logger, ex.GetType().Name);
            throw Unavailable();
        }
    }

    private static AssistantUnavailableException Unavailable() => new("Asistan şu anda yanıt veremiyor. Biraz sonra yeniden deneyin.");

    [LoggerMessage(Level = LogLevel.Error, Message = "Yapay zekâ hizmeti isteği reddetti: HTTP {Status}, istek {RequestId}. 401 anahtarın, 400 çoğu zaman kredinin veya model adının sorunudur")]
    private static partial void LogRejected(ILogger logger, int status, string? requestId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Yapay zekâ hizmetine ulaşılamadı veya süre doldu: {Reason}")]
    private static partial void LogUnreachable(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Yapay zekâ metinsiz yanıt verdi: {Reason}")]
    private static partial void LogEmpty(ILogger logger, string? reason);
}

internal sealed class ConversationSeal(IDataProtectionProvider protection) : IConversationSeal
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);
    private readonly ITimeLimitedDataProtector _protector = protection.CreateProtector("ModernCVProject.Assistant.Conversation").ToTimeLimitedDataProtector();

    public string Seal(IReadOnlyList<ConversationTurn> turns) => _protector.Protect(JsonSerializer.Serialize(turns), Lifetime);

    public IReadOnlyList<ConversationTurn> Open(string? sealedTurns)
    {
        if (string.IsNullOrEmpty(sealedTurns)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<ConversationTurn>>(_protector.Unprotect(sealedTurns)) ?? [];
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException)
        {
            return [];
        }
    }
}
