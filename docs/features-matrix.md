# Features and Target Framework Compatibility Matrix

This document details the target framework support, NativeAOT capability, trimming safety, and feature matrix for all packages in the `EricksonLopez.DomainPrimitives` ecosystem.

---

## 1. Target Frameworks & Runtime Compatibility Matrix

| Package | Target Framework | NativeAOT | Trimming Safe | Notes |
|---------|:----------------:|:---------:|:-------------:|-------|
| `EricksonLopez.DomainPrimitives` | `net10.0` (.NET 10 LTS) | ✅ | ✅ | Zero reflection; NativeAOT-verified |
| `EricksonLopez.DomainPrimitives.Abstractions` | `net10.0` (.NET 10 LTS) | ✅ | ✅ | Core contracts; zero dependencies; zero legacy polyfills |
| `EricksonLopez.DomainPrimitives.Generators` | `netstandard2.0` (Roslyn Host) | N/A | N/A | Roslyn 5.9 Incremental Source Generator |
| `EricksonLopez.DomainPrimitives.Analyzers` | `netstandard2.0` (Roslyn Host) | N/A | N/A | Roslyn 5.9 Analyzers (DP0001–DP0018) |
| `EricksonLopez.DomainPrimitives.AspNetCore` | `net10.0` (.NET 10 LTS) | ✅ | ✅ | Model binding, minimal API endpoints |
| `EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A | N/A | Compile-time route metadata generation |
| `EricksonLopez.DomainPrimitives.EFCore` | `net10.0` (.NET 10 LTS) | ✅ | ✅ | Compile-time Value Converter registration (EF Core 10) |
| `EricksonLopez.DomainPrimitives.EFCore.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A | N/A | Compile-time DbContext model configurators |
| `EricksonLopez.DomainPrimitives.Dapper` | `net10.0` (.NET 10 LTS) | ✅ | ✅ | TypeHandler mappings without reflection |
| `EricksonLopez.DomainPrimitives.Dapper.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A | N/A | Discovers VOs across assemblies (ADR-044) |
| `EricksonLopez.DomainPrimitives.OpenApi` | `net10.0` (.NET 10 LTS) | ⚠️ Partial (`EX-AOT-PARTIAL`) | ⚠️ Partial (`EX-AOT-PARTIAL`) | Generated filters are reflection-free; `Swashbuckle.AspNetCore.SwaggerGen 6.6.2` uses reflection |
| `EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators` | `netstandard2.0` (Roslyn Host) | N/A | N/A | Compile-time schema generator |
| `EricksonLopez.DomainPrimitives.Testing` | `net10.0` (.NET 10 LTS) | ❌ | ❌ | Test-only (`EX-AOT-PARTIAL`); AwesomeAssertions & Verify reflection helpers |
| `EricksonLopez.DomainPrimitives.NewtonsoftJson` | `net10.0` (.NET 10 LTS) | ❌ | ❌ | Uses `Newtonsoft.Json`; `[RequiresDynamicCode]` (ADR-026) |

---

## 2. Feature Capability Matrix by Category

### Domain Primitives Core

| Feature | `DomainPrimitives` | `Abstractions` | `Generators` | `Analyzers` |
|---------|:------------------:|:--------------:|:------------:|:-----------:|
| `StringPrimitive` Generator | ❌ | ❌ | ✅ | ❌ |
| `NumericPrimitive` Generator | ❌ | ❌ | ✅ | ❌ |
| `StrongId` Generator | ❌ | ❌ | ✅ | ❌ |
| `DatePrimitive` Generator | ❌ | ❌ | ✅ | ❌ |
| `DomainPrimitive<T>` Base Class | ✅ | ❌ | ❌ | ❌ |
| `ValueObject` Base Class | ✅ | ❌ | ❌ | ❌ |
| `SmartEnum<TEnum, TValue>` | ✅ | ❌ | ❌ | ❌ |
| Core Interfaces (`IDomainPrimitive<T>`, etc.) | ❌ | ✅ | ❌ | ❌ |
| Compile-Time Invariant Enforcement | ❌ | ❌ | ❌ | ✅ (DP0001–DP0018) |

### Integration Packages

| Ecosystem Integration | Package | Reflection Free | Compile-time Gen Available | NativeAOT Verified |
|-----------------------|---------|:---------------:|:--------------------------:|:------------------:|
| ASP.NET Core Minimal APIs / MVC | `.AspNetCore` | ✅ | ✅ (`.AspNetCore.SourceGenerators`) | ✅ |
| Entity Framework Core | `.EFCore` | ✅ | ✅ (`.EFCore.SourceGenerators`) | ✅ |
| Dapper Micro-ORM | `.Dapper` | ✅ | ✅ (`.Dapper.SourceGenerators`) | ✅ |
| OpenAPI / Swagger | `.OpenApi` | ⚠️ (`Swashbuckle` upstream) | ✅ (`.OpenApi.SourceGenerators`) | ⚠️ Partial (`EX-AOT-PARTIAL`) |
| Newtonsoft.Json Legacy Bridge | `.NewtonsoftJson` | ❌ | ❌ | ❌ (ADR-026) |
| Testing Harness | `.Testing` | ❌ | ❌ | ❌ (`EX-AOT-PARTIAL`, Test-Only) |
