# Architecture Functional Map — Archetype I (Domain Primitives, Functional Types & Compile-Time Metaprogramming)

This functional map models the end-to-end invariant lifecycle of **EricksonLopez.DomainPrimitives** strictly according to its real **Archetype I** architecture and the verified Phase 1 AST inventory (`docs/showcase/api-inventory.md`).

> **Canonical Showcase Copy**: Synchronized 1:1 with [`docs/showcase/functional-map.md`](showcase/functional-map.md).

---

## 1. Archetype I Lifecycle Stages

1. **Construction / Parsing & Precondition Guard** (`Create`, `TryCreate`, `Parse`, `TryParse`, `Reconstitute`, `INormalizer<T>.Normalize`, NFC Unicode normalization, DoS length ceilings)
2. **Immutable Invariant Representation** (`readonly partial record struct` with `private` constructor, `IsDefault`, `Value`, `PrimitiveName`, `Errors`, `ValueObject` base sequence equality)
3. **Monadic / Expression / Mapping Composition** (`checked` arithmetic operators, `with` expression copy-constructor re-validation, `PrimitiveCollectionExtensions`, `AmortizationScheduleCalculator`)
4. **Compile-Time Source Generation & Analyzer Diagnostics** (6 `IIncrementalGenerator` / `DiagnosticAnalyzer` packages emitting `net10.0` partial code and `DP0001`–`DP0018` / `DP1001`–`DP1005` diagnostics)
5. **Serialization / Persistence / Transport Boundary Mapping** (`System.Text.Json` `JsonSerializerContext`, `DapperTypeHandlerGenerator` / `DapperValueObjectGenerator` / `JsonConverterGenerator`, `EFCoreValueConverterGenerator`, `AspNetCore` model binders & action filters, `OpenApi` schema filters, `NewtonsoftJson`)
6. **Deterministic Consumer Pattern Matching** (`SmartEnum` exhaustive `Match` / `Map` / `Switch`, `PrimitiveError` deconstruction, `DomainPrimitivesMetrics` / `DomainPrimitiveEventSource` observability)

---

## 2. End-to-End Archetype I Lifecycle Flow

```mermaid
flowchart LR
    S1["1. Construction & Precondition Guard (TryCreate / Parse / INormalizer)"] --> S2["2. Immutable Representation (readonly partial record struct)"]
    S2 --> S3["3. Composition (checked operators / with re-validation / Amortization)"]
    S3 --> S4["4. Compile-Time Tooling (6 Roslyn Generators + DP0001-DP0018)"]
    S4 --> S5["5. Boundary Mapping (STJ AOT / EF Core / Dapper / AspNetCore / OpenAPI)"]
    S5 --> S6["6. Deterministic Pattern Matching (SmartEnum Match/Map/Switch + Telemetry)"]
```

---

## 3. Five Formal Invariant Axes

### Axis (a): Caller Preconditions
- Callers invoking `Create(TValue)` on string-backed primitives MUST supply a non-null `string`; `null` throws `ArgumentNullException` immediately.
- Callers invoking `TryCreate(TValue?, out TSelf, out PrimitiveError)` or `TryParse(...)` may pass `null` or malformed input safely without exceptions; `TryCreate` returns `false` with `PrimitiveError("NULL_INPUT", ...)` or the specific rule error.
- Callers accessing `.Value`, explicit cast operators `(TBacking)primitive`, or `Deconstruct(...)` MUST verify `!primitive.IsDefault` first; accessing `.Value` on `default(T)` throws `InvalidOperationException` (flagged at compile time by `DP0007`).
- `AmortizationScheduleCalculator` requires `principal > 0`, `decimals` in `[0, 6]`, `endDate > startDate` (or `months` in `[1, 1200]`), and a defined `AmortizationMode`.

### Axis (b): Atomicity & Consistency Boundary
- Every primitive struct is **self-contained and deeply immutable** (`readonly partial record struct`). No partial or unvalidated state can escape `Create` or `TryCreate`.
- On `[ValueObject]` structs, the generated copy constructor `public T(T original)` re-executes `Validate(ref copy, ref err)` on every C# `with` expression so non-atomic property mutations cannot create invalid composite states.
- `AmortizationScheduleCalculator` guarantees exact penny reconciliation in a single deterministic pass (`Sum(slice.Amount) == Math.Round(principal, decimals, AwayFromZero)`).

### Axis (c): Failure Model (`PrimitiveError` vs Guard Exceptions)
- **Non-throwing functional perimeter (`TryCreate`, `TryParse`, `AmortizationScheduleCalculator.TryCalculate*`)**: returns `bool` and outputs stack-allocated `PrimitiveError` (`Code`, `Message`, `IsError`), with `PrimitiveError.None` (`default`) on success and zero heap allocations.
- **Fail-fast domain boundary (`Create`)**: throws `DomainPrimitiveValidationException` (an `ArgumentException` subclass carrying `.Error`) or the custom exception configured via `[assembly: DomainPrimitivesDefaults(ExceptionType = ...)]` (validated by `DP0017`).
- **BCL parsing contract (`Parse`)**: throws `System.FormatException` on invalid syntax or domain failure without echoing raw PII input (`SEC-005`).
- **Infrastructure null-guard boundaries**: `DapperTypeHandlerGenerator` (`Parse`) throws `DataException` on `DBNull` for non-nullable primitives; `NewtonsoftJson` converters throw `JsonSerializationException` on JSON `null` for non-nullable primitives; `DefaultDomainPrimitiveActionFilter` emits `400` validation errors when non-nullable DTO primitives have `IsDefault == true`.

### Axis (d): Temporal Semantics
- `[DatePrimitive(Kind = DatePrimitiveKind.DateTime)]` normalizes `DateTimeKind.Unspecified` via `DateTime.SpecifyKind(..., DateTimeKind.Utc)` and `DateTimeKind.Local` via `.ToUniversalTime()`.
- `[DatePrimitive]` (`PastOnly`, `FutureOnly`, `[BirthDate]`, `[ExpirationDate]`) accepts `System.TimeProvider` in `Create(T, TimeProvider?)` and `TryCreate(T, TimeProvider?, out T, out PrimitiveError)` for deterministic clock testing, plus `Reconstitute(T)` for historical persistence hydration without wall-clock rejection.
- `[StrongId<Guid>(UuidVersion = UuidVersion.V7)]` generates monotonic Unix-epoch time-ordered RFC 9562 Version 7 UUIDs (`Guid.CreateVersion7()`) via `Create()` and `Create(DateTimeOffset)`.
- `[Month]`, `[Quarter]`, and `[Week(IsoWeekNumbering = true)]` normalize `DateOnly` inputs to canonical period start dates.

### Axis (e): Safety & Liveness Guarantees Under Concurrency & Zero-Allocation
- All generated primitives are immutable `readonly record struct` value types — completely thread-safe for concurrent reads and sharing across threads with zero locks.
- String hot paths enforce DoS length caps (`4096` chars default, `16384` UTF-8 bytes), NFC Unicode normalization (`FormC`), `RegexOptions.NonBacktracking` (`SEC-002`), and `stackalloc char[256]` / `ArrayPool<char>.Shared` with `clearArray: true` (`SEC-006`).
- `SmartEnum` lookups use `FrozenDictionary` (`O(1)` lock-free reads) on .NET 10 LTS; registration helpers (`DapperDomainPrimitivesRegistration.RegisterAll`, `DomainPrimitivesJsonRegistration.RegisterAll`) are thread-safe and idempotent via lock + `ConditionalWeakTable` / `volatile bool`.
- `DomainPrimitiveEventSource.ClearSubscribers()` enables deterministic teardown in long-lived hosts without static delegate retention leaks.

---

## 4. Per-Transition Contracts

| Stage Transition | Input Type | Responsible Component | Observable Mutation / Effect | Output Type |
|---|---|---|---|---|
| **1 -> 2** | Raw scalar (`string`, `Guid`, `int`, `long`, `decimal`, `double`, `DateOnly`, `DateTime`, `DateTimeOffset`, `TimeOnly`) or `ReadOnlySpan<char>` / `ReadOnlySpan<byte>` | Generated `Create` / `TryCreate` / `Parse` / `TryParse` / `Reconstitute` | Executes `INormalizer<T>`, built-in trim/casing, NFC normalization, length/range/regex/checksum rules, and `ICustomValidator<T>` | Validated `readonly partial record struct` (`IsDefault == false`) or `PrimitiveError` / `DomainPrimitiveValidationException` |
| **2 -> 3** | Validated `TSelf` (`IDomainPrimitive<TSelf, TValue>`), `IEnumerable<TValue>`, `ReadOnlySpan<TValue>`, or financial principal + dates | Generated operators, copy constructor, `PrimitiveCollectionExtensions`, `AmortizationScheduleCalculator` | Applies `checked` arithmetic, re-runs `Validate` on `with` cloning, pre-sizes arrays/lists, reconciles final amortization slice | Transformed `TSelf`, `List<TPrimitive>`, `TPrimitive[]`, or `IReadOnlyList<AmortizationSlice>` |
| **3 -> 4** | User-declared `partial` structs & assembly attributes (`[assembly: DomainPrimitivesDefaults]`) | 6 Roslyn packages (`Generators`, `Analyzers`, `*.SourceGenerators`) | Emits `.g.cs` partial types, converters, binders, handlers, schema filters; reports `DP0001`–`DP0018` and `DP1001`–`DP1005` at build time | Compiled zero-reflection assembly |
| **4 -> 5** | Domain primitives & composite `[ValueObject]` DTOs | `AspNetCore`, `EFCore`, `Dapper`, `OpenApi`, `System.Text.Json`, `NewtonsoftJson` | Binds HTTP route/query/form values, guards `IsDefault` via `DefaultDomainPrimitiveActionFilter`, maps DB columns via `ValueConverter` / `TypeHandler`, documents scalar OpenAPI schemas | HTTP `200`/`400`, SQL parameters/rows, JSON scalar tokens, `OpenApiSchema` |
| **5 -> 6** | Validated `SmartEnum`, `PrimitiveError`, or validation outcome | Generated `Match` / `Map` / `Switch`, `DomainPrimitivesMetrics`, `DomainPrimitivesDiagnostics`, `DomainPrimitiveEventSource` | Dispatches exhaustive branch without heap closures (`TState` overloads), records `Meter` counters and `DiagnosticSource` / event callbacks | `TResult`, `void`, `Meter` counters, `ValidationFailureEventArgs` |
