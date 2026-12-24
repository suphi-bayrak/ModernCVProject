using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ModernCVProject.Tests;

public sealed class PublicSchemeTests(AppFixture app)
{
    /// <summary>Barındırmada TLS önde biter: uygulamaya http gelir, X-Forwarded-Proto gelmeyebilir.</summary>
    [Theory]
    [InlineData("suphibayrak.com", "https")]
    [InlineData("www.suphibayrak.com", "https")]
    [InlineData("localhost", "http")]
    public async Task Yonlendirme_sitenin_adresinde_https_yerelde_http_kalir(string host, string scheme)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"http://{host}"), AllowAutoRedirect = false });

        var response = await client.GetAsync(AppFixture.PanelPath + "/genel", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith($"{scheme}://{host}{AppFixture.PanelPath}/giris", response.Headers.Location!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Site_yonlendirme_dongusune_girmeden_acilir()
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://suphibayrak.com"), AllowAutoRedirect = false });

        var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
    }
}
