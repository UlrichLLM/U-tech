using System.Security.Cryptography;
using UTech.Application.Security;
using UTech.Domain.Identity;

namespace UTech.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int IterationCount = 600_000;
    private const int SaltLength = 16;
    private const int HashLength = 32;

    public PasswordHash Hash(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            IterationCount,
            HashAlgorithmName.SHA256,
            HashLength);

        return new PasswordHash(
            Convert.ToBase64String(hash),
            Convert.ToBase64String(salt),
            IterationCount);
    }

    public bool Verify(string password, PasswordHash hash)
    {
        ArgumentNullException.ThrowIfNull(hash);

        if (hash.Iterations < IterationCount)
        {
            return false;
        }

        var salt = Convert.FromBase64String(hash.Salt);
        var expectedHash = Convert.FromBase64String(hash.Hash);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            hash.Iterations,
            HashAlgorithmName.SHA256,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
