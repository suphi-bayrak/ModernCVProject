using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;

namespace ModernCVProject.Tests;

/// <summary>Telefondaki doğrulama uygulamasının yaptığı hesap (RFC 6238).</summary>
internal static class Totp
{
    private const string Base32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Now(string key)
    {
        var secret = new List<byte>();
        var (buffer, bits) = (0, 0);
        foreach (var c in key.ToUpperInvariant())
        {
            buffer = (buffer << 5 | Base32.IndexOf(c, StringComparison.Ordinal)) & 0xFFFF;
            bits += 5;
            if (bits < 8) continue;
            bits -= 8;
            secret.Add((byte)(buffer >> bits));
        }
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
#pragma warning disable CA5350 // Doğrulama uygulamalarının standardı SHA-1
        var hash = HMACSHA1.HashData([.. secret], counter);
#pragma warning restore CA5350
        var number = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(hash[^1] & 0xF)) & int.MaxValue;
        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }
}
