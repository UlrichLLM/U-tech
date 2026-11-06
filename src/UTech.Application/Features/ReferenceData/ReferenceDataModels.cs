namespace UTech.Application.Features.ReferenceData;

public sealed record SizeScaleReference(long Id, string Code, string Name);

public sealed record CategoryReference(
    long Id,
    string Code,
    string Name,
    long SizeScaleId,
    int SortOrder,
    bool IsActive);

public sealed record SizeReference(
    long Id,
    long SizeScaleId,
    string Code,
    string Label,
    int SortOrder,
    bool IsActive);

public sealed record ColorReference(
    long Id,
    string Code,
    string Name,
    string? Hex,
    bool IsActive);

public sealed record PaymentMethodReference(
    long Id,
    string Code,
    string Name,
    bool IsCash,
    bool RequiresReference,
    bool IsActive,
    int SortOrder);

public sealed record ReferenceDataSnapshot(
    IReadOnlyList<SizeScaleReference> SizeScales,
    IReadOnlyList<CategoryReference> Categories,
    IReadOnlyList<SizeReference> Sizes,
    IReadOnlyList<ColorReference> Colors,
    IReadOnlyList<PaymentMethodReference> PaymentMethods);

public enum ReferenceDataSaveOutcome
{
    Succeeded,
    NotFound,
    DuplicateCode,
    InvalidSizeScale,
    LastActiveCashMethod,
    CategoryHasProducts
}
