using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.ReferenceData;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfReferenceDataStore(UTechDbContext context) : IReferenceDataStore
{
    public async Task<ReferenceDataSnapshot> ListAsync(CancellationToken cancellationToken) =>
        new(
            await context.SizeScales.AsNoTracking()
                .OrderBy(scale => scale.Name)
                .Select(scale => new SizeScaleReference(scale.Id, scale.Code, scale.Name))
                .ToListAsync(cancellationToken),
            await context.Categories.AsNoTracking()
                .OrderBy(category => category.SortOrder)
                .ThenBy(category => category.Name)
                .Select(category => new CategoryReference(
                    category.Id,
                    category.Code,
                    category.Name,
                    category.SizeScaleId,
                    category.SortOrder,
                    category.IsActive))
                .ToListAsync(cancellationToken),
            await context.Sizes.AsNoTracking()
                .OrderBy(size => size.SizeScaleId)
                .ThenBy(size => size.SortOrder)
                .Select(size => new SizeReference(
                    size.Id,
                    size.SizeScaleId,
                    size.Code,
                    size.Label,
                    size.SortOrder,
                    size.IsActive))
                .ToListAsync(cancellationToken),
            await context.Colors.AsNoTracking()
                .OrderBy(color => color.Name)
                .Select(color => new ColorReference(
                    color.Id,
                    color.Code,
                    color.Name,
                    color.Hex,
                    color.IsActive))
                .ToListAsync(cancellationToken),
            await context.PaymentMethods.AsNoTracking()
                .OrderBy(method => method.SortOrder)
                .ThenBy(method => method.Name)
                .Select(method => new PaymentMethodReference(
                    method.Id,
                    method.Code,
                    method.Name,
                    method.IsCash,
                    method.RequiresReference,
                    method.IsActive,
                    method.SortOrder))
                .ToListAsync(cancellationToken));

    public Task<ReferenceDataSaveOutcome> SaveCategoryAsync(
        CategoryReference category,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        SaveEntityAsync(
            category.Id,
            actorUserId,
            atUtc,
            "Category",
            async () =>
            {
                if (!await context.SizeScales.AnyAsync(
                        scale => scale.Id == category.SizeScaleId,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.InvalidSizeScale, null);
                }

                if (await context.Categories.AnyAsync(
                        existing => existing.Id != category.Id && existing.Code == category.Code,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.DuplicateCode, null);
                }

                var entity = category.Id == 0
                    ? new Category
                    {
                        Code = category.Code,
                        Name = category.Name,
                        SizeScaleId = category.SizeScaleId,
                        SortOrder = category.SortOrder,
                        IsActive = category.IsActive
                    }
                    : await context.Categories.SingleOrDefaultAsync(
                        existing => existing.Id == category.Id,
                        cancellationToken);
                if (entity is not null
                    && entity.SizeScaleId != category.SizeScaleId
                    && await context.Products.AnyAsync(
                        product => product.CategoryId == category.Id,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.CategoryHasProducts, null);
                }

                return entity is null
                    ? (ReferenceDataSaveOutcome.NotFound, null)
                    : (ReferenceDataSaveOutcome.Succeeded, entity);
            },
            entity =>
            {
                entity.Code = category.Code;
                entity.Name = category.Name;
                entity.SizeScaleId = category.SizeScaleId;
                entity.SortOrder = category.SortOrder;
                entity.IsActive = category.IsActive;
            },
            categoryEntity => categoryEntity.Id,
            cancellationToken);

    public Task<ReferenceDataSaveOutcome> SaveSizeAsync(
        SizeReference size,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        SaveEntityAsync(
            size.Id,
            actorUserId,
            atUtc,
            "Size",
            async () =>
            {
                if (!await context.SizeScales.AnyAsync(
                        scale => scale.Id == size.SizeScaleId,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.InvalidSizeScale, null);
                }

                if (await context.Sizes.AnyAsync(
                        existing => existing.Id != size.Id
                            && existing.SizeScaleId == size.SizeScaleId
                            && existing.Code == size.Code,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.DuplicateCode, null);
                }

                var entity = size.Id == 0
                    ? new Size
                    {
                        SizeScaleId = size.SizeScaleId,
                        Code = size.Code,
                        Label = size.Label,
                        SortOrder = size.SortOrder,
                        IsActive = size.IsActive
                    }
                    : await context.Sizes.SingleOrDefaultAsync(
                        existing => existing.Id == size.Id,
                        cancellationToken);
                return entity is null
                    ? (ReferenceDataSaveOutcome.NotFound, null)
                    : (ReferenceDataSaveOutcome.Succeeded, entity);
            },
            entity =>
            {
                entity.SizeScaleId = size.SizeScaleId;
                entity.Code = size.Code;
                entity.Label = size.Label;
                entity.SortOrder = size.SortOrder;
                entity.IsActive = size.IsActive;
            },
            sizeEntity => sizeEntity.Id,
            cancellationToken);

    public Task<ReferenceDataSaveOutcome> SaveColorAsync(
        ColorReference color,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        SaveEntityAsync(
            color.Id,
            actorUserId,
            atUtc,
            "Color",
            async () =>
            {
                if (await context.Colors.AnyAsync(
                        existing => existing.Id != color.Id && existing.Code == color.Code,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.DuplicateCode, null);
                }

                var entity = color.Id == 0
                    ? new Color
                    {
                        Code = color.Code,
                        Name = color.Name,
                        Hex = color.Hex,
                        IsActive = color.IsActive
                    }
                    : await context.Colors.SingleOrDefaultAsync(
                        existing => existing.Id == color.Id,
                        cancellationToken);
                return entity is null
                    ? (ReferenceDataSaveOutcome.NotFound, null)
                    : (ReferenceDataSaveOutcome.Succeeded, entity);
            },
            entity =>
            {
                entity.Code = color.Code;
                entity.Name = color.Name;
                entity.Hex = color.Hex;
                entity.IsActive = color.IsActive;
            },
            colorEntity => colorEntity.Id,
            cancellationToken);

    public Task<ReferenceDataSaveOutcome> SavePaymentMethodAsync(
        PaymentMethodReference paymentMethod,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken) =>
        SaveEntityAsync(
            paymentMethod.Id,
            actorUserId,
            atUtc,
            "PaymentMethod",
            async () =>
            {
                if (await context.PaymentMethods.AnyAsync(
                        existing => existing.Id != paymentMethod.Id && existing.Code == paymentMethod.Code,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.DuplicateCode, null);
                }

                var entity = paymentMethod.Id == 0
                    ? new PaymentMethod
                    {
                        Code = paymentMethod.Code,
                        Name = paymentMethod.Name,
                        IsCash = paymentMethod.IsCash,
                        RequiresReference = paymentMethod.RequiresReference,
                        IsActive = paymentMethod.IsActive,
                        SortOrder = paymentMethod.SortOrder
                    }
                    : await context.PaymentMethods.SingleOrDefaultAsync(
                        existing => existing.Id == paymentMethod.Id,
                        cancellationToken);
                if (entity is null)
                {
                    return (ReferenceDataSaveOutcome.NotFound, null);
                }

                if (entity.IsActive
                    && entity.IsCash
                    && (!paymentMethod.IsActive || !paymentMethod.IsCash)
                    && !await context.PaymentMethods.AnyAsync(
                        existing => existing.Id != paymentMethod.Id
                            && existing.IsActive
                            && existing.IsCash,
                        cancellationToken))
                {
                    return (ReferenceDataSaveOutcome.LastActiveCashMethod, null);
                }

                return (ReferenceDataSaveOutcome.Succeeded, entity);
            },
            entity =>
            {
                entity.Code = paymentMethod.Code;
                entity.Name = paymentMethod.Name;
                entity.IsCash = paymentMethod.IsCash;
                entity.RequiresReference = paymentMethod.RequiresReference;
                entity.IsActive = paymentMethod.IsActive;
                entity.SortOrder = paymentMethod.SortOrder;
            },
            paymentEntity => paymentEntity.Id,
            cancellationToken);

    private async Task<ReferenceDataSaveOutcome> SaveEntityAsync<TEntity>(
        long id,
        long actorUserId,
        DateTime atUtc,
        string entityType,
        Func<Task<(ReferenceDataSaveOutcome Outcome, TEntity? Entity)>> findEntityAsync,
        Action<TEntity> updateEntity,
        Func<TEntity, long> getEntityId,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var (outcome, entity) = await findEntityAsync();
        if (outcome != ReferenceDataSaveOutcome.Succeeded || entity is null)
        {
            return outcome;
        }

        updateEntity(entity);
        if (id == 0)
        {
            context.Add(entity);
        }

        await context.SaveChangesAsync(cancellationToken);
        var entityId = id == 0 ? getEntityId(entity) : id;
        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = atUtc,
            UserId = actorUserId,
            Action = "ReferenceDataChanged",
            EntityType = entityType,
            EntityId = entityId
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ReferenceDataSaveOutcome.Succeeded;
    }
}
