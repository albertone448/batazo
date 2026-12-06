using System.Globalization;
using System.Security.Cryptography;

namespace Batazo.Domain.Pools;

public static class InviteCodeGenerator
{
    public const int Length = 8;

    public static string Generate()
    {
        var number = RandomNumberGenerator.GetInt32(0, 100_000_000);
        return number.ToString("D8", CultureInfo.InvariantCulture);
    }

    public static bool IsValid(string? code)
    {
        if (string.IsNullOrEmpty(code) || code.Length != Length)
        {
            return false;
        }

        foreach (var ch in code)
        {
            if (ch is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }
}
