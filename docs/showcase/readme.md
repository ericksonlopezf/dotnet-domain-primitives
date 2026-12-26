# Executable Showcase Walkthrough (`Levels 00–11`)

Progressive showcase documentation for **EricksonLopez.DomainPrimitives** (`.NET 10 LTS`, C# 14). Every chapter mirrors its corresponding executable implementation under [`samples/EricksonLopez.DomainPrimitives.Showcase/Levels`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels) (`Level00_Conceptual.cs` through `Level11_ComprehensiveApiCoverage.cs`) and exercises **100% of the public API surface** across all 14 `src/` packages.

## Quick Execution

```powershell
# Run all 12 progressive levels non-interactively (CI mode)
dotnet run --project samples/EricksonLopez.DomainPrimitives.Showcase/EricksonLopez.DomainPrimitives.Showcase.csproj -c Release -- --all

# Launch interactive menu console
dotnet run --project samples/EricksonLopez.DomainPrimitives.Showcase/EricksonLopez.DomainPrimitives.Showcase.csproj -c Release

# Build standalone multi-layer enterprise OfficialSample solution
dotnet build samples/OfficialSample/OfficialSample.slnx -c Release -warnaserror
```

## Progressive Level Index

| Level | Guide | Executable Implementation | Core Topics |
|---|---|---|---|
| `00` | [Level 00: Conceptual Foundation](level-00-conceptual.md) | [`Level00_Conceptual.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level00_Conceptual.cs) | Primitive Obsession vs Strongly-Typed IDs, `IsDefault`, `Empty`, trade-offs |
| `01` | [Level 01: Quick Start](level-01-quickstart.md) | [`Level01_QuickStart.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level01_QuickStart.cs) | `TryCreate`, `PrimitiveError`, `Create`, semantic shortcuts (`[Email]`, `[Slug]`) |
| `02` | [Level 02: Full Configuration & AOT](level-02-full-configuration.md) | [`Level02_Configuration.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level02_Configuration.cs) | `[DomainPrimitivesDefaults]`, `JsonSerializerContext`, `DomainPrimitivesJsonRegistration`, `NewtonsoftJson` |
| `03` | [Level 03: Real-World Domain Scenarios](level-03-real-use-cases.md) | [`Level03_RealWorldUseCases.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level03_RealWorldUseCases.cs) | `[ValueObject]` (`with` re-validation), `ValueObject.SequenceEqual`, `[SmartEnum<T>]`, `AmortizationScheduleCalculator` |
| `04` | [Level 04: Advanced Integration](level-04-advanced-integration.md) | [`Level04_AdvancedIntegration.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level04_AdvancedIntegration.cs) | `AspNetCore` model binders, `DefaultDomainPrimitiveActionFilter`, `RemoveGuidRouteConstraintConvention`, DataAnnotations |
| `05` | [Level 05: Execution Mechanics & Batching](level-05-processing.md) | [`Level05_Processing.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level05_Processing.cs) | All 5 `PrimitiveCollectionExtensions` overloads, bounded `Channel<string>`, cooperative cancellation |
| `06` | [Level 06: Fault Models & Error Handling](level-06-error-handling.md) | [`Level06_ErrorHandling.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level06_ErrorHandling.cs) | `PrimitiveError` value semantics, `DomainPrimitiveValidationException` (all 4 ctors), `FormatException` hygiene |
| `07` | [Level 07: High-Throughput & Zero-Alloc](level-07-scalability.md) | [`Level07_Scalability.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level07_Scalability.cs) | `IUtf8SpanParsable`, `ISpanFormattable`, RFC 9562 `UuidVersion.V7`, `TimeProvider`, `Reconstitute` |
| `08` | [Level 08: Custom Extensibility](level-08-customization.md) | [`Level08_Customization.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level08_Customization.cs) | `INormalizer<T>`, `ICustomValidator<T>`, custom `DomainPrimitiveTypeHandler<TPrimitive, TValue>` |
| `09` | [Level 09: Satellite Adapters & Testing](level-09-extensions.md) | [`Level09_Extensions.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level09_Extensions.cs) | `DomainPrimitivesMetrics`, `EventSource`, `EFCore`, `Dapper` SQLite, `OpenApi` schema filter, `Testing` SDK |
| `10` | [Level 10: Enterprise Reference Architecture](level-10-enterprise-architecture.md) | [`Level10_EnterpriseArchitecture.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level10_EnterpriseArchitecture.cs) | Clean Architecture layering (`Domain` ← `Application` ← `Infrastructure`) with financial schedules |
| `11` | [Level 11: Comprehensive Public API Gate](level-11-comprehensive-api-coverage.md) | [`Level11_ComprehensiveApiCoverage.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level11_ComprehensiveApiCoverage.cs) | All 39 semantic shortcuts, explicit casts, `NumericOperations`, `SmartEnum<string>`, `FakeFactory` & `Scenarios` |

## Authoritative Contracts & Architecture
- [Public API Inventory](api-inventory.md)
- [Functional Map (Archetype I)](functional-map.md)
- [Architecture Overview](../architecture.md)
- [Cookbook](../cookbook.md)
- [API Reference](../api-reference.md)
