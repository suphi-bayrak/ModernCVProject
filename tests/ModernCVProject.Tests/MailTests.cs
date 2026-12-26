using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;
using ModernCVProject.Application.Assistant;
using ModernCVProject.Application.Common;

namespace ModernCVProject.Tests;

public sealed class MailTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sifresiz_baglantiya_yalnizca_ayar_acikken_izin_verilir()
    {
        // Ayar yokken: SSL/TLS desteklemeyen sunucuya şifre ve mesaj gönderilmez
        var (error, received) = await SendAsync(disableEncryption: null);
        Assert.IsType<OperationFailedException>(error);
        Assert.DoesNotContain("AUTH", received);
        Assert.DoesNotContain("Merhaba", received);

        (error, received) = await SendAsync(disableEncryption: "true");
        Assert.Null(error);
        Assert.Contains("AUTH", received);
        Assert.Contains("Merhaba", received);
    }

    [Fact]
    public async Task Mesaj_ve_asistana_sorulan_soru_ayardaki_adrese_bildirilir()
    {
        using var listener = Listen();
        await using var host = NotifyingHost(listener, "bildirim@example.com");
        var client = app.NewClient(host);

        var served = ServeAsync(listener);
        await (await client.PostAsync("/api/assistant/ask", new { question = "AWS biliyor mu?\nBana ali@example.com ile yazın", language = "tr" })).JsonAsync();
        var received = await served.WaitAsync(TimeSpan.FromSeconds(20), Ct);
        var mail = Mail(received);
        Assert.Contains("RCPT TO:<bildirim@example.com>", received);
        Assert.Equal("Asistana yeni soru: AWS biliyor mu? Bana [gizlendi] ile yazın", mail.Subject);
        Assert.Contains("Evet, AWS kullandı.", mail.TextBody);
        Assert.DoesNotContain("ali@example.com", received);

        served = ServeAsync(listener);
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsync("/api/contact", new
        {
            name = "Ayşe Örnek", email = "ayse@example.com", subject = "Bildirim denemesi", body = "Merhaba, yirmi karakterden uzun bir mesaj.",
        })).StatusCode);
        received = await served.WaitAsync(TimeSpan.FromSeconds(20), Ct);
        mail = Mail(received);
        Assert.Contains("RCPT TO:<bildirim@example.com>", received);
        Assert.Equal("Siteden yeni mesaj: Bildirim denemesi", mail.Subject);
        Assert.Contains("ayse@example.com", mail.ReplyTo.ToString());
        Assert.DoesNotContain("bildirim@example.com", await client.GetStringAsync("/api/site", Ct));
    }

    [Fact]
    public async Task Yanit_verilemeyen_soru_da_bildirilir_ve_adres_yoksa_site_ayarindaki_kullanilir()
    {
        using var listener = Listen();
        await using var host = NotifyingHost(listener, null, new UnavailableAi());
        var served = ServeAsync(listener);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await app.NewClient(host).PostAsync("/api/assistant/ask", new { question = "AWS?" })).StatusCode);
        var received = await served.WaitAsync(TimeSpan.FromSeconds(20), Ct);
        Assert.Contains("RCPT TO:<iletisim@suphibayrak.com>", received);
        Assert.Contains("Asistan yanıt veremedi", Mail(received).TextBody);
    }

    [Fact]
    public async Task Bildirim_basarisiz_olursa_yeniden_denenir_ve_uygulama_kapanirken_kaybolmaz()
    {
        using var listener = Listen();
        var host = NotifyingHost(listener, "bildirim@example.com");
        await (await app.NewClient(host).PostAsync("/api/assistant/ask", new { question = "AWS?" })).JsonAsync();
        (await listener.AcceptTcpClientAsync(Ct)).Dispose(); // sunucu ilk bağlantıyı kapattı

        var served = ServeAsync(listener);
        await host.DisposeAsync();
        Assert.Contains("RCPT TO:<bildirim@example.com>", await served.WaitAsync(TimeSpan.FromSeconds(5), Ct));
    }

    [Fact]
    public async Task Aydinlatma_metni_bildirimlerin_gittigi_yeri_soyler_ama_adresi_gostermez()
    {
        using var listener = Listen();
        foreach (var (url, text) in new[]
        {
            ("/gizlilik", "Microsoft’taki posta kutuma"), ("/en/privacy", "my Microsoft mailbox"), ("/ar/privacy", "صندوق بريدي لدى"),
        })
        {
            await using var hotmail = NotifyingHost(listener, "kutu@hotmail.com");
            var html = WebUtility.HtmlDecode(await app.NewClient(hotmail).GetStringAsync(url, Ct));
            Assert.Contains(text, html);
            Assert.DoesNotContain("kutu@hotmail.com", html);
            Assert.DoesNotContain("Microsoft", await app.Visitor.GetStringAsync(url, Ct)); // e-posta ayarlı değil
        }
    }

    private static TcpListener Listen()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return listener;
    }

    private WebApplicationFactory<Program> NotifyingHost(TcpListener listener, string? address, IAiProvider? ai = null) => app.WithWebHostBuilder(b =>
    {
        b.UseSetting("Smtp:Host", "127.0.0.1").UseSetting("Smtp:Port", ((IPEndPoint)listener.LocalEndpoint).Port.ToString());
        b.UseSetting("Smtp:User", "kutu@example.com").UseSetting("Smtp:Password", "deneme").UseSetting("Smtp:DisableEncryption", "true");
        if (address is not null) b.UseSetting("Notifications:Email", address);
        b.ConfigureServices(s => s.AddSingleton(ai ?? new AnsweringAi()));
    });

    /// <summary>SMTP kaydındaki DATA bölümünü e-posta olarak okur.</summary>
    private static MimeMessage Mail(string received)
    {
        var lines = received.ReplaceLineEndings("\n").Split('\n');
        var data = lines.SkipWhile(l => l != "DATA").Skip(1).TakeWhile(l => l != ".");
        return MimeMessage.Load(new MemoryStream(Encoding.UTF8.GetBytes(string.Join("\r\n", data))), Ct);
    }

    private class AnsweringAi : IAiProvider
    {
        public bool IsConfigured => true;
        public string Model => "test";
        public string Company => "TestFirma";
        public virtual Task<AiReply> ReplyAsync(AiRequest request, CancellationToken ct = default) =>
            Task.FromResult(new AiReply("**Evet**, AWS kullandı.", 100, 20));
    }

    private sealed class UnavailableAi : AnsweringAi
    {
        public override Task<AiReply> ReplyAsync(AiRequest request, CancellationToken ct = default) =>
            throw new AssistantUnavailableException("Ulaşılamadı.");
    }

    private async Task<(Exception? Error, string Received)> SendAsync(string? disableEncryption)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var server = ServeAsync(listener);
        await using var host = app.WithWebHostBuilder(b =>
        {
            b.UseSetting("Smtp:Host", "127.0.0.1").UseSetting("Smtp:Port", ((IPEndPoint)listener.LocalEndpoint).Port.ToString());
            b.UseSetting("Smtp:User", "kutu@example.com").UseSetting("Smtp:Password", "deneme");
            if (disableEncryption is not null) b.UseSetting("Smtp:DisableEncryption", disableEncryption);
        });
        var error = await Record.ExceptionAsync(() =>
            host.Services.GetRequiredService<IEmailSender>().SendAsync("alici@example.com", "Konu", "Merhaba", ct: Ct));
        return (error, await server.WaitAsync(TimeSpan.FromSeconds(10), Ct));
    }

    /// <summary>SSL/TLS bilmeyen küçük bir SMTP sunucusu. Bağlantı kapanınca gelen her şeyi döndürür.</summary>
    private static async Task<string> ServeAsync(TcpListener listener)
    {
        using var client = await listener.AcceptTcpClientAsync(Ct);
        using var reader = new StreamReader(client.GetStream(), Encoding.UTF8);
        await using var writer = new StreamWriter(client.GetStream()) { NewLine = "\r\n", AutoFlush = true };
        var received = new StringBuilder();
        var inData = false;
        await writer.WriteLineAsync("220 deneme");
        while (await reader.ReadLineAsync(Ct) is { } line)
        {
            received.AppendLine(line);
            if (inData && line != ".") continue;
            inData = line == "DATA";
            await writer.WriteLineAsync(line.Split(' ')[0] switch
            {
                "EHLO" => "250-deneme\r\n250 AUTH PLAIN",
                "AUTH" => "235 tamam",
                "DATA" => "354 yazın",
                "QUIT" => "221 güle güle",
                _ => "250 tamam",
            });
            if (line == "QUIT") break;
        }
        return received.ToString();
    }
}
