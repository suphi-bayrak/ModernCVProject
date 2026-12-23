using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModernCVProject.Application.Common;

namespace ModernCVProject.Infrastructure;

public sealed class RecaptchaOptions
{
    /// <summary>Sayfada görünen anahtar.</summary>
    public string? SiteKey { get; set; }
    /// <summary>Yalnızca sunucuda kalan gizli anahtar.</summary>
    public string? SecretKey { get; set; }
}

/// <summary>
/// Google reCAPTCHA v2 ("Ben robot değilim" kutusu). Ziyaretçinin IP adresi Google'a ayrıca gönderilmez.
/// recaptcha.net, google.com'un diğer çerezlerini kullanmamak için Google'ın önerdiği adrestir.
/// </summary>
internal sealed partial class Recaptcha : IHumanCheck
{
    public const string HttpClientName = "recaptcha";
    private static readonly Uri VerifyUrl = new("https://www.recaptcha.net/recaptcha/api/siteverify");

    private readonly IHttpClientFactory _http;
    private readonly ILogger<Recaptcha> _logger;
    private readonly string _secret;

    public Recaptcha(IHttpClientFactory http, IOptions<RecaptchaOptions> options, ILogger<Recaptcha> logger)
    {
        (_http, _logger, _secret) = (http, logger, options.Value.SecretKey?.Trim() ?? "");
        var siteKey = options.Value.SiteKey?.Trim() ?? "";
        if (siteKey.Length > 0 && _secret.Length > 0) SiteKey = siteKey;
        else if (siteKey.Length > 0 || _secret.Length > 0) LogHalfConfigured(logger);
    }

    public string? SiteKey { get; }

    public async Task EnsureHumanAsync(string? token, CancellationToken ct = default)
    {
        if (SiteKey is null) return;
        if (string.IsNullOrWhiteSpace(token)) throw Rejected();

        Answer? answer;
        try
        {
            using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["secret"] = _secret, ["response"] = token });
            using var response = await _http.CreateClient(HttpClientName).PostAsync(VerifyUrl, form, ct);
            response.EnsureSuccessStatusCode();
            answer = await response.Content.ReadFromJsonAsync<Answer>(ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogUnreachable(_logger, ex);
            throw new OperationFailedException("Robot doğrulaması şu anda yapılamıyor. Biraz sonra yeniden deneyin.");
        }
        if (answer is { Success: true }) return;

        var errors = answer?.ErrorCodes ?? [];
        if (errors.Any(e => e.EndsWith("input-secret", StringComparison.Ordinal))) LogWrongSecret(_logger);
        throw Rejected();
    }

    private static ValidationFailedException Rejected() => new("Captcha", "Robot olmadığınızı doğrulayın.");

    private sealed record Answer(bool Success, [property: JsonPropertyName("error-codes")] string[]? ErrorCodes);

    [LoggerMessage(Level = LogLevel.Error, Message = "reCAPTCHA kapalı: Recaptcha:SiteKey ve Recaptcha:SecretKey birlikte yazılmalı")]
    private static partial void LogHalfConfigured(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "reCAPTCHA gizli anahtarı hatalı, iletişim formu mesaj kabul etmiyor")]
    private static partial void LogWrongSecret(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "reCAPTCHA sunucusuna ulaşılamadı")]
    private static partial void LogUnreachable(ILogger logger, Exception ex);
}
