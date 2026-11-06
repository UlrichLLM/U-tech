namespace UTech.Infrastructure.Persistence.Entities;

public sealed class SizeScale
{
    public long Id { get; set; }

    public required string Code { get; set; }

    public required string Name { get; set; }
}
