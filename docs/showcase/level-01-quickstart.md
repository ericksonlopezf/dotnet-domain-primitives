# Level 01 — Quick Start (`Create` & `TryCreate`)

> **Executable Source:** [`Level01_QuickStart.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level01_QuickStart.cs)  
> **Domain Types:** [`DomainTypes.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Domain/DomainTypes.cs)

## 1. Purpose & Invariant
Demonstrate zero-exception perimeter ingestion via `TryCreate(raw, out result, out PrimitiveError)` alongside fail-fast domain construction via `Create(raw)` using semantic shortcut attributes (`[Email]`, `[Slug]`, `[StrongId<int>]`).

## 2. Executed Walkthrough
```csharp
using System;
using EricksonLopez.DomainPrimitives;

if (CustomerEmail.TryCreate("  Engineering@Example.COM  ", out var validEmail, out var error))
{
    Console.WriteLine($"Normalized CustomerEmail: {validEmail.Value}");
}

if (!CustomerEmail.TryCreate("invalid-email-address", out _, out var invalidError))
{
    Console.WriteLine($"Rejected invalid email: {invalidError.Code} - {invalidError.Message}");
}

var slug = ProductSlug.Create("edge-industrial-sensor-v2");
var codeId = ProductCodeId.Create(42);

[Email(MaxLength = 254)]
public readonly partial record struct CustomerEmail;

[Slug(MaxLength = 120)]
public readonly partial record struct ProductSlug;

[StrongId<int>]
public readonly partial record struct ProductCodeId;
```

---
[Previous: Level 00](level-00-conceptual.md) | [Index](readme.md) | [Next: Level 02 — Configuration & AOT](level-02-full-configuration.md)
