# Capability Traceability Matrix

> **Version:** 1.3.0-draft  
> **Last Updated:** 2026-08-10  
> **Required by:** Engineering Specification v4.0 §11.2  
> **Audit:** Applied corrections from Engineering Spec v4.0 Audit (2026-08-10) — added Release + AC columns (MED-V4-005)

## Legend

| Symbol | Meaning |
|--------|---------|
| ✅ | Fully implemented & verified |
| ⚠️ | Partially implemented or unverified |
| ❌ | Missing or not implemented |
| 🔧 | Fixed in audit 2026-08-10 |
| N/A | Not applicable |

## Core Primitives

| Capability | README | Design Doc | Implementation | Unit Tests | Mutation Test | Benchmark | CI Gate | Sample | Release | AC Doc |
|---|---|---|---|---|---|---|---|---|---|---|
| `[StringPrimitive]` | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | v1.0 | [AC-SP-01..10](acceptance-criteria.md#stringprimitive) |
| `[NumericPrimitive<T>]` | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ⚠️ | v1.0 | [AC-NP-01..03](acceptance-criteria.md#numericprimitive) |
| `[DatePrimitive]` | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ⚠️ | v1.0 | [AC-DP-01..02](acceptance-criteria.md#dateprimitive) |
| `[StrongId]` | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | v1.0 | [AC-SI-01..04](acceptance-criteria.md#strongid) |
| `[ValueObject]` | ✅ | ✅ | 🔧✅ | ✅ | ✅ | ✅ | ✅ | ✅ | v1.0 | [AC-VO-01..03](acceptance-criteria.md#valueobject) |
| `[SmartEnum]` | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | v1.0 | [AC-SE-01..05](acceptance-criteria.md#smartenum) |

## Domain Shortcut Attributes

| Capability | README | Design Doc | Implementation | Unit Tests | CI Gate |
|---|---|---|---|---|---|
| `[Email]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[Phone]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[Url]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[Slug]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[CountryCode]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[LanguageCode]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[CurrencyCode]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[Username]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[PasswordHash]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[HexColor]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[IPAddress]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[MacAddress]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[IBAN]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[ISBN]` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `[VIN]` | ✅ | ✅ | ✅ | ✅ | ✅ |

## BCL Interface Coverage (Generated Code)

| Interface | String | Numeric | Date | StrongId | ValueObject |
|---|---|---|---|---|---|
| `IDomainPrimitive<T>` | ✅ | ✅ | ✅ | ✅ (IStrongId) | ✅ |
| `IParsable<T>` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `ISpanParsable<T>` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `IUtf8SpanParsable<T>` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `IFormattable` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `ISpanFormattable` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `IUtf8SpanFormattable` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `IComparable<T>` | ✅ | ✅ | ✅ | ✅ | ❌ (N/A — composite types have no natural order) |
| `IEqualityOperators` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `IComparisonOperators` | ✅ | ✅ | ✅ | ✅ | ❌ (N/A — no natural order for composite types) |
| `TypeConverter` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `IsDefault` | ✅ | ✅ | ✅ | ✅ | ✅ |
| `STJ JsonConverter` | ✅ | ✅ | ✅ | ✅ | ✅ |

> **Note:** `IComparable<T>` and `IComparisonOperators` are intentionally NOT implemented for
> `ValueObject` because composite value objects have no canonical ordering unless the domain
> explicitly defines one. Users who need ordering should implement `IComparable<T>` in their
> partial struct definition.

## Integration Packages

| Integration | Package | SourceGen | Unit Tests | Sample | AC |
|---|---|---|---|---|---|
| System.Text.Json | ✅ (Inline, Core) | ✅ | ✅ | ⚠️ | Covered in AC-SP-08 |
| EF Core | ✅ | ✅ | ✅ | ⚠️ | AC-SI-04 |
| Dapper | ✅ | ✅ | ✅ | ✅ ([23-DapperIntegration](../samples/OfficialSample/23-DapperIntegration/)) | AC-SI-04 analogue |
| ASP.NET Core | ✅ | ✅ | ✅ | ⚠️ | — |
| Mapster / Mapperly | Native explicit operators | — | ✅ | — | [adr-017](adr/adr-017-mapster-integration-rationale.md) |
| OpenAPI | ✅ | ✅ | ✅ | ✅ ([24-OpenApiIntegration](../samples/OfficialSample/24-OpenApiIntegration/)) | — |
| Newtonsoft.Json | ✅ | — (runtime, not SourceGen) | ✅ | — | [adr-026](adr/adr-026-newtonsoft-json-gap-plan.md) |

## Security Gates

| Gate | Specification | Status | Test |
|------|--------------|--------|------|
| SEC-001: 4096 char limit | All string primitives without MaxLength reject inputs > 4096 chars | 🔧✅ | `SEC001_*` tests |
| SEC-002: NonBacktracking regex | `RegexOptions.NonBacktracking` on NET7+, timeout on older TFMs | ✅ | `SEC002_*` tests |
| SEC-003: 100ms regex timeout | `TimeSpan.FromMilliseconds(100)` injected by generator | ✅ | `SEC003_*` tests |
| SEC-004: NFC normalization | All string inputs normalized to FormC before validation (🔧 fast path fixed in audit) | 🔧✅ | `SEC004_*` tests |
| SEC-005: No PII in errors | Sensitive type errors do not expose input values | 🔧✅ | `SEC005_*` tests |
| SEC-006: ArrayPool limits | Stackalloc ≤ 256 chars (512 bytes) on char span path; ≤ 256 bytes on UTF-8 byte path; ArrayPool with try/finally for larger inputs | 🔧✅ | `SEC006_*` tests |

## Infrastructure

| Capability | Status | Notes |
|---|---|---|
| Roslyn Analyzers (DP0001–DP0018) | ✅ | 18 diagnostics implemented (DP0001–DP0017 user-facing and configuration; DP0018 enforces collection immutability in ValueObjects per [adr-045](adr/adr-045-analyzer-dp0018-valueobject-collection-immutability.md)) |
| `[assembly: DomainPrimitivesDefaults]` global configuration | ✅ | Supports `Trim`, `NotEmpty`, `MaxLength`, `ExceptionType`; all generators read assembly-level defaults; per-type takes precedence. [adr-033](adr/adr-033-global-assembly-configuration.md) |
| Configurable `ExceptionType` + DP0017 | ✅ | Generator emits custom throw site; DP0017 enforces `System.Exception` derivation and `(string message)` constructor at compile time. [adr-034](adr/adr-034-configurable-exception-type.md) |
| SmartEnum exhaustive `Switch`/`Map`/`Match` | ✅ | Generated `Match<TResult>`, `Map<TResult>`, `Switch` with one parameter per declared member. [adr-035](adr/adr-035-smartenum-exhaustive-switch-map.md) |
| SmartEnum case-insensitive `TryFromName` / `FromName` | ✅ | `TryFromName(string, bool ignoreCase, out T)` and `FromName(string, bool ignoreCase)` overloads. [adr-036](adr/adr-036-smartenum-case-insensitive-parsing.md) |
| Diagnostic ID collision avoidance | ✅ | TD-010 resolved |
| Strong naming | ✅ | Conditional on .snk presence |
| SourceLink | ✅ | Requires git remote |
| NuGet package validation | ✅ | Baseline v1.1.0 |
| Deterministic builds | 🔧✅ | CRIT-006 fixed: `EmbedUntrackedSources` is now unconditional (was CI-only) |
| NativeAOT compatibility | ✅ | `IsAotCompatible=true` + `dotnet publish` CI gate |
| Mutation testing (Stryker) | ✅ | Configured and running in CI |
| Benchmark execution | ✅ | `dotnet run` benchmark gate in CI |
| API compatibility tracking | 🔧✅ | ApiCompat step added to CI (CRIT-003) |
| Benchmark regression gate | 🔧✅ | `check-regression.sh` comparing vs baseline (MED-005) |
| Security gate CI step | 🔧✅ | Dedicated `Security` trait test filter step (HIGH-002) |

## README Claims Audit (§11.1)

This section audits every public claim in the README against implementation reality.

| README Claim | Status | Evidence |
|-------------|--------|---------|
| "Allocation-minimized hot paths" | ✅ ACCURATE (README rewritten 2026-08-10) | README now shows per-path allocation table: 0 allocs success (no normalization), 1 alloc success (NFC), 1 alloc failure, 1 alloc TryParse(span). JSON ValueSpan path VERIFIED (GeneratorHelpers.cs:45-51, NET8+). Old claim "zero-allocation" was inaccurate — removed. |
| "NativeAOT-ready" | ✅ IMPLEMENTED | `IsAotCompatible=true`, `[DynamicDependency]` not used, zero reflection in generators. CI gate validates publish. |
| "Zero reflection" | ✅ IMPLEMENTED | All generation is compile-time. No `Type.GetMethod()`, `Expression<>`, or Activator calls in hot paths. |
| "BCL-conventional API" | ✅ IMPLEMENTED | FormatException standardization complete (rfc-0003). ValueObject interfaces fully implemented. ValueObject intentionally omits `IComparable<T>` as composites have no natural order. |
| "Source-generated — no runtime overhead" | ✅ IMPLEMENTED | All types are generated at compile time with `IIncrementalGenerator`. |
| "Roslyn Analyzers enforce correct usage" | ✅ IMPLEMENTED | DP0001–DP0018 active. DP0018 covers ValueObject collection immutability. |
| "15-year design horizon (2026–2041)" | ⚠️ UNVERIFIED | Planning risks documented in `planning-risks.md`. Spec v4.0 is the governing document. No forward-compat tests yet beyond NET10. |
| "STJ integration is inline (no extra package)" | ✅ IMPLEMENTED | Generated converter is a private nested class. No `EricksonLopez.DomainPrimitives.Json` package. |
| "Pure .NET 10 LTS runtime floor" | ✅ IMPLEMENTED | All 8 runtime packages target pure `net10.0`; the 6 Roslyn analyzer/generator packages target `netstandard2.0` exclusively for IDE/compiler host compatibility. |
