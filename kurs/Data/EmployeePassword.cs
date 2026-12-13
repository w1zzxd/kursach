using System.Buffers;
using System.Security.Cryptography;

namespace Kurs.Cafe.Data;

internal static class EmployeePassword
{
    private const int Iterations = 600_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToHexString(salt)}:{Convert.ToHexString(hash)}";
    }

    public static bool Verify(string password, string storedHash)
    {
        if (storedHash.Length != 97 || storedHash[32] != ':')
            return false;

        Span<byte> salt = stackalloc byte[16];
        Span<byte> expected = stackalloc byte[32];
        if (Convert.FromHexString(storedHash.AsSpan(0, 32), salt, out _, out _) != OperationStatus.Done
            || Convert.FromHexString(storedHash.AsSpan(33), expected, out _, out _) != OperationStatus.Done)
            return false;

        Span<byte> actual = stackalloc byte[32];
        Rfc2898DeriveBytes.Pbkdf2(password.AsSpan(), salt, actual, Iterations, HashAlgorithmName.SHA256);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
