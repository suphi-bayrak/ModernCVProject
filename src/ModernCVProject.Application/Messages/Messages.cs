using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Content;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Messages;

public sealed record ReplyDto(string Body, DateTime SentAt, bool IsEmailed);

public sealed class MessageDto : IDto
{
    public int Id { get; set; }
    public string Name { get; init; } = "";
    public string Email { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Body { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public MessageStatus Status { get; init; }
    public IReadOnlyList<ReplyDto> Replies { get; init; } = [];
}

/// <summary>Sitedeki iletişim formu.</summary>
public sealed class ContactRequest
{
    [Required(ErrorMessage = "Ad gerekli."), StringLength(100, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "E-posta gerekli."), MailAddress, StringLength(254, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Konu gerekli."), StringLength(150, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Subject { get; set; } = "";
    [Required(ErrorMessage = "Mesaj gerekli."), StringLength(4000, MinimumLength = 20, ErrorMessage = "Mesaj {2} ile {1} karakter arasında olmalı.")]
    public string Body { get; set; } = "";
    public string? Language { get; set; }

    /// <summary>İnsanların görmediği alan. Doluysa gönderen bir bottur.</summary>
    public string? Website { get; set; }

    /// <summary>Robot doğrulama kutusunun ürettiği tek kullanımlık yanıt.</summary>
    public string? Captcha { get; set; }
}

public sealed class ReplyRequest
{
    [Required(ErrorMessage = "Yanıt gerekli."), StringLength(4000, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Body { get; set; } = "";
}

public interface IMessageService : IListService<MessageDto>, IRestorable
{
    Task SubmitAsync(ContactRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<MessageDto>> UnreadAsync(CancellationToken ct = default);
    Task SetReadAsync(int id, bool read, CancellationToken ct = default);
    Task MarkAllReadAsync(CancellationToken ct = default);
    /// <summary>Yanıtı kaydeder. Dönen değer e-postanın da gönderilip gönderilmediğidir.</summary>
    Task<bool> ReplyAsync(int id, ReplyRequest request, CancellationToken ct = default);
}

public sealed class MessageService(
    IAppDbContext db, ICurrentUser user, TimeProvider clock, IEmailSender email, IMessageNotifier notifier, IHumanCheck humanCheck)
    : ContentListService<Message, MessageDto>(db, user, clock), IMessageService
{
    protected override IQueryable<Message> Source => Db.Messages.Include(m => m.Replies.OrderBy(r => r.Id));

    protected override IQueryable<Message> Search(IQueryable<Message> source, string text) =>
        source.Where(m => m.Name.Contains(text) || m.Email.Contains(text) || m.Subject.Contains(text) || m.Body.Contains(text));

    protected override IQueryable<Message> Filter(IQueryable<Message> source, ListQuery query) =>
        Parse<MessageStatus>(query.Status) is { } status ? source.Where(m => m.Status == status) : source;

    protected override IOrderedQueryable<Message> Sort(IQueryable<Message> source, string? field, bool desc) => field switch
    {
        "name" => source.By(m => m.Name, desc),
        "subject" => source.By(m => m.Subject, desc),
        "status" => source.By(m => m.Status, desc),
        "date" => source.By(m => m.CreatedAt, desc),
        _ => source.OrderByDescending(m => m.CreatedAt),
    };

    protected override string TitleOf(Message entity) => $"{entity.Name}, {entity.Subject}";

    protected override MessageDto ToDto(Message m) => new()
    {
        Id = m.Id, Name = m.Name, Email = m.Email, Subject = m.Subject, Body = m.Body, CreatedAt = m.CreatedAt, Status = m.Status,
        Replies = [.. m.Replies.Select(r => new ReplyDto(r.Body, r.SentAt, r.IsEmailed))],
    };

    protected override Task OnChangedAsync()
    {
        notifier.MessagesChanged();
        return Task.CompletedTask;
    }

    public async Task SubmitAsync(ContactRequest request, CancellationToken ct = default)
    {
        Validation.Ensure(request);
        var isOpen = await Db.SiteSettings.AnyAsync(s => s.ShowContactForm, ct);
        if (!isOpen) throw new NotFoundException("İletişim formu şu anda kapalı.");
        if (!string.IsNullOrEmpty(request.Website)) return; // bot: başarılı gibi yanıtla, kaydetme
        await humanCheck.EnsureHumanAsync(request.Captcha, ct);

        var message = new Message
        {
            Name = OneLine(request.Name), Email = request.Email.Trim(), Subject = OneLine(request.Subject),
            Body = request.Body.Trim(), Language = SiteLanguages.OrDefault(request.Language),
            CreatedAt = Now, UpdatedAt = Now, Status = MessageStatus.New,
        };
        Db.Messages.Add(message);
        await Db.SaveChangesAsync(ct);
        notifier.MessageArrived(new NewMessageNotice(message.Name, message.Email, message.Subject, message.Body));
    }

    public async Task<IReadOnlyList<MessageDto>> UnreadAsync(CancellationToken ct = default)
    {
        User.EnsureCanRead();
        var items = await Db.Messages.AsNoTracking().Where(m => m.Status == MessageStatus.New)
            .OrderByDescending(m => m.CreatedAt).ToListAsync(ct);
        return [.. items.Select(ToDto)];
    }

    public async Task SetReadAsync(int id, bool read, CancellationToken ct = default)
    {
        User.EnsureCanWrite();
        var message = await FindAsync(id, ct);
        message.Status = !read ? MessageStatus.New : message.Replies.Count > 0 ? MessageStatus.Replied : MessageStatus.Read;
        message.UpdatedAt = Now;
        await Db.SaveChangesAsync(ct);
        notifier.MessagesChanged();
    }

    public async Task MarkAllReadAsync(CancellationToken ct = default)
    {
        User.EnsureCanWrite();
        await Db.Messages.Where(m => m.Status == MessageStatus.New)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MessageStatus.Read).SetProperty(m => m.UpdatedAt, Now), ct);
        notifier.MessagesChanged();
    }

    public async Task<bool> ReplyAsync(int id, ReplyRequest request, CancellationToken ct = default)
    {
        User.EnsureCanWrite();
        Validation.Ensure(request);
        var message = await FindAsync(id, ct);
        var body = request.Body.Trim();
        if (email.IsConfigured)
        {
            var replyTo = await Db.SiteSettings.Select(s => s.Email).SingleOrDefaultAsync(ct);
            await email.SendAsync(message.Email, "Re: " + message.Subject, body, replyTo, ct);
        }

        message.Replies.Add(new MessageReply { UserId = User.Id, Body = body, SentAt = Now, IsEmailed = email.IsConfigured });
        message.Status = MessageStatus.Replied;
        message.UpdatedAt = Now;
        Log($"{message.Name} yanıtlandı");
        await Db.SaveChangesAsync(CancellationToken.None); // e-posta gittiyse kayıt yarım kalmasın
        notifier.MessagesChanged();
        return email.IsConfigured;
    }

    private static string OneLine(string value) => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
