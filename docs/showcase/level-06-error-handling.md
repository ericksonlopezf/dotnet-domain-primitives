# Level 06 — Fault Models & Error Handling

> **Executable Source:** [`Level06_ErrorHandling.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level06_ErrorHandling.cs)

## 1. Purpose & Invariant
Separate non-throwing perimeter error reporting (`PrimitiveError` value semantics, `Deconstruct`, `Equals`, `Create`, `None`, `IsError`) from fail-fast domain guards (`DomainPrimitiveValidationException` with all 4 constructor overloads) and BCL `IParsable.Parse` (`FormatException` without raw PII echoing per `SEC-005`).

## 2. Executed Walkthrough
```csharp
using System;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Validation;

if (!CustomerEmail.TryCreate("not-a-valid-email", out _, out var error))
{
    var (code, message) = error;
    Console.WriteLine($"Captured error: Code={code}, Message={message}, IsError={error.IsError}");
}

var sampleErr = PrimitiveError.Create("INVALID_STATE", "Invariant violated.");
var inner = new InvalidOperationException("Underlying invariant failure.");
var ex1 = new DomainPrimitiveValidationException(sampleErr);
var ex2 = new DomainPrimitiveValidationException(sampleErr, "email");
var ex3 = new DomainPrimitiveValidationException(sampleErr, inner);
var ex4 = new DomainPrimitiveValidationException(sampleErr, inner, "amount");
```

---
[Previous: Level 05](level-05-processing.md) | [Index](readme.md) | [Next: Level 07 — Scalability & Zero-Allocation](level-07-scalability.md)
