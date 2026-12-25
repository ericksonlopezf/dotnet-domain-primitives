// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Financial;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 03 - Real-World Domain Scenarios: Composite Value Objects, SmartEnums, and Financial Amortization.
/// </summary>
public sealed class Level03_RealWorldUseCases : ILevel
{
    public int LevelNumber => 3;
    public string Title => "Real-World Domain Scenarios";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 03: REAL-WORLD DOMAIN SCENARIOS (VALUE OBJECTS, SMARTENUMS, AMORTIZATION)");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. Composite ValueObject & 'with' Expression Re-Validation:");
        var usd = CurrencyIsoCode.Create("usd");
        var line = MoneyLine.Create("Primary Settlement", usd.Value);
        var updatedLine = line with { Label = "Updated Settlement" };
        Console.WriteLine($"   MoneyLine: {line} -> updated via 'with': {updatedLine}");

        Console.WriteLine("\n2. Custom Reference ValueObject with Structural Sequence Equality:");
        var bundleA = new TagBundle(["billing", "priority"]);
        var bundleB = new TagBundle(["billing", "priority"]);
        Console.WriteLine($"   TagBundle structural equality: Equals={bundleA.Equals(bundleB)}, SameHash={bundleA.GetHashCode() == bundleB.GetHashCode()}");

        Console.WriteLine("\n3. SmartEnum Exhaustive Pattern Matching & Lookups:");
        var status = OrderStatus.FromName("confirmed", ignoreCase: true);
        string label = status.Match(
            whenPending: static () => "Awaiting payment",
            whenConfirmed: static () => "Inventory reserved",
            whenShipped: static () => "Dispatched to carrier");
        string mapped = status.Map(
            "ORD-100",
            whenPending: static (s, code) => $"{code}:{s.Name}({s.Value})",
            whenConfirmed: static (s, code) => $"{code}:{s.Name}({s.Value})",
            whenShipped: static (s, code) => $"{code}:{s.Name}({s.Value})");
        status.Switch(
            whenPending: static () => { },
            whenConfirmed: static () => Console.WriteLine("   SmartEnum.Switch executed Confirmed branch."),
            whenShipped: static () => { });
        Console.WriteLine($"   Match='{label}', Map='{mapped}', All.Count={OrderStatus.All.Count}");

        Console.WriteLine("\n4. Financial AmortizationScheduleCalculator (Linear & Proportional Modes):");
        var start = new DateOnly(2026, 1, 15);
        var end = new DateOnly(2026, 4, 14);
        if (AmortizationScheduleCalculator.TryCalculate(1000.00m, start, end, AmortizationMode.Linear, out var linearByRange, out var calcErr) &&
            AmortizationScheduleCalculator.TryCalculateLinear(1000.00m, 3, start, out var linearFixed, out PrimitiveError _) &&
            AmortizationScheduleCalculator.TryCalculateProportional(1000.00m, start, end, out var proportional, out PrimitiveError _))
        {
            Console.WriteLine($"   Linear (range): {linearByRange.Count} slices; Slice 1 Amount={linearByRange[0].Amount}, Remaining={linearByRange[0].RemainingAmount}");
            Console.WriteLine($"   Linear (fixed 3m): {linearFixed.Count} slices; Final Accumulated={linearFixed[^1].AccumulatedAmount}");
            Console.WriteLine($"   Proportional (exact days): {proportional.Count} slices; Final Remaining={proportional[^1].RemainingAmount}");
        }
        else
        {
            throw new InvalidOperationException($"Amortization calculation failed: {calcErr.Code}");
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 03 Real-World Domain Scenarios completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
