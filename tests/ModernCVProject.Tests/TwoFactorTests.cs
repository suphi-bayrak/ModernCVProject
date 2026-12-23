using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ModernCVProject.Application.Users;

namespace ModernCVProject.Tests;

public sealed partial class TwoFactorTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [GeneratedRegex("name=\"(?<n>[^\"]+)\"[^>]*value=\"(?<v>[^\"]*)\"")]
    private static partial Regex HiddenFields();

    [GeneratedRegex("<p class=\"key\">(?<k>[^<]+)</p>")]
    private static partial Regex SetupKey();

    [GeneratedRegex("<li>(?<c>[A-Z0-9-]{8,})</li>")]
    private static partial Regex RecoveryCodes();

    [Fact]
    public async Task Panel_yalnizca_ayardaki_adreste_acilir_ve_site_adresi_sizdirmaz()
    {
        foreach (var url in new[] { "/admin", "/admin/giris", "/giris", "/genel", "/projeler", "/kurulum", "/dogrulama", "/_blazor", "/_blazor/negotiate" })
        {
            var response = await app.Visitor.GetAsync(url, Ct);
            Assert.True(HttpStatusCode.NotFound == response.StatusCode, $"{url}: {response.StatusCode}");
        }
        Assert.Equal(HttpStatusCode.NotFound, (await app.Visitor.PostAsync("/cikis", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Visitor.GetAsync(AppFixture.PanelPath + "/giris", Ct)).StatusCode);

        foreach (var url in new[] { "/", "/en", "/robots.txt", "/sitemap.xml", "/yok", "/giris", "/api/site", "/api/projects", "/js/site.js", "/js/admin.js" })
        {
            var response = await app.Visitor.GetAsync(url, Ct);
            var all = response.ToString() + await response.Content.ReadAsStringAsync(Ct);
            Assert.DoesNotContain(AppFixture.PanelPath.Trim('/'), all, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("admin")]
    [InlineData("iki/parcali-adres")]
    public async Task Adres_yazilmamis_veya_zayifsa_panel_kapali_kalir_site_calisir(string path)
    {
        await using var other = app.WithWebHostBuilder(b => b.UseSetting("Admin:Path", path));
        var client = other.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/", Ct)).StatusCode);
        foreach (var url in new[] { "/giris", "/admin/giris", $"/{path}/giris".Replace("//", "/", StringComparison.Ordinal) })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url, Ct)).StatusCode);
    }

    [Fact]
    public async Task Ilk_giriste_telefon_tanitilir_sonra_kod_sorulur()
    {
        const string email = "telefon@example.com";
        await CreateUserAsync(email);
        var client = app.NewClient();

        Assert.Contains("iki-adim-kurulumu", await PasswordStepAsync(client, email));
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync(AppFixture.PanelPath + "/genel", Ct)).StatusCode); // şifre tek başına yetmez
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/dashboard", Ct)).StatusCode);

        var page = await client.GetStringAsync(AppFixture.PanelPath + "/iki-adim-kurulumu", Ct);
        var key = SetupKey().Match(page).Groups["k"].Value.Replace(" ", "", StringComparison.Ordinal);
        Assert.Contains("Kod hatalı", await SubmitTextAsync(client, "iki-adim-kurulumu", "000000"));
        var done = await SubmitTextAsync(client, "iki-adim-kurulumu", Totp.Now(key));
        var codes = RecoveryCodes().Matches(done).Select(m => m.Groups["c"].Value).ToArray();
        Assert.Equal(10, codes.Length);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/dashboard", Ct)).StatusCode);

        // Sonraki giriş: kurulum sayfası artık anahtarı göstermez
        var second = app.NewClient();
        Assert.Contains("dogrulama", await PasswordStepAsync(second, email));
        Assert.Equal(HttpStatusCode.Redirect, (await second.GetAsync(AppFixture.PanelPath + "/iki-adim-kurulumu", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await SubmitAsync(second, "dogrulama", Totp.Now(key))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/api/dashboard", Ct)).StatusCode);

        // Telefon yokken kurtarma kodu bir kez çalışır
        foreach (var (allowed, code) in new[] { (true, codes[0]), (false, codes[0]) })
        {
            var third = app.NewClient();
            await PasswordStepAsync(third, email);
            await SubmitAsync(third, "dogrulama?kurtarma=true", code);
            Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Unauthorized, (await third.GetAsync("/api/dashboard", Ct)).StatusCode);
        }
    }

    [Fact]
    public async Task Api_kodsuz_acilmaz_ve_kod_denemeleri_hesabi_kilitler()
    {
        const string email = "kod@example.com";
        await CreateUserAsync(email);
        var client = app.NewClient();
        Task<HttpResponseMessage> Login(string? code) => client.PostAsync("/api/auth/login", new { email, password = AppFixture.Password, code });

        Assert.Equal(HttpStatusCode.Conflict, (await Login(null)).StatusCode); // telefon tanıtılmamış
        var key = await app.EnrolAsync(email);
        Assert.Equal(HttpStatusCode.Conflict, (await Login(null)).StatusCode);
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.Conflict, (await Login("000000")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Login(Totp.Now(key))).StatusCode); // doğru kod da kilidi açmaz
    }

    [Fact]
    public async Task Yonetici_baskasinin_telefonunu_sifirlar_kurulum_anahtari_kendi_hesabini_kurtarir()
    {
        const string email = "kayip@example.com";
        var id = await CreateUserAsync(email);
        await app.EnrolAsync(email);
        await (await app.Admin.PutAsync($"/api/users/{id}", new { name = "Kayıp", email, role = "Viewer", isActive = true, resetTwoFactor = true })).JsonAsync();
        Assert.Contains("iki-adim-kurulumu", await PasswordStepAsync(app.NewClient(), email));

        await app.EnrolAsync(email);
        await using (var scope = app.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<ISetupService>().CompleteAsync(new SetupRequest
            {
                Key = AppFixture.SetupKey, Name = "Kayıp", Email = email, Password = AppFixture.Password, PasswordAgain = AppFixture.Password,
            }, Ct);
        Assert.Contains("iki-adim-kurulumu", await PasswordStepAsync(app.NewClient(), email));
        await app.Admin.DeleteAsync($"/api/users/{id}", Ct);
    }

    private Task<int> CreateUserAsync(string email) =>
        app.Admin.CreateAsync("/api/users", new { name = "Deneme", email, role = "Viewer", password = AppFixture.Password });

    private static async Task<string> PasswordStepAsync(HttpClient client, string email)
    {
        var response = await PostFormAsync(client, "giris", new() { ["Input.Email"] = email, ["Input.Password"] = AppFixture.Password });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location!.ToString();
    }

    private static Task<HttpResponseMessage> SubmitAsync(HttpClient client, string page, string code) =>
        PostFormAsync(client, page, new() { ["Input.Code"] = code });

    private static async Task<string> SubmitTextAsync(HttpClient client, string page, string code) =>
        WebUtility.HtmlDecode(await (await SubmitAsync(client, page, code)).Content.ReadAsStringAsync(Ct));

    /// <summary>Sayfayı açar, gizli alanlarını alır ve formu tarayıcı gibi gönderir.</summary>
    private static async Task<HttpResponseMessage> PostFormAsync(HttpClient client, string page, Dictionary<string, string> fields)
    {
        var url = $"{AppFixture.PanelPath}/{page}";
        var html = await client.GetStringAsync(url, Ct);
        foreach (Match m in HiddenFields().Matches(html)) fields.TryAdd(m.Groups["n"].Value, WebUtility.HtmlDecode(m.Groups["v"].Value));
        return await client.PostAsync(url, new FormUrlEncodedContent(fields), Ct);
    }
}
