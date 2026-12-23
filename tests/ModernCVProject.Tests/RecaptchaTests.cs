using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace ModernCVProject.Tests;

public sealed class RecaptchaTests(AppFixture app)
{
    private const string Secret = "test-gizli-anahtar";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object Contact(string subject, string? captcha) => new
    {
        name = "Ayşe Örnek", email = "ayse@example.com", subject, body = "Merhaba, yirmi karakterden uzun bir mesaj.", captcha,
    };

    [Fact]
    public async Task Mesaj_ancak_Google_onaylayinca_kaydedilir()
    {
        var google = new FakeGoogle();
        await using var host = Host(google, "test-site-anahtari", Secret);
        var client = Client(host);

        var problem = await (await client.PostAsync("/api/contact", Contact("Kutu boş", null))).JsonAsync(HttpStatusCode.BadRequest);
        Assert.Equal(["Captcha"], problem.ErrorFields());
        Assert.Empty(google.Requests); // yanıt yoksa Google'a sorulmaz

        google.Reply = """{ "success": false, "error-codes": ["timeout-or-duplicate"] }""";
        problem = await (await client.PostAsync("/api/contact", Contact("Kutu geçersiz", "eski"))).JsonAsync(HttpStatusCode.BadRequest);
        Assert.Equal(["Captcha"], problem.ErrorFields());

        google.Reply = null; // Google'a ulaşılamıyor
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync("/api/contact", Contact("Kutu ulaşılamaz", "yanıt"))).StatusCode);

        google.Reply = """{ "success": true, "hostname": "localhost" }""";
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsync("/api/contact", Contact("Kutu tamam", "gecerli"))).StatusCode);
        Assert.Equal($"secret={Secret}&response=gecerli", google.Requests[^1]); // ad, e-posta ve IP adresi gitmez

        var saved = (await app.Editor.GetJsonAsync("/api/messages?search=Kutu")).GetProperty("items");
        Assert.Equal("Kutu tamam", Assert.Single(saved.EnumerateArray()).GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Kutu_metin_ve_guvenlik_basligi_yalnizca_anahtarlar_varken_degisir()
    {
        await using var on = Host(new FakeGoogle(), "test-site-anahtari", Secret);
        await using var half = Host(new FakeGoogle(), "test-site-anahtari", null);
        foreach (var (client, open) in new[] { (Client(on), true), (Client(half), false), (app.Visitor, false) })
        {
            var home = await client.GetAsync("/", Ct);
            var html = await home.Content.ReadAsStringAsync(Ct);
            Assert.Equal(open, html.Contains("data-key=\"test-site-anahtari\""));
            Assert.DoesNotContain(Secret, html);
            Assert.False(home.Headers.Contains("Set-Cookie"));
            Assert.Equal(open, Policy(home).Contains("recaptcha"));
            Assert.DoesNotContain("recaptcha", Policy(await client.GetAsync(AppFixture.PanelPath + "/giris", Ct)));
            foreach (var url in new[] { "/gizlilik", "/en/privacy", "/ar/privacy" })
                Assert.Equal(open, (await client.GetStringAsync(url, Ct)).Contains("_GRECAPTCHA"));
        }
    }

    private static string Policy(HttpResponseMessage page) => page.Headers.GetValues("Content-Security-Policy").Single();

    private static HttpClient Client(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> host) =>
        host.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> Host(FakeGoogle google, string siteKey, string? secret) =>
        app.WithWebHostBuilder(b =>
        {
            b.UseSetting("Recaptcha:SiteKey", siteKey);
            if (secret is not null) b.UseSetting("Recaptcha:SecretKey", secret);
            b.ConfigureServices(s => s.AddHttpClient("recaptcha").ConfigurePrimaryHttpMessageHandler(() => google));
        });

    /// <summary>Google'ın doğrulama adresinin yerine geçer, gerçek ağa çıkılmaz.</summary>
    private sealed class FakeGoogle : HttpMessageHandler
    {
        public string? Reply { get; set; }
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(await request.Content!.ReadAsStringAsync(ct));
            if (Reply is null) throw new HttpRequestException("ağ yok");
            return new(HttpStatusCode.OK) { Content = new StringContent(Reply, Encoding.UTF8, "application/json") };
        }
    }
}
