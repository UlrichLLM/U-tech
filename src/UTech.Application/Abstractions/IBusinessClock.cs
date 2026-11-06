namespace UTech.Application.Abstractions;

public interface IBusinessClock
{
    public DateTime UtcNow { get; }

    public DateOnly Today { get; }

    public DateOnly ToBusinessDate(DateTime utc);
}
