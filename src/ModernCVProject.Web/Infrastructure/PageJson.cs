using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace ModernCVProject.Web.Infrastructure;

/// <summary>Sayfaya gömülen JSON.</summary>
internal static class PageJson
{
    /// <summary>Türkçe ve Arapça harfler okunur kalsın diye yalnızca HTML için riskli karakterler kaçırılır.</summary>
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);
}
