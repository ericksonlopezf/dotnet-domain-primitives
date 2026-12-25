// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Financial;

/// <summary>
/// Provides pure IFRS/GAAP financial amortization schedule calculations supporting linear monthly and proportional exact-day allocations
/// with deterministic final-period residual penny reconciliation (<c>Sum(Amount) == principal</c>).
/// </summary>
public static class AmortizationScheduleCalculator
{
    /// <summary>
    /// Calculates an amortization schedule between <paramref name="startDate"/> and <paramref name="endDate"/> using the specified <paramref name="mode"/>.
    /// </summary>
    /// <param name="principal">The positive principal amount to amortize.</param>
    /// <param name="startDate">The inclusive start date of the amortization window.</param>
    /// <param name="endDate">The inclusive end date of the amortization window.</param>
    /// <param name="mode">The amortization distribution mode.</param>
    /// <param name="schedule">When successful, receives the immutable ordered list of <see cref="AmortizationSlice"/> entries; otherwise, an empty list.</param>
    /// <param name="error">When validation fails, receives the structured <see cref="PrimitiveError"/>; otherwise, <see cref="PrimitiveError.None"/>.</param>
    /// <param name="decimals">The decimal rounding scale (<c>0</c>–<c>6</c>). The default value is <c>2</c>.</param>
    /// <returns><see langword="true"/> if the schedule was computed; otherwise, <see langword="false"/>.</returns>
    public static bool TryCalculate(
        decimal principal,
        DateOnly startDate,
        DateOnly endDate,
        AmortizationMode mode,
        out IReadOnlyList<AmortizationSlice> schedule,
        out PrimitiveError error,
        int decimals = 2)
    {
        if (endDate <= startDate)
        {
            schedule = Array.Empty<AmortizationSlice>();
            error = PrimitiveError.Create("Amortization.InvalidDateRange", "End date must be strictly after start date.");
            return false;
        }

        if (!Enum.IsDefined(mode))
        {
            schedule = Array.Empty<AmortizationSlice>();
            error = PrimitiveError.Create("Amortization.InvalidMode", "Specified amortization mode is not defined.");
            return false;
        }

        if (mode == AmortizationMode.Proportional)
        {
            return TryCalculateProportional(principal, startDate, endDate, out schedule, out error, decimals);
        }

        int months = ((endDate.Year - startDate.Year) * 12) + endDate.Month - startDate.Month + 1;
        return TryCalculateLinear(principal, months, startDate, out schedule, out error, decimals, endDate);
    }

    /// <summary>
    /// Calculates a linear (equal monthly) amortization schedule across <paramref name="months"/> periods starting at <paramref name="startDate"/>.
    /// </summary>
    /// <param name="principal">The positive principal amount to amortize.</param>
    /// <param name="months">The number of monthly periods (must be between 1 and 1200).</param>
    /// <param name="startDate">The start date of the first period.</param>
    /// <param name="schedule">When successful, receives the immutable ordered list of <see cref="AmortizationSlice"/> entries; otherwise, an empty list.</param>
    /// <param name="error">When validation fails, receives the structured <see cref="PrimitiveError"/>; otherwise, <see cref="PrimitiveError.None"/>.</param>
    /// <param name="decimals">The decimal rounding scale (<c>0</c>–<c>6</c>). The default value is <c>2</c>.</param>
    /// <returns><see langword="true"/> if the schedule was computed; otherwise, <see langword="false"/>.</returns>
    public static bool TryCalculateLinear(
        decimal principal,
        int months,
        DateOnly startDate,
        out IReadOnlyList<AmortizationSlice> schedule,
        out PrimitiveError error,
        int decimals = 2)
        => TryCalculateLinear(principal, months, startDate, out schedule, out error, decimals, explicitEndDate: null);

    /// <summary>
    /// Calculates a proportional exact-day amortization schedule between <paramref name="startDate"/> and <paramref name="endDate"/>.
    /// </summary>
    /// <param name="principal">The positive principal amount to amortize.</param>
    /// <param name="startDate">The inclusive start date of the amortization window.</param>
    /// <param name="endDate">The inclusive end date of the amortization window.</param>
    /// <param name="schedule">When successful, receives the immutable ordered list of <see cref="AmortizationSlice"/> entries; otherwise, an empty list.</param>
    /// <param name="error">When validation fails, receives the structured <see cref="PrimitiveError"/>; otherwise, <see cref="PrimitiveError.None"/>.</param>
    /// <param name="decimals">The decimal rounding scale (<c>0</c>–<c>6</c>). The default value is <c>2</c>.</param>
    /// <returns><see langword="true"/> if the schedule was computed; otherwise, <see langword="false"/>.</returns>
    public static bool TryCalculateProportional(
        decimal principal,
        DateOnly startDate,
        DateOnly endDate,
        out IReadOnlyList<AmortizationSlice> schedule,
        out PrimitiveError error,
        int decimals = 2)
    {
        if (!ValidateCommonInputs(principal, decimals, out error))
        {
            schedule = Array.Empty<AmortizationSlice>();
            return false;
        }

        if (endDate <= startDate)
        {
            schedule = Array.Empty<AmortizationSlice>();
            error = PrimitiveError.Create("Amortization.InvalidDateRange", "End date must be strictly after start date.");
            return false;
        }

        int proportionalMonths = ((endDate.Year - startDate.Year) * 12) + endDate.Month - startDate.Month + 1;
        if (proportionalMonths is < 1 or > 1200)
        {
            schedule = Array.Empty<AmortizationSlice>();
            error = PrimitiveError.Create("Amortization.InvalidMonths", "Months must be between 1 and 1200.");
            return false;
        }

        decimal roundedPrincipal = Math.Round(principal, decimals, MidpointRounding.AwayFromZero);
        int totalDays = endDate.DayNumber - startDate.DayNumber + 1;

        var slices = new List<AmortizationSlice>(proportionalMonths);
        decimal accumulated = 0m;
        DateOnly current = startDate;
        int periodNumber = 1;

        while (current <= endDate)
        {
            DateOnly lastDayOfMonth = new DateOnly(current.Year, current.Month, DateTime.DaysInMonth(current.Year, current.Month));
            DateOnly periodEnd = endDate < lastDayOfMonth ? endDate : lastDayOfMonth;
            int daysInPeriod = periodEnd.DayNumber - current.DayNumber + 1;
            DateOnly nextPeriodStart = lastDayOfMonth.AddDays(1);
            bool isLast = nextPeriodStart > endDate;

            decimal remainingBefore = roundedPrincipal - accumulated;
            decimal rawSlice = Math.Round(roundedPrincipal * daysInPeriod / totalDays, decimals, MidpointRounding.AwayFromZero);
            decimal amount = isLast
                ? remainingBefore
                : Math.Min(Math.Max(0m, rawSlice), Math.Max(0m, remainingBefore));

            accumulated += amount;
            decimal remaining = roundedPrincipal - accumulated;

            slices.Add(new AmortizationSlice(
                periodNumber: periodNumber,
                periodYear: current.Year,
                periodMonth: current.Month,
                periodStart: current,
                periodEnd: periodEnd,
                daysInPeriod: daysInPeriod,
                amount: amount,
                accumulatedAmount: accumulated,
                remainingAmount: remaining));

            current = nextPeriodStart;
            periodNumber++;
        }

        schedule = slices;
        error = PrimitiveError.None;
        return true;
    }

    private static bool TryCalculateLinear(
        decimal principal,
        int months,
        DateOnly startDate,
        out IReadOnlyList<AmortizationSlice> schedule,
        out PrimitiveError error,
        int decimals,
        DateOnly? explicitEndDate)
    {
        if (months is < 1 or > 1200)
        {
            schedule = Array.Empty<AmortizationSlice>();
            error = PrimitiveError.Create("Amortization.InvalidMonths", "Months must be between 1 and 1200.");
            return false;
        }

        if (!ValidateCommonInputs(principal, decimals, out error))
        {
            schedule = Array.Empty<AmortizationSlice>();
            return false;
        }

        decimal roundedPrincipal = Math.Round(principal, decimals, MidpointRounding.AwayFromZero);
        decimal monthlyAmount = Math.Round(roundedPrincipal / months, decimals, MidpointRounding.AwayFromZero);

        var slices = new List<AmortizationSlice>(months);
        decimal accumulated = 0m;
        int year = startDate.Year;
        int month = startDate.Month;

        for (int i = 0; i < months; i++)
        {
            bool isFirst = i == 0;
            bool isLast = i == months - 1;

            DateOnly periodStart = isFirst ? startDate : new DateOnly(year, month, 1);
            DateOnly monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
            DateOnly periodEnd = isLast && explicitEndDate.HasValue && explicitEndDate.Value < monthEnd
                ? explicitEndDate.Value
                : monthEnd;

            int daysInPeriod = periodEnd.DayNumber - periodStart.DayNumber + 1;
            decimal remainingBefore = roundedPrincipal - accumulated;
            decimal amount = isLast
                ? remainingBefore
                : Math.Min(Math.Max(0m, monthlyAmount), Math.Max(0m, remainingBefore));
            accumulated += amount;
            decimal remaining = roundedPrincipal - accumulated;

            slices.Add(new AmortizationSlice(
                periodNumber: i + 1,
                periodYear: year,
                periodMonth: month,
                periodStart: periodStart,
                periodEnd: periodEnd,
                daysInPeriod: daysInPeriod,
                amount: amount,
                accumulatedAmount: accumulated,
                remainingAmount: remaining));

            if (month == 12)
            {
                year++;
                month = 1;
            }
            else
            {
                month++;
            }
        }

        schedule = slices;
        error = PrimitiveError.None;
        return true;
    }

    private static bool ValidateCommonInputs(decimal principal, int decimals, out PrimitiveError error)
    {
        if (decimals is < 0 or > 6)
        {
            error = PrimitiveError.Create("Amortization.InvalidScale", "Rounding decimals must be between 0 and 6.");
            return false;
        }

        decimal roundedPrincipal = Math.Round(principal, decimals, MidpointRounding.AwayFromZero);
        if (principal <= 0m || roundedPrincipal <= 0m)
        {
            error = PrimitiveError.Create("Amortization.InvalidPrincipal", "Principal amount must be strictly positive.");
            return false;
        }

        error = PrimitiveError.None;
        return true;
    }
}
