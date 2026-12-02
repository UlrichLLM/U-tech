using Microsoft.Extensions.Time.Testing;
using Shouldly;
using UTech.Application.Time;

namespace UTech.Application.Tests.Time;

public sealed class BusinessClockTests
{
    [Fact]
    public void ToBusinessDate_WhenUtcIsLateEvening_UsesAntananarivoDate()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 22, 30, 0, TimeSpan.Zero));
        var clock = new BusinessClock(timeProvider);

        clock.Today.ShouldBe(new DateOnly(2026, 1, 2));
    }

    [Fact]
    public void ToBusinessDateTime_ConvertsUtcTimestampToAntananarivoTime()
    {
        BusinessClock.ToBusinessDateTime(new DateTime(2026, 1, 1, 22, 30, 0, DateTimeKind.Utc))
            .ShouldBe(new DateTime(2026, 1, 2, 1, 30, 0));
    }

    [Fact]
    public void ToUtc_ConvertsBusinessMidnightToUtc()
    {
        BusinessClock.ToUtc(new DateOnly(2026, 1, 2), TimeOnly.MinValue)
            .ShouldBe(new DateTime(2026, 1, 1, 21, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void UtcNow_UsesInjectedTimeProvider()
    {
        var expected = new DateTime(2026, 1, 1, 22, 30, 0, DateTimeKind.Utc);
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(expected));
        var clock = new BusinessClock(timeProvider);

        clock.UtcNow.ShouldBe(expected);
    }

    [Fact]
    public void ToBusinessDate_WhenTimestampIsNotUtc_Throws()
    {
        var clock = new BusinessClock(new FakeTimeProvider());

        Should.Throw<ArgumentException>(() => clock.ToBusinessDate(DateTime.SpecifyKind(
            new DateTime(2026, 1, 1, 22, 30, 0),
            DateTimeKind.Local)));
    }

    [Fact]
    public void ToBusinessDateTime_WhenTimestampIsNotUtc_Throws()
    {
        Should.Throw<ArgumentException>(() => BusinessClock.ToBusinessDateTime(
            DateTime.SpecifyKind(new DateTime(2026, 1, 1, 22, 30, 0), DateTimeKind.Local)));
    }
}
