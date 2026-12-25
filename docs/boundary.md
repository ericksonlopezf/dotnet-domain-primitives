# Architectural Boundary Specification: EricksonLopez.DomainPrimitives.Abstractions

> This document defines the architectural contract of the `Abstractions` package — the zero-dependency foundational layer of the entire ecosystem.

---

## 1. Purpose

`EricksonLopez.DomainPrimitives.Abstractions` defines the zero-dependency foundational contracts and attributes for strongly-typed domain primitives in .NET. It provides the marker interfaces, type declaration attributes, validation attributes, and normalization attributes that all other packages in the ecosystem depend on.

**Target Framework:** `net10.0` (.NET 10 LTS)  
**NativeAOT Compatible:** `true`  
**Trimmable:** `true`  
**External Dependencies:** **None** (pure BCL)

---

## 2. Owns

### Marker Interfaces

| Type | Namespace | Purpose |
|------|-----------|---------|
| `IDomainPrimitive<TSelf>` | `EricksonLopez.DomainPrimitives` | Base interface for all domain primitives (CRTP) |
| `IDomainPrimitive<TSelf, TValue>` | `EricksonLopez.DomainPrimitives` | Value-bearing domain primitive interface |
| `IStrongId` | `EricksonLopez.DomainPrimitives` | Non-generic marker for all strong IDs |
| `IStrongId<TSelf, TValue>` | `EricksonLopez.DomainPrimitives` | Generic strong ID with factory methods |
| `IGuidStrongId<TSelf>` | `EricksonLopez.DomainPrimitives` | Guid-backed strong ID with parameterless `Create()` factory |

### Value Object Base

| Type | Namespace | Purpose |
|------|-----------|---------|
| `ValueObject` | `EricksonLopez.DomainPrimitives` | Abstract record base class for structural equality in composite value objects |

### Type Declaration Attributes

| Attribute | Namespace | Marks |
|-----------|-----------|-------|
| `[StrongId]` / `[StrongId<T>]` | `EricksonLopez.DomainPrimitives` | Strongly-typed identifier (`Guid`, `int`, `long`, `string`, `Ulid`) |
| `[StringPrimitive]` | `EricksonLopez.DomainPrimitives` | String-backed domain primitive |
| `[NumericPrimitive<T>]` | `EricksonLopez.DomainPrimitives` | Numeric-backed domain primitive |
| `[DatePrimitive]` | `EricksonLopez.DomainPrimitives` | Date/time-backed domain primitive (`DateOnly`, `DateTime`, `DateTimeOffset`, `TimeOnly`) |
| `[SmartEnum]` / `[SmartEnum<T>]` | `EricksonLopez.DomainPrimitives` | Exhaustive strongly-typed enumeration with BCL parsing |
| `[ValueObject]` | `EricksonLopez.DomainPrimitives` | Composite value object |

### Validation & Error Types

| Type | Namespace | Purpose |
|------|-----------|---------|
| `PrimitiveError` | `EricksonLopez.DomainPrimitives.Validation` | Zero-allocation error model (struct) |
| `DomainPrimitiveValidationException` | `EricksonLopez.DomainPrimitives` | Thrown by `Create()` on validation failure |
| `DomainPrimitivesDefaultsAttribute` | `EricksonLopez.DomainPrimitives` | Assembly-level defaults for Trim, NotEmpty, MaxLength, ExceptionType |
| `ICustomValidator<T>` | `EricksonLopez.DomainPrimitives.Validation` | Compile-time static validation hook |
| `INormalizer<T>` | `EricksonLopez.DomainPrimitives.Validation` | Compile-time static normalization hook |

### Validation Attributes (applied to primitive declarations)

- `[NotEmpty]`, `[MaxLength]`, `[MinLength]`, `[ExactLength]`, `[Length]`
- `[Regex]`
- `[PrimitiveRange]`
- `[CustomValidator<T>]`

### Normalization Attributes

- `[Trim]`, `[TrimStart]`, `[TrimEnd]`
- `[UpperCase]`, `[LowerCase]`
- `[Normalize<T>]` (custom `INormalizer<T>`; Unicode NFC `FormC` is applied automatically via `SEC-004`)

### Semantic Shortcut Attributes (39 built-in)

Pre-composed attributes combining validation, checksums, and normalization:
- **String (23):** `[Email]`, `[Phone]`, `[Url]`, `[Uri]`, `[Slug]`, `[Username]`, `[PasswordHash]`, `[HexColor]`, `[IpAddress]`, `[MacAddress]`, `[CountryCode]`, `[CurrencyCode]`, `[Locale]`, `[TimeZoneId]`, `[FileExtension]`, `[MimeType]`, `[SemVer]`, `[Cron]`, `[Base64]`, `[Jwt]`, `[IBAN]`, `[ISBN]`, `[VIN]`
- **Numeric (11):** `[Money]`, `[Price]`, `[Percentage]`, `[TaxRate]`, `[Age]`, `[Latitude]`, `[Longitude]`, `[Port]`, `[Rating]`, `[Score]`, `[Quantity]`
- **Date (5):** `[BirthDate]`, `[FutureDate]`, `[PastDate]`, `[BusinessDate]`, `[FiscalYear]`, `[Month]`, `[Quarter]`, `[Week]`
- **Physical (4):** `[Weight]`, `[Height]`, `[Distance]`, `[Temperature]`

*(Note: 39 total semantic shortcut attributes live in `EricksonLopez.DomainPrimitives.Abstractions` across string, numeric, date, and physical measurements.)*

### Utility Types

| Type | Purpose |
|------|---------|
| `PrimitiveCollectionExtensions` | Allocation-aware collection conversion helpers (`ToDomainPrimitiveList`, `ToDomainPrimitiveArray`) |
| `DatePrimitiveKind` | Enum distinguishing `DateOnly`, `DateTime`, `DateTimeOffset`, and `TimeOnly` |
| `UuidVersion` | Enum selecting RFC 9562 UUID Version 4 (`V4`) or monotonic Version 7 (`V7`) on `[StrongId<Guid>]` |

---

## 3. Does Not Own

| Concern | Responsible Package |
|---------|-------------------|
| Source generator implementations | `EricksonLopez.DomainPrimitives.Generators` |
| Roslyn analyzer implementations | `EricksonLopez.DomainPrimitives.Analyzers` |
| Diagnostics (`EventSource`, `Metrics`) | `EricksonLopez.DomainPrimitives` (Core) |
| Dapper type handlers | `EricksonLopez.DomainPrimitives.Dapper` |
| EF Core value converters | `EricksonLopez.DomainPrimitives.EFCore` |
| ASP.NET Core model binders | `EricksonLopez.DomainPrimitives.AspNetCore` |
| OpenAPI schema filters | `EricksonLopez.DomainPrimitives.OpenApi` |
| Newtonsoft.Json converters | `EricksonLopez.DomainPrimitives.NewtonsoftJson` |

---

## 4. Allowed Dependencies

- **.NET 10 BCL only** (`System.*`, zero legacy polyfills)
- **Zero** `EricksonLopez.*` package references

---

## 5. Forbidden Dependencies

- `EricksonLopez.Result`, `EricksonLopez.Events.*`, `EricksonLopez.SharedKernel`
- `Dapper`, `Microsoft.EntityFrameworkCore`, `Newtonsoft.Json`
- `Microsoft.AspNetCore.*`
- `System.Diagnostics.DiagnosticSource` (moved to Core per [ADR-015](adr/adr-015-meta-package-target-frameworks.md))

---

## 6. Reverse Dependency Matrix

Packages that may take a dependency on `Abstractions`:

| Package | Dependency Justification |
|---------|--------------------------|
| `EricksonLopez.DomainPrimitives` (Core) | L1 — meta-package bundles Abstractions |
| `EricksonLopez.DomainPrimitives.EFCore` | Needs marker interfaces for type detection only |
| `EricksonLopez.DomainPrimitives.OpenApi` | Needs marker interfaces for schema filter detection |
| `EricksonLopez.DomainPrimitives.NewtonsoftJson` | Needs marker interfaces for converter detection |
| Any downstream `.NET 10` domain library | Can reference `Abstractions` for zero-dependency shared contract libraries |

> [!NOTE]
> `AspNetCore`, `Dapper`, and `Testing` depend on the **meta-package** (not Abstractions directly) because they require runtime-generated code from the generators.

---

## 7. API Design Rules

- All `static abstract` members must be trim-safe and AOT-compliant
- No boxing of strongly-typed ID value types in any interface member
- `PrimitiveError` must remain a `readonly struct` — no heap allocation on the error path

---

## 8. AOT & Trimming Expectations

| TFM | IsAotCompatible | IsTrimmable |
|-----|----------------|-------------|
| `net10.0` | `true` | `true` |

> `EricksonLopez.DomainPrimitives.Abstractions` targets pure `net10.0` with `IsAotCompatible=true` and `IsTrimmable=true` enforced unconditionally. Only the 6 compile-time Roslyn analyzer and source-generator packages target `netstandard2.0`.

---

## 9. Testing Isolation

- Test doubles and fixtures live in `EricksonLopez.DomainPrimitives.Testing`
- Architecture conformance is verified by `EricksonLopez.DomainPrimitives.ArchitectureTests` using deterministic BCL `System.Reflection` assertions
