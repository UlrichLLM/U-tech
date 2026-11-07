using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Domain.Cash;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfCashSessionStore(UTechDbContext context) : ICashSessionStore
{
    public async Task<CashSessionStatus> GetSessionStatusAsync(
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        var session = await context.CashSessions.AsNoTracking()
            .Where(item => item.Status == "Open")
            .Select(item => new
            {
                item.Id,
                item.BusinessDate,
                item.OpenedAtUtc,
                item.OpeningFloatAr
            })
            .SingleOrDefaultAsync(cancellationToken);
        return new CashSessionStatus(
            session?.Id,
            session?.BusinessDate == businessDate,
            session is not null && session.BusinessDate < businessDate,
            session?.OpenedAtUtc,
            session?.OpeningFloatAr,
            session?.BusinessDate);
    }

    public async Task<CashJournalSummary?> GetCurrentJournalAsync(
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        var session = await context.CashSessions.AsNoTracking()
            .Where(item => item.Status == "Open" && item.BusinessDate == businessDate)
            .Select(item => new { item.Id, item.OpeningFloatAr })
            .SingleOrDefaultAsync(cancellationToken);
        if (session is null)
        {
            return null;
        }

        var sales = await context.Sales.AsNoTracking()
            .Where(item => item.CashSessionId == session.Id)
            .OrderBy(item => item.CreatedAtUtc)
            .ThenBy(item => item.Id)
            .Select(item => new
            {
                item.Id,
                item.TicketNumber,
                item.CreatedAtUtc,
                item.TotalAr,
                IsCancelled = item.Status == "Cancelled"
            })
            .ToArrayAsync(cancellationToken);
        var saleIds = sales.Select(item => item.Id).ToArray();
        var payments = saleIds.Length == 0
            ? []
            : await context.Payments.AsNoTracking()
                .Where(payment => saleIds.Contains(payment.SaleId))
                .Join(
                    context.PaymentMethods.AsNoTracking(),
                    payment => payment.PaymentMethodId,
                    method => method.Id,
                    (payment, method) => new
                    {
                        payment.SaleId,
                        Payment = new CashDuePayment(
                            method.Name,
                            method.IsCash,
                            payment.AmountAr)
                    })
                .ToArrayAsync(cancellationToken);
        var paymentsBySale = payments
            .GroupBy(item => item.SaleId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<CashDuePayment>)group.Select(item => item.Payment).ToArray());
        var movements = await context.CashMovements.AsNoTracking()
            .Where(item => item.CashSessionId == session.Id)
            .Select(item => item.AmountAr)
            .ToArrayAsync(cancellationToken);
        var journalSales = sales.Select(sale => new CashJournalSaleInput(
            sale.TicketNumber,
            sale.CreatedAtUtc,
            sale.TotalAr,
            sale.IsCancelled,
            paymentsBySale.GetValueOrDefault(sale.Id, []),
            sale.Id)).ToArray();

        return CashDueCalculator.CalculateJournal(
            session.OpeningFloatAr,
            journalSales,
            movements);
    }

    public async Task<CashSessionCloseSnapshot?> GetCloseSnapshotAsync(
        CancellationToken cancellationToken)
    {
        var session = await context.CashSessions.AsNoTracking()
            .Where(item => item.Status == "Open")
            .Select(item => new { item.Id, item.OpeningFloatAr })
            .SingleOrDefaultAsync(cancellationToken);
        return session is null
            ? null
            : await LoadCloseSnapshotAsync(session.Id, session.OpeningFloatAr, cancellationToken);
    }

    public async Task<(CashSessionCloseOutcome Outcome, CashDueSummary? Summary)> CloseAsync(
        long countedCashAr,
        long floatLeftAr,
        string varianceReason,
        long actorUserId,
        DateTime closedAtUtc,
        CancellationToken cancellationToken)
    {
        await SqliteWriteGate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var session = await context.CashSessions.SingleOrDefaultAsync(
                item => item.Status == "Open",
                cancellationToken);
            if (session is null)
            {
                return (CashSessionCloseOutcome.NoOpenSession, null);
            }

            if (countedCashAr < 0 || floatLeftAr < 0 || floatLeftAr > countedCashAr)
            {
                return (CashSessionCloseOutcome.InvalidAmounts, null);
            }

            var snapshot = await LoadCloseSnapshotAsync(
                session.Id,
                session.OpeningFloatAr,
                cancellationToken);
            var summary = CashDueCalculator.Calculate(
                snapshot!.OpeningFloatAr,
                snapshot.Payments,
                snapshot.CashMovementsAr,
                countedCashAr,
                floatLeftAr);
            var reason = varianceReason.Trim();
            if (summary.VarianceAr != 0 && reason.Length < 5)
            {
                return (CashSessionCloseOutcome.VarianceReasonRequired, summary);
            }

            if (reason.Length > 250)
            {
                return (CashSessionCloseOutcome.InvalidAmounts, null);
            }

            session.Status = "Closed";
            session.ClosedAtUtc = closedAtUtc;
            session.CashCountedAr = summary.CountedCashAr;
            session.CashExpectedAr = summary.ExpectedCashAr;
            session.VarianceAr = summary.VarianceAr;
            session.VarianceReason = summary.VarianceAr == 0 ? null : reason;
            session.FloatLeftAr = summary.FloatLeftAr;
            session.RemittanceAr = summary.RemittanceAr;
            var sellerDisplayName = await context.Users.AsNoTracking()
                .Where(user => user.Id == session.OpenedByUserId)
                .Select(user => user.DisplayName)
                .SingleAsync(cancellationToken);
            var ticketNumbers = await context.Sales.AsNoTracking()
                .Where(sale => sale.CashSessionId == session.Id)
                .OrderBy(sale => sale.CreatedAtUtc)
                .ThenBy(sale => sale.Id)
                .Select(sale => sale.TicketNumber)
                .ToArrayAsync(cancellationToken);
            var closedSummary = summary with
            {
                CashSessionId = session.Id,
                BusinessDate = session.BusinessDate,
                SellerDisplayName = sellerDisplayName,
                TicketNumbers = ticketNumbers
            };
            context.CashRemittances.Add(new CashRemittanceRecord
            {
                CashSessionId = session.Id,
                AmountAr = summary.RemittanceAr,
                CreatedByUserId = actorUserId,
                CreatedAtUtc = closedAtUtc
            });
            context.AuditLogs.Add(new AuditLog
            {
                AtUtc = closedAtUtc,
                UserId = actorUserId,
                Action = "CashSessionClosed",
                EntityType = "CashSession",
                EntityId = session.Id,
                DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    closedSummary.ExpectedCashAr,
                    closedSummary.CountedCashAr,
                    closedSummary.VarianceAr,
                    closedSummary.FloatLeftAr,
                    closedSummary.RemittanceAr,
                    VarianceReason = session.VarianceReason
                })
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (CashSessionCloseOutcome.Succeeded, closedSummary);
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

    public async Task<CashMovementRecordOutcome> RecordMovementAsync(
        CashMovementType type,
        long amountAr,
        string reason,
        long actorUserId,
        DateTime createdAtUtc,
        CancellationToken cancellationToken)
    {
        var trimmedReason = reason?.Trim() ?? string.Empty;
        if (!Enum.IsDefined(type) || amountAr <= 0 || trimmedReason.Length is < 5 or > 250)
        {
            return CashMovementRecordOutcome.Invalid;
        }

        await SqliteWriteGate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var session = await context.CashSessions.SingleOrDefaultAsync(
                item => item.Status == "Open",
                cancellationToken);
            if (session is null)
            {
                return CashMovementRecordOutcome.NoOpenSession;
            }

            var amount = type == CashMovementType.Deposit ? amountAr : -amountAr;
            var movement = new CashMovementRecord
            {
                CashSessionId = session.Id,
                Type = type.ToString(),
                AmountAr = amount,
                Reason = trimmedReason,
                UserId = actorUserId,
                CreatedAtUtc = createdAtUtc
            };
            context.CashMovements.Add(movement);
            await context.SaveChangesAsync(cancellationToken);
            context.AuditLogs.Add(new AuditLog
            {
                AtUtc = createdAtUtc,
                UserId = actorUserId,
                Action = "CashMovementRecorded",
                EntityType = "CashMovement",
                EntityId = movement.Id,
                DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    movement.Type,
                    movement.AmountAr,
                    movement.Reason,
                    movement.CashSessionId
                })
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return CashMovementRecordOutcome.Succeeded;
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

    public async Task<CashSessionOpenOutcome> OpenAsync(
        long openingFloatAr,
        long actorUserId,
        DateTime openedAtUtc,
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        await SqliteWriteGate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var openSessionDate = await context.CashSessions
                .Where(session => session.Status == "Open")
                .Select(session => (DateOnly?)session.BusinessDate)
                .SingleOrDefaultAsync(cancellationToken);
            if (openSessionDate is { } existingDate)
            {
                return existingDate < businessDate
                    ? CashSessionOpenOutcome.PreviousSessionRequiresClosure
                    : CashSessionOpenOutcome.AlreadyOpen;
            }

            context.CashSessions.Add(new CashSessionRecord
            {
                BusinessDate = businessDate,
                OpenedByUserId = actorUserId,
                OpenedAtUtc = openedAtUtc,
                OpeningFloatAr = openingFloatAr,
                Status = "Open"
            });
            context.AuditLogs.Add(new AuditLog
            {
                AtUtc = openedAtUtc,
                UserId = actorUserId,
                Action = "CashSessionOpened",
                EntityType = "CashSession",
                DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    businessDate,
                    openingFloatAr
                })
            });
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return CashSessionOpenOutcome.Succeeded;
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

    private async Task<CashSessionCloseSnapshot?> LoadCloseSnapshotAsync(
        long sessionId,
        long openingFloatAr,
        CancellationToken cancellationToken)
    {
        var payments = await context.Payments.AsNoTracking()
            .Where(payment => context.Sales.Any(sale =>
                sale.Id == payment.SaleId
                && sale.CashSessionId == sessionId
                && sale.Status == "Completed"))
            .Join(
                context.PaymentMethods.AsNoTracking(),
                payment => payment.PaymentMethodId,
                method => method.Id,
                (payment, method) => new CashDuePayment(
                    method.Name,
                    method.IsCash,
                    payment.AmountAr))
            .ToArrayAsync(cancellationToken);
        var movements = await context.CashMovements.AsNoTracking()
            .Where(movement => movement.CashSessionId == sessionId)
            .Select(movement => movement.AmountAr)
            .ToArrayAsync(cancellationToken);
        return new CashSessionCloseSnapshot(sessionId, openingFloatAr, payments, movements);
    }
}
