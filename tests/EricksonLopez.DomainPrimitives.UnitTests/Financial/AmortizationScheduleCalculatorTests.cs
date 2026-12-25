// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using EricksonLopez.DomainPrimitives.Financial;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace EricksonLopez.DomainPrimitives.UnitTests.Financial;

public sealed class AmortizationScheduleCalculatorTests
{
    [Fact]
    public void TryCalculateLinear_ReconcilesResidualPennyInFinalPeriod_ConservingExactPrincipal()
    {
        bool ok = AmortizationScheduleCalculator.TryCalculateLinear(
            100.00m,
            3,
            new DateOnly(2026, 1, 1),
            out IReadOnlyList<AmortizationSlice> schedule,
            out PrimitiveError error);

        Assert.True(ok);
        Assert.False(error.IsError);
        Assert.Equal(3, schedule.Count);
        Assert.Equal(33.33m, schedule[0].Amount);
        Assert.Equal(33.33m, schedule[1].Amount);
        Assert.Equal(33.34m, schedule[2].Amount);
        Assert.Equal(100.00m, schedule.Sum(static s => s.Amount));
        Assert.Equal(0.00m, schedule[^1].RemainingAmount);
        Assert.Equal(100.00m, schedule[^1].AccumulatedAmount);
    }

    [Fact]
    public void TryCalculateProportional_AcrossYearBoundary_ConservesExactPrincipalAndDays()
    {
        var start = new DateOnly(2026, 11, 15);
        var end = new DateOnly(2027, 2, 14);

        bool ok = AmortizationScheduleCalculator.TryCalculate(
            1250.75m,
            start,
            end,
            AmortizationMode.Proportional,
            out IReadOnlyList<AmortizationSlice> schedule,
            out PrimitiveError error);

        Assert.True(ok);
        Assert.False(error.IsError);
        Assert.Equal(4, schedule.Count);
        Assert.Equal(16, schedule[0].DaysInPeriod);
        Assert.Equal(31, schedule[1].DaysInPeriod);
        Assert.Equal(31, schedule[2].DaysInPeriod);
        Assert.Equal(14, schedule[3].DaysInPeriod);
        Assert.Equal(1250.75m, schedule.Sum(static s => s.Amount));
        Assert.Equal(0.00m, schedule[^1].RemainingAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void TryCalculateLinear_WithNonPositivePrincipal_ReturnsInvalidPrincipalError(decimal badPrincipal)
    {
        bool ok = AmortizationScheduleCalculator.TryCalculateLinear(
            badPrincipal,
            12,
            new DateOnly(2026, 1, 1),
            out IReadOnlyList<AmortizationSlice> schedule,
            out PrimitiveError error);

        Assert.False(ok);
        Assert.Empty(schedule);
        Assert.True(error.IsError);
        Assert.Equal("Amortization.InvalidPrincipal", error.Code);
    }

    [Fact]
    public void TryCalculate_WhenEndDateIsNotAfterStartDate_ReturnsInvalidDateRange()
    {
        var date = new DateOnly(2026, 6, 1);
        bool ok = AmortizationScheduleCalculator.TryCalculate(
            500m,
            date,
            date,
            AmortizationMode.Linear,
            out _,
            out PrimitiveError error);

        Assert.False(ok);
        Assert.Equal("Amortization.InvalidDateRange", error.Code);
        Assert.Equal("End date must be strictly after start date.", error.Message);
    }

    [Fact]
    public void TryCalculate_LinearAcrossYearBoundaryAndExactMonthEnd_SetsDatesYearRolloverAndResidual()
    {
        var start = new DateOnly(2026, 11, 15);
        var endEarly = new DateOnly(2027, 2, 14);
        Assert.True(AmortizationScheduleCalculator.TryCalculate(
            100.00m, start, endEarly, AmortizationMode.Linear, out var schedule, out var err));
        Assert.False(err.IsError);
        Assert.Equal(4, schedule.Count);
        Assert.Equal(1, schedule[0].PeriodNumber);
        Assert.Equal(2026, schedule[0].PeriodYear);
        Assert.Equal(11, schedule[0].PeriodMonth);
        Assert.Equal(start, schedule[0].PeriodStart);
        Assert.Equal(new DateOnly(2026, 11, 30), schedule[0].PeriodEnd);
        Assert.Equal(16, schedule[0].DaysInPeriod);
        Assert.Equal(2026, schedule[1].PeriodYear);
        Assert.Equal(12, schedule[1].PeriodMonth);
        Assert.Equal(new DateOnly(2026, 12, 1), schedule[1].PeriodStart);
        Assert.Equal(2027, schedule[2].PeriodYear);
        Assert.Equal(1, schedule[2].PeriodMonth);
        Assert.Equal(2027, schedule[3].PeriodYear);
        Assert.Equal(2, schedule[3].PeriodMonth);
        Assert.Equal(endEarly, schedule[3].PeriodEnd);
        Assert.Equal(14, schedule[3].DaysInPeriod);
        Assert.Equal(4, schedule[3].PeriodNumber);

        // When explicit endDate == monthEnd (2027-02-28), full month days = 28
        Assert.True(AmortizationScheduleCalculator.TryCalculate(
            100.00m, new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 28), AmortizationMode.Linear, out var fullMonthEnd, out _));
        Assert.Equal(new DateOnly(2027, 2, 28), fullMonthEnd[1].PeriodEnd);
        Assert.Equal(28, fullMonthEnd[1].DaysInPeriod);
    }

    [Fact]
    public void TryCalculateProportional_ExactPeriodsSingleMonthAndYearBoundary_VerifiesAllSliceFields()
    {
        var start = new DateOnly(2026, 11, 15);
        var end = new DateOnly(2027, 2, 14);
        Assert.True(AmortizationScheduleCalculator.TryCalculate(
            1250.75m, start, end, AmortizationMode.Proportional, out var schedule, out _));

        // 16 + 31 + 31 + 14 = 92 days total
        Assert.Equal(1, schedule[0].PeriodNumber);
        Assert.Equal(2, schedule[1].PeriodNumber);
        Assert.Equal(3, schedule[2].PeriodNumber);
        Assert.Equal(4, schedule[3].PeriodNumber);
        Assert.Equal(new DateOnly(2026, 11, 30), schedule[0].PeriodEnd);
        Assert.Equal(new DateOnly(2027, 2, 14), schedule[3].PeriodEnd);
        Assert.Equal(217.52m, schedule[0].Amount);
        Assert.Equal(421.45m, schedule[1].Amount);
        Assert.Equal(421.45m, schedule[2].Amount);
        Assert.Equal(190.33m, schedule[3].Amount);

        // Single-month proportional + endDate == lastDayOfMonth
        Assert.True(AmortizationScheduleCalculator.TryCalculateProportional(
            500.00m, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31), out var single, out _));
        Assert.Single(single);
        Assert.Equal(31, single[0].DaysInPeriod);
        Assert.Equal(500.00m, single[0].Amount);

        // Proportional validation failures & boundaries
        Assert.False(AmortizationScheduleCalculator.TryCalculate(100m, start, end, (AmortizationMode)999, out _, out var modeErr));
        Assert.Equal("Amortization.InvalidMode", modeErr.Code);
        Assert.Equal("Specified amortization mode is not defined.", modeErr.Message);

        Assert.False(AmortizationScheduleCalculator.TryCalculateProportional(100m, end, start, out _, out var rangeErr));
        Assert.Equal("Amortization.InvalidDateRange", rangeErr.Code);
        Assert.Equal("End date must be strictly after start date.", rangeErr.Message);

        Assert.False(AmortizationScheduleCalculator.TryCalculateProportional(100m, start, start, out _, out _));

        // Months boundaries: 1200 allowed, 1201 rejected
        Assert.True(AmortizationScheduleCalculator.TryCalculateProportional(12000m, new DateOnly(2000, 1, 1), new DateOnly(2099, 12, 31), out var maxP, out _));
        Assert.Equal(1200, maxP.Count);
        Assert.False(AmortizationScheduleCalculator.TryCalculateProportional(12000m, new DateOnly(2000, 1, 1), new DateOnly(2100, 1, 1), out _, out var tooLongErr));
        Assert.Equal("Amortization.InvalidMonths", tooLongErr.Code);
        Assert.Equal("Months must be between 1 and 1200.", tooLongErr.Message);

        // Linear months boundaries: 0 and 1201 rejected, 1 and 1200 allowed
        Assert.False(AmortizationScheduleCalculator.TryCalculateLinear(100m, 0, start, out _, out var lin0Err));
        Assert.Equal("Amortization.InvalidMonths", lin0Err.Code);
        Assert.Equal("Months must be between 1 and 1200.", lin0Err.Message);
        Assert.False(AmortizationScheduleCalculator.TryCalculateLinear(100m, 1201, start, out _, out _));
        Assert.True(AmortizationScheduleCalculator.TryCalculateLinear(100m, 1, start, out var lin1, out _));
        Assert.Single(lin1);
        Assert.True(AmortizationScheduleCalculator.TryCalculateLinear(1200m, 1200, new DateOnly(2000, 1, 1), out var lin1200, out _));
        Assert.Equal(1200, lin1200.Count);

        // Decimals boundaries: 0 and 6 allowed; -1 and 7 rejected
        Assert.True(AmortizationScheduleCalculator.TryCalculateLinear(100m, 2, start, out _, out _, decimals: 0));
        Assert.True(AmortizationScheduleCalculator.TryCalculateLinear(100m, 2, start, out _, out _, decimals: 6));
        Assert.False(AmortizationScheduleCalculator.TryCalculateProportional(100m, start, end, out _, out var decNegErr, decimals: -1));
        Assert.Equal("Amortization.InvalidScale", decNegErr.Code);
        Assert.Equal("Rounding decimals must be between 0 and 6.", decNegErr.Message);
        Assert.False(AmortizationScheduleCalculator.TryCalculateLinear(100m, 2, start, out _, out _, decimals: 7));

        // Positive principal rounding down to 0 at 2 decimals must fail
        Assert.False(AmortizationScheduleCalculator.TryCalculateLinear(0.001m, 2, start, out _, out var roundZeroErr, decimals: 2));
        Assert.Equal("Amortization.InvalidPrincipal", roundZeroErr.Code);
        Assert.Equal("Principal amount must be strictly positive.", roundZeroErr.Message);
    }
}
