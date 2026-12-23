using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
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
