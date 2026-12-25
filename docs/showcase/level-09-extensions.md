# Level 09 — Official Satellite Packages, Persistence & Testing SDK

> **Executable Source:** [`Level09_Extensions.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level09_Extensions.cs)

## 1. Purpose & Invariant
Exercise all official satellite packages end-to-end against real in-memory hosts without external containers:
- **Diagnostics & Metrics (`EricksonLopez.DomainPrimitives`)**: `DomainPrimitivesMetrics` (`IsEnabled`, `RecordCreation`, `RecordValidationSuccess`, `RecordValidationFailure`, `TryCreateWithTelemetry`, `CreateWithTelemetry`), `DomainPrimitivesDiagnostics`, and `DomainPrimitiveEventSource` (`OnValidationFailed`, `ClearSubscribers()`).
- **EF Core (`EFCore` + `EFCore.SourceGenerators`)**: `ShowcaseDbContext` with `configurationBuilder.ConfigureDomainPrimitives()` over `UseInMemoryDatabase`.
- **Dapper (`Dapper` + `Dapper.SourceGenerators`)**: SQLite `:memory:` execution via `DapperDomainPrimitivesRegistration.RegisterAll()`, `DomainPrimitiveTypeHandler<TPrimitive, TValue>`, `DynamicParameters.AddParameters(...)`, `ParseMoneyLine()`, and `ParseValueObject()`.
- **OpenAPI (`OpenApi` + `OpenApi.SourceGenerators`)**: `DomainPrimitivesSchemaFilter.Apply(...)`.
- **Testing SDK (`Testing`)**: `DomainPrimitiveVerifyExtensions.Initialize()`, `DomainPrimitiveTestBuilder`, `DomainPrimitiveAssertionsExtensions`, `DomainPrimitiveFakeFactory`, and `DomainPrimitiveScenarios`.

## 2. Executed Walkthrough
```csharp
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Dapper.Generated;
using EricksonLopez.DomainPrimitives.Diagnostics;
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using EricksonLopez.DomainPrimitives.OpenApi.Generated;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Testing;

DomainPrimitivesMetrics.IsEnabled = true;
var telemetryEmail = DomainPrimitivesMetrics.CreateWithTelemetry<CustomerEmail, string>("telemetry@example.com");
DomainPrimitiveEventSource.ClearSubscribers();

DapperDomainPrimitivesRegistration.RegisterAll();

DomainPrimitiveVerifyExtensions.Initialize();
var built = DomainPrimitiveTestBuilder.For<CustomerEmail, string>()
    .WithValue(DomainPrimitiveFakeFactory.Strings.ValidEmail)
    .Must(static e => e.Contains('@'), "FORMAT", "Must contain @.")
    .BuildOrThrow();
((object)built).Should().HavePrimitiveValue<CustomerEmail, string>(DomainPrimitiveFakeFactory.Strings.ValidEmail);
```

---
[Previous: Level 08](level-08-customization.md) | [Index](readme.md) | [Next: Level 10 — Enterprise Reference Architecture](level-10-enterprise-architecture.md)
