# EricksonLopez.DomainPrimitives

Allocation-minimized, compile-time validated Domain Primitives, SmartEnums, and Roslyn Code Analyzers for modern .NET enterprise systems.

[![CI](https://img.shields.io/github/actions/workflow/status/ericksonlopezf/dotnet-domain-primitives/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/ericksonlopezf/dotnet-domain-primitives/actions)
[![Coverage](https://img.shields.io/codecov/c/github/ericksonlopezf/dotnet-domain-primitives?style=for-the-badge&logo=codecov&logoColor=white)](https://codecov.io/gh/ericksonlopezf/dotnet-domain-primitives)
[![Quality Gate](https://img.shields.io/sonar/quality_gate/ericksonlopezf_dotnet-domain-primitives?server=https%3A%2F%2Fsonarcloud.io&style=for-the-badge&logo=sonarcloud&logoColor=white)](https://sonarcloud.io/summary/new_code?id=ericksonlopezf_dotnet-domain-primitives)
[![Mutation Score](https://img.shields.io/badge/Mutation_Score-100%25-brightgreen?style=for-the-badge&logo=stryker&logoColor=white)](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/mutation-score.md)
[![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives?style=for-the-badge&logo=nuget&logoColor=white&color=512BD4)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EricksonLopez.DomainPrimitives?style=for-the-badge&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET_10_LTS-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![NativeAOT](https://img.shields.io/badge/NativeAOT-Core_Full_%7C_Partial-blue?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/features-matrix.md)

---

**EricksonLopez.DomainPrimitives** is the enterprise standard for modeling **provably valid, allocation-minimized scalar value types, strongly-typed identifiers, composite value objects, and SmartEnums** in modern .NET (`.NET 10 LTS`, plus `.NET Standard 2.0` exclusively for Roslyn Analyzers & Source Generators). By combining compile-time Roslyn source generators, architectural code analyzers, and NativeAOT-first converters, it eliminates Primitive Obsession and defensive validation boilerplate while delivering bare-metal execution performance and allocation-minimized hot paths.

---

## Table of Contents

- [What Problem It Solves](#-what-problem-it-solves)
- [Key Features](#-key-features)
- [Ecosystem](#-ecosystem)
- [Documentation](#-documentation)
  - [Step-by-Step Interactive Showcase (Levels 00 to 11)](#-step-by-step-interactive-showcase-levels-00-to-11)
  - [Technical Reference & Architecture Guides](#-technical-reference--architecture-guides)
- [Installation](#-installation)
  - [1. Core & Abstractions Packages](#1-core--abstractions-packages)
  - [2. Optional Framework & Integration Packages](#2-optional-framework--integration-packages)
  - [3. Analyzers, Source Generators & Testing Packages](#3-analyzers-source-generators--testing-packages)
- [Quick Start](#-quick-start)
  - [1. Declarative Domain Primitive](#1-declarative-domain-primitive)
  - [2. Strongly-Typed Identifier](#2-strongly-typed-identifier)
  - [3. Type-Safe SmartEnum](#3-type-safe-smartenum)
  - [4. Composite Value Object](#4-composite-value-object)
  - [5. Zero-Allocation Validation & Result Pipeline](#5-zero-allocation-validation--result-pipeline)
- [Core Use Cases](#-core-use-cases)
  - [Use Case 1: Clean Architecture / CQRS Command Handler](#use-case-1-clean-architecture--cqrs-command-handler)
  - [Use Case 2: Multi-Step Domain Validation Pipeline](#use-case-2-multi-step-domain-validation-pipeline)
  - [Use Case 3: Zero-Allocation Minimal API Route & Body Model Binding](#use-case-3-zero-allocation-minimal-api-route--body-model-binding)
  - [Use Case 4: EF Core Relational Persistence Mapping](#use-case-4-ef-core-relational-persistence-mapping)
  - [Use Case 5: High-Throughput Microservice Queries with Dapper](#use-case-5-high-throughput-microservice-queries-with-dapper)
  - [Use Case 6: Live Compile-Time Roslyn Architectural Enforcement](#use-case-6-live-compile-time-roslyn-architectural-enforcement)
- [Configuration & Integrations](#-configuration--integrations)
  - [ASP.NET Core Binding](#aspnet-core-binding)
  - [OpenAPI / Swagger Schema Generation](#openapi--swagger-schema-generation)
  - [Entity Framework Core Value Converters](#entity-framework-core-value-converters)
  - [Dapper Type Handlers](#dapper-type-handlers)
  - [System.Text.Json & NativeAOT](#systemtextjson--nativeaot)
  - [Newtonsoft.Json Migration Integration](#newtonsoftjson-migration-integration)
  - [Roslyn Diagnostic Analyzers](#roslyn-diagnostic-analyzers)
- [Testing & Quality](#-testing--quality)
  - [Fluent Assertions API](#fluent-assertions-api)
  - [Realistic Test Data Generation](#realistic-test-data-generation)
  - [Mutation Testing & Quality Gates](#mutation-testing--quality-gates)
- [Performance Benchmarks](#-performance-benchmarks)
  - [Primary Operations Benchmark](#primary-operations-benchmark)
  - [BCL Span & UTF-8 Zero-Allocation Paths](#bcl-span--utf-8-zero-allocation-paths)
  - [Integration Overhead (EF Core & Dapper)](#integration-overhead-ef-core--dapper)
- [Compatibility & Technical Matrix](#-compatibility--technical-matrix)
  - [Target Frameworks & NativeAOT](#target-frameworks--nativeaot)
  - [Primitive Category Taxonomy & Generated Interfaces](#primitive-category-taxonomy--generated-interfaces)
- [Architecture & Design Principles](#-architecture--design-principles)
  - [End-to-End Architectural Pipeline](#end-to-end-architectural-pipeline)
  - [Primitive Lifecycle & State Machine](#primitive-lifecycle--state-machine)
  - [Architectural Boundaries & Non-Goals](#architectural-boundaries--non-goals)
- [Best Practices & Anti-Patterns](#-best-practices--anti-patterns)
- [Troubleshooting & Common Pitfalls](#-troubleshooting--common-pitfalls)
- [Part of the EricksonLopez Ecosystem](#-part-of-the-ericksonlopez-ecosystem)
- [Contributing](#-contributing)
  - [Prerequisites](#prerequisites)
  - [Development Workflow](#development-workflow)
- [License](#-license)

---

## 🎯 What Problem It Solves

Primitive Obsession is among the most pervasive anti-patterns in enterprise software engineering:

1. **The Hidden Cost of Primitive Obsession:**
   Using raw `string`, `Guid`, `int`, or `decimal` types allows illegal and unnormalized values (such as empty strings, malformed email addresses, or negative monetary balances) to traverse domain boundaries undetected. This forces developers to duplicate defensive validation logic across controllers, services, repositories, and UI layers.
2. **Heap Allocations & GC Overhead in Class-Based Wrappers:**
   Traditional object-oriented Value Object implementations rely on `class` reference types. In high-throughput distributed systems, instantiating millions of transient identifier and scalar wrapper objects triggers intense Gen0/Gen1 heap churn, resulting in GC pauses and degraded P99 latencies.
3. **Runtime Reflection in ORMs, Serializers, and Mappers:**
   Conventional value converters rely on runtime reflection (`Activator.CreateInstance`, `MethodInfo.Invoke`), inducing startup latency, degrading throughput, and breaking NativeAOT trimming optimization.
4. **Accidental Type Substitution & Invariant Drift:**
   Passing raw scalar types into methods accepting multiple parameters of the same underlying type (e.g. `TransferFunds(Guid sourceId, Guid targetId, decimal amount)`) leads to catastrophic silent bugs that the compiler cannot detect.

### How `EricksonLopez.DomainPrimitives` Solves This

- **Guaranteed Validity by Construction:** Instances cannot be created in an invalid state. Constructors are private and creation is routed through source-generated `Create`, `TryCreate`, and `TryParse` methods that enforce validation rules deterministically.
- **Allocation-Minimized Hot Paths:** Source-generated primitives are `readonly partial record struct` types that reside entirely on the stack or inline within entity memory layouts. Non-string primitives and StrongIds achieve **0 bytes allocated**. String primitives with NFC Unicode normalization incur at most **1 string allocation** when non-NFC input normalization is required (for homoglyph-attack prevention per SEC-004 / [ADR-027](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/adr/adr-027-positioning-zero-allocation-correction.md)).
- **Compile-Time Incremental Code Generation:** All factory methods, parsers (`IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`), formatters (`ISpanFormattable`, `IUtf8SpanFormattable`), equality operators, JSON converters, EF Core ValueConverters, and Dapper TypeHandlers are emitted at compile time.
- **Live IDE Architectural Enforcement:** 18 dedicated Roslyn analyzer rules (`DP0001`–`DP0018`) and 5 generator configuration diagnostics (`DP1001`–`DP1005`) intercept invalid modeling patterns, direct string comparisons, and public constructor bypasses in real time with automated code fixes.
- **NativeAOT & Trimming Readiness:** Core and first-party runtime adapters (`DomainPrimitives`, `Abstractions`, `AspNetCore`, `EFCore`, `Dapper`) compile cleanly with `<IsAotCompatible>true</IsAotCompatible>` and `<EnableTrimAnalyzer>true</EnableTrimAnalyzer>`, `OpenApi` generates reflection-free filters while depending on non-AOT `Swashbuckle.AspNetCore.SwaggerGen 6.6.2` (`Partial` / `EX-AOT-PARTIAL`), and legacy `NewtonsoftJson` and test-only `Testing` carry explicit `EX-AOT-PARTIAL` exemptions.

---

## ⚡ Key Features

- 🚀 **Allocation-Minimized Memory Footprint**: Stack-allocated `readonly record struct` value types achieve **0 B** on non-string paths (StrongId, SmartEnum, NumericPrimitive). String primitives incur 1 allocation for NFC normalization. See [Performance Benchmarks](#-performance-benchmarks).
- 🛠️ **Roslyn Incremental Source Generators**: Compile-time emission of `IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`, `ISpanFormattable`, and explicit conversion operators.
- 🔍 **Live Architectural Code Analyzers**: 18 Roslyn diagnostic rules (DP0001–DP0018) with automated code fixes enforce immutability, validation integrity, and API surface budgets.
- 🏷️ **39 Pre-Configured Semantic Shortcuts**: Instant domain modeling with built-in attributes (`15` string, `15` numeric, `9` date shortcuts — full catalog in [API Reference](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/api-reference.md)) such as `[Email]`, `[Phone]`, `[Url]`, `[Slug]`, `[CountryCode]`, `[IBAN]`, `[ISBN]`, `[Money]`, `[Price]`, `[TaxRate]`, `[Percentage]`, `[Quantity]`, `[Rating]`, `[BirthDate]`, and `[ExpirationDate]`. Emitted `StringPrimitive` regex validators guard `RegexOptions.NonBacktracking` under `#if NET7_0_OR_GREATER` for consumer TFM safety.
- 🧩 **Zero-Contamination Persistence Adapters**: Compile-time auto-discovery adapters for Entity Framework Core (`ConfigureDomainPrimitives`) and Dapper (`RegisterAll`).
- 🌐 **NativeAOT & Trimming-First Architecture**: Trim-safe, zero-reflection execution across core and first-party runtime packages (see [compatibility table](#target-frameworks--nativeaot)); `NewtonsoftJson` and test-only `Testing` carry explicit `EX-AOT-PARTIAL` exemptions.
- 🎯 **Railway-Oriented Result Pattern Interop**: Zero-overhead integration with `EricksonLopez.Result` and third-party functional monads via the `TryCreate` `out` parameter pattern.
- 🧪 **Comprehensive Testing & Data Tooling**: Fluent assertions, scenario suites (`DomainPrimitiveScenarios`), and realistic fake data generators (`DomainPrimitiveFakeFactory`).

---

## 📦 Ecosystem

| Package | Version | Description |
|---|---|---|
| [`EricksonLopez.DomainPrimitives`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives) | Core domain primitives, SmartEnums, attributes, and Roslyn generators |
| [`EricksonLopez.DomainPrimitives.Abstractions`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.Abstractions?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Abstractions) | Zero-dependency contracts (`IDomainPrimitive<TSelf, TValue>`, `IStrongId<TSelf, TValue>`, `PrimitiveError`) |
| [`EricksonLopez.DomainPrimitives.AspNetCore`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.AspNetCore) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.AspNetCore?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.AspNetCore) | ASP.NET Core Minimal APIs model binding & route parameter validation |
| [`EricksonLopez.DomainPrimitives.EFCore`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.EFCore) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.EFCore?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.EFCore) | Entity Framework Core zero-contamination ValueConverter conventions |
| [`EricksonLopez.DomainPrimitives.Dapper`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Dapper) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.Dapper?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Dapper) | Dapper compile-time type handlers and bulk auto-registration |
| [`EricksonLopez.DomainPrimitives.OpenApi`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.OpenApi) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.OpenApi?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.OpenApi) | Swagger / OpenAPI schema filter generators for primitive documentation |
| [`EricksonLopez.DomainPrimitives.Testing`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Testing) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.Testing?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Testing) | Fluent assertions, test builders, scenario data, and fake generators |
| [`EricksonLopez.DomainPrimitives.NewtonsoftJson`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.NewtonsoftJson) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.NewtonsoftJson?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.NewtonsoftJson) | Newtonsoft.Json contract resolvers and converters for legacy systems |
| [`EricksonLopez.DomainPrimitives.Analyzers`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Analyzers) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.Analyzers?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Analyzers) | Roslyn diagnostic analyzers (DP0001–DP0018) and automated code fixes |
| [`EricksonLopez.DomainPrimitives.Generators`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Generators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.Generators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Generators) | Roslyn incremental source generators emitting parsers, formatters, and factory methods |
| [`EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators) | Roslyn source generators emitting ASP.NET Core model binding and route parsers |
| [`EricksonLopez.DomainPrimitives.EFCore.SourceGenerators`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.EFCore.SourceGenerators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.EFCore.SourceGenerators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.EFCore.SourceGenerators) | Roslyn source generators emitting EF Core ValueConverter configurations |
| [`EricksonLopez.DomainPrimitives.Dapper.SourceGenerators`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Dapper.SourceGenerators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.Dapper.SourceGenerators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.Dapper.SourceGenerators) | Roslyn source generators emitting Dapper TypeHandler registrations |
| [`EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators`](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators) | Roslyn source generators emitting OpenAPI schema filters and descriptions |

> [!NOTE]
> The ecosystem consists of **14 coordinated NuGet packages** released in lockstep, including 6 compile-time Roslyn Source Generator and Analyzer packages (`Generators`, `Analyzers`, `AspNetCore.SourceGenerators`, `EFCore.SourceGenerators`, `Dapper.SourceGenerators`, `OpenApi.SourceGenerators`). See the [Full Packages Specification](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/packages.md) for the complete dependency graph and target framework matrix.

---

## 📚 Documentation

> 🌐 **Official Portal & Landing:** [Library Landing](https://ericksonlopez.dev/libraries/domain-primitives/) · [Conceptual Docs](https://ericksonlopez.dev/docs/domain-primitives/) · [API Reference](https://ericksonlopez.dev/api-reference/domain-primitives/)  
> 📦 **GitHub Docs Hub:** [https://github.com/ericksonlopezf/dotnet-domain-primitives/tree/main/docs](https://github.com/ericksonlopezf/dotnet-domain-primitives/tree/main/docs)

### 🎓 Step-by-Step Interactive Showcase (Levels 00 to 11)

> 📖 **Showcase Catalog & Implementation Guide:** [`docs/showcase/readme.md`](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/readme.md)  
> ▶️ **Run Complete CI Showcase (`--all`):** `dotnet run --project samples/EricksonLopez.DomainPrimitives.Showcase/EricksonLopez.DomainPrimitives.Showcase.csproj -c Release -- --all`

| Level | Topic | Showcase Projects | Description |
|---|---|---|---|
| [**Level 00**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-00-conceptual.md) | **Conceptual Architecture** | `README.md` | Core foundational philosophy, advantages, trade-offs, and competitive comparisons |
| [**Level 01**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-01-quickstart.md) | **Quick Start** | `01-GettingStarted` | Minimum configuration, first functional primitive (`[Email]`, `[StrongId<Guid>]`), `TryCreate` |
| [**Level 02**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-02-full-configuration.md) | **Full Configuration** | `08-SerializationAndMapping`, `09-SourceGenerators`, `11-SmartEnums` | Assembly defaults (`[assembly: DomainPrimitivesDefaults]`), JSON serialization, Smart Enums |
| [**Level 03**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-03-real-use-cases.md) | **Real Use Cases** | `04-ValueObjects`, `05-StronglyTypedIds`, `13-DomainCollections` | 39 semantic shortcuts, composite Value Objects, `AmortizationScheduleCalculator`, `Match`/`Map`/`Switch` |
| [**Level 04**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-04-advanced-integration.md) | **Advanced Integration** | `15-AspNetCoreIntegration`, `16-EFCoreIntegration`, `17-MediatRIntegration` | ASP.NET Core model binding, EF Core `ConfigureDomainPrimitives()`, MediatR CQRS pipelines |
| [**Level 05**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-05-processing.md) | **Processing** | `21-BackgroundProcessing` | High-throughput `Channel<T>` producer/consumer with boundary reconstruction via `TryCreate` |
| [**Level 06**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-06-error-handling.md) | **Error Handling** | `02-FirstResult`, `03-Errors`, `19-UnitTesting` | `PrimitiveError` struct, standardized error codes, Result pattern, fluent test builders |
| [**Level 07**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-07-scalability.md) | **Scalability & Performance** | `14-Performance` | Stack-allocated structs, zero GC allocations on success, span-based parsing (`ISpanParsable<T>`) |
| [**Level 08**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-08-customization.md) | **Customization** | `22-CustomImplementations` | Custom validators (`ICustomValidator<T>`), normalizers (`INormalizer<T>`), assembly defaults |
| [**Level 09**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-09-extensions.md) | **Extensions** | `18-Observability`, `23-DapperIntegration`, `24-OpenApiIntegration` | OpenTelemetry metrics, static event sources, Dapper `RegisterAll()`, OpenAPI Swagger filters |
| [**Level 10**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-10-enterprise-architecture.md) | **Enterprise Architecture** | `06-EntitiesAndAggregates`, `07-DomainEvents`, `12-Specifications`, `20-EndToEndApplication` | Tactical DDD aggregates, domain events, specification pattern, full Clean Architecture |
| [**Level 11**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/level-11-comprehensive-api-coverage.md) | **Comprehensive API Gate** | `Level11_ComprehensiveApiCoverage.cs` | 100.00% AST coverage across all 39 shortcuts, casts, operators, `NumericOperations`, `FakeFactory` |

### 📖 Technical Reference & Architecture Guides

- [**Quick Start**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/quickstart.md) & [**Getting Started**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/getting-started.md) — Toolchain prerequisites (`global.json`), package selection, DI lifetimes, and 5-minute setup.
- [**Public API Inventory**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/api-inventory.md) ([root mirror](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/api-inventory.md)) — 100% authoritative inventory of public types, attributes, and extension methods across all 14 `src/` packages.
- [**Architecture Functional Map**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/showcase/functional-map.md) ([root mirror](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/functional-map.md)) — Complete Archetype I 6-stage lifecycle mapping and 5 formal invariant axes.
- [**API Reference**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/api-reference.md) — Microsoft Learn standard documentation (12 sections per member).
- [**Architecture & Invariants**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/architecture.md) — Complete architectural blueprint, Mermaid 12 diagrams, memory layouts, and domain boundaries.
- [**Architecture & Flow Diagrams**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/diagrams.md) — 5 focused Mermaid 12 diagrams covering pipeline, validation, adapters, telemetry, and testing.
- [**Architectural Decision Records (ADRs)**](https://github.com/ericksonlopezf/dotnet-domain-primitives/tree/main/docs/adr) — 46 formal ADRs (`adr-000`–`adr-045`) documenting design rationale and rejected proposals.
- [**Technical Audit**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/audit.md) — Comprehensive technical audit, guarantees, and system invariants.
- [**Competitive Audit**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/competitive-audit.md) — In-depth market comparison vs StronglyTypedId and Vogen.
- [**Features & Compatibility Matrix**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/features-matrix.md) — Target framework matrix, diagnostics, and supported features.
- [**Roslyn Diagnostic Rules Reference**](https://github.com/ericksonlopezf/dotnet-domain-primitives/tree/main/docs/rules) — Complete reference for analyzer rules `DP0001`–`DP0018` and generator rules `DP1001`–`DP1005`.
- [**Testing & Quality Audit**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/quality-audit.md) & [**Quality Gates**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/quality-gates.md) — Quality gates, compiler settings, and mutation test verification.
- [**Cookbook & Production Recipes**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/cookbook.md) — Ready-to-use production recipes for enterprise architectures.
- [**Best Practices & Guidelines**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/best-practices.md) — Official production guidelines for domain modeling and persistence.
- [**Troubleshooting & FAQ**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/troubleshooting.md) — Common compiler errors, Roslyn analyzer fixes, and FAQ ([FAQ Guide](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/faq.md)).
- [**Migration Guide (v4)**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/migration-v4.md) — Step-by-step upgrade guide from `v3.0.0` to `v4.0.0`, verified breaking changes, and replacements.
- [**Performance & Allocation Analysis**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/performance.md) ([Allocation Deep-Dive](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/analysis/allocations.md)) — Measured BenchmarkDotNet results and zero-allocation proofs.
- [**Mutation Score Report**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/mutation-score.md) — Package-by-package Stryker.NET mutation testing score report (`break >= 95%`).
- [**Security Architecture**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/security.md) — ReDoS prevention (`SEC-002`), Unicode NFC normalization (`SEC-004`), and PII protection (`SEC-005`).
- [**CI/CD & Build Pipeline**](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/ci-cd-pipelines.md) — Automated GitHub Actions workflows, NativeAOT probes, and OIDC/Sigstore release automation.

---

## 📥 Installation

Install the necessary packages using the .NET CLI or NuGet Package Manager:

### 1. Core & Abstractions Packages

```bash
# Core package (bundles EricksonLopez.DomainPrimitives.Generators and .Analyzers)
dotnet add package EricksonLopez.DomainPrimitives

# Zero-dependency contracts for pure Domain layers (IDomainPrimitive, IStrongId, PrimitiveError)
dotnet add package EricksonLopez.DomainPrimitives.Abstractions
```

### 2. Optional Framework & Integration Packages

```bash
# ASP.NET Core Minimal APIs & MVC model binding (bundles AspNetCore.SourceGenerators)
dotnet add package EricksonLopez.DomainPrimitives.AspNetCore

# Entity Framework Core ValueConverter auto-configuration (bundles EFCore.SourceGenerators)
dotnet add package EricksonLopez.DomainPrimitives.EFCore

# Dapper TypeHandler registration (bundles Dapper.SourceGenerators)
dotnet add package EricksonLopez.DomainPrimitives.Dapper

# Swagger / OpenAPI Schema generation (bundles OpenApi.SourceGenerators)
dotnet add package EricksonLopez.DomainPrimitives.OpenApi

# Newtonsoft.Json legacy serialization support (non-AOT)
dotnet add package EricksonLopez.DomainPrimitives.NewtonsoftJson
```

### 3. Analyzers, Source Generators & Testing Packages

```bash
# Fluent assertions, fake data factories, and scenario runners
dotnet add package EricksonLopez.DomainPrimitives.Testing

# Standalone Roslyn analyzer & generator packages (already bundled in parent packages above)
dotnet add package EricksonLopez.DomainPrimitives.Analyzers
dotnet add package EricksonLopez.DomainPrimitives.Generators
dotnet add package EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators
dotnet add package EricksonLopez.DomainPrimitives.EFCore.SourceGenerators
dotnet add package EricksonLopez.DomainPrimitives.Dapper.SourceGenerators
dotnet add package EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators
```

---

## 🚀 Quick Start

### 1. Declarative Domain Primitive

Decorate a `readonly partial record struct` with semantic attributes. The source generator automatically emits parsers, formatters, validation pipelines, equality operators, and JSON converters.

```csharp
using EricksonLopez.DomainPrimitives;

// Usage:
CountryIsoCode code = CountryIsoCode.Create("  us  "); // Value: "US"
EmailAddress email = EmailAddress.Create("user@example.com"); // Validated & normalized

// String primitive with normalization and regex constraints
[StringPrimitive]
[Trim, UpperCase, Length(2, 2)]
public readonly partial record struct CountryIsoCode;

// Built-in shortcut for RFC 5321 compliant email addresses
[Email]
public readonly partial record struct EmailAddress;
```

### 2. Strongly-Typed Identifier

Eliminate identifier transposition bugs by declaring strongly-typed IDs backed by `Guid`, `long`, `int`, or `string`:

```csharp
using EricksonLopez.DomainPrimitives;

// Usage:
CustomerId customerId = CustomerId.Create(); // Generates new Guid
OrderId orderId = OrderId.Create(1001L);      // Validated non-empty identifier

[StrongId<Guid>]
public readonly partial record struct CustomerId;

[StrongId<long>]
public readonly partial record struct OrderId;
```

### 3. Type-Safe SmartEnum

Model exhaustive, polymorphic business states with $O(1)$ dictionary lookups and compile-time pattern matching:

```csharp
using EricksonLopez.DomainPrimitives;

// Compile-time exhaustive pattern matching:
OrderStatus status = OrderStatus.Processing;
string description = status.Match(
    whenPending: () => "Awaiting payment",
    whenProcessing: () => "Fulfilling items in warehouse",
    whenShipped: () => "In transit with carrier",
    whenDelivered: () => "Successfully delivered");

[SmartEnum<int>]
public readonly partial record struct OrderStatus
{
    public static readonly OrderStatus Pending = new(1);
    public static readonly OrderStatus Processing = new(2);
    public static readonly OrderStatus Shipped = new(3);
    public static readonly OrderStatus Delivered = new(4);
}
```

### 4. Composite Value Object

Model multi-property domain concepts that enforce cross-property invariants via partial validation hooks:

```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

[ValueObject]
public readonly partial record struct Address
{
    public required string Street { get; init; }
    public required string City { get; init; }
    public required string ZipCode { get; init; }

    static partial void Validate(ref Address value, ref PrimitiveError error)
    {
        if (string.IsNullOrWhiteSpace(value.Street))
            error = new PrimitiveError("Address.EmptyStreet", "Street cannot be empty.");
        else if (string.IsNullOrWhiteSpace(value.City))
            error = new PrimitiveError("Address.EmptyCity", "City cannot be empty.");
        else if (string.IsNullOrWhiteSpace(value.ZipCode))
            error = new PrimitiveError("Address.EmptyZipCode", "Zip code cannot be empty.");
    }
}
```

### 5. Zero-Allocation Validation & Result Pipeline

Execute high-throughput validation without throwing exceptions or incurring heap allocations:

```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

// Stack-allocated TryCreate with out PrimitiveError (0 bytes allocated)
if (EmailAddress.TryCreate(userInput, out EmailAddress email, out PrimitiveError error))
{
    Console.WriteLine($"Valid email: {email.Value}");
}
else
{
    Console.WriteLine($"Validation failed [{error.Code}]: {error.Message}");
}

// High-performance UTF-8 byte span parsing (Zero string allocations)
ReadOnlySpan<byte> utf8Buffer = "alice@example.com"u8;
if (EmailAddress.TryParse(utf8Buffer, null, out EmailAddress parsedEmail))
{
    Console.WriteLine($"Parsed from UTF-8 span: {parsedEmail}");
}
```

---

## 💡 Core Use Cases

### Use Case 1: Clean Architecture / CQRS Command Handler

Strongly-typed IDs and primitives guarantee invariant integrity before business logic executes in Application handlers:

```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives;

public readonly record struct RegisterCustomerCommand(
    CustomerId Id,
    EmailAddress Email,
    AccountBalance InitialDeposit);

public sealed class RegisterCustomerHandler
{
    private readonly ICustomerRepository _repository;

    public RegisterCustomerHandler(ICustomerRepository repository) => _repository = repository;

    public async Task<CustomerId> HandleAsync(RegisterCustomerCommand command, CancellationToken ct)
    {
        // Command parameters are guaranteed valid and non-null by the type system
        var customer = new Customer(command.Id, command.Email, command.InitialDeposit);
        await _repository.SaveAsync(customer, ct);
        return customer.Id;
    }
}
```

### Use Case 2: Multi-Step Domain Validation Pipeline

Bridge `TryCreate` with `EricksonLopez.Result` for Railway-Oriented Programming without coupling domain types to external monad libraries:

```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.Result;

// Chained functional flow:
Result<CustomerProfile> profileResult = DomainResultBridge.ToResult(rawEmail)
    .Map(email => new CustomerProfile(email));

public static class DomainResultBridge
{
    public static Result<EmailAddress> ToResult(string? raw) =>
        EmailAddress.TryCreate(raw, out EmailAddress email, out PrimitiveError error)
            ? Result<EmailAddress>.Success(email)
            : Result<EmailAddress>.Failure(Error.Validation(error.Code ?? "VALIDATION_ERROR", error.Message ?? "Invalid email."));
}
```

### Use Case 3: Zero-Allocation Minimal API Route & Body Model Binding

Primitives automatically bind from route parameters, query strings, and JSON bodies via `IParsable<T>` and `IUtf8SpanParsable<T>`:

```csharp
using EricksonLopez.DomainPrimitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var app = WebApplication.Create();

// Automatically parsed from route via IParsable<CustomerId>
app.MapGet("/api/customers/{id}", (CustomerId id) => Results.Ok(new { Id = id.Value }));

// Automatically deserialized and validated from JSON body
app.MapPost("/api/customers", (CreateCustomerRequest request) =>
{
    // Properties are already strongly-typed primitives
    return Results.Created($"/api/customers/{request.Id}", request);
});
```

### Use Case 4: EF Core Relational Persistence Mapping

Persist domain primitives into relational databases without contaminating domain models with persistence attributes:

```csharp
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using Microsoft.EntityFrameworkCore;

public sealed class ApplicationDbContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Automatically discovers and applies ValueConverters & column lengths for all primitives
        configurationBuilder.ConfigureDomainPrimitives();
    }
}
```

### Use Case 5: High-Throughput Microservice Queries with Dapper

Execute high-performance database queries where Dapper maps database scalar columns directly into domain structs:

```csharp
using Dapper;
using EricksonLopez.DomainPrimitives.Dapper.Generated;

// Startup registration (single call in Program.cs):
DapperDomainPrimitivesRegistration.RegisterAll();

// Queries materialize directly into domain types with zero reflection overhead:
var customer = await connection.QuerySingleAsync<Customer>(
    "SELECT Id, Email, Balance FROM Customers WHERE Id = @Id",
    new { Id = customerId });
```

### Use Case 6: Live Compile-Time Roslyn Architectural Enforcement

Roslyn analyzers guard domain invariants at edit time inside the IDE, preventing common pitfalls before compilation:

```csharp
// ❌ Roslyn Warning DP0007: Avoid using default constructor for domain primitive
EmailAddress email = default; // Analyzer flags uninitialized state

// ❌ Roslyn Error DP0001: Domain primitive must be declared as 'partial'
[StringPrimitive]
public readonly record struct ApiKey;

// ❌ Roslyn Error DP0002: Domain primitive must be declared as 'readonly'
[StringPrimitive]
public partial record struct SessionToken;
```

---

## 🔌 Configuration & Integrations

### ASP.NET Core Binding

Register model binding support in your ASP.NET Core application for MVC and Minimal APIs:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register source-generated model binders
builder.Services.AddControllers()
    .AddDomainPrimitivesModelBinding();
```

### OpenAPI / Swagger Schema Generation

Enable OpenAPI schema filters to document primitives accurately as primitive types (e.g. `string` format `email`) rather than complex objects:

```csharp
builder.Services.AddSwaggerGen(options =>
{
    options.SchemaFilter<EricksonLopez.DomainPrimitives.OpenApi.Generated.DomainPrimitivesSchemaFilter>();
});
```

### Entity Framework Core Value Converters

Register all source-generated `ValueConverter` instances in one line using EF Core convention discovery:

```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    configurationBuilder.ConfigureDomainPrimitives();
}
```

### Dapper Type Handlers

Register all source-generated Dapper `SqlMapper.TypeHandler<T>` instances at application startup:

```csharp
using EricksonLopez.DomainPrimitives.Dapper.Generated;

// Program.cs
DapperDomainPrimitivesRegistration.RegisterAll();
```

### System.Text.Json & NativeAOT

All primitives implement source-generated JSON converters that serialize directly to scalar JSON tokens (e.g. `"user@example.com"` instead of `{"Value":"user@example.com"}`). For NativeAOT, include your types in your `JsonSerializerContext`:

```csharp
[JsonSerializable(typeof(CustomerDto))]
[JsonSerializable(typeof(EmailAddress))]
[JsonSerializable(typeof(CustomerId))]
public partial class AppJsonContext : JsonSerializerContext;
```

### Newtonsoft.Json Migration Integration

For legacy applications using `Newtonsoft.Json`:

```csharp
using EricksonLopez.DomainPrimitives.NewtonsoftJson;
using Newtonsoft.Json;

var settings = new JsonSerializerSettings();
settings.AddDomainPrimitives(); // Registers ContractResolver and converters
```

### Roslyn Diagnostic Analyzers

The `EricksonLopez.DomainPrimitives.Analyzers` package provides 18 compile-time analyzer rules (`DP0001`–`DP0018`), and `EricksonLopez.DomainPrimitives.Generators` emits 5 generator configuration diagnostics (`DP1001`–`DP1005`):

| Diagnostic ID | Severity | Category | Description | CodeFix |
|---|:---:|---|---|:---:|
| **DP0001** | Error | Correctness | Domain primitive type must be declared as `partial` | ✅ Available |
| **DP0002** | Error | Correctness | Domain primitive type must be declared as `readonly` | ✅ Available |
| **DP0003** | Error | Correctness | Domain primitive type must be declared as `record struct` | ✅ Available |
| **DP0004** | Error | Correctness | Invalid regular expression pattern in `[Regex]` attribute | ❌ Manual |
| **DP0005** | Error | Correctness | Conflicting normalization attributes (e.g. `[LowerCase]` and `[UpperCase]`) | ❌ Manual |
| **DP0006** | Error | Correctness | Invalid constraint bounds (Min value cannot be greater than Max) | ❌ Manual |
| **DP0007** | Warning | Design | Avoid uninitialized domain primitive via `default` constructor | ✅ Available |
| **DP0008** | Error | Correctness | ValueObject properties must declare `init` accessors | ❌ Manual |
| **DP0009** | Warning | Design | Domain primitive lacks validation rules | ✅ Available |
| **DP0010** | Warning | Performance | Raw `string` compared directly with domain primitive using `==` | ✅ Available |
| **DP0011** | Warning | Performance | `string` assigned directly from domain primitive without accessing `.Value` | ✅ Available |
| **DP0012** | Warning | Design | Public constructor bypasses source-generated domain primitive validation | ❌ Manual |
| **DP0013** | Info | Design | Possible duplicate domain primitive logic detected | ❌ Manual |
| **DP0014** | Warning | ApiReview | API surface budget exceeded on domain primitive | ❌ Manual |
| **DP0015** | Warning | ApiReview | Public member on domain primitive is missing XML documentation | ✅ Available |
| **DP0016** | Warning | ApiReview | Custom factory method must be named `Create`, `TryCreate`, `Parse`, or `TryParse` | ✅ Available |
| **DP0017** | Error | Correctness | Invalid custom exception type in `[DomainPrimitivesDefaults]` | ❌ Manual |
| **DP0018** | Warning | Design | Value object property should not be a mutable collection or array | ❌ Manual |
| **DP1001** ¹ | Error | Generator | Domain primitive type must be declared as `partial` | ❌ Manual |
| **DP1002** ¹ | Error | Generator | Domain primitive type must be declared as `readonly partial record struct` | ❌ Manual |
| **DP1003** ¹ | Error | Generator | Unsupported backing type specified for primitive attribute | ❌ Manual |
| **DP1004** ¹ | Error | Generator | Conflicting attributes combined on domain primitive type | ❌ Manual |
| **DP1005** ¹ | Error | Generator | Invalid attribute parameter supplied to source generator | ❌ Manual |

> ¹ **`DP1001`–`DP1005`** are emitted by `EricksonLopez.DomainPrimitives.Generators` (bundled in `EricksonLopez.DomainPrimitives`).

---

## 🧪 Testing & Quality

### Fluent Assertions API

The `EricksonLopez.DomainPrimitives.Testing` package provides declarative assertions for xUnit, NUnit, and MSTest:

```csharp
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Testing;
using Xunit;

public class DomainPrimitiveTests
{
    [Fact]
    public void EmailAddress_ValidInput_ShouldSucceed()
    {
        var email = DomainPrimitiveAssertionsExtensions
            .ShouldSucceedCreation<EmailAddress, string>("user@example.com");

        email.Should().HavePrimitiveValue<EmailAddress, string>("user@example.com");
    }

    [Fact]
    public void EmailAddress_InvalidInput_ShouldFailWithErrorCode()
    {
        DomainPrimitiveAssertionsExtensions
            .ShouldFailCreationWith<EmailAddress, string>("invalid-email", "FORMAT");
    }
}
```

### Realistic Test Data Generation

Generate curated valid and invalid test datasets with `DomainPrimitiveFakeFactory`:

```csharp
using EricksonLopez.DomainPrimitives.Testing;

// Valid and invalid sample datasets for parameterized tests
IReadOnlyList<string> validEmails   = DomainPrimitiveFakeFactory.Strings.ValidEmails;
IReadOnlyList<string> invalidEmails = DomainPrimitiveFakeFactory.Strings.InvalidEmails;
IReadOnlyList<decimal> validMoney   = DomainPrimitiveFakeFactory.Numerics.ValidMoneyAmounts;
IReadOnlyList<int> validAges        = DomainPrimitiveFakeFactory.Numerics.ValidAges;

// Grouped test scenarios
var scenarios = DomainPrimitiveScenarios.EmailNormalizationScenarios;
foreach (var (raw, expected) in scenarios)
{
    var created = EmailAddress.Create(raw);
    Assert.Equal(expected, created.Value);
}
```

### Mutation Testing & Quality Gates

Every package in `src/` has a dedicated 1:1 Stryker.NET configuration profile (`stryker-*-config.json`) enforced by `scripts/verify-compliance.ps1`, `mutation-testing.yml`, and the fail-closed release gate `scripts/verify-mutation-gate.js` (`thresholds: high=100, low=98, break=95`, `concurrency=2`, zero-gaming method exclusion policy):

| Package | Stryker Profile | Break Gate | Target |
|---|---|:---:|:---:|
| `EricksonLopez.DomainPrimitives` | `stryker-core-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.Abstractions` | `stryker-abstractions-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.Generators` | `stryker-generators-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.Analyzers` | `stryker-analyzers-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.AspNetCore` | `stryker-aspnetcore-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators` | `stryker-aspnetcore-sourcegen-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.EFCore` | `stryker-efcore-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.EFCore.SourceGenerators` | `stryker-efcore-sourcegen-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.Dapper` | `stryker-dapper-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.Dapper.SourceGenerators` | `stryker-dapper-sourcegen-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.OpenApi` | `stryker-openapi-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators` | `stryker-openapi-sourcegen-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.NewtonsoftJson` | `stryker-newtonsoftjson-config.json` | **>= 95%** | **100%** |
| `EricksonLopez.DomainPrimitives.Testing` | `stryker-testing-config.json` | **>= 95%** | **100%** |

---

## ⚡ Performance Benchmarks

> **Environment (Verified Artifacts):** Windows 11 (10.0.26300.9974), AMD Ryzen 7 9800X3D 4.70GHz (8 physical / 8 logical cores), .NET SDK 10.0.403, .NET 10.0.14 X64 RyuJIT x86-64-v4, BenchmarkDotNet v0.15.8 (`benchmarks/results/results/`).

### Primary Operations Benchmark

| Method | Mean | Ratio | Allocated | Zero-Alloc? |
|---|---:|---:|---:|:---:|
| **Raw `Guid`** (`RawGuid_Create` baseline) | 0.0017 ns | 1.12 | **0 B** | ✅ |
| **`[StrongId<Guid>]` Creation** (`DomainPrimitives_Create`) | **0.3872 ns** | — | **0 B** | ✅ |
| **`[StrongId<Guid>]` TryParse** (`DomainPrimitives_TryParse`) | **13.2729 ns** | — | **0 B** | ✅ |
| **`[Email]` Creation** (`PrimitiveEmail_Create`) | 57.5701 ns | — | **0 B*** | ⚠️ (NFC Norm) |
| **`[SmartEnum]` Lookup** (`SmartEnum_FromValue`) | **1.3592 ns** | — | **0 B** | ✅ |
| **`[NumericPrimitive]` Add** (`NumericPrimitive_Money_Add`) | **3.8935 ns** | — | **0 B** | ✅ |

*\*Note: Already-trimmed, lowercase, NFC-normalized ASCII inputs execute with `0 B` heap allocation; non-NFC Unicode inputs allocate 1 string via `string.Normalize(NormalizationForm.FormC)` per Unicode security standards (`SEC-004` / [ADR-027](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/adr/adr-027-positioning-zero-allocation-correction.md)).*

### BCL Span & UTF-8 Zero-Allocation Paths

| Benchmark | Interface Tested | Mean | Allocated | Zero-Alloc? |
|---|---|---:|---:|:---:|
| `DomainPrimitives_TryParse` | `IParsable<T>` | 13.2729 ns | **0 B** | ✅ |
| `DomainPrimitives_SpanParse` | `ISpanParsable<T>` | 14.2871 ns | **0 B** | ✅ |
| `DomainPrimitives_Utf8SpanParse` | `IUtf8SpanParsable<T>` | 13.7491 ns | **0 B** | ✅ |
| `DomainPrimitives_SpanFormat` | `ISpanFormattable` | 2.3129 ns | **0 B** | ✅ |
| `DomainPrimitives_Utf8SpanFormat` | `IUtf8SpanFormattable` | 2.1295 ns | **0 B** | ✅ |

### Integration Overhead (EF Core & Dapper)

| Benchmark | Integration Layer | Mean | Allocated |
|---|---|---:|---:|
| `Dapper_TypeHandler_SetValue` | Dapper Parameter Binding | 1.5402 ns | **0 B** |
| `Dapper_TypeHandler_Parse` | Dapper Reader Materialization | 0.5897 ns | **0 B** |
| `EFCore_ValueConverter_ConvertToProvider` | EF Core Write Pipeline | 1.5502 ns | **0 B** |
| `EFCore_ValueConverter_ConvertFromProvider` | EF Core Read Pipeline | 0.5747 ns | **0 B** |

---

## 🌐 Compatibility & Technical Matrix

### Target Frameworks & NativeAOT

| Package | Target Framework | NativeAOT | Trimming Safe |
|---|:---:|:---:|:---:|
| `EricksonLopez.DomainPrimitives` | `net10.0` (.NET 10 LTS) | ✅ Supported | ✅ 100% Trim-Safe |
| `EricksonLopez.DomainPrimitives.Abstractions` | `net10.0` (.NET 10 LTS) | ✅ Supported | ✅ 100% Trim-Safe |
| `EricksonLopez.DomainPrimitives.AspNetCore` | `net10.0` (.NET 10 LTS) | ✅ Supported | ✅ 100% Trim-Safe |
| `EricksonLopez.DomainPrimitives.EFCore` | `net10.0` (.NET 10 LTS) | ✅ Supported | ✅ 100% Trim-Safe |
| `EricksonLopez.DomainPrimitives.Dapper` | `net10.0` (.NET 10 LTS) | ✅ Supported | ✅ 100% Trim-Safe |
| `EricksonLopez.DomainPrimitives.OpenApi` | `net10.0` (.NET 10 LTS) | ⚠️ Partial (`EX-AOT-PARTIAL`)² | ⚠️ Partial (`EX-AOT-PARTIAL`)² |
| `EricksonLopez.DomainPrimitives.Testing` | `net10.0` (.NET 10 LTS) | ❌ Not Compatible (Test-Only) | ❌ Not Trim-Safe (Test-Only) |
| `EricksonLopez.DomainPrimitives.NewtonsoftJson` | `net10.0` (.NET 10 LTS) | ❌ Not Compatible¹ | ❌ Not Trim-Safe¹ |
| `EricksonLopez.DomainPrimitives.Analyzers` | `netstandard2.0` (Roslyn Host) | N/A (Compile-Time) | N/A (Compile-Time) |
| `EricksonLopez.DomainPrimitives.Generators` | `netstandard2.0` (Roslyn Host) | N/A (Compile-Time) | N/A (Compile-Time) |
| `EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A (Compile-Time) | N/A (Compile-Time) |
| `EricksonLopez.DomainPrimitives.EFCore.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A (Compile-Time) | N/A (Compile-Time) |
| `EricksonLopez.DomainPrimitives.Dapper.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A (Compile-Time) | N/A (Compile-Time) |
| `EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A (Compile-Time) | N/A (Compile-Time) |

> ¹ `EricksonLopez.DomainPrimitives.NewtonsoftJson` is a **legacy compatibility package** targeting projects that cannot migrate to `System.Text.Json`. It uses Newtonsoft.Json's reflection-based pipeline (`[RequiresDynamicCode]` is applied on the converter) and is therefore **not NativeAOT or trimming compatible** (`IsAotCompatible=false`, `IsTrimmable=false` in the project file, `EX-AOT-PARTIAL`). For NativeAOT scenarios, use `System.Text.Json` with the source-generated converters bundled in `EricksonLopez.DomainPrimitives` instead. See [ADR-026](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/adr/adr-026-newtonsoft-json-gap-plan.md).
>
> ² `EricksonLopez.DomainPrimitives.OpenApi` emits reflection-free source-generated `DomainPrimitivesSchemaFilter` / `DomainPrimitivesOpenApiSchemaTransformer` adapters (`IsAotCompatible=true`), while its upstream dependency `Swashbuckle.AspNetCore.SwaggerGen` (`6.6.2`) relies on runtime reflection and is not covered by `AotSmokeTest`. For NativeAOT hosts, use `Microsoft.AspNetCore.OpenApi` with the generated `IOpenApiSchemaTransformer`.

### Primitive Category Taxonomy & Generated Interfaces

| Category | Decorator Attribute | Underlying Type | Key Generated Interfaces & Capabilities |
|---|---|---|---|
| **Strong ID** | `[StrongId<T>]` | `Guid`, `long`, `int`, `string` | `IDomainPrimitive<TSelf, TValue>`, `IStrongId<TSelf, TValue>`, `IParsable<T>`, `ISpanParsable<T>` |
| **String Primitive** | `[StringPrimitive]`, `[Email]`, `[Phone]`, ... | `string` | `IDomainPrimitive<TSelf, string>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`, `ISpanFormattable` |
| **Numeric Primitive** | `[NumericPrimitive<T>]`, `[Money]`, `[Price]`, ... | `decimal`, `double`, `int`, `long` | `IDomainPrimitive<TSelf, T>`, `IComparable<T>`, arithmetic operators (`+`, `-`, `*`, `/`) |
| **Date Primitive** | `[DatePrimitive]` | `DateOnly`, `DateTime`, `DateTimeOffset` | `IDomainPrimitive<TSelf, TDate>`, `IComparable<T>`, past/future invariant guards |
| **SmartEnum** | `[SmartEnum<T>]` | `int`, `string` | `IDomainPrimitive<TSelf, T>`, exhaustive `Match<T>`, `Map<T>`, $O(1)$ dictionary lookups |
| **Value Object** | `[ValueObject]` | Composite | `IDomainPrimitive<TSelf>`, `IParsable<T>`, `ISpanParsable<T>`, structural equality |

> **Target Framework & Lifecycle Policy**: Pure `.NET 10` (`net10.0` Modern LTS) runtime floor with zero legacy polyfills and NativeAOT & trimming compatibility across core and first-party runtime adapters (`NewtonsoftJson` and `Testing` carry `EX-AOT-PARTIAL` exemptions) — alongside `.NET Standard 2.0` (`netstandard2.0`) exclusively for Roslyn analyzers and incremental source generators.

---

## 🏛️ Architecture & Design Principles

### End-to-End Architectural Pipeline

```mermaid
flowchart TD
    Client(["HTTP Client or Caller"])

    subgraph Presentation ["Presentation and Serialization Layer"]
        Json["System.Text.Json Converter (Auto-converts via TryCreate)"]
        OpenApi["OpenApi Schema Filter (Generates Swagger specs)"]
        AspNet["ASP.NET Core Model Binder (Route and Query Binding)"]
    end

    subgraph Domain ["Domain Layer (Zero Heap Allocation)"]
        Prim["Domain Primitive (readonly partial record struct)"]
        Pipeline["Validation Pipeline: 1. Unicode Normalization (NFC) - 2. Range/Regex - 3. Custom Validate"]
    end

    subgraph Persistence ["Persistence Layer"]
        EF["EF Core ValueConverter (ConfigureDomainPrimitives)"]
        Dapper["Dapper TypeHandler (RegisterAll)"]
        DB[("Database")]
    end

    Client -->|"JSON Request Body"| Json
    Client -->|"Route or Query Parameter"| AspNet
    Client -->|"API Documentation"| OpenApi

    Json --> Prim
    AspNet --> Prim
    Prim --> Pipeline
    Pipeline -->|"Valid struct"| EF
    Pipeline -->|"Valid struct"| Dapper

    EF --> DB
    Dapper --> DB
```

### Primitive Lifecycle & State Machine

```mermaid
stateDiagram-v2
    [*] --> RawInput: "Caller invokes Create() or TryCreate()"

    RawInput --> Normalizing: "Has Trim / LowerCase / UpperCase"
    RawInput --> Validating: "No normalization"

    Normalizing --> Validating: "Normalized value"

    Validating --> InvalidState: "Built-in validation fails (LENGTH, REGEX, RANGE)"
    Validating --> CustomValidating: "Built-in validation passes"

    CustomValidating --> InvalidState: "Custom partial Validate() fails"
    CustomValidating --> ValidState: "All invariants satisfied"

    InvalidState --> ThrowsException: "Create() throws DomainPrimitiveValidationException"
    InvalidState --> ReturnsFalse: "TryCreate() returns false + PrimitiveError"

    ThrowsException --> [*]
    ReturnsFalse --> [*]

    ValidState --> Instantiated: "readonly partial record struct on Stack"
    Instantiated --> Serialized: "System.Text.Json or Newtonsoft.Json"
    Instantiated --> Persisted: "EF Core or Dapper"
    Instantiated --> [*]: "Zero GC overhead (Stack released)"
```

### Architectural Boundaries & Non-Goals

- **Single-Value & Structural Primitive Focus**: `EricksonLopez.DomainPrimitives` generates validated scalar primitives, `StrongId<T>`, `SmartEnum<T>`, and composite `[ValueObject]` structs at compile time. Multi-currency monetary arithmetic, tax/fiscal satellites, and standardized business value objects belong in [`EricksonLopez.ValueObjects`](https://github.com/ericksonlopezf/dotnet-value-objects).
- **Zero Domain-Layer Framework Coupling**: Generated primitives expose BCL interfaces (`IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`, `ISpanFormattable`) and `TryCreate(..., out PrimitiveError)`. Railway-oriented error monads belong in [`EricksonLopez.Result`](https://github.com/ericksonlopezf/dotnet-result), while entity/aggregate lifecycles belong in [`EricksonLopez.SharedKernel`](https://github.com/ericksonlopezf/dotnet-shared-kernel).

---

## 🛡️ Best Practices & Anti-Patterns

| Scenario | ❌ Avoid | ✅ Recommended |
|---|---|---|
| **Control Flow** | Throwing exceptions for business validation | Using `TryCreate` with stack-allocated `PrimitiveError` |
| **Memory Allocation** | Declaring domain primitives as `class` reference types | Using `readonly partial record struct` for zero GC allocations |
| **Struct Initialization** | Using `default(Primitive)` or parameterless `new()` | Instantiating via source-generated `Create()` or `TryCreate()` |
| **String Comparison** | Comparing raw `string` directly with a primitive (`str == email`) | Parsing the raw string into the primitive or using `email.Value` |
| **Value Object Mutation** | Modifying property values directly | Creating a new instance with updated properties (immutable replacement) |
| **Persistence Mapping** | Contaminating domain models with EF Core annotations | Using zero-contamination `ConfigureDomainPrimitives()` in `DbContext` |
| **Validation Architecture** | Running asynchronous I/O or DB queries inside primitive validators | Keeping domain primitive validators 100% synchronous and deterministic |

---

## ⚠️ Troubleshooting & Common Pitfalls

> [!CAUTION]
> Always use generated factory methods (`Create`, `TryCreate`, `TryParse`) rather than `default` structs to ensure validation invariants are enforced.

### 1. Uninitialized Struct via `default` Constructor
- **Symptom:** A domain primitive struct contains a null or uninitialized backing value, bypassing domain invariants.
- **Root Cause:** C# allows struct initialization via `default(T)` or parameterless `new T()`.
- **Solution & Roslyn Rule:** Roslyn analyzer **DP0007** warns against uninitialized primitives. Always use `Primitive.Create(...)` or `Primitive.TryCreate(...)`.

### 2. Bypassing Validation via Public Constructors
- **Symptom:** Developers instantiate primitives with raw data that violates regex, range, or length rules.
- **Root Cause:** Declaring a custom public constructor overrides the source generator's controlled factory pattern.
- **Solution & Roslyn Rule:** Roslyn analyzer **DP0012** flags public constructors on primitives. Primitives must only be instantiated through generated factory methods.

### 3. Direct String Comparisons Bypassing Type Safety
- **Symptom:** Comparing a domain primitive directly against a raw `string` (`email == "admin@example.com"`) fails to normalize the input.
- **Root Cause:** Direct string comparison bypasses trimming and casing rules emitted by the generator.
- **Solution & Roslyn Rule:** Roslyn analyzers **DP0010** and **DP0011** flag direct string comparisons and assignments. Parse the raw string into the primitive first.

### 4. Mutating Value Objects Instead of Replacement
- **Symptom:** Compile errors or invariant drift when attempting to mutate properties on a `[ValueObject]`.
- **Root Cause:** Value objects are immutable by design.
- **Solution & Roslyn Rule:** Roslyn analyzer **DP0008** enforces `init` accessors on all properties. Create new instances when updating values.

### 5. Missing `partial` or `readonly` Modifiers
- **Symptom:** Compilation error stating the source generator cannot augment the type definition.
- **Root Cause:** Source generators require `partial` to emit code and `readonly record struct` for immutability.
- **Solution & Roslyn Rule:** Roslyn analyzers **DP0001**, **DP0002**, and **DP0003** detect missing modifiers and provide one-click IDE CodeFixes.

---

## 🌐 Part of the EricksonLopez Ecosystem

`EricksonLopez.DomainPrimitives` is a foundational component of the [**EricksonLopez**](https://ericksonlopez.dev) open-source library ecosystem:

- 🧩 **EricksonLopez.DomainPrimitives** — Allocation-Minimized Domain Primitives, StrongIds, SmartEnums & Roslyn Analyzers.
- ⚡ [**EricksonLopez.Result**](https://github.com/ericksonlopezf/dotnet-result) — High-Performance Struct-Based Result Pattern & Railway-Oriented Programming.
- 📬 [**EricksonLopez.Events**](https://github.com/ericksonlopezf/dotnet-events) — Enterprise Event-Driven Architecture & Distributed Messaging Substrate.
- 🧱 [**EricksonLopez.SharedKernel**](https://github.com/ericksonlopezf/dotnet-shared-kernel) — Sovereign Tier-0 DDD Foundational Substrate & Specifications.
- 💎 [**EricksonLopez.ValueObjects**](https://github.com/ericksonlopezf/dotnet-value-objects) — Pre-Built Enterprise Value Objects & Multi-Country Fiscal Satellites.
- 🔍 [**EricksonLopez.Specification**](https://github.com/ericksonlopezf/dotnet-specification) — Composable AOT-First Specification Pattern for .NET.

---

## 🤝 Contributing

Contributions are welcome! Follow these steps to set up your local development environment:

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`10.0.100` or later, pinned in `global.json`)
- Git & modern C# IDE (Visual Studio 2022 v17.12+, JetBrains Rider 2024+, or VS Code with C# Dev Kit)

### Development Workflow

1. **Clone the repository:**
   ```bash
   git clone https://github.com/ericksonlopezf/dotnet-domain-primitives.git
   cd dotnet-domain-primitives
   ```
2. **Build the solution:**
   ```bash
   dotnet build EricksonLopez.DomainPrimitives.slnx -c Release -warnaserror
   ```
3. **Execute unit & integration tests:**
   ```bash
   dotnet test EricksonLopez.DomainPrimitives.slnx -c Release
   ```
4. **Run compliance & Stryker mutation testing quality gates (`>= 95%` break threshold):**
   ```bash
   powershell -NoProfile -ExecutionPolicy Bypass -File "./scripts/verify-compliance.ps1" -RepoPath "."
   dotnet stryker --config-file stryker-config.json
   ```

Please review our [Contributing Guidelines](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/CONTRIBUTING.md), [Code of Conduct](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/CODE_OF_CONDUCT.md), [Security Policy](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/SECURITY.md), and [Support Guide](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/SUPPORT.md) before submitting pull requests.

---

## 📄 License

Distributed under the [MIT License](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/LICENSE). Copyright © 2026 Erickson Lopez.
