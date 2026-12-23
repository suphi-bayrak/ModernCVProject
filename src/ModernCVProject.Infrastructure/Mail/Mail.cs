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

/// <summary>Yeni mesajları açık panellere hemen, site sahibine arka planda e-postayla duyurur.</summary>
internal sealed partial class MessageNotifier(IServiceScopeFactory scopes, IEmailSender email, ILogger<MessageNotifier> logger)
    : BackgroundService, IMessageNotifier
{
    private readonly Channel<NewMessageNotice> _queue =
        Channel.CreateBounded<NewMessageNotice>(new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.DropOldest });

    public event Action? Changed;

    public void MessagesChanged() => Changed?.Invoke();

    public void MessageArrived(NewMessageNotice notice)
    {
        MessagesChanged();
        if (email.IsConfigured) _queue.Writer.TryWrite(notice);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notice in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var to = await scope.ServiceProvider.GetRequiredService<IAppDbContext>()
                    .SiteSettings.Select(s => s.Email).SingleOrDefaultAsync(stoppingToken);
                if (string.IsNullOrEmpty(to)) continue;
                await email.SendAsync(to, "Siteden yeni mesaj: " + notice.Subject,
                    $"{notice.Name} <{notice.Email}>\n\n{notice.Body}", notice.Email, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogFailed(logger, ex); // mesaj veritabanında, yalnızca bildirimi gitmedi
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Yeni mesaj bildirimi gönderilemedi")]
    private static partial void LogFailed(ILogger logger, Exception ex);
}
