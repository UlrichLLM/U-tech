using UTech.Application.Abstractions;
using UTech.Application.Security;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Identity;

public sealed class SetupOwnerHandler(
    IIdentityStore identityStore,
    IPasswordHasher passwordHasher,
    IBusinessClock businessClock)
{
    public async Task<Result> ExecuteAsync(
        SetupOwnerCommand command,
        CancellationToken cancellationToken)
    {
        if (await identityStore.HasUsersAsync(cancellationToken))
        {
            return Result.Failure(new Error(
                "Setup.AlreadyCompleted",
                "La configuration initiale a déjà été effectuée."));
        }

        var shopName = command.ShopName.Trim();
        if (shopName.Length is 0 or > 120)
        {
            return Result.Failure(new Error(
                "Setup.InvalidShopName",
                "Le nom de la boutique est obligatoire et limité à 120 caractères."));
        }

        if (command.Password.Length < 8)
        {
            return Result.Failure(new Error(
                "Auth.PasswordTooShort",
                "Le mot de passe doit contenir au moins 8 caractères."));
        }

        if (!string.Equals(command.Password, command.PasswordConfirmation, StringComparison.Ordinal))
        {
            return Result.Failure(new Error(
                "Setup.PasswordMismatch",
                "Les mots de passe ne correspondent pas."));
        }

        if (HasOverlongValue(command.Address, 240)
            || HasOverlongValue(command.Phone, 40)
            || HasOverlongValue(command.Nif, 40)
            || HasOverlongValue(command.Stat, 40))
        {
            return Result.Failure(new Error(
                "Setup.InvalidShopDetails",
                "Une information de la boutique dépasse la longueur autorisée."));
        }

        var passwordHash = passwordHasher.Hash(command.Password);
        var userResult = User.Create(
            command.Username,
            command.DisplayName,
            Role.Owner,
            passwordHash,
            businessClock.UtcNow);
        if (!userResult.IsSuccess)
        {
            return Result.Failure(userResult.Error);
        }

        var profile = new ShopProfile(
            shopName,
            NormalizeOptional(command.Address),
            NormalizeOptional(command.Phone),
            NormalizeOptional(command.Nif),
            NormalizeOptional(command.Stat));
        var created = await identityStore.CreateInitialOwnerAsync(
            userResult.Value,
            profile,
            cancellationToken);

        return created
            ? Result.Success()
            : Result.Failure(new Error("Setup.AlreadyCompleted", "La configuration initiale a déjà été effectuée."));
    }

    private static bool HasOverlongValue(string? value, int maximumLength) =>
        value?.Length > maximumLength;

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }
}
