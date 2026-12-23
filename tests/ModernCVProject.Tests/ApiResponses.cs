using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ModernCVProject.Tests;

internal static class ApiResponses
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.True(expected == response.StatusCode, $"Beklenen {expected}, gelen {response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    public static async Task<JsonElement> GetJsonAsync(this HttpClient client, string url) =>
        await (await client.GetAsync(url, Ct)).JsonAsync();

    public static Task<HttpResponseMessage> PostAsync(this HttpClient client, string url, object body) => client.PostAsJsonAsync(url, body, Ct);

    public static Task<HttpResponseMessage> PutAsync(this HttpClient client, string url, object body) => client.PutAsJsonAsync(url, body, Ct);

    public static async Task<int> CreateAsync(this HttpClient client, string url, object body) =>
        (await (await client.PostAsync(url, body)).JsonAsync(HttpStatusCode.Created)).GetProperty("id").GetInt32();

    public static string[] ErrorFields(this JsonElement problem) =>
        [.. problem.GetProperty("errors").EnumerateObject().Select(e => e.Name).Order(StringComparer.Ordinal)];
}
