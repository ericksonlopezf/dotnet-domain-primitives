# adr-029: Discriminated Unions — Explicit Scope Exclusion

## Status
Accepted (Explicit Scope Exclusion Pending Language-Level Unions)

## Date
2026-08-10

**Date:** 2026-08-10 (Revised: 2026-08-19)
**Status:** Accepted (Explicit Non-Goal Pending C# Native Type Unions)
**Authors:** Core maintainers
**Related audit items:** GAP-001 (feature-gaps.md), FUNCTIONAL_PARITY_AUDIT.md §19

---

## Context

`Thinktecture.Runtime.Extensions` is the only competitor that supports Discriminated Unions (DUs)
as first-class generated types. The feature enables modeling domain states as "one of":

```csharp
// Usage (exhaustive):
result.Switch(
    success: s => ProcessSuccess(s.Amount),
    declined: d => HandleDecline(d.Reason),
    pending: p => AwaitTransaction(p.TransactionId));

// Thinktecture pattern:
[DiscriminatedUnion]
public abstract partial class PaymentResult
{
    public sealed partial class Success(decimal amount);
    public sealed partial class Declined(string reason);
    public sealed partial class Pending(Guid transactionId);
}
```

The functional parity audit (§19) confirmed that while DU support is valuable, establishing an unachievable pre-condition (e.g. 2,000 GitHub stars) creates a circular dependency: without DUs, some teams don't adopt; without adoption, the threshold is never met.

---

## Decision

**Multi-payload Discriminated Union source generation is excluded from `EricksonLopez.DomainPrimitives`** in favor of native C# type union evolution and `[SmartEnum]` exhaustive matching.

Design guidance:
1. Document `[SmartEnum]` with exhaustive `Match<TResult>` / `Map<TResult>` / `Switch` as the recommended lightweight alternative for state-machine style single-value unions.
2. Revisit criteria are anchored to C# language design stability and active community RFCs rather than vanity metrics.

---

## Interim Workaround Pattern: SmartEnum with Match

For state machines and tagged status outcomes where cases do not carry independent multi-property payloads, `[SmartEnum<int>]` or `[SmartEnum<string>]` provides full compile-time exhaustiveness:

```csharp
// Exhaustive compile-time pattern matching with 0 allocations:
var message = status.Match(
    whenPlaced: () => "Order waiting for payment.",
    whenPaid: () => "Order paid and being fulfilled.",
    whenCancelled: () => "Order was cancelled.");

[SmartEnum<string>]
public readonly partial record struct OrderStatus
{
    public static readonly OrderStatus Placed = new("PLACED");
    public static readonly OrderStatus Paid = new("PAID");
    public static readonly OrderStatus Cancelled = new("CANCELLED");
}
```

---

## Rationale

### 1. Implementation cost is high
DU support requires complex nested partial declarations, compile-time exhaustiveness generators, polymorphic JSON discriminator converters, and EF Core owned entity mapping (40–80h effort).

### 2. Design stability
C# language proposals for native Discriminated Unions / Type Unions continue to evolve in the .NET design team. Rushing a library-specific syntax risks obsolescence once Roslyn standardizes language-level unions.

---

## Pre-conditions for Resuming (Calibrated)

The following will trigger the drafting and implementation of the DU generator:

- [ ] NuGet downloads ≥ 1,000/month or GitHub stars ≥ 500.
- [ ] At least 3 documented user issues / architectural RFC submissions requesting complex payload DUs.
- [ ] RFC for Discriminated Union generator approved.

---

## Consequences

- **Positive:** Engineering efforts remain focused on core BCL depth, AOT perfection, and DX cookbook.
- **Positive:** Clear, non-blocking path forward for users via `[SmartEnum]` exhaustive matching.
- **Negative:** Full payload-carrying unions (e.g. `Success(Amount)` vs `Declined(Reason, ErrorCode)`) require custom records or Thinktecture until v2.x.

