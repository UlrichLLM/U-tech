namespace UTech.Infrastructure.Persistence.Entities;

public sealed class AuditLog
{
    public long Id { get; set; }

    public DateTime AtUtc { get; set; }

    public long? UserId { get; set; }

    public required string Action { get; set; }

    public required string EntityType { get; set; }

    public long? EntityId { get; set; }

    public string? DetailsJson { get; set; }
}
