# Level 11 — Comprehensive Public API Coverage Verification Gate

> **Executable Source:** [`Level11_ComprehensiveApiCoverage.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level11_ComprehensiveApiCoverage.cs)  
> **Domain Types:** [`DomainTypes.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Domain/DomainTypes.cs)

## 1. Purpose & Invariant
Verify **100.00% AST and semantic contract coverage** across every remaining overload, shortcut attribute constructor, enum flag, explicit operator, and testing catalog member from [`docs/showcase/api-inventory.md`](api-inventory.md):
1. `[StrongId<T>]` across `Guid` (`V4`/`V7`, `RejectEmpty = false`), `int`, `long`, and `string`, including explicit conversions, `==`/`!=`, `Deconstruct`, and `CompareTo`.
2. All `15` string semantic shortcuts plus `[TrimStart]`, `[TrimEnd]`, `[NormalizeWhitespace]`, `[ExactLength]`, `[MinLength]`, `[MaxLength]`, and `[Regex]`.
3. Numeric primitives with `NumericOperations.All`, `NumericOperations.Additive`, `NumericOperations.Multiplicative`, `[Money]`, `[Money(string)]`, `[Money(string, double, double)]`, `[PrimitiveRange]` string bounds, exclusive bounds, and `ScaleFactor`.
4. All `9` date shortcuts and all `4` `DatePrimitiveKind` values (`DateOnly`, `DateTime`, `DateTimeOffset`, `TimeOnly`).
5. String-backed `[SmartEnum<string>]` lookups (`FromValue`, `TryFromValue`, `TryFromName`).
6. `AmortizationMode.Proportional`, `DomainPrimitiveFakeFactory` catalogs (`Identifiers`, `Shortcuts`, `Dates`, `Numerics`, `Strings`), and `DomainPrimitiveScenarios`.

## 2. Scope Boundaries & Capability Gaps
- `[Weight]`, `[Height]`, `[Distance]`, and `[Temperature]` are generated as `double` by `NumericPrimitiveGenerator` while `GeneratorSharedCatalog` maps those four shortcut names to `decimal` for `Dapper.SourceGenerators`/`EFCore.SourceGenerators`. When those generators are attached to the same assembly, use `[NumericPrimitive<double>]` with `[PrimitiveRange(...)]`.

---
[Previous: Level 10](level-10-enterprise-architecture.md) | [Index](readme.md)
