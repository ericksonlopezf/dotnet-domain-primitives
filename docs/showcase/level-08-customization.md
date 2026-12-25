# Level 08 — Custom Extensibility & Seam Replacement

> **Executable Source:** [`Level08_Customization.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level08_Customization.cs)

## 1. Purpose & Invariant
Demonstrate user-authored extensions for pre-validation normalization (`INormalizer<T>`), algorithmic check rules (`ICustomValidator<T>`), and custom Dapper type handler subclassing (`DomainPrimitiveTypeHandler<TPrimitive, TValue>`).

## 2. Executed Walkthrough
```csharp
using EricksonLopez.DomainPrimitives.Dapper;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

var sku = SkuCode.Create("  prd-99999-a  "); // Normalized to "PRD-99999-A" via SkuNormalizer

private sealed class AuditableSkuTypeHandler : DomainPrimitiveTypeHandler<SkuCode, string>
{
    public override SkuCode Parse(object value) => base.Parse(value);
}
```

---
[Previous: Level 07](level-07-scalability.md) | [Index](readme.md) | [Next: Level 09 — Satellite Adapters & Testing](level-09-extensions.md)
