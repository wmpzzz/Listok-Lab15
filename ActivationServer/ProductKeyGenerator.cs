using System.Security.Cryptography;

namespace ActivationServer;

internal static class ProductKeyGenerator
{
    internal static string Generate()
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var key = RandomNumberGenerator.GetString(alphabet, 12);
        return $"{key[..4]}-{key[4..8]}-{key[8..]}";
    }
}
