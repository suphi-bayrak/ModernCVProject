using System.Threading.Channels;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using ModernCVProject.Application.Common;

namespace ModernCVProject.Infrastructure.Mail;

public sealed class SmtpOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    /// <summary>Gönderen adres. Boşsa User kullanılır.</summary>
    public string? From { get; set; }
    /// <summary>
    /// Şifre ve mesajlar ağda açık gider. Yalnızca posta sunucusu SSL/TLS desteklemiyorsa ve
    /// yalnızca yayındaki ayar dosyasında açılır.
    /// </summary>
    public bool DisableEncryption { get; set; }
}

internal sealed partial class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);
    private readonly SmtpOptions _smtp = options.Value;

    private string? From => string.IsNullOrWhiteSpace(_smtp.From) ? _smtp.User : _smtp.From;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_smtp.Host) && !string.IsNullOrWhiteSpace(From);

    public async Task SendAsync(string to, string subject, string body, string? replyTo = null, CancellationToken ct = default)
    {
        if (_smtp.Host is not { Length: > 0 } host || From is not { Length: > 0 } from)
            throw new InvalidOperationException("SMTP ayarlı değil.");
        var mail = new MimeMessage { Subject = subject, Body = new TextPart("plain") { Text = body } };
        mail.From.Add(new MailboxAddress("Suphi Bayrak", from));
        mail.To.Add(MailboxAddress.Parse(to));
        if (!string.IsNullOrWhiteSpace(replyTo)) mail.ReplyTo.Add(MailboxAddress.Parse(replyTo));

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Timeout);
        try
        {
            using var client = new SmtpClient();
            // Ayarda açıkça kapatılmadıkça bağlantı şifreli olmak zorunda
            var security = _smtp.DisableEncryption ? SecureSocketOptions.None
                : _smtp.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            await client.ConnectAsync(host, _smtp.Port, security, limit.Token);
            if (!string.IsNullOrEmpty(_smtp.User)) await client.AuthenticateAsync(_smtp.User, _smtp.Password ?? "", limit.Token);
            await client.SendAsync(new SmtpSendRequest(mail), limit.Token);
            await client.DisconnectAsync(true, limit.Token);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogFailed(logger, ex);
            throw new OperationFailedException("E-posta gönderilemedi. SMTP ayarlarını kontrol edin.");
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "E-posta gönderilemedi")]
    private static partial void LogFailed(ILogger logger, Exception ex);
}

public sealed class NotificationOptions
{
    /// <summary>Bildirimlerin gideceği adres. Boşsa Site ayarları'ndaki adres kullanılır.</summary>
    public string? Email { get; set; }
}

/// <summary>Yeni mesajları açık panellere hemen, mesajları ve asistana sorulan soruları site sahibine arka planda e-postayla duyurur.</summary>
internal sealed partial class MessageNotifier(
    IServiceScopeFactory scopes, IEmailSender email, IOptions<NotificationOptions> options, ILogger<MessageNotifier> logger)
    : BackgroundService, IMessageNotifier
{
    private const int SubjectLength = 80;
    /// <summary>Gönderilemeyen bildirimin yeniden denenme araları. Soru metinleri başka yerde saklanmadığı için önemlidir.</summary>
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(30)];

    private readonly Channel<Notice> _queue =
        Channel.CreateBounded<Notice>(new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.DropOldest });

    public event Action? Changed;

    public void MessagesChanged() => Changed?.Invoke();

    public void MessageArrived(NewMessageNotice notice)
    {
        MessagesChanged();
        Enqueue(new Notice("Siteden yeni mesaj: " + notice.Subject, $"{notice.Name} <{notice.Email}>\n\n{notice.Body}", notice.Email));
    }

    public void QuestionAsked(NewQuestionNotice notice)
    {
        var line = string.Join(' ', notice.Question.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var subject = line.Length <= SubjectLength ? line : line[..SubjectLength] + "…";
        var answer = notice.Answer?.Replace("**", "") ?? "Asistan yanıt veremedi veya ziyaretçi yanıtı beklemeden ayrıldı.";
        Enqueue(new Notice("Asistana yeni soru: " + subject,
            $"Soru:\n{notice.Question}\n\nAsistanın yanıtı:\n{answer}\n\nSayfanın dili: {notice.Language.ToUpperInvariant()}\n" +
            $"Zaman: {TurkeyTime.FromUtc(notice.AskedAt):dd.MM.yyyy HH:mm}"));
    }

    private void Enqueue(Notice notice)
    {
        if (email.IsConfigured) _queue.Writer.TryWrite(notice);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notice in _queue.Reader.ReadAllAsync(stoppingToken)) await SendAsync(notice, stoppingToken);
    }

    /// <summary>Uygulama kapanırken bekleyen bildirimler, sunucunun tanıdığı süre içinde gönderilir.</summary>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.Writer.TryComplete();
        if (ExecuteTask is { } sending)
            await sending.WaitAsync(cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await base.StopAsync(cancellationToken);
    }

    private async Task SendAsync(Notice notice, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                if (await RecipientAsync(ct) is { Length: > 0 } to) await email.SendAsync(to, notice.Subject, notice.Body, notice.ReplyTo, ct);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (attempt == RetryDelays.Length)
                {
                    LogFailed(logger, ex);
                    return;
                }
            }
            await Task.Delay(RetryDelays[attempt], ct);
        }
    }

    private async Task<string?> RecipientAsync(CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(options.Value.Email)) return options.Value.Email.Trim();
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAppDbContext>().SiteSettings.Select(s => s.Email).SingleOrDefaultAsync(ct);
    }

    private sealed record Notice(string Subject, string Body, string? ReplyTo = null);

    [LoggerMessage(Level = LogLevel.Error, Message = "Bildirim e-postası gönderilemedi")]
    private static partial void LogFailed(ILogger logger, Exception ex);
}
