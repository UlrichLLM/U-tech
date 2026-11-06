using UTech.Application.Abstractions;

namespace UTech.Application.Time;

public sealed class BusinessClock(TimeProvider timeProvider) : IBusinessClock
{
    private static readonly TimeZoneInfo BusinessTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Indian/Antananarivo");

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly Today => ToBusinessDate(UtcNow);

    public DateOnly ToBusinessDate(DateTime utc)
        => DateOnly.FromDateTime(ToBusinessDateTime(utc));

    public static DateTime ToBusinessDateTime(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The business clock accepts UTC timestamps only.", nameof(utc));
        }

        return TimeZoneInfo.ConvertTimeFromUtc(utc, BusinessTimeZone);
    }
}
