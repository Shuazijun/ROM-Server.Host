using System.Security.Cryptography;
using System.Text;

namespace ROMServer.Host;

internal static class AuthPhraseHelper
{
    public const int MinLength = 8;
    public const int GeneratedLength = 16;
    private const string Alphanumeric = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";

    public static bool IsValid(string? phrase) =>
        !string.IsNullOrEmpty(phrase) && phrase.Length >= MinLength;

    public static string Generate()
    {
        Span<char> buffer = stackalloc char[GeneratedLength];
        Span<byte> random = stackalloc byte[GeneratedLength];
        RandomNumberGenerator.Fill(random);

        for (var i = 0; i < GeneratedLength; i++)
            buffer[i] = Alphanumeric[random[i] % Alphanumeric.Length];

        return new string(buffer);
    }
}
