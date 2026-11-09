using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Identity;
using UTech.Domain.Identity;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfIdentityStore(UTechDbContext context) : IIdentityStore
{
    public Task<bool> HasUsersAsync(CancellationToken cancellationToken) =>
        context.Users.AsNoTracking().AnyAsync(cancellationToken);

    public Task<string?> GetShopNameAsync(CancellationToken cancellationToken) =>
        context.ShopSettings
            .AsNoTracking()
            .Where(settings => settings.Id == 1)
            .Select(settings => settings.ShopName)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken) =>
        context.Users.SingleOrDefaultAsync(
            user => user.Username == username,
            cancellationToken);

    public async Task<bool> CreateInitialOwnerAsync(
        User owner,
        ShopProfile shopProfile,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.Users.AnyAsync(cancellationToken))
        {
            return false;
        }

        var settings = await context.ShopSettings.SingleAsync(
            shopSettings => shopSettings.Id == 1,
            cancellationToken);
        settings.ShopName = shopProfile.ShopName;
        settings.Address = shopProfile.Address;
        settings.Phone = shopProfile.Phone;
        settings.Nif = shopProfile.Nif;
        settings.Stat = shopProfile.Stat;
        context.Users.Add(owner);
        await context.SaveChangesAsync(cancellationToken);
        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = owner.CreatedAtUtc,
            UserId = owner.Id,
            Action = "UserCreated",
            EntityType = "User",
            EntityId = owner.Id
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task RecordSignInAttemptAsync(
        User? user,
        bool succeeded,
        DateTime atUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (user is not null && context.Entry(user).State == EntityState.Detached)
        {
            context.Users.Update(user);
        }

        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = atUtc,
            UserId = user?.Id,
            Action = succeeded ? "SignInSucceeded" : "SignInFailed",
            EntityType = "User",
            EntityId = user?.Id
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserSummary>> ListUsersAsync(CancellationToken cancellationToken) =>
        await context.Users
            .AsNoTracking()
            .OrderBy(user => user.Username)
            .Select(user => new UserSummary(
                user.Id,
                user.Username,
                user.DisplayName,
                user.Role,
                user.IsActive,
                user.MustChangePassword))
            .ToListAsync(cancellationToken);

    public async Task<UserChangeOutcome> CreateUserAsync(
        User user,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.Users.AnyAsync(
                existing => existing.Username == user.Username,
                cancellationToken))
        {
            return UserChangeOutcome.UsernameAlreadyExists;
        }

        context.Users.Add(user);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            context.Entry(user).State = EntityState.Detached;
            return UserChangeOutcome.UsernameAlreadyExists;
        }

        context.AuditLogs.Add(CreateAuditLog(
            user.CreatedAtUtc,
            actorUserId,
            "UserCreated",
            user.Id));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return UserChangeOutcome.Succeeded;
    }

    public Task<UserChangeOutcome> DeactivateUserAsync(
        long userId,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        UpdateUserAsync(
            userId,
            actorUserId,
            atUtc,
            "UserDeactivated",
            user => user.Role == Role.Owner && user.IsActive,
            user =>
            {
                user.Deactivate();
                return UserChangeOutcome.Succeeded;
            },
            cancellationToken);

    public Task<UserChangeOutcome> ChangeUserRoleAsync(
        long userId,
        Role role,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        UpdateUserAsync(
            userId,
            actorUserId,
            atUtc,
            "UserRoleChanged",
            user => user.Role == Role.Owner && user.IsActive && role != Role.Owner,
            user =>
            {
                user.ChangeRole(role);
                return UserChangeOutcome.Succeeded;
            },
            cancellationToken);

    public Task<UserChangeOutcome> ResetUserPasswordAsync(
        long userId,
        PasswordHash passwordHash,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        UpdateUserAsync(
            userId,
            actorUserId,
            atUtc,
            "UserPasswordReset",
            _ => false,
            user =>
            {
                user.ResetPassword(passwordHash);
                return UserChangeOutcome.Succeeded;
            },
            cancellationToken);

    public Task<UserChangeOutcome> CompletePasswordChangeAsync(
        long userId,
        PasswordHash passwordHash,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        UpdateUserAsync(
            userId,
            userId,
            atUtc,
            "UserPasswordChanged",
            _ => false,
            user =>
            {
                if (!user.IsActive)
                {
                    return UserChangeOutcome.Inactive;
                }

                if (!user.MustChangePassword)
                {
                    return UserChangeOutcome.PasswordChangeNotRequired;
                }

                user.CompletePasswordChange(passwordHash);
                return UserChangeOutcome.Succeeded;
            },
            cancellationToken);

    private async Task<UserChangeOutcome> UpdateUserAsync(
        long userId,
        long actorUserId,
        DateTime atUtc,
        string action,
        Func<User, bool> wouldRemoveActiveOwner,
        Func<User, UserChangeOutcome> update,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var user = await context.Users.SingleOrDefaultAsync(
            existing => existing.Id == userId,
            cancellationToken);
        if (user is null)
        {
            return UserChangeOutcome.NotFound;
        }

        if (wouldRemoveActiveOwner(user)
            && !await context.Users.AnyAsync(
                existing => existing.Id != userId
                    && existing.Role == Role.Owner
                    && existing.IsActive,
                cancellationToken))
        {
            return UserChangeOutcome.LastActiveOwner;
        }

        var outcome = update(user);
        if (outcome != UserChangeOutcome.Succeeded)
        {
            return outcome;
        }

        context.AuditLogs.Add(CreateAuditLog(atUtc, actorUserId, action, userId));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return UserChangeOutcome.Succeeded;
    }

    private static AuditLog CreateAuditLog(
        DateTime atUtc,
        long actorUserId,
        string action,
        long entityId) =>
        new()
        {
            AtUtc = atUtc,
            UserId = actorUserId,
            Action = action,
            EntityType = "User",
            EntityId = entityId
        };

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: 19,
            SqliteExtendedErrorCode: 2067
        };
}
