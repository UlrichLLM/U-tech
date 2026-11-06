namespace UTech.Infrastructure.Persistence.Entities;

public sealed class Size
{
    public long Id { get; set; }

    public long SizeScaleId { get; set; }

    public required string Code { get; set; }

    public required string Label { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }
}
