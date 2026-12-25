// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives.Financial;

/// <summary>
/// Represents an immutable single-period allocation slice within a financial amortization schedule.
/// </summary>
public readonly record struct AmortizationSlice
{
    /// <summary>
    /// Gets the one-based sequential period index within the schedule.
    /// </summary>
    public int PeriodNumber { get; }

    /// <summary>
    /// Gets the calendar year of the period.
    /// </summary>
    public int PeriodYear { get; }

    /// <summary>
    /// Gets the calendar month (1–12) of the period.
    /// </summary>
    public int PeriodMonth { get; }

    /// <summary>
    /// Gets the inclusive start date of this amortization slice.
    /// </summary>
    public DateOnly PeriodStart { get; }

    /// <summary>
    /// Gets the inclusive end date of this amortization slice.
    /// </summary>
    public DateOnly PeriodEnd { get; }

    /// <summary>
    /// Gets the number of calendar days covered by this slice.
    /// </summary>
    public int DaysInPeriod { get; }

    /// <summary>
    /// Gets the amortized amount allocated to this period.
    /// </summary>
    public decimal Amount { get; }

    /// <summary>
    /// Gets the cumulative amortized amount up to and including this period.
    /// </summary>
    public decimal AccumulatedAmount { get; }

    /// <summary>
    /// Gets the remaining unamortized balance after this period.
    /// </summary>
    public decimal RemainingAmount { get; }

    internal AmortizationSlice(
        int periodNumber,
        int periodYear,
        int periodMonth,
        DateOnly periodStart,
        DateOnly periodEnd,
        int daysInPeriod,
        decimal amount,
        decimal accumulatedAmount,
        decimal remainingAmount)
    {
        PeriodNumber = periodNumber;
        PeriodYear = periodYear;
        PeriodMonth = periodMonth;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        DaysInPeriod = daysInPeriod;
        Amount = amount;
        AccumulatedAmount = accumulatedAmount;
        RemainingAmount = remainingAmount;
    }
}
