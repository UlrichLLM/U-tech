namespace UTech.Infrastructure.Persistence.Entities;

public sealed class Color
{
    public long Id { get; set; }

    public required string Code { get; set; }

    public required string Name { get; set; }

    public string? Hex { get; set; }

    public bool IsActive { get; set; }
}
