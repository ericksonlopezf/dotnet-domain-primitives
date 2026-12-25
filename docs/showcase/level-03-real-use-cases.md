# Level 03 — Real-World Domain Scenarios (`[ValueObject]`, `SmartEnum`, `AmortizationScheduleCalculator`)

> **Executable Source:** [`Level03_RealWorldUseCases.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level03_RealWorldUseCases.cs)

## 1. Purpose & Invariant
Compose multi-property domain concepts without losing invariant safety:
- `[ValueObject]` (`MoneyLine`) automatically re-validates on C# `with` expressions via a generated copy constructor.
- Reference-type `ValueObject` (`TagBundle`) enforces order-sensitive structural equality via `SequenceEqual` and `SequenceHashCode`.
- `[SmartEnum<int>]` (`OrderStatus`) enforces exhaustive branching via `Match`, `Map`, and `Switch`.
- `AmortizationScheduleCalculator` computes deterministic IFRS/GAAP accrual schedules (`TryCalculate`, `TryCalculateLinear`, `TryCalculateProportional`) with exact final-period penny reconciliation.

## 2. Executed Walkthrough
```csharp
using System;
using EricksonLopez.DomainPrimitives.Financial;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

var usd = CurrencyIsoCode.Create("usd");
var line = MoneyLine.Create("Primary Settlement", usd.Value);
var updatedLine = line with { Label = "Updated Settlement" };

var bundleA = new TagBundle(["billing", "priority"]);
var bundleB = new TagBundle(["billing", "priority"]); // Equals == true

var status = OrderStatus.FromName("confirmed", ignoreCase: true);
string label = status.Match(
    whenPending: static () => "Awaiting payment",
    whenConfirmed: static () => "Inventory reserved",
    whenShipped: static () => "Dispatched to carrier");

var start = new DateOnly(2026, 1, 15);
var end = new DateOnly(2026, 4, 14);
AmortizationScheduleCalculator.TryCalculate(1000.00m, start, end, AmortizationMode.Linear, out var slices, out _);
AmortizationScheduleCalculator.TryCalculateLinear(1000.00m, 3, start, out _, out _);
AmortizationScheduleCalculator.TryCalculateProportional(1000.00m, start, end, out _, out _);
```

---
[Previous: Level 02](level-02-full-configuration.md) | [Index](readme.md) | [Next: Level 04 — Advanced Integration](level-04-advanced-integration.md)
