using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace ModernCVProject.Tests;

public sealed class MessageTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object Contact(string subject, string? website = null) => new
    {
        name = "Ayşe Örnek", email = "ayse@example.com", subject, body = "Merhaba, yirmi karakterden uzun bir mesaj.", website,
    };

    [Fact]
    public async Task Mesaj_panele_duser_okunur_ve_yanitlanir()
    {
        Assert.Equal(HttpStatusCode.Accepted, (await app.Visitor.PostAsync("/api/contact", Contact("Teklif"))).StatusCode);
        var item = (await app.Editor.GetJsonAsync("/api/messages?search=Teklif")).GetProperty("items")[0];
        var url = $"/api/messages/{item.GetProperty("id").GetInt32()}";
        Assert.Equal("New", item.GetProperty("status").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await app.Editor.PutAsync(url + "/read", new { read = true })).StatusCode);
        Assert.Equal("Read", (await app.Editor.GetJsonAsync(url)).GetProperty("status").GetString());

        var reply = await (await app.Editor.PostAsync(url + "/replies", new { body = "Teşekkürler" })).JsonAsync();
        Assert.False(reply.GetProperty("emailed").GetBoolean()); // testte SMTP yok, gönderildi denmemeli
        var saved = await app.Editor.GetJsonAsync(url);
        Assert.Equal("Replied", saved.GetProperty("status").GetString());
        Assert.Equal(1, saved.GetProperty("replies").GetArrayLength());
    }

    [Fact]
    public async Task Eksik_form_hata_bot_mesaji_ise_sessizce_yok_sayilir()
    {
        var problem = await (await app.Visitor.PostAsync("/api/contact", new { email = "bozuk" })).JsonAsync(HttpStatusCode.BadRequest);
        Assert.Equal(["Body", "Email", "Name", "Subject"], problem.ErrorFields());

        Assert.Equal(HttpStatusCode.Accepted, (await app.Visitor.PostAsync("/api/contact", Contact("Bot konusu", "http://spam.example"))).StatusCode);
        Assert.Equal(0, (await app.Editor.GetJsonAsync("/api/messages?search=Bot%20konusu")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Form_kisa_surede_cok_kez_gonderilemez()
    {
        await using var fresh = app.WithWebHostBuilder(_ => { }); // kendi sayacı olan ayrı bir sunucu
        var client = fresh.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++) codes.Add((await client.PostAsync("/api/contact", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, codes[^1]);
        Assert.DoesNotContain(HttpStatusCode.TooManyRequests, codes[..5]);
    }

    [Fact]
    public async Task Ayarlar_kaydedilince_site_degisir()
    {
        var settings = await app.Admin.GetJsonAsync("/api/settings");
        var changed = System.Text.Json.Nodes.JsonNode.Parse(settings.GetRawText())!;
        changed["mottoTr"] = "Testten gelen söz";
        Assert.Equal(HttpStatusCode.NoContent, (await app.Admin.PutAsync("/api/settings", changed)).StatusCode);
        Assert.Contains("Testten gelen söz", WebUtility.HtmlDecode(await app.Visitor.GetStringAsync("/", Ct)));
        Assert.Equal(HttpStatusCode.NoContent, (await app.Admin.PutAsync("/api/settings", settings)).StatusCode);
    }

    [Fact]
    public async Task Ozet_ve_arama_calisir()
    {
        var dashboard = await app.Viewer.GetJsonAsync("/api/dashboard");
        Assert.Equal(30, dashboard.GetProperty("visits").GetArrayLength());
        Assert.NotEqual(0, (await app.Viewer.GetJsonAsync("/api/search?q=net")).GetArrayLength());
    }
}
