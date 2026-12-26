# Level 10 — Enterprise Reference Architecture (Clean Architecture)

> **Executable Source:** [`Level10_EnterpriseArchitecture.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level10_EnterpriseArchitecture.cs)

## 1. Purpose & Invariant
Compose `Domain` (`SubscriptionAggregate`), `Application` (`ISubscriptionRepository`, `CreateSubscriptionHandler`), and `Infrastructure` (`InMemorySubscriptionRepository`) in strict unidirectional Clean Architecture using `CustomerId`, `OrderId`, `CustomerEmail`, `OrderAmount`, `OrderStatus`, and `AmortizationScheduleCalculator`.

## 2. Executed Walkthrough
```csharp
using System;
using EricksonLopez.DomainPrimitives.Financial;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

// Unvalidated perimeter inputs enter CreateSubscriptionHandler -> TryCreate guards ->
// SubscriptionAggregate preserves domain invariants -> AmortizationScheduleCalculator splits schedule.
var startDate = new DateOnly(2026, 1, 1);
AmortizationScheduleCalculator.TryCalculateLinear(1_200.00m, 4, startDate, out var slices, out _);
```

---
[Previous: Level 09](level-09-extensions.md) | [Index](readme.md) | [Next: Level 11 — Comprehensive Public API Coverage Gate](level-11-comprehensive-api-coverage.md)
