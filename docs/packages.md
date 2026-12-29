# NuGet Packages

`EricksonLopez.DomainPrimitives` is published as a family of 14 coordinated NuGet packages. All packages share the same version number and are released simultaneously.

---

## Package Overview

### Core Packages

These four packages form the foundation. Most consumers only need `EricksonLopez.DomainPrimitives`.

| Package ID | TFM | Role |
|-----------|------|------|
| `EricksonLopez.DomainPrimitives` | `net10.0` | **Primary Core Package** — single install for most users. Ships runtime diagnostics, OpenTelemetry metrics, and `AmortizationScheduleCalculator` (`9` public types) while bundling Abstractions + Generators + Analyzers. |
| `EricksonLopez.DomainPrimitives.Abstractions` | `net10.0` | Marker interfaces, declaration attributes, validation attributes, normalization attributes, `PrimitiveError`. Zero external dependencies. |
| `EricksonLopez.DomainPrimitives.Generators` | `netstandard2.0` | Roslyn Incremental Source Generator (`IIncrementalGenerator`) and attribute configuration diagnostics (`DP1001`–`DP1005`). Compile-time only — no runtime reference. |
| `EricksonLopez.DomainPrimitives.Analyzers` | `netstandard2.0` | Roslyn Analyzers & CodeFixes — enforce correct usage, immutability, API surface budget (`DP0001`–`DP0018`). Compile-time only. |

> [!NOTE]
> `Generators` and `Analyzers` are referenced by the meta-package as `OutputItemType="Analyzer" ReferenceOutputAssembly="false"`. They add zero runtime overhead.

---

### Integration Packages

Each integration package contains runtime components and source generators (bundled as `analyzers/dotnet/cs` assets). The generators enable **auto-discovery** — no per-type annotation is required in your domain layer.

| Package ID | TFM | Integrates With | Auto-discovery |
|-----------|------|-----------------|:-:|
| `EricksonLopez.DomainPrimitives.AspNetCore` | `net10.0` | ASP.NET Core model binding, route parameters, query strings | ✅ |
| `EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators` | `netstandard2.0` | Roslyn generator bundled inside AspNetCore package | — |
| `EricksonLopez.DomainPrimitives.EFCore` | `net10.0` | Entity Framework Core 10 `ValueConverter<TDomain, TValue>` | ✅ |
| `EricksonLopez.DomainPrimitives.EFCore.SourceGenerators` | `netstandard2.0` | Roslyn generator bundled inside EFCore package | — |
| `EricksonLopez.DomainPrimitives.Dapper` | `net10.0` | Dapper `SqlMapper.TypeHandler<T>` | ✅ |
| `EricksonLopez.DomainPrimitives.Dapper.SourceGenerators` | `netstandard2.0` | Roslyn generator bundled inside Dapper package | — |
| `EricksonLopez.DomainPrimitives.OpenApi` | `net10.0` | Swagger/OpenAPI schema filters (`Swashbuckle.AspNetCore`) and `IOpenApiSchemaTransformer` | ✅ |
| `EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators` | `netstandard2.0` | Roslyn generator bundled inside OpenApi package | — |
| `EricksonLopez.DomainPrimitives.NewtonsoftJson` | `net10.0` | Newtonsoft.Json (Json.NET) converters and contract resolver | ✅ |

> [!NOTE]
> **All five integration packages** (`AspNetCore`, `Dapper`, `EFCore`, `OpenApi`, and `NewtonsoftJson`) depend directly on `EricksonLopez.DomainPrimitives.Abstractions`, while **Testing** depends on `EricksonLopez.DomainPrimitives`.

> [!NOTE]
> **Mapping Note (Mapster / Mapperly):** For scalar primitives (`[StringPrimitive]`, `[StrongId]`, `[NumericPrimitive<T>]`), object mappers resolve the generated `explicit operator` automatically without requiring a dedicated mapping package. See [adr-017](adr/adr-017-mapster-integration-rationale.md).

---

### Testing Package

| Package ID | TFM | Role |
|-----------|------|------|
| `EricksonLopez.DomainPrimitives.Testing` | `net10.0` | Test helpers: fluent assertions, builders (`DomainPrimitiveTestBuilder`), scenarios (`DomainPrimitiveScenarios`), fake factories (`DomainPrimitiveFakeFactory`), and runner-agnostic `Verify` snapshot converters. |

---

## Dependency Graph

```mermaid
flowchart TD
    subgraph Core["Core Packages"]
        A["Abstractions\nnet10.0"]
        G["Generators\nnetstandard2.0"]
        An["Analyzers\nnetstandard2.0"]
        C["DomainPrimitives\n(meta-package)\nnet10.0"]
    end

    subgraph Integrations["Integration Packages"]
        ASP["AspNetCore\nnet10.0"]
        EF["EFCore\nnet10.0"]
        Dap["Dapper\nnet10.0"]
        OpenApi["OpenApi\nnet10.0"]
        Newtonsoft["NewtonsoftJson\nnet10.0"]
    end

    subgraph Generators["Bundled Source Generators (netstandard2.0)"]
        ASPSG["AspNetCore.SourceGenerators"]
        EFSG["EFCore.SourceGenerators"]
        DapSG["Dapper.SourceGenerators"]
        OpenApiSG["OpenApi.SourceGenerators"]
    end

    subgraph TestPkg["Testing"]
        Test["DomainPrimitives.Testing\nnet10.0"]
    end

    A --> G
    A --> An
    A --> C
    G --> C
    An --> C

    A --> ASP
    A --> EF
    A --> OpenApi
    A --> Dap
    A --> Newtonsoft
    C --> Test

    ASP -.- ASPSG
    EF -.- EFSG
    Dap -.- DapSG
    OpenApi -.- OpenApiSG

    classDef core fill:#512BD4,stroke:#fff,color:#fff;
    classDef integration fill:#28a745,stroke:#fff,color:#fff;
    classDef generator fill:#6c757d,stroke:#fff,color:#fff,stroke-dasharray:5 5;
    classDef testing fill:#ffc107,stroke:#fff,color:#000;

    class A,G,An,C core;
    class ASP,EF,Dap,OpenApi,Newtonsoft integration;
    class ASPSG,EFSG,DapSG,OpenApiSG generator;
    class Test testing;
```

---

## Installation

### Typical Application (Web API / Worker)

```bash
# Core — domain primitives
dotnet add package EricksonLopez.DomainPrimitives

# Add integrations as needed:
dotnet add package EricksonLopez.DomainPrimitives.EFCore
dotnet add package EricksonLopez.DomainPrimitives.AspNetCore
dotnet add package EricksonLopez.DomainPrimitives.Dapper
dotnet add package EricksonLopez.DomainPrimitives.OpenApi
dotnet add package EricksonLopez.DomainPrimitives.NewtonsoftJson

# For tests:
dotnet add package EricksonLopez.DomainPrimitives.Testing
```

### Zero-Dependency Contract Library (`net10.0`)

```bash
# Abstractions only — no generators, no external runtime dependencies
dotnet add package EricksonLopez.DomainPrimitives.Abstractions
```

---

## Central Package Management (CPM)

This repository uses `Directory.Packages.props` with `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`. All dependency versions are pinned centrally.

Key pinned versions (from `Directory.Packages.props`):

| Package | Version |
|---------|---------|
| `Microsoft.CodeAnalysis.CSharp` | `5.9.0` |
| `Microsoft.EntityFrameworkCore` | `10.0.16` |
| `Newtonsoft.Json` | `13.0.4` |
| `Dapper` | `2.1.100` |
| `Swashbuckle.AspNetCore.SwaggerGen` | `6.6.2` |
| `Verify` | `31.12.5` |
| `xunit` | `2.9.3` |
| `AwesomeAssertions` | `9.6.0` |
| `BenchmarkDotNet` | `0.15.8` |
| `coverlet.collector` | `10.1.1` |

---

## NuGet Links

All packages are published to [NuGet.org](https://www.nuget.org) under the `EricksonLopez` owner:

| Package | NuGet |
|---------|-------|
| `EricksonLopez.DomainPrimitives` | [nuget.org/packages/EricksonLopez.DomainPrimitives](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives) |
| `EricksonLopez.DomainPrimitives.Abstractions` | [nuget.org/packages/EricksonLopez.DomainPrimitives.Abstractions](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Abstractions) |
| `EricksonLopez.DomainPrimitives.EFCore` | [nuget.org/packages/EricksonLopez.DomainPrimitives.EFCore](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.EFCore) |
| `EricksonLopez.DomainPrimitives.AspNetCore` | [nuget.org/packages/EricksonLopez.DomainPrimitives.AspNetCore](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.AspNetCore) |
| `EricksonLopez.DomainPrimitives.Dapper` | [nuget.org/packages/EricksonLopez.DomainPrimitives.Dapper](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Dapper) |
| `EricksonLopez.DomainPrimitives.OpenApi` | [nuget.org/packages/EricksonLopez.DomainPrimitives.OpenApi](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.OpenApi) |
| `EricksonLopez.DomainPrimitives.NewtonsoftJson` | [nuget.org/packages/EricksonLopez.DomainPrimitives.NewtonsoftJson](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.NewtonsoftJson) |
| `EricksonLopez.DomainPrimitives.Testing` | [nuget.org/packages/EricksonLopez.DomainPrimitives.Testing](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Testing) |
