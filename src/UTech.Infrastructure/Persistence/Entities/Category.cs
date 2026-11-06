namespace UTech.Infrastructure.Persistence.Entities;

public sealed class Category
{
    public long Id { get; set; }

    public required string Code { get; set; }

    public required string Name { get; set; }

    public long SizeScaleId { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }
}
