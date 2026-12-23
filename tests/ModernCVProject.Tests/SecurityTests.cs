using System.Net;
using Microsoft.Extensions.DependencyInjection;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Users;

namespace ModernCVProject.Tests;

public sealed class SecurityTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly string[] SecureUrls =
        ["projects", "experiences", "skill-groups", "educations", "messages", "messages/unread", "users", "settings", "dashboard", "search?q=ab", "auth/me"];

    [Fact]
    public async Task Giris_yapmayan_hicbir_yonetim_ucuna_erisemez()
    {
        foreach (var url in SecureUrls)
            Assert.Equal(HttpStatusCode.Unauthorized, (await app.Visitor.GetAsync("/api/" + url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Visitor.PostAsync("/api/projects", new { })).StatusCode);
        var panel = await app.Visitor.GetAsync(AppFixture.PanelPath + "/projeler", Ct);
        Assert.Equal(HttpStatusCode.Redirect, panel.StatusCode);
        Assert.Contains(AppFixture.PanelPath + "/giris", panel.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Izleyici_okur_ama_degistiremez()
    {
        await app.Viewer.GetJsonAsync("/api/projects");
        var body = new { nameTr = "x", summaryTr = "x", startDate = "2024-01-01" };
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Viewer.PostAsync("/api/projects", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Viewer.PutAsync("/api/projects/1", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Viewer.DeleteAsync("/api/projects/1", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Viewer.PostAsync("/api/messages/read-all", new { })).StatusCode);
    }

    [Fact]
    public async Task Kullanicilar_ve_ayarlar_yalnizca_yoneticiye_aciktir()
    {
        foreach (var client in new[] { app.Editor, app.Viewer })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/settings", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync("/api/settings", new { })).StatusCode);
        }
        Assert.DoesNotContain("example.com", (await app.Editor.GetJsonAsync("/api/search?q=example.com")).ToString());
    }

    [Fact]
    public async Task Yanlis_sifreler_hesabi_kilitler_ve_var_olmayan_hesapla_ayni_cevabi_verir()
    {
        await app.Admin.CreateAsync("/api/users", new { name = "Kilit", email = "kilit@example.com", role = "Viewer", password = AppFixture.Password });
        var client = app.NewClient();
        var wrong = await (await client.PostAsync("/api/auth/login", new { email = "kilit@example.com", password = "yanlis-sifre" })).JsonAsync(HttpStatusCode.Conflict);
        var unknown = await (await client.PostAsync("/api/auth/login", new { email = "yok@example.com", password = "yanlis-sifre" })).JsonAsync(HttpStatusCode.Conflict);
        Assert.Equal(unknown.GetProperty("title").GetString(), wrong.GetProperty("title").GetString());
        for (var i = 0; i < 4; i++) await client.PostAsync("/api/auth/login", new { email = "kilit@example.com", password = "yanlis-sifre" });
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.PostAsync("/api/auth/login", new { email = "kilit@example.com", password = AppFixture.Password })).StatusCode);
    }

    [Fact]
    public async Task Kullanici_kurallari_korunur()
    {
        var users = await app.Admin.GetJsonAsync("/api/users?search=" + AppFixture.AdminEmail);
        var admin = users.GetProperty("items")[0];
        var id = admin.GetProperty("id").GetInt32();
        Assert.DoesNotContain("hash", users.ToString(), StringComparison.OrdinalIgnoreCase);

        Assert.Equal(HttpStatusCode.Conflict, (await app.Admin.DeleteAsync($"/api/users/{id}", Ct)).StatusCode); // kendini silemez
        await (await app.Admin.PostAsync("/api/users", new { name = "Aynı", email = AppFixture.AdminEmail, role = "Editor", password = AppFixture.Password })).JsonAsync(HttpStatusCode.BadRequest);
        var weak = await app.Admin.PostAsync("/api/users", new { name = "Kısa", email = "kisa@example.com", role = "Editor", password = "123" });
        Assert.Equal(["Password"], (await weak.JsonAsync(HttpStatusCode.BadRequest)).ErrorFields());

        // Son yönetici kendi yetkisini düşüremez
        var demote = await app.Admin.PutAsync($"/api/users/{id}", new { id, name = "Test Yönetici", email = AppFixture.AdminEmail, role = "Viewer", isActive = true });
        Assert.False(demote.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Kapatilan_hesap_giremez()
    {
        var user = new { name = "Kapalı", email = "kapali@example.com", role = "Viewer", password = AppFixture.Password };
        var id = await app.Admin.CreateAsync("/api/users", user);
        await (await app.Admin.PutAsync($"/api/users/{id}", new { user.name, user.email, user.role, isActive = false })).JsonAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await app.NewClient().PostAsync("/api/auth/login", new { user.email, user.password })).StatusCode);
    }

    [Fact]
    public async Task Kurulum_yanlis_anahtari_kabul_etmez()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var setup = scope.ServiceProvider.GetRequiredService<ISetupService>();
        await Assert.ThrowsAnyAsync<AppException>(() => setup.CompleteAsync(new SetupRequest
        {
            Key = "yanlis-anahtar-yanlis", Name = "Saldırgan", Email = "x@example.com", Password = AppFixture.Password, PasswordAgain = AppFixture.Password,
        }, Ct));
    }

    [Fact]
    public async Task Guvenlik_basliklari_ve_cerez_ayarlari_dogrudur()
    {
        var page = await app.Visitor.GetAsync("/", Ct);
        Assert.Contains("default-src", page.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", page.Headers.GetValues("X-Content-Type-Options").Single());

        await app.Admin.CreateAsync("/api/users", new { name = "Çerez", email = "cerez@example.com", role = "Viewer", password = AppFixture.Password });
        var code = Totp.Now(await app.EnrolAsync("cerez@example.com"));
        var login = await app.NewClient().PostAsync("/api/auth/login", new { email = "cerez@example.com", password = AppFixture.Password, code });
        var cookie = login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("ModernCV.Auth", StringComparison.Ordinal)).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=lax", cookie);
    }
}
