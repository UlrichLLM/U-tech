using Shouldly;
using UTech.Domain.Identity;

namespace UTech.Domain.Tests.Identity;

public sealed class UserTests
{
    private static readonly DateTime CreatedAtUtc =
        new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ValidOwner_ReturnsNormalizedOwner()
    {
        var result = User.Create(
            "  owner  ",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            CreatedAtUtc);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Username.ShouldBe("owner");
        result.Value.Role.ShouldBe(Role.Owner);
        result.Value.IsActive.ShouldBeTrue();
    }

    [Theory]
    [InlineData("", "Propriétaire")]
    [InlineData("owner", " ")]
    public void Create_RequiredIdentityFieldMissing_ReturnsValidationError(
        string username,
        string displayName)
    {
        var result = User.Create(
            username,
            displayName,
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            CreatedAtUtc);

        result.IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Create_InvalidRole_ReturnsValidationError()
    {
        var result = User.Create(
            "owner",
            "Propriétaire",
            (Role)99,
            new PasswordHash("hash", "salt", 600_000),
            CreatedAtUtc);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Identity.InvalidRole");
    }

    [Fact]
    public void Create_NonUtcTimestamp_Throws()
    {
        Should.Throw<ArgumentException>(() => User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            DateTime.SpecifyKind(CreatedAtUtc, DateTimeKind.Local)));
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(10, 5)]
    [InlineData(15, 15)]
    [InlineData(20, 15)]
    public void RecordFailedSignIn_BR62_LocksForIncreasingDurations(
        int failures,
        int expectedMinutes)
    {
        var user = CreateUser();

        for (var failure = 0; failure < failures; failure++)
        {
            user.RecordFailedSignIn(CreatedAtUtc);
        }

        user.LockedUntilUtc.ShouldBe(CreatedAtUtc.AddMinutes(expectedMinutes));
        user.FailedAttempts.ShouldBe(failures);
    }

    [Fact]
    public void RecordSuccessfulSignIn_ClearsFailureLockout()
    {
        var user = CreateUser();
        for (var failure = 0; failure < 5; failure++)
        {
            user.RecordFailedSignIn(CreatedAtUtc);
        }

        user.RecordSuccessfulSignIn();

        user.FailedAttempts.ShouldBe(0);
        user.LockedUntilUtc.ShouldBeNull();
    }

    [Fact]
    public void ResetPassword_BR61_RequiresChangeAndClearsLockout()
    {
        var user = CreateUser();
        for (var failure = 0; failure < 5; failure++)
        {
            user.RecordFailedSignIn(CreatedAtUtc);
        }

        user.ResetPassword(new PasswordHash("temporary-hash", "temporary-salt", 600_000));

        user.MustChangePassword.ShouldBeTrue();
        user.PasswordHash.Hash.ShouldBe("temporary-hash");
        user.FailedAttempts.ShouldBe(0);
        user.LockedUntilUtc.ShouldBeNull();
    }

    [Fact]
    public void CompletePasswordChange_ClearsRequiredChangeFlag()
    {
        var user = CreateUser();
        user.ResetPassword(new PasswordHash("temporary-hash", "temporary-salt", 600_000));

        user.CompletePasswordChange(new PasswordHash("new-hash", "new-salt", 600_000));

        user.MustChangePassword.ShouldBeFalse();
        user.PasswordHash.Hash.ShouldBe("new-hash");
    }

    [Fact]
    public void ChangeRole_ValidRole_UpdatesRole()
    {
        var user = CreateUser();

        user.ChangeRole(Role.Seller);

        user.Role.ShouldBe(Role.Seller);
    }

    [Fact]
    public void ChangeRole_InvalidRole_Throws()
    {
        var user = CreateUser();

        Should.Throw<ArgumentOutOfRangeException>(() => user.ChangeRole((Role)99));
    }

    [Fact]
    public void Deactivate_DisablesAccount()
    {
        var user = CreateUser();

        user.Deactivate();

        user.IsActive.ShouldBeFalse();
    }

    private static User CreateUser() =>
        User.Create(
            "owner",
            "Propriétaire",
            Role.Owner,
            new PasswordHash("hash", "salt", 600_000),
            CreatedAtUtc).Value;
}
