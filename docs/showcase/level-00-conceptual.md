# Level 00 — Conceptual & Invariant Foundation

> **Executable Source:** [`Level00_Conceptual.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level00_Conceptual.cs)  
> **Domain Types:** [`DomainTypes.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Domain/DomainTypes.cs)

## 1. Purpose & Invariant
Eliminate **Primitive Obsession** (passing raw `Guid`, `string`, `decimal`, and `int` scalars across application methods) by generating compile-time, nominal `readonly partial record struct` wrappers that share zero-allocation value semantics and enforce `IsDefault` guards (`DP0007`).

## 2. Trade-Offs vs Traditional Approaches
- **Compile-Time Nominal Safety**: `CustomerId` and `OrderId` cannot be swapped accidentally across parameter lists.
- **Zero Heap Churn**: `readonly partial record struct` instances live on the stack or inline inside parent records.
- **Deliberate Trade-Off**: Requires declaring `readonly partial record struct` types and running C# 14 Roslyn source generation (`Generators` + `Analyzers`).

## 3. Executed Walkthrough
```csharp
using System;
using EricksonLopez.DomainPrimitives;

var customerId = CustomerId.Create();
var orderId = OrderId.Create();
var emptyCustomer = CustomerId.Empty;

Console.WriteLine($"CustomerId ({CustomerId.PrimitiveName}): {customerId}, IsDefault={customerId.IsDefault}");
Console.WriteLine($"OrderId ({OrderId.PrimitiveName}): {orderId}, IsDefault={orderId.IsDefault}");
Console.WriteLine($"Empty Sentinel IsDefault={emptyCustomer.IsDefault}");

[StrongId<Guid>]
public readonly partial record struct CustomerId;

[StrongId<Guid>]
public readonly partial record struct OrderId;
```

---
[Index](readme.md) | [Next: Level 01 — Quick Start](level-01-quickstart.md)
