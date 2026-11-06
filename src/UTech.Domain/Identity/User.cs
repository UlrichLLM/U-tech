using UTech.Domain.Common;

namespace UTech.Domain.Identity;

public sealed class User : Entity
{
    private static readonly int[] LockoutDurationsMinutes = [1, 5, 15];

    private User()
    {
        Username = string.Empty;
        DisplayName = string.Empty;
    }

    private User(
        string username,
        string displayName,
        Role role,
        PasswordHash passwordHash,
        DateTime createdAtUtc)
    {
        Username = username;
        DisplayName = displayName;
        Role = role;
        PasswordHash = passwordHash;
        CreatedAtUtc = createdAtUtc;
        IsActive = true;
    }

    public string Username { get; private set; }

    public string DisplayName { get; private set; }

    public Role Role { get; private set; }

    public PasswordHash PasswordHash { get; private set; } = new(string.Empty, string.Empty, 0);

    public bool IsActive { get; private set; }

    public int FailedAttempts { get; private set; }

    public DateTime? LockedUntilUtc { get; private set; }

    public bool MustChangePassword { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public static Result<User> Create(
        string username,
        string displayName,
        Role role,
        PasswordHash passwordHash,
        DateTime createdAtUtc)
    {
        var normalizedUsername = username.Trim();
        var normalizedDisplayName = displayName.Trim();
        if (normalizedUsername.Length is 0 or > 40 || normalizedDisplayName.Length is 0 or > 80)
        {
            return Result<User>.Failure(new Error(
                "Identity.InvalidUser",
                "Le nom d'utilisateur et le nom affiché sont obligatoires et limités en longueur."));
        }

        if (!Enum.IsDefined(role))
        {
            return Result<User>.Failure(new Error("Identity.InvalidRole", "Le rôle est invalide."));
        }

        ArgumentNullException.ThrowIfNull(passwordHash);
        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The creation time must be UTC.", nameof(createdAtUtc));
        }

        return Result<User>.Success(new User(
            normalizedUsername,
            normalizedDisplayName,
            role,
            passwordHash,
            createdAtUtc));
    }

    public bool IsLocked(DateTime utcNow) =>
        LockedUntilUtc is not null && LockedUntilUtc > utcNow;

    public void RecordFailedSignIn(DateTime utcNow)
    {
        FailedAttempts++;
        if (FailedAttempts % 5 == 0)
        {
            var durationIndex = Math.Min((FailedAttempts / 5) - 1, LockoutDurationsMinutes.Length - 1);
            LockedUntilUtc = utcNow.AddMinutes(LockoutDurationsMinutes[durationIndex]);
        }
    }

    public void RecordSuccessfulSignIn()
    {
        FailedAttempts = 0;
        LockedUntilUtc = null;
    }

    public void Deactivate() => IsActive = false;

    public void ChangeRole(Role role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        Role = role;
    }

    public void ResetPassword(PasswordHash passwordHash)
    {
        ArgumentNullException.ThrowIfNull(passwordHash);
        PasswordHash = passwordHash;
        MustChangePassword = true;
        RecordSuccessfulSignIn();
    }

    public void CompletePasswordChange(PasswordHash passwordHash)
    {
        ArgumentNullException.ThrowIfNull(passwordHash);
        PasswordHash = passwordHash;
        MustChangePassword = false;
        RecordSuccessfulSignIn();
    }
}
