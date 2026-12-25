# Architecture & Sequence Diagrams — `EricksonLopez.DomainPrimitives`

This catalog provides focused Mermaid 12 diagrams illustrating package layering, compile-time Roslyn generation, validation pipelines, persistence mapping, and observability in **EricksonLopez.DomainPrimitives**.

---

## 1. End-to-End Developer & Compile-Time Workflow

```mermaid
flowchart LR
    Dev["Developer writes partial struct with [Email], [StrongId], [SmartEnum]"]
    Roslyn["C# Compiler & 6 Roslyn Components (netstandard2.0)"]
    Ana["Analyzers enforce DP0001-DP0018 rules"]
    Gen["Generators emit .g.cs (Create, TryCreate, STJ, Dapper, EF Core, MVC, OpenAPI)"]
    Bin["Zero-Reflection Native AOT Binary (net10.0)"]

    Dev --> Roslyn
    Roslyn --> Ana
    Roslyn --> Gen
    Ana -->|"Compile Error on violation"| Dev
    Gen --> Bin
```

---

## 2. Internal Validation Pipeline Order

Every generated primitive executes preconditions in a fixed, deterministic order before constructing a validated value:

```mermaid
flowchart TD
    In["Raw Value Input (TValue)"] --> NullCheck{"Reference type is null?"}
    NullCheck -- "Yes" --> FailNull["Fail: NULL_INPUT / ArgumentNullException"]
    NullCheck -- "No" --> DosCap{"Exceeds MaxLength / UTF-8 Cap?"}
    DosCap -- "Yes" --> FailCap["Fail: MAX_LENGTH before normalization"]
    DosCap -- "No" --> Norm["1. INormalizer&lt;T&gt;.Normalize -> 2. Trim / Case -> 3. NFC FormC"]
    Norm --> BuiltIn["4. Built-in Rules (NotEmpty / Length / Range / Regex NonBacktracking)"]
    BuiltIn --> Custom["5. ICustomValidator&lt;T&gt;.Validate + partial Validate(ref error)"]
    Custom --> Valid{"All checks passed?"}
    Valid -- "Yes" --> ReturnOk["Construct readonly partial record struct (IsDefault = false)"]
    Valid -- "No" --> ReturnErr["Emit PrimitiveError (Code, Message)"]
```

---

## 3. Satellite Adapter Integration Map

```mermaid
flowchart LR
    Domain["Domain Primitives Assembly (Abstractions + Generators)"]
    AspNet["AspNetCore + AspNetCore.SourceGenerators"]
    EFCore["EFCore + EFCore.SourceGenerators"]
    Dapper["Dapper + Dapper.SourceGenerators"]
    OpenApi["OpenApi + OpenApi.SourceGenerators"]
    Stj["System.Text.Json (JsonSerializerContext)"]
    Legacy["NewtonsoftJson (Non-AOT Legacy Hosts)"]
    Testing["Testing (AwesomeAssertions, TestBuilder, FakeFactory, Verify)"]

    Domain --> AspNet
    Domain --> EFCore
    Domain --> Dapper
    Domain --> OpenApi
    Domain --> Stj
    Domain --> Legacy
    Domain --> Testing
```

---

## 4. Telemetry & Event Flow (`DomainPrimitivesDiagnostics`, `Metrics`, `EventSource`)

```mermaid
sequenceDiagram
    participant App as "Application Service"
    participant Metrics as "DomainPrimitivesMetrics"
    participant Diag as "DomainPrimitivesDiagnostics"
    participant Evt as "DomainPrimitiveEventSource"
    participant Otel as "OpenTelemetry / Listener"

    App->>Metrics: "TryCreateWithTelemetry<CustomerEmail, string>(raw)"
    alt Valid Input
        Metrics->>Diag: "WriteValidationSuccess(primitiveName)"
        Metrics->>Otel: "domain_primitive.creation + validation.success (+1)"
        Diag-->>Otel: "Emit ValidationSuccessPayload if enabled"
    else Invalid Input
        Metrics->>Diag: "WriteValidationFailure(primitiveName, code, msg)"
        Metrics->>Otel: "domain_primitive.validation.failure (+1)"
        Evt-->>App: "Invoke OnValidationFailed(ValidationFailureEventArgs)"
    end
```

---

## 5. Multi-Format Testing Surface (`EricksonLopez.DomainPrimitives.Testing`)

```mermaid
flowchart TD
    TestSuite["Consumer xUnit / NUnit Test Suite"]
    Builder["DomainPrimitiveTestBuilder.For<T, V>()"]
    Unval["DomainPrimitiveTestBuilder.CreateUnvalidated<T, V>()"]
    Fakes["DomainPrimitiveFakeFactory & DomainPrimitiveScenarios"]
    Assert["DomainPrimitiveAssertionsExtensions (AwesomeAssertions)"]
    Verify["DomainPrimitiveVerifyExtensions.Initialize()"]

    TestSuite --> Builder
    TestSuite --> Unval
    TestSuite --> Fakes
    TestSuite --> Assert
    TestSuite --> Verify
```
