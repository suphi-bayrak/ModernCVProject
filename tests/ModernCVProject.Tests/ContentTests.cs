using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace ModernCVProject.Tests;

public sealed class ContentTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object Project(string name, string status = "Published", string? url = null, string? end = null) => new
    {
        nameTr = name, summaryTr = "Kısa açıklama", category = "Personal", status, startDate = "2024-05-17", endDate = end, url,
        technologies = new[] { "C#", " Blazor " }, highlightsTr = new[] { "Birinci", "İkinci" }, metricsTr = new[] { "10+ | kullanıcı" },
    };

    [Fact]
    public async Task Proje_eklenir_okunur_guncellenir_silinir_ve_geri_alinir()
    {
        var id = await app.Editor.CreateAsync("/api/projects", Project("Döngü projesi"));
        var created = await app.Editor.GetJsonAsync($"/api/projects/{id}");
        Assert.Equal("2024-05-01", created.GetProperty("startDate").GetString()); // yalnızca ay saklanır
        Assert.Equal(["C#", "Blazor"], created.GetProperty("technologies").EnumerateArray().Select(x => x.GetString()!));
        Assert.Contains("Döngü projesi", await SiteAsync());

        await (await app.Editor.PutAsync($"/api/projects/{id}", Project("Yeni ad", "Draft"))).JsonAsync();
        var updated = await app.Editor.GetJsonAsync($"/api/projects/{id}");
        Assert.Equal("Yeni ad", updated.GetProperty("nameTr").GetString());
        Assert.Equal(2, updated.GetProperty("highlightsTr").GetArrayLength()); // eski satırlar çoğalmaz
        Assert.DoesNotContain("Yeni ad", await SiteAsync()); // taslak sitede görünmez

        Assert.Equal(HttpStatusCode.NoContent, (await app.Editor.DeleteAsync($"/api/projects/{id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Editor.GetAsync($"/api/projects/{id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await app.Editor.PostAsync($"/api/projects/{id}/restore", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await app.Editor.GetAsync($"/api/projects/{id}", Ct)).StatusCode);
        await app.Editor.DeleteAsync($"/api/projects/{id}", Ct);
    }

    [Fact]
    public async Task Diger_icerik_turleri_de_eklenir_guncellenir_ve_silinir()
    {
        (string Url, object Body)[] kinds =
        [
            ("/api/experiences", new { titleTr = "Geliştirici", companyTr = "Deneme", descriptionTr = "Açıklama", startDate = "2020-01-01" }),
            ("/api/skill-groups", new { nameTr = "Grup", skills = new[] { "Bir", "İki" }, level = "Familiar" }),
            ("/api/educations", new { nameTr = "Kurs", type = "Certificate", year = 2020 }),
        ];
        foreach (var (url, body) in kinds)
        {
            var id = await app.Editor.CreateAsync(url, body);
            await (await app.Editor.PutAsync($"{url}/{id}", body)).JsonAsync();
            Assert.Equal(HttpStatusCode.NoContent, (await app.Editor.DeleteAsync($"{url}/{id}", Ct)).StatusCode);
        }
    }

    [Fact]
    public async Task Gecersiz_proje_alan_alan_hata_doner()
    {
        var response = await app.Editor.PostAsync("/api/projects", new { nameTr = " ", url = "javascript:alert(1)", metricsTr = new[] { "eksik" }, sortOrder = 0 });
        var problem = await response.JsonAsync(HttpStatusCode.BadRequest);
        Assert.Subset(problem.ErrorFields().ToHashSet(), new HashSet<string> { "NameTr", "SummaryTr", "StartDate", "Url", "SortOrder" });

        var dates = await (await app.Editor.PostAsync("/api/projects", Project("Ters", end: "2023-01-01"))).JsonAsync(HttpStatusCode.BadRequest);
        Assert.Equal(["EndDate"], dates.ErrorFields());
    }

    [Fact]
    public async Task Bozuk_istek_ayrintisiz_400_doner()
    {
        var response = await app.Editor.PostAsync("/api/projects", new { nameTr = "x", status = "BöyleBirDurumYok" });
        Assert.DoesNotContain("Exception", (await response.JsonAsync(HttpStatusCode.BadRequest)).ToString());
    }

    [Theory]
    [InlineData("şişe")]
    [InlineData("ŞİŞE")]
    [InlineData("ığdır")]
    public async Task Arama_turkce_buyuk_kucuk_harfe_duyarsizdir(string text)
    {
        var id = await app.Editor.CreateAsync("/api/projects", Project("Iğdır Şişe", "Draft"));
        var found = await app.Editor.GetJsonAsync($"/api/projects?search={Uri.EscapeDataString(text)}");
        Assert.Contains(found.GetProperty("items").EnumerateArray(), x => x.GetProperty("id").GetInt32() == id);
        await app.Editor.DeleteAsync($"/api/projects/{id}", Ct);
    }

    [Fact]
    public async Task Butun_siralama_suzme_ve_sayfalama_secenekleri_calisir()
    {
        (string Url, string[] Sorts, string Filter)[] lists =
        [
            ("/api/projects", ["order", "name", "group", "date", "status"], "status=Published&group=Corporate"),
            ("/api/experiences", ["title", "company", "place", "date", "status"], "status=Published"),
            ("/api/skill-groups", ["order", "name", "skills", "group"], "group=Expert"),
            ("/api/educations", ["name", "group", "organization", "year", "status"], "status=Published&group=Certificate"),
            ("/api/messages", ["name", "subject", "date", "status"], "status=New"),
            ("/api/users", ["name", "email", "group", "date", "status"], "group=Admin"),
        ];
        foreach (var (url, sorts, filter) in lists)
        {
            foreach (var sort in sorts)
                foreach (var desc in new[] { "true", "false" })
                    await app.Admin.GetJsonAsync($"{url}?sort={sort}&desc={desc}&page=2&pageSize=2&search=a");
            var all = (await app.Admin.GetJsonAsync(url)).GetProperty("total").GetInt32();
            Assert.InRange((await app.Admin.GetJsonAsync($"{url}?{filter}")).GetProperty("total").GetInt32(), 0, all);
        }
        var last = await app.Admin.GetJsonAsync("/api/projects?page=999&pageSize=100000");
        Assert.Equal(1, last.GetProperty("page").GetInt32());
        Assert.InRange(last.GetProperty("pageSize").GetInt32(), 1, 100);
    }

    [Fact]
    public async Task Ilk_icerik_yuklenmis_ve_sayfalar_iki_dilde_acilir()
    {
        var site = await app.Visitor.GetJsonAsync("/api/site");
        Assert.NotEqual(0, site.GetProperty("projects").GetArrayLength());
        Assert.NotEqual(0, site.GetProperty("experiences").GetArrayLength());
        foreach (var url in new[] { "/", "/en", "/index.html", "/en/index.html", "/gizlilik", "/en/privacy", "/robots.txt", "/sitemap.xml" })
            Assert.Equal(HttpStatusCode.OK, (await app.Visitor.GetAsync(url, Ct)).StatusCode);
        Assert.Contains("<html lang=\"en\"", await app.Visitor.GetStringAsync("/en", Ct));
    }

    [Fact]
    public async Task Aydinlatma_metni_formdan_acilir_ve_e_posta_ayarina_uyar()
    {
        Assert.Contains("href=\"/gizlilik\"", await SiteAsync());
        Assert.Contains("href=\"/en/privacy\"", await app.Visitor.GetStringAsync("/en", Ct));
        Assert.Contains("<html lang=\"en\"", await app.Visitor.GetStringAsync("/en/privacy", Ct));

        var page = await app.Visitor.GetAsync("/gizlilik", Ct);
        Assert.False(page.Headers.Contains("Set-Cookie")); // metin "çerez yerleştirmez" diyor
        Assert.False((await app.Visitor.GetAsync("/", Ct)).Headers.Contains("Set-Cookie"));
        Assert.DoesNotContain("yurt dışı", WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync(Ct))); // testte SMTP yok

        Assert.Contains("mailto:iletisim@suphibayrak.com", await app.Visitor.GetStringAsync("/en/privacy", Ct));

        await using var gmail = app.WithWebHostBuilder(b => b.UseSetting("Smtp:Host", "smtp.gmail.com").UseSetting("Smtp:User", "a@example.com"));
        var client = gmail.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Contains("yurt dışına aktarılır", WebUtility.HtmlDecode(await client.GetStringAsync("/gizlilik", Ct)));
    }

    [Fact]
    public async Task Icerikteki_html_sitede_calismaz()
    {
        var id = await app.Editor.CreateAsync("/api/projects", Project("<script>alert(1)</script>"));
        var html = await app.Visitor.GetStringAsync("/", Ct);
        Assert.DoesNotContain("<script>alert(1)", html);
        await app.Editor.DeleteAsync($"/api/projects/{id}", Ct);
    }

    private async Task<string> SiteAsync() => WebUtility.HtmlDecode(await app.Visitor.GetStringAsync("/", Ct));
}
