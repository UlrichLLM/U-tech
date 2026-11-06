using Shouldly;
using UTech.Domain.Reporting;

namespace UTech.Domain.Tests.Reporting;

public sealed class ReportingPeriodCalculatorTests
{
    [Fact]
    public void GetRange_Day_UsesSameDateForBothInclusiveBounds()
    {
        var date = new DateOnly(2026, 11, 6);

        ReportingPeriodCalculator.GetRange(ReportingPeriodKind.Day, date)
            .ShouldBe(new ReportingDateRange(date, date));
    }

    [Fact]
    public void GetRange_IsoWeek_WhenReferenceIsMonday_StartsOnThatMonday()
    {
        var monday = new DateOnly(2026, 11, 2);

        ReportingPeriodCalculator.GetRange(ReportingPeriodKind.IsoWeek, monday)
            .ShouldBe(new ReportingDateRange(monday, new DateOnly(2026, 11, 8)));
    }

    [Fact]
    public void GetRange_IsoWeek_WhenReferenceIsSunday_CrossesCalendarYear()
    {
        ReportingPeriodCalculator.GetRange(
                ReportingPeriodKind.IsoWeek,
                new DateOnly(2026, 1, 4))
            .ShouldBe(new ReportingDateRange(
                new DateOnly(2025, 12, 29),
                new DateOnly(2026, 1, 4)));
    }

    [Fact]
    public void GetRange_Month_InLeapYearIncludesFebruary29()
    {
        ReportingPeriodCalculator.GetRange(
                ReportingPeriodKind.Month,
                new DateOnly(2024, 2, 1))
            .ShouldBe(new ReportingDateRange(
                new DateOnly(2024, 2, 1),
                new DateOnly(2024, 2, 29)));
    }

    [Fact]
    public void GetRange_Year_IncludesCalendarYearBoundaries()
    {
        ReportingPeriodCalculator.GetRange(
                ReportingPeriodKind.Year,
                new DateOnly(2024, 6, 15))
            .ShouldBe(new ReportingDateRange(
                new DateOnly(2024, 1, 1),
                new DateOnly(2024, 12, 31)));
    }

    [Fact]
    public void GetRange_Custom_IncludesBothRequestedDates()
    {
        ReportingPeriodCalculator.GetRange(
                ReportingPeriodKind.Custom,
                new DateOnly(2026, 11, 6),
                new DateOnly(2026, 10, 30),
                new DateOnly(2026, 11, 6))
            .ShouldBe(new ReportingDateRange(
                new DateOnly(2026, 10, 30),
                new DateOnly(2026, 11, 6)));
    }

    [Fact]
    public void GetRange_CustomWithReversedBounds_Throws()
    {
        Should.Throw<ArgumentException>(() => ReportingPeriodCalculator.GetRange(
            ReportingPeriodKind.Custom,
            new DateOnly(2026, 11, 6),
            new DateOnly(2026, 11, 7),
            new DateOnly(2026, 11, 6)));
    }

    [Fact]
    public void GetRange_CustomWithoutBothBounds_Throws()
    {
        Should.Throw<ArgumentException>(() => ReportingPeriodCalculator.GetRange(
            ReportingPeriodKind.Custom,
            new DateOnly(2026, 11, 6),
            new DateOnly(2026, 11, 1)));
    }

    [Fact]
    public void GetRange_NonCustomWithCustomBounds_Throws()
    {
        Should.Throw<ArgumentException>(() => ReportingPeriodCalculator.GetRange(
            ReportingPeriodKind.Day,
            new DateOnly(2026, 11, 6),
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 2)));
    }

    [Fact]
    public void GetRange_IsoWeekAtMaximumDate_ThrowsWhenWeekCannotBeRepresented()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => ReportingPeriodCalculator.GetRange(
            ReportingPeriodKind.IsoWeek,
            DateOnly.MaxValue));
    }

    [Fact]
    public void GetRange_UnknownPeriod_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => ReportingPeriodCalculator.GetRange(
            (ReportingPeriodKind)int.MaxValue,
            new DateOnly(2026, 11, 6)));
    }
}
