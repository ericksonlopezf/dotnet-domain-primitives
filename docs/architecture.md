# Architecture Overview — `EricksonLopez.DomainPrimitives`

**EricksonLopez.DomainPrimitives** implements **Archetype I (Domain Primitives, Functional Types & Compile-Time Metaprogramming)** for **.NET 10 LTS** (`net10.0`, C# 14). Every domain identifier, scalar value, temporal boundary, smart enumeration, and composite value object is generated at compile time as a zero-allocation, Native AOT-safe `readonly partial record struct` with built-in Roslyn diagnostic enforcement (`DP0001`–`DP0018`, `DP1001`–`DP1005`).

---

## 1. Core Architectural Tenets

1. **Zero Runtime Reflection**: All validation pipelines, `System.Text.Json` converters, `TypeConverter` implementations, ASP.NET Core model binders, Dapper type handlers, EF Core value converters, and OpenAPI schema filters are emitted deterministically at compile time by Roslyn `IIncrementalGenerator` pipelines (`netstandard2.0`).
2. **Parse, Don't Validate**: Domain boundaries accept strongly typed primitives (`CustomerId`, `OrderAmount`, `EmailAddress`) rather than raw `Guid`, `decimal`, or `string` scalars. Once constructed via `Create` or `TryCreate`, an invariant holds for the lifetime of the value.
3. **Pure .NET 10 LTS & Explicit Imports**: All runtime and adapter libraries target `net10.0` with `<ImplicitUsings>disable</ImplicitUsings>`, `<Nullable>enable</Nullable>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, and `EricksonLopez.snk` strong-name assembly signing.
4. **RFC-0003 Compliant Exception & Error Hygiene**: Perimeter parsing via `TryCreate`, `TryParse`, and `AmortizationScheduleCalculator.TryCalculate*` never throws for expected domain failures and outputs stack-allocated `PrimitiveError` values. Domain `Create()` throws `DomainPrimitiveValidationException` (a `System.ArgumentException` subclass carrying `.Error`, or a configured custom exception via `[assembly: DomainPrimitivesDefaults(ExceptionType = ...)]`). BCL `Parse()` throws `System.FormatException` without echoing raw PII inputs (`SEC-005`). Zero `[Obsolete]` members remain in the library.

---

## 2. Package & Layer Topology

The repository contains **14 packable `src/` projects**: 6 runtime/adapter assemblies, 2 meta-packages (`EFCore`, `OpenApi`), and 6 Roslyn analyzer/source-generator assemblies (`netstandard2.0`):

```mermaid
flowchart TD
    ABS["EricksonLopez.DomainPrimitives.Abstractions (Core Contracts & Attributes)"]
    CORE["EricksonLopez.DomainPrimitives (Diagnostics, Metrics & Financial Engine)"]
    GEN["EricksonLopez.DomainPrimitives.Generators (Roslyn IIncrementalGenerator)"]
    ANA["EricksonLopez.DomainPrimitives.Analyzers (Roslyn DP0001-DP0018 Diagnostics)"]

    ASP["EricksonLopez.DomainPrimitives.AspNetCore (Binders, Filters & Route Conventions)"]
    ASPSG["EricksonLopez.DomainPrimitives.AspNetCore.SourceGenerators (Roslyn MVC Binders)"]

    DAP["EricksonLopez.DomainPrimitives.Dapper (Generic TypeHandler Base)"]
    DAPSG["EricksonLopez.DomainPrimitives.Dapper.SourceGenerators (Roslyn Handlers & STJ)"]

    EF["EricksonLopez.DomainPrimitives.EFCore (Meta-Package)"]
    EFSG["EricksonLopez.DomainPrimitives.EFCore.SourceGenerators (Roslyn ValueConverters)"]

    OAPI["EricksonLopez.DomainPrimitives.OpenApi (Meta-Package)"]
    OAPISG["EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators (Roslyn Schema Filters)"]

    NJSON["EricksonLopez.DomainPrimitives.NewtonsoftJson (Legacy Non-AOT Converters)"]
    TEST["EricksonLopez.DomainPrimitives.Testing (Builders, Assertions, Verify, Fakes)"]

    CORE --> ABS
    ASP --> ABS
    DAP --> ABS
    NJSON --> ABS
    TEST --> ABS
    EF --> EFSG
    OAPI --> OAPISG
    GEN -.->|"Emits .g.cs for"| ABS
    ANA -.->|"Validates compile-time rules"| ABS
    ASPSG -.->|"Emits AOT binders for"| ASP
    DAPSG -.->|"Emits handlers for"| DAP
    EFSG -.->|"Emits ValueConverters for"| EF
    OAPISG -.->|"Emits OpenApi filters for"| OAPI
```

---

## 3. Primitive Type Taxonomy

| Category | Declaration Attribute | Supported Backing Types | Key Generated Members |
|---|---|---|---|
| **Strongly-Typed IDs** | `[StrongId<T>]` (`RejectEmpty`, `UuidVersion`) | `Guid` (`V4` / `V7`), `int`, `long`, `string` | `IStrongId<TSelf, T>`, `IGuidStrongId<TSelf>.Create()`, `Empty`, `New()` absent (use `Create()`) |
| **String Primitives** | `[StringPrimitive]` + 15 semantic shortcuts | `string` (NFC normalized, DoS capped) | `Create`, `TryCreate`, `Parse`, `TryParse`, `ISpanParsable`, `IUtf8SpanParsable`, `Span` formatting |
| **Numeric Primitives** | `[NumericPrimitive<T>]` (`Operations`) + 15 semantic shortcuts | `int`, `long`, `decimal`, `double`, `float`, `short`, `byte`, `uint`, `ulong`, `ushort`, `Half` | Checked arithmetic operators gated by `NumericOperations`, `IComparable<TSelf>`, `TryFormat` |
| **Temporal Primitives** | `[DatePrimitive]` (`Kind`, `PastOnly`, `FutureOnly`) + 9 shortcuts | `DateOnly`, `DateTime` (UTC), `DateTimeOffset`, `TimeOnly` | `Create(T, TimeProvider?)`, `TryCreate(T, TimeProvider?, ...)`, `Reconstitute(T)` |
| **Smart Enumerations** | `[SmartEnum<T>]` | `int`, `string` | `FrozenDictionary` O(1) lookup, `FromValue`, `TryFromValue`, `FromName`, `Match`, `Map`, `Switch` |
| **Composite Value Objects** | `[ValueObject]` / `ValueObject` base class | Arbitrary properties (`init` / `required`) | Re-validating copy constructor on `with` expressions, `Errors` / `TryCreate`, `SequenceEqual` |

---

## 4. Archetype I End-to-End Flow

The lifecycle of a domain primitive flows deterministically from raw input parsing through compile-time metaprogramming to boundary serialization and consumer pattern matching:

```mermaid
flowchart LR
    S1["1. Construction & Guard (TryCreate / Parse / INormalizer)"] --> S2["2. Immutable Type (readonly partial record struct)"]
    S2 --> S3["3. Composition (checked ops / with copy-ctor / Amortization)"]
    S3 --> S4["4. Roslyn Tooling (6 Source Generators + DP0001-DP0018)"]
    S4 --> S5["5. Boundary Mapping (STJ AOT / EF Core / Dapper / AspNetCore / OpenAPI)"]
    S5 --> S6["6. Consumer Dispatch (SmartEnum Match/Map/Switch + Metrics)"]
```

---

## 5. Runtime Interaction Sequence

When a request crosses an application boundary (ASP.NET Core HTTP endpoint or service call) and persists through Dapper or EF Core, zero runtime reflection is invoked:

```mermaid
sequenceDiagram
    participant Client as "HTTP Client / Caller"
    participant AspNet as "AspNetCore ModelBinder & ActionFilter"
    participant Prim as "Generated Primitive (TryCreate / INormalizer)"
    participant Domain as "Domain Aggregate & SmartEnum"
    participant Repo as "EF Core ValueConverter / Dapper TypeHandler"
    participant Telemetry as "DomainPrimitivesMetrics & EventSource"

    Client->>AspNet: "Send HTTP request (route ID, query, JSON DTO)"
    AspNet->>Prim: "Invoke generated binder or JsonConverter (Read)"
    Prim->>Prim: "Execute INormalizer, NFC, length/regex & ICustomValidator"
    alt Validation Fails
        Prim-->>Telemetry: "WriteValidationFailure & OnValidationFailed"
        AspNet-->>Client: "400 Bad Request ProblemDetails (IsDefault or validation error)"
    else Validation Succeeds
        AspNet->>Domain: "Pass validated non-default primitives"
        Domain->>Repo: "Persist via ValueConverter or TypeHandler (Reconstitute on read)"
        Domain-->>Telemetry: "RecordCreation / RecordValidationSuccess (Meter)"
        AspNet-->>Client: "200 OK serialized via JsonSerializerContext"
    end
```

---

## 6. Primitive State Machine & Lifecycle

Every generated `readonly partial record struct` enforces strict separation between an uninitialized default value (`IsDefault == true`) and a validated instance (`IsDefault == false`):

```mermaid
stateDiagram-v2
    [*] --> UnvalidatedInput: "Raw scalar or UTF-8 span"
    UnvalidatedInput --> DefaultSentinel: "default(T) or Empty accessed"
    DefaultSentinel --> InvalidFailure: "Access .Value throws InvalidOperationException (DP0007)"
    UnvalidatedInput --> NormalizedInput: "INormalizer.Normalize + Trim/Casing + NFC"
    NormalizedInput --> ValidPrimitive: "All guards & ICustomValidator pass (IsDefault = false)"
    NormalizedInput --> InvalidFailure: "Rule violation returns PrimitiveError"
    ValidPrimitive --> ValidPrimitive: "with expression / checked operator re-validates"
    InvalidFailure --> [*]: "TryCreate returns false or Create throws DomainPrimitiveValidationException"
    [*] --> ReconstitutedPrimitive: "Trusted persistence read via Reconstitute(T)"
    ReconstitutedPrimitive --> ValidPrimitive: "Bypasses wall-clock checks while keeping structural integrity"
```

---

## 7. Structural Contracts Model

All 14 packages share lightweight compile-time contracts in `EricksonLopez.DomainPrimitives.Abstractions`:

```mermaid
classDiagram
    class IDomainPrimitive~TSelf~ {
        <<interface>>
        +PrimitiveName$ string
        +IsDefault bool
    }
    class IDomainPrimitive~TSelf, TValue~ {
        <<interface>>
        +Value TValue
        +Create(TValue value)$ TSelf
        +TryCreate(TValue value, out TSelf result, out PrimitiveError error)$ bool
    }
    class IStrongId~TSelf, TValue~ {
        <<interface>>
        +Empty$ TSelf
    }
    class IGuidStrongId~TSelf~ {
        <<interface>>
        +Create()$ TSelf
    }
    class INormalizer~T~ {
        <<interface>>
        +Normalize(T value)$ T
    }
    class ICustomValidator~T~ {
        <<interface>>
        +Validate(T value)$ PrimitiveError
    }
    class PrimitiveError {
        <<readonly record struct>>
        +None$ PrimitiveError
        +Code string
        +Message string
        +IsError bool
        +Create(string code, string message)$ PrimitiveError
    }
    class DomainPrimitiveValidationException {
        +Error PrimitiveError
    }
    class ValueObject {
        <<abstract record>>
        #SequenceEqual~T~(IEnumerable~T~, IEnumerable~T~)$ bool
        #SequenceHashCode~T~(IEnumerable~T~)$ int
    }

    IDomainPrimitive~TSelf, TValue~ --|> IDomainPrimitive~TSelf~
    IStrongId~TSelf, TValue~ --|> IDomainPrimitive~TSelf, TValue~
    IGuidStrongId~TSelf~ --|> IStrongId~TSelf, Guid~
    DomainPrimitiveValidationException --> PrimitiveError : "exposes"
    IDomainPrimitive~TSelf, TValue~ ..> PrimitiveError : "outputs on TryCreate"
```

---

## 8. Decision & Error Handling Tree

Select the appropriate entry point based on trust boundary and desired failure semantics:

```mermaid
flowchart TD
    Entry["Caller receives raw input or domain command"] --> Trust{"Is source trusted historical DB storage?"}
    Trust -- "Yes (trusted row)" --> Reconstitute["Use Reconstitute(value) or EFCore/Dapper hydration"]
    Trust -- "No (untrusted boundary)" --> Boundary{"What failure mode is required?"}
    Boundary -- "Non-throwing railway flow" --> TryCreate["Call TryCreate(...) or DomainPrimitivesMetrics.TryCreateWithTelemetry(...)"]
    TryCreate --> OkTry{"Returns true?"}
    OkTry -- "Yes" --> Valid["Use validated TSelf (IsDefault == false)"]
    OkTry -- "No" --> Err["Handle PrimitiveError (Code, Message) with 0 heap allocation"]
    Boundary -- "Fail-fast domain guard" --> Create["Call Create(value)"]
    Create -- "Invalid" --> ValEx["Throws DomainPrimitiveValidationException (or Defaults ExceptionType)"]
    Boundary -- "BCL IParsable / ISpanParsable" --> Parse["Call Parse(span, provider)"]
    Parse -- "Invalid" --> FmtEx["Throws FormatException (zero PII echoed, SEC-005)"]
```

---

## 9. Security, Memory & Native AOT Invariants

- **ReDoS Prevention (`SEC-002`)**: All declarative `[Regex]` attributes and shortcut email/URL/username validators compile regexes with `RegexOptions.NonBacktracking` (plus `DP0003`/`DP0004` compile-time verification).
- **DoS Input Caps & Pooled Normalization (`SEC-006`)**: String primitives cap input lengths (`4096` chars default, `16384` UTF-8 bytes) before invoking `Normalize()` or `Regex.IsMatch`, using `stackalloc char[256]` or `ArrayPool<char>.Shared` with `clearArray: true`.
- **PII Redaction (`SEC-005`)**: `[PasswordHash]` types redact values in `ToString()`, `DebuggerDisplay`, and validation failures; `FormatException` and `PrimitiveError` messages never echo secret or user-submitted values.
- **Zero-Allocation Hot Paths**: `Span<char>` / `ReadOnlySpan<byte>` parsing and formatting avoid intermediate `string` allocations, while `DomainPrimitivesDiagnostics` / `DomainPrimitivesMetrics` skip payload allocation entirely when `IsEnabled()` is `false`.
