using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Cash;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfCashRemittanceStore(UTechDbContext context) : ICashRemittanceStore
{
    public async Task<IReadOnlyList<PendingCashRemittance>> GetPendingAsync(
        CancellationToken cancellationToken) =>
        await context.CashRemittances.AsNoTracking()
            .Where(remittance => remittance.ConfirmedAtUtc == null)
            .Join(
                context.CashSessions.AsNoTracking(),
                remittance => remittance.CashSessionId,
                session => session.Id,
                (remittance, session) => new { Remittance = remittance, Session = session })
            .OrderBy(item => item.Session.BusinessDate)
            .ThenBy(item => item.Remittance.Id)
            .Select(item => new PendingCashRemittance(
                item.Remittance.Id,
                item.Session.Id,
                item.Session.BusinessDate,
                item.Remittance.AmountAr))
            .ToArrayAsync(cancellationToken);

    public async Task<CashRemittanceConfirmationOutcome> ConfirmReceivedAsync(
        long remittanceId,
        long ownerId,
        DateTime confirmedAtUtc,
        CancellationToken cancellationToken)
    {
        await SqliteWriteGate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var remittance = await context.CashRemittances.SingleOrDefaultAsync(
                item => item.Id == remittanceId,
                cancellationToken);
            if (remittance is null)
            {
                return CashRemittanceConfirmationOutcome.NotFound;
            }

            if (remittance.ConfirmedAtUtc is not null)
            {
                return CashRemittanceConfirmationOutcome.AlreadyConfirmed;
            }

            remittance.ConfirmedByUserId = ownerId;
            remittance.ConfirmedAtUtc = confirmedAtUtc;
            context.AuditLogs.Add(new AuditLog
            {
                AtUtc = confirmedAtUtc,
                UserId = ownerId,
                Action = "CashRemittanceConfirmed",
                EntityType = "CashRemittance",
                EntityId = remittance.Id,
                DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    remittance.CashSessionId,
                    remittance.AmountAr
                })
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return CashRemittanceConfirmationOutcome.Succeeded;
        }
        catch
        {
            context.ChangeTracker.Clear();
            throw;
        }
        finally
        {
            SqliteWriteGate.Semaphore.Release();
        }
    }
}
