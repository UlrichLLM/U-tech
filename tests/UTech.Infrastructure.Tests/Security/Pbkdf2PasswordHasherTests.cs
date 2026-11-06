using Shouldly;
using UTech.Infrastructure.Security;

namespace UTech.Infrastructure.Tests.Security;

public sealed class Pbkdf2PasswordHasherTests
{
    [Fact]
    public void Hash_WhenCalled_UsesRandomSaltAndAtLeastSixHundredThousandIterations()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var first = hasher.Hash("fake-password-123");
        var second = hasher.Hash("fake-password-123");

        Convert.FromBase64String(first.Salt).Length.ShouldBe(16);
        first.Iterations.ShouldBeGreaterThanOrEqualTo(600_000);
        first.Hash.ShouldNotBe(second.Hash);
        first.Salt.ShouldNotBe(second.Salt);
    }

    [Fact]
    public void Verify_WhenPasswordMatches_ReturnsTrue()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("fake-password-123");

        hasher.Verify("fake-password-123", hash).ShouldBeTrue();
    }

    [Fact]
    public void Verify_WhenPasswordDoesNotMatch_ReturnsFalse()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("fake-password-123");

        hasher.Verify("wrong-password-456", hash).ShouldBeFalse();
    }
}
