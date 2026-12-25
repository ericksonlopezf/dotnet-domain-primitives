# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [4.0.0] - 2026-12-25
### Breaking Changes

- **BC-025: Active Generator Enforcement of `[CustomValidator<T>]`, `[Normalize<T>]`, Algorithmic Checksums (`[IBAN]`, `[ISBN]`, `[VIN]`), Shortcut Attributes, and RFC 5321 254-Char `[Email]` Cap**
  - **Component**: `StringPrimitiveGenerator`, `NumericPrimitiveGenerator`, `DatePrimitiveGenerator`, and `EmailAttribute.MaxLength` (`src/EricksonLopez.DomainPrimitives.Generators/StringPrimitiveGenerator.cs:95-470`, `src/EricksonLopez.DomainPrimitives.Abstractions/Attributes/EmailAttribute.cs:20-23`)
  - **Previous State**: Several shortcut, `[CustomValidator<T>]`, and `[Normalize<T>]` attributes lacked emitted enforcement pipelines in the source generators, and `EmailAttribute.MaxLength` defaulted to `320` characters.
  - **Current State**: `StringPrimitiveGenerator`, `NumericPrimitiveGenerator`, and `DatePrimitiveGenerator` actively emit `[CustomValidator<T>]`, `[Normalize<T>]`, `[IBAN]` (ISO 13616 Mod-97), `[ISBN]` (ISBN-10/13), `[VIN]` (ISO 3779 Mod-11), and 13+ shortcut validations during `Create`/`TryCreate`/`Parse`, and `EmailAttribute.MaxLength` defaults to `254` (RFC 5321).
  - **Impact**: Inputs decorated with these attributes that previously bypassed checksum, range, 254-character email bounds, or custom validator rules now fail validation with `DomainPrimitiveValidationException` (or `false` in `TryCreate`).
  - **Migration**: Ensure test fixtures and domain inputs satisfy algorithmic checksums and the 254-character email ceiling, or set `MaxLength = 320` explicitly on `[Email]` if legacy bounds are required.
    ```csharp
    using EricksonLopez.DomainPrimitives;

    // Before: Invalid Mod-97 checksum IBAN bypassed validation in test fixtures
    BankIban invalid = BankIban.Create("DE00123456789012345678");

    // After: Supply valid ISO 13616 Mod-97 IBAN or inspect TryCreate
    bool ok = BankIban.TryCreate("DE89370400440532013000", out BankIban iban, out _);
    ```

- **BC-026: `[ValueObject]` Enforces Domain Invariant Re-Validation on C# `with` Expressions and Rejects `"null"` String Literals**
  - **Component**: `ValueObjectGenerator` (`src/EricksonLopez.DomainPrimitives.Generators/ValueObjectGenerator.cs:287-305`)
  - **Previous State**: Mutating a `[ValueObject]` via a C# `with` expression (`validVo with { Amount = -10 }`) bypassed `Create` and `Validate`, producing an invalid domain object.
  - **Current State**: `ValueObjectGenerator` emits a custom copy constructor `public T(T original)` that re-executes `Validate(ref copy, ref err)` during C# `with` cloning, and generated `IParsable<T>` / `JsonConverter<T>` reject literal `"null"` strings.
  - **Impact**: C# `with` expressions that transition a `[ValueObject]` into an invalid state now throw `DomainPrimitiveValidationException` (or the configured `ExceptionType`) at runtime.
  - **Migration**: Ensure all `with` mutations on `[ValueObject]` instances preserve multi-property domain invariants or validate via `TryCreate`.
    ```csharp
    using System;
    using EricksonLopez.DomainPrimitives;

    // Before: with-expression bypassed Validate() invariant checks
    DateRange invalidRange = validDateRange with { End = validDateRange.Start.AddDays(-5) };

    // After: Ensure mutated properties satisfy multi-property invariants
    DateRange updatedRange = validDateRange with { End = validDateRange.Start.AddDays(5) };
    ```

- **BC-027: `SmartEnumGenerator` Defaults `FromName` to `ignoreCase = true`, Returns `string.Empty` on `default.Name`, and Returns `false` on `TryCreate(null!, ...)`**
  - **Component**: `SmartEnumGenerator` (`src/EricksonLopez.DomainPrimitives.Generators/SmartEnumGenerator.cs:164-410`)
  - **Previous State**: `FromName(string name, bool ignoreCase = false)` defaulted `ignoreCase` to `false`, `default(TSmartEnum).Name` could return `null`, and calling `TryCreate(null!, ...)` on string-backed SmartEnums threw `ArgumentNullException`.
  - **Current State**: `FromName(string name, bool ignoreCase = true)` defaults `ignoreCase` to `true`, `default(TSmartEnum).Name` returns `string.Empty`, and `TryCreate(null!, out var result, out var err)` returns `false`.
  - **Impact**: Callers relying on case-sensitive `FromName("pending")` rejection, expecting `null` from `default(TSmartEnum).Name`, or catching `ArgumentNullException` on `TryCreate(null!, ...)` observe case-insensitive matches, `string.Empty`, and `false`.
  - **Migration**: Pass `ignoreCase: false` explicitly when strict case-sensitive lookup is required, and inspect `.IsDefault` and boolean `TryCreate` returns.
    ```csharp
    using EricksonLopez.DomainPrimitives;

    // Before: Relied on default ignoreCase: false or caught ArgumentNullException on TryCreate(null!)
    OrderStatus strict = OrderStatus.FromName("Pending");

    // After: Pass ignoreCase: false explicitly when strict ordinal casing is required
    OrderStatus strict = OrderStatus.FromName("Pending", ignoreCase: false);
    if (!OrderStatus.TryCreate(rawStatus!, out OrderStatus parsed, out _)) { /* handle invalid/null */ }
    ```

- **BC-028: Segregated `IGuidStrongId<TSelf>` Interface and Enforced `struct` Generic Constraint on `IDomainPrimitive` and `IStrongId`**
  - **Component**: `IGuidStrongId<TSelf>`, `IStrongId<TSelf, TValue>`, `IDomainPrimitive<TSelf>`, and `IDomainPrimitive<TSelf, TValue>` (`src/EricksonLopez.DomainPrimitives.Abstractions/IStrongId.cs:18-34`, `src/EricksonLopez.DomainPrimitives.Abstractions/IGuidStrongId.cs:11-19`)
  - **Previous State**: `IStrongId<TSelf, TValue>` declared parameterless `static abstract TSelf Create()` across all backing types (`Guid`, `int`, `long`, `string`), and `IDomainPrimitive<TSelf>` / `IStrongId<TSelf, TValue>` did not require `where TSelf : struct`.
  - **Current State**: Parameterless `static abstract TSelf Create()` is segregated into `IGuidStrongId<TSelf> : IStrongId<TSelf, Guid>` (implemented only by `Guid`-backed StrongIds), and `IDomainPrimitive<TSelf>`, `IDomainPrimitive<TSelf, TValue>`, and `IStrongId<TSelf, TValue>` enforce `where TSelf : struct`.
  - **Impact**: Generic helpers calling `TId.Create()` or constraining class types against `IDomainPrimitive` / `IStrongId` fail compilation (`CS0117` / `CS0453`).
  - **Migration**: Constrain auto-generating Guid ID helpers to `where TId : struct, IGuidStrongId<TId>` and constrain value-type generic helpers with `struct`.
    ```csharp
    using System;
    using EricksonLopez.DomainPrimitives;

    // Before: Constrained to IStrongId<TId, Guid> without struct constraint
    // public static TId NewId<TId>() where TId : IStrongId<TId, Guid> => TId.Create();

    // After: Constrain auto-generating helpers to struct, IGuidStrongId<TId>
    public static TId NewId<TId>() where TId : struct, IGuidStrongId<TId> => TId.Create();
    ```

- **BC-029: `PrimitiveError` Normalizes Empty/Whitespace Pairs to Non-Error State and Enforces Null Guards in `Create`**
  - **Component**: `PrimitiveError` (`src/EricksonLopez.DomainPrimitives.Abstractions/Validation/PrimitiveError.cs:14-149`)
  - **Previous State**: `new PrimitiveError("", "")` produced `IsError == true` (because `IsError` checked `Code is not null`), `new PrimitiveError(null, "msg")` left `Code` null, and `PrimitiveError.Create(null!, null!)` did not eagerly throw `ArgumentNullException`.
  - **Current State**: `PrimitiveError.Create(code, message)` calls `ArgumentNullException.ThrowIfNull`, constructor inputs where both `Code` and `Message` are empty/whitespace normalize to non-error state (`IsError == false`, equal to `PrimitiveError.None`), whitespace `Code` with non-empty `Message` normalizes `Code` to `"VALIDATION_ERROR"`, and `IsError` requires non-whitespace content.
  - **Impact**: Callers constructing `new PrimitiveError("", "")` or `new PrimitiveError(" ", " ")` expecting `IsError == true` now observe `IsError == false` and equality with `PrimitiveError.None`, while `PrimitiveError.Create(null!, ...)` throws `ArgumentNullException`.
  - **Migration**: Use `PrimitiveError.None` for the no-error sentinel and pass non-whitespace `code` and `message` strings when constructing validation errors.
    ```csharp
    using EricksonLopez.DomainPrimitives.Validation;

    // Before: Constructed empty PrimitiveError expecting non-null Code error or passed null to Create
    PrimitiveError noError = new PrimitiveError("", "");

    // After: Use PrimitiveError.None for no-error state and non-whitespace codes for errors
    PrimitiveError noError = PrimitiveError.None;
    PrimitiveError validError = PrimitiveError.Create("INVALID_EMAIL", "Email format is invalid.");
    ```

- **BC-030: Removed `PrimitiveBuilder<TPrimitive, TValue>` from `EricksonLopez.DomainPrimitives.Abstractions`**
  - **Component**: `EricksonLopez.DomainPrimitives.Advanced.PrimitiveBuilder<TPrimitive, TValue>` (`src/EricksonLopez.DomainPrimitives.Abstractions/EricksonLopez.DomainPrimitives.Abstractions.csproj:1-26`)
  - **Previous State**: `EricksonLopez.DomainPrimitives.Abstractions` shipped `PrimitiveBuilder<TPrimitive, TValue>` (`For()`, `WithValue()`, `Must()`, `Build()`, `BuildOrThrow()`).
  - **Current State**: `PrimitiveBuilder<TPrimitive, TValue>` has been deleted from `EricksonLopez.DomainPrimitives.Abstractions`.
  - **Impact**: Code referencing `PrimitiveBuilder<TPrimitive, TValue>` fails compilation with `CS0246` and binary consumers fail with `TypeLoadException`.
  - **Migration**: Replace `PrimitiveBuilder<T, V>.For()` pipelines with source-generated `T.Create(value)` or `T.TryCreate(value, out var primitive, out var error)` calls.
    ```csharp
    using EricksonLopez.DomainPrimitives.Validation;

    // Before: Heap-allocated fluent builder
    // bool ok = PrimitiveBuilder<EmailAddress, string>.For().WithValue(raw).Build(out var email);

    // After: Zero-overhead generated factory method
    bool ok = EmailAddress.TryCreate(raw, out EmailAddress email, out PrimitiveError error);
    ```

- **BC-031: Consolidated All 8 Runtime and Testing Packages Exclusively onto `.NET 10.0 LTS` (`net10.0`), Dropping `net8.0`, `net9.0`, and `Abstractions` `netstandard2.0`**
  - **Component**: All 8 runtime and testing `.csproj` packages (`Directory.Build.props:28-36`, `src/EricksonLopez.DomainPrimitives.Abstractions/EricksonLopez.DomainPrimitives.Abstractions.csproj:4`)
  - **Previous State**: Runtime and testing packages targeted `net8.0;net9.0;net10.0` (and `Abstractions` additionally targeted `netstandard2.0`).
  - **Current State**: All 8 runtime and testing packages target `<TargetFramework>net10.0</TargetFramework>` exclusively (while the 6 Roslyn analyzer and source generator packages retain `netstandard2.0`).
  - **Impact**: Consuming projects targeting `net8.0`, `net9.0`, or `netstandard2.0` fail NuGet restore (`NU1202`) when upgrading to `4.0.0`.
  - **Migration**: Upgrade consuming applications and domain class libraries to target `net10.0` on .NET SDK `10.0.100+`.
    ```xml
    <!-- Before (v3.0.0 consumer project) -->
    <TargetFramework>net8.0</TargetFramework>

    <!-- After (v4.0.0 consumer project) -->
    <TargetFramework>net10.0</TargetFramework>
    ```

- **BC-032: Changed Attribute Property Accessors from `init` to `set` Across `EricksonLopez.DomainPrimitives.Abstractions`**
  - **Component**: Attribute properties across `EricksonLopez.DomainPrimitives.Abstractions` (`EmailAttribute`, `MoneyAttribute`, `PriceAttribute`, `DistanceAttribute`, `DatePrimitiveAttribute`, `NumericPrimitiveAttribute<TValue>`, etc.) (`src/EricksonLopez.DomainPrimitives.Abstractions/Attributes/MoneyAttribute.cs:37-46`)
  - **Previous State**: Optional named-argument properties on primitive and shortcut attributes used `{ get; init; }` accessors with `modreq(IsExternalInit)`.
  - **Current State**: Attribute properties use `{ get; set; }` accessors for consistent inspection across `net10.0` runtime and `netstandard2.0` Roslyn hosts.
  - **Impact**: Binary consumers compiled against `v3.0.0` that call attribute property setters directly experience `MissingMethodException` until recompiled against `4.0.0`.
  - **Migration**: Recompile downstream assemblies referencing `EricksonLopez.DomainPrimitives.Abstractions`; attribute usage syntax remains unchanged.
    ```csharp
    using EricksonLopez.DomainPrimitives;

    // Before: Attribute property setters used init-only modreq(IsExternalInit) in v3.0.0
    var attrBefore = new MoneyAttribute { Currency = "USD", Min = 0, Max = 100000 };

    // After: Attribute properties use standard set accessors (recompile binary callers)
    var attrAfter = new MoneyAttribute { Currency = "USD", Min = 0, Max = 100000 };
    ```

- **BC-033: Moved `Generators` Assembly to `analyzers/dotnet/cs/` (`IncludeBuildOutput=false`) and Bundled Analyzers/Generators Inside Runtime Packages**
  - **Component**: `EricksonLopez.DomainPrimitives.Generators`, `EricksonLopez.DomainPrimitives`, `AspNetCore`, `EFCore`, `Dapper`, and `OpenApi` (`src/EricksonLopez.DomainPrimitives.Generators/EricksonLopez.DomainPrimitives.Generators.csproj:18-38`, `src/EricksonLopez.DomainPrimitives/EricksonLopez.DomainPrimitives.csproj:34-43`)
  - **Previous State**: In `v3.0.0`, `EricksonLopez.DomainPrimitives.Generators` shipped its DLL under `lib/netstandard2.0/`, and `EricksonLopez.DomainPrimitives`, `AspNetCore`, `EFCore`, `Dapper`, and `OpenApi` did not bundle `analyzers/dotnet/cs/*.dll` payloads.
  - **Current State**: `EricksonLopez.DomainPrimitives.Generators` sets `<IncludeBuildOutput>false</IncludeBuildOutput>` and packs solely into `analyzers/dotnet/cs/`, while the runtime packages bundle their companion `Analyzers` and `SourceGenerators` assemblies under `analyzers/dotnet/cs/`.
  - **Impact**: Runtime consumers referencing only `EricksonLopez.DomainPrimitives` now execute `DP0001`–`DP0018` and `DP1001`–`DP1005` during build under `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, and `Generators` no longer ships a `lib/` assembly.
  - **Migration**: Fix flagged primitive usage diagnostics (`DP0001`–`DP0018`) and remove any runtime assembly references expecting `EricksonLopez.DomainPrimitives.Generators.dll` in `lib/`.
    ```csharp
    using EricksonLopez.DomainPrimitives;

    // Before: Missing partial/readonly compiled without bundled analyzer errors when Analyzers was omitted
    // [Email] public record struct BadEmail;

    // After: Satisfy DP0001-DP0003 structural rules enforced by bundled Analyzers/Generators
    [Email]
    public readonly partial record struct GoodEmail;
    ```

- **BC-034: `EricksonLopez.DomainPrimitives.Testing` Switches Snapshot Dependency from `Verify.Xunit` to `Verify`**
  - **Component**: `EricksonLopez.DomainPrimitives.Testing` (`src/EricksonLopez.DomainPrimitives.Testing/EricksonLopez.DomainPrimitives.Testing.csproj:21-24`)
  - **Previous State**: `EricksonLopez.DomainPrimitives.Testing` depended transitively on `Verify.Xunit` (coupling test projects to xUnit snapshot integration).
  - **Current State**: `EricksonLopez.DomainPrimitives.Testing` depends directly on framework-agnostic `Verify`.
  - **Impact**: Test projects relying transitively on `Verify.Xunit` APIs (`Verifier.Verify(...)` xUnit bindings) through `EricksonLopez.DomainPrimitives.Testing` fail compilation until `Verify.Xunit` is referenced directly.
  - **Migration**: Add an explicit `<PackageReference Include="Verify.Xunit" />` in xUnit test projects using `Verify` snapshot assertions.
    ```xml
    <!-- Before (v3.0.0 test project relied on transitive Verify.Xunit) -->
    <PackageReference Include="EricksonLopez.DomainPrimitives.Testing" Version="3.0.0" />

    <!-- After (v4.0.0 test project adds explicit Verify.Xunit if using Verifier.Verify) -->
    <PackageReference Include="EricksonLopez.DomainPrimitives.Testing" Version="4.0.0" />
    <PackageReference Include="Verify.Xunit" Version="28.13.0" />
    ```

### Added

- **ADR-058: `[GenerateValueObjectHandler]` Attribute & Incremental Caching Hardening** (`EricksonLopez.DomainPrimitives.Abstractions`, `EricksonLopez.DomainPrimitives.Dapper.SourceGenerators`):
  - Added `[GenerateValueObjectHandler]` (`AttributeTargets.Struct`) to opt both single-column scalar value objects (emitting `SqlMapper.TypeHandler<T>` and `JsonConverter<T>`) and compound multi-property value objects (emitting `DynamicParameters` / `IDataRecord` extensions) into Dapper and `System.Text.Json` source generation.
  - Hardened `DapperTypeHandlerGenerator`, `DapperValueObjectGenerator`, and `JsonConverterGenerator` to Rule 9 generated output (`// <auto-generated />`, `#nullable enable`, `[GeneratedCode("EricksonLopez.DomainPrimitives.Dapper.SourceGenerators", "4.0.0")]`, full `global::` qualification, deterministic ordering) and verified `IncrementalStepRunReason.Cached` across all three incremental generators.
- **Core, Analyzers & Financial Extensions**:
  - Added `IGuidStrongId<TSelf>`, `UuidVersion` enum on `[StrongId<Guid>]`, `ValueObject.SequenceEqual<T>` / `SequenceHashCode<T>`, `AmortizationScheduleCalculator`, `GeneratorValidationDiagnosticsGenerator` (`DP1001`–`DP1005`), `PrimitiveUsageCodeFixProvider`, `DefaultDomainPrimitiveActionFilter`, `DomainPrimitiveFallbackModelBinderProvider`, `RemoveGuidRouteConstraintConvention`, and `DomainPrimitiveTestBuilder<TPrimitive, TValue>`.

### Changed

- Standardized build baseline to pure `.NET 10 LTS` (`net10.0`) across all 8 runtime packages (preserving `netstandard2.0` exclusively for the 6 Roslyn analyzer and source-generator packages), .NET SDK `10.0.100`, `LangVersion=14.0`, `AnalysisLevel=10.0-recommended`, explicit `ImplicitUsings=disable`, strict one-top-level-type-per-file (`Count == 1`) under `src/`, zero legacy runtime polyfills, BCL `System.Reflection` architecture tests, Roslyn `5.9.0`, EF Core `10.0.12`, and remediated transitive `System.Security.Cryptography.Pkcs` (`10.0.16`) advisories.
- Unified `StringPrimitiveGenerator` and `DomainPrimitiveFakeFactory` partial files into single-file `Count == 1` structures and cleaned up stale historical entries in `PublicAPI.Shipped.txt`.

## [3.0.0] - 2026-09-20

### Breaking Changes

- **BC-009: StrongId explicit conversion to backing type on default instance throws `InvalidOperationException`**
  - **Component**: Generated `explicit operator` converting a Strongly-Typed ID to its backing primitive type (`Guid`, `int`, etc.) now guards against default (uninitialized) instances.
  - **Previous State**: Casting `(Guid)default(UserId)` or `(int)default(OrderId)` returned `Guid.Empty` or `0`.
  - **Current State**: Casting a default Strongly-Typed ID throws `System.InvalidOperationException` with message `"Cannot convert a default <TypeName> to <BackingType>. Check IsDefault before casting."`.
  - **Impact**: Any code performing explicit casts from uninitialized or `default(TStrongId)` instances to raw backing primitives.
  - **Migration**: Guard casts using the `.IsDefault` property or `.Value` getter instead of direct unchecked casting from default instances.

- **BC-010: StrongId explicit conversion from backing type validates via `Create()`**
  - **Component**: Generated `explicit operator` converting from the raw backing type to the Strongly-Typed ID now routes through `Create(value)` instead of invoking the internal struct constructor `new(value)`.
  - **Previous State**: Casting `(UserId)Guid.Empty` bypassed all invariant checks (e.g., `RejectEmpty`).
  - **Current State**: Casting `(UserId)Guid.Empty` invokes `Create(value)` and throws `DomainPrimitiveValidationException` (or configured custom exception) if `RejectEmpty` is enabled.
  - **Impact**: Codebases relying on explicit cast syntax `(TStrongId)rawValue` to construct identifiers from potentially empty or invalid raw values.
  - **Migration**: Ensure raw values satisfy domain invariants before casting, or use `TryCreate(value, out var id, out var err)` for graceful fallback handling.

- **BC-011: StrongId `ToString()` returns `string.Empty` on default instances**
  - **Component**: Formatter methods `ToString()` and `ToString(format, formatProvider)` on Guid- and Integer-backed StrongIds now inspect `IsDefault`.
  - **Previous State**: `default(UserId).ToString()` emitted `"00000000-0000-0000-0000-000000000000"`; `default(OrderId).ToString()` emitted `"0"`.
  - **Current State**: Formatter methods return `string.Empty` when `IsDefault` is true.
  - **Impact**: Any consumers asserting, logging, or formatting default Strongly-Typed IDs expecting `"00000000-0000-0000-0000-000000000000"` or `"0"`.
  - **Migration**: Check `id.IsDefault` before formatting, or adapt format assertions to accept `string.Empty` for uninitialized instances.

- **BC-012: StrongId `TryParse` validates domain invariants and rejects `Guid.Empty`**
  - **Component**: Generated `TryParse(string, ...)` and `TryParse(ReadOnlySpan<char>, ...)` methods now delegate to `TryCreate` instead of instantiating directly via struct constructor.
  - **Previous State**: `UserId.TryParse("00000000-0000-0000-0000-000000000000", out var id)` returned `true` even when `RejectEmpty` was true.
  - **Current State**: `TryParse` returns `false` when input represents `Guid.Empty` and `RejectEmpty` is enabled.
  - **Impact**: Codebases expecting `TryParse` to succeed on `Guid.Empty` string representations for types with `RejectEmpty = true`.
  - **Migration**: If empty identifiers are semantically permissible in your domain, specify `[StrongId(RejectEmpty = false)]`. Otherwise, handle `false` returns from `TryParse`.

- **BC-013: DatePrimitive explicit conversion to backing temporal type on default instance throws `InvalidOperationException`**
  - **Component**: Generated explicit operator converting a DatePrimitive to its underlying temporal type (`DateTime`, `DateOnly`, etc.) now guards against default instances.
  - **Previous State**: `(DateTime)default(BirthDate)` returned `0001-01-01 00:00:00`.
  - **Current State**: Casting a default DatePrimitive throws `System.InvalidOperationException` with message `"Cannot convert a default <TypeName> to <BackingType>. Check IsDefault before casting."`.
  - **Impact**: Consumers casting default DatePrimitive instances to raw temporal types.
  - **Migration**: Check `datePrimitive.IsDefault` before casting, or access `.Value` safely.

- **BC-014: DatePrimitive `ToString()` returns `string.Empty` on default instances**
  - **Component**: `ToString()` and `ToString(format, formatProvider)` on generated DatePrimitives now check `IsDefault`.
  - **Previous State**: `default(BirthDate).ToString()` returned `"01/01/0001 00:00:00"`.
  - **Current State**: `ToString()` returns `string.Empty` when `IsDefault` is true.
  - **Impact**: String formatting or template rendering of uninitialized DatePrimitives.
  - **Migration**: Verify `IsDefault` prior to display formatting, or expect `string.Empty` for default values.

- **BC-015: DatePrimitive `DateTime` factory normalizes unspecified and local kinds to UTC**
  - **Component**: `Create(DateTime)` and `TryCreate(DateTime, ...)` now normalize incoming `DateTimeKind`.
  - **Previous State**: Incoming `DateTime` values were stored with their original `Kind` untouched.
  - **Current State**: `DateTimeKind.Unspecified` is assigned `DateTimeKind.Utc` via `DateTime.SpecifyKind(value, DateTimeKind.Utc)`; `DateTimeKind.Local` is converted via `value.ToUniversalTime()`.
  - **Impact**: Systems passing local or unspecified `DateTime` values expecting local time retention without conversion.
  - **Migration**: Explicitly pass UTC `DateTime` instances, or account for UTC normalization when querying the stored `.Value`.

- **BC-016: NumericPrimitive arithmetic operators enforce `checked` arithmetic**
  - **Component**: Generated overloaded arithmetic operators (`+`, `-`, `*`, `/`) and unary negation now wrap arithmetic operations in `checked(...)`.
  - **Previous State**: Operations overflowing the range of the backing type wrapped around silently.
  - **Current State**: Arithmetic overflow throws `System.OverflowException`.
  - **Impact**: Calculations on NumericPrimitives near boundary limits that relied on unchecked wrap-around.
  - **Migration**: Catch `OverflowException` or perform range pre-validation before performing arithmetic operations.

- **BC-017: SmartEnum `All` collection changed from mutable array (`T[]`) to `ReadOnlyCollection<T>`**
  - **Component**: The static `All` collection is now wrapped with `Array.AsReadOnly(...)`.
  - **Previous State**: `All` was backed by a mutable array `T[]` exposed through `IReadOnlyList<T>`, allowing casts to `(T[])` and element mutation.
  - **Current State**: `All` is backed by `ReadOnlyCollection<T>`. Explicit casts to `(T[])All` fail at runtime.
  - **Impact**: Downstream code casting `(MyEnum[])MyEnum.All`.
  - **Migration**: Consume `All` strictly as `IReadOnlyList<T>`, or invoke `.ToArray()` if an independent array instance is required.

- **BC-018: ValueObject `System.Text.Json` deserializer throws `JsonException` on missing non-nullable properties**
  - **Component**: Generated `JsonConverter<T>` for `[ValueObject]` now tracks property presence during JSON object token parsing.
  - **Previous State**: Omitted non-nullable JSON properties silently received `default` values and were forwarded into `Create(...)`.
  - **Current State**: If a declared non-nullable property is omitted or contains JSON `null`, deserialization throws `JsonException($"Required property '{p.Name}' was missing or null in JSON object for {typeName}.")`.
  - **Impact**: API clients or message consumers receiving partial JSON payloads for composite Value Objects.
  - **Migration**: Ensure JSON payloads supply all required non-nullable properties, or mark optional properties as nullable (`T?`).

- **BC-019: ValueObject and scalar primitives serialize default instances as JSON `null`**
  - **Component**: Generated `System.Text.Json` converter `Write(...)` methods for ValueObjects and domain primitives now verify `value.IsDefault`.
  - **Previous State**: Default ValueObjects serialized as `{ "prop1": ..., "prop2": ... }` with default fields; default primitives serialized as raw zero/empty values.
  - **Current State**: `value.IsDefault` writes a JSON `null` value via `writer.WriteNullValue()`.
  - **Impact**: Systems expecting empty JSON objects or raw zero values when serializing default domain structs.
  - **Migration**: Update consumers expecting `{}` to handle JSON `null`, or ensure primitives are initialized via `Create(...)` rather than `default`.

- **BC-020: `PrimitiveCollectionExtensions.ToDomainPrimitiveList` wraps validation failures into `ArgumentException`**
  - **Component**: `ToDomainPrimitiveList<TPrimitive, TValue>` now catches `DomainPrimitiveValidationException` and rethrows as `ArgumentException` including element index.
  - **Previous State**: Threw `DomainPrimitiveValidationException` directly out of the extension method.
  - **Current State**: Throws `System.ArgumentException` with the original `DomainPrimitiveValidationException` nested in `ex.InnerException`.
  - **Impact**: Callers with specific `catch (DomainPrimitiveValidationException)` blocks around `ToDomainPrimitiveList`.
  - **Migration**: Update exception handling to `catch (ArgumentException ex)` and inspect `ex.InnerException as DomainPrimitiveValidationException`.

- **BC-021: Roslyn Analyzer DP0018 (`ValueObjectMutableCollection`) enabled with `Warning` severity**
  - **Component**: Added analyzer DP0018 checking for mutable collection types (`T[]`, `List<T>`, `Dictionary<K, V>`, `HashSet<T>`) within `[ValueObject]` definitions.
  - **Previous State**: No analyzer warned on collection properties in ValueObjects.
  - **Current State**: Emits diagnostic `DP0018` with severity `Warning`. In projects with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, this breaks compilation.
  - **Impact**: Projects defining ValueObjects with arrays or mutable collections compiled under TreatWarningsAsErrors.
  - **Migration**: Replace mutable collections with `ImmutableArray<T>` or `IReadOnlyList<T>`, or apply `#pragma warning disable DP0018` locally if mutation safety is externally guaranteed.

- **BC-022: Roslyn Analyzer DP0001 (`PublicConstructorBypass`) now flags explicit parameterless constructors**
  - **Component**: Analyzer DP0001 was updated to flag any public constructor that is not implicitly compiler-generated (`constructor.IsImplicitlyDeclared`).
  - **Previous State**: Parameterless constructors (`Parameters.Length == 0`) were skipped, allowing explicit `public MyPrimitive() { }` declarations without diagnostics.
  - **Current State**: Explicit public parameterless constructors on domain primitives are reported with diagnostic `DP0001` (`Warning`).
  - **Impact**: Projects that explicitly defined parameterless constructors on domain primitive types compiled under TreatWarningsAsErrors.
  - **Migration**: Remove explicit public parameterless constructors and rely on `Create(...)` factory methods.

- **BC-023: NewtonsoftJson converters throw `JsonSerializationException` on `null` for non-nullable primitives**
  - **Component**: `DomainPrimitiveNewtonsoftJsonConverter` and `DomainPrimitiveUniversalNewtonsoftJsonConverter` now reject JSON `null` for non-nullable primitive types.
  - **Previous State**: Deserializing `null` returned `default` (or `Activator.CreateInstance(objectType)`).
  - **Current State**: Throws `JsonSerializationException($"Cannot deserialize null into non-nullable domain primitive '{objectType.Name}'.")`.
  - **Impact**: Applications using Newtonsoft.Json deserializing payloads with `null` fields into non-nullable domain primitives.
  - **Migration**: Ensure incoming payloads supply valid primitive values, or declare destination properties as nullable `TPrimitive?`.

- **BC-024: EF Core Value Converter Generator corrected inverted `DatePrimitiveKind` mapping for `DateTimeOffset` and `TimeOnly`**
  - **Component**: In `EFCoreValueConverterGenerator`, the integer mapping for `DatePrimitiveKind.DateTimeOffset` (`2`) and `DatePrimitiveKind.TimeOnly` (`3`) was corrected.
  - **Previous State**: `Kind = 2` mapped to `TimeOnly` and `Kind = 3` mapped to `DateTimeOffset`.
  - **Current State**: `Kind = 2` maps to `DateTimeOffset` and `Kind = 3` maps to `TimeOnly`.
  - **Impact**: EF Core entity models utilizing `[DatePrimitive(Kind = DatePrimitiveKind.DateTimeOffset)]` or `[DatePrimitive(Kind = DatePrimitiveKind.TimeOnly)]`.
  - **Migration**: Regenerate EF Core model snapshots and migrations to align with corrected converter types.

### Added

- **`DapperTypeHandlerGenerator`: Convention and interface discovery for Dapper TypeHandler generation**
  - Expanded generator discovery to identify domain types implementing `IDomainPrimitive<TSelf, TValue>` or adhering to standard ValueObject conventions across referenced project assemblies, automatically emitting zero-overhead Dapper `SqlMapper.TypeHandler<T>` registrations.
- **Roslyn Analyzer DP0018 & Code Fix: ValueObject collection immutability enforcement**
  - Added diagnostic analyzer DP0018 that flags array (`T[]`) or mutable collection properties (`List<T>`, `Dictionary<TKey, TValue>`, `HashSet<T>`) within `[ValueObject]` definitions to ensure deep immutability, with automated code fixes to `ImmutableArray<T>` ([adr-045](docs/adr/adr-045-analyzer-dp0018-valueobject-collection-immutability.md), [rules/dp0018](docs/rules/dp0018.md)).
- **`AspNetCore`: DataAnnotations & `IValidatableObject` integration**
  - Added `DomainPrimitiveValidationAttribute<TPrimitive, TValue>` and static helper `DomainPrimitiveValidator.Validate<TPrimitive, TValue>()` enabling seamless participation in ASP.NET Core DataAnnotations and MVC model validation pipelines.
- **`Dapper.SourceGenerators`: Compile-time `JsonConverter<T>` generation**
  - Added `JsonConverterGenerator` generating reflection-free `System.Text.Json` converter classes and centralized `DomainPrimitivesJsonRegistration.RegisterAll(JsonSerializerOptions)` for discovered domain primitive and entity ID types.
- **Benchmark Regression Quality Gate CI Workflow**
  - Added `.github/workflows/benchmark-regression-gate.yml` and `scripts/verify-benchmark-gate.ps1` asserting 0 B heap allocation on hot paths and capping PR latency regressions at $\le 5\%$ against `benchmarks/results/baseline.json`.
- **14-Job Parallel Mutation Testing Matrix**
  - Re-architected `.github/workflows/mutation-testing.yml` to execute a 14-job parallel matrix covering all individual packages using dedicated `stryker-*.json` configuration profiles.
- **NativeAOT Smoke Test Pipeline**
  - Added dedicated standalone probe project `tests/EricksonLopez.DomainPrimitives.AotSmokeTest` and reusable workflow `.github/workflows/aot-smoke-test.yml` verifying standalone Linux-x64 compilation with `PublishAot=true` and runtime execution without IL3050/IL2026 warnings.
- **Adversarial, Fuzzing & Property-Based Contract Tests**
  - Added `AdversarialSecurityTests.cs`, `ConcurrencyAndFuzzingTests.cs`, and `PropertyBasedContractTests.cs` to the test suite to validate thread-safety, immutability, and boundary conditions.

### Changed

- **`DapperTypeHandlerGenerator`: Unified syntax and referenced assembly ValueObject convention discovery**
  - Unified candidate inspection pipeline between current compilation syntax trees and referenced assembly metadata symbols to ensure consistent TypeHandler emission across multi-assembly solution topologies.

### Fixed

- **`DapperTypeHandlerGenerator`: Extended assembly deny-list to prevent generation for third-party library types**
  - **Problem:** During a `--no-incremental` build, the generator walked `Npgsql.Internal` and generated
    a `SizeTypeHandler` that referenced `Npgsql.Internal.Size` (an experimental API). This caused 4 build
    errors with diagnostic `NPG9001`. The deny-list only excluded `System`, `Microsoft`, `netstandard`,
    `mscorlib`, `Dapper`, and `EricksonLopez` prefixes.
  - **Fix:** Added the following prefixes to the assembly deny-list:
    `Npgsql`, `Polly`, `FluentValidation`, `Serilog`, `OpenTelemetry`, `Azure`, `AWSSDK`,
    `StackExchange`, `Newtonsoft`, `AutoMapper`, `MediatR`, `Mapster`, `Bogus`,
    `xunit`, `NUnit`, `Moq`, `NSubstitute`.
  - **Impact**: No change to generated handler count for domain types. The generator continues to produce
    738 Entity ID and Value Object handlers for enterprise consumer workloads. Handlers for Npgsql internal types are no
    longer generated.
  - **Related:** CAP-003, `GetReferencedAssemblyPrimitives()` in `DapperTypeHandlerGenerator.cs`.

## [2.0.0] - 2026-08-24

### Breaking Changes

- **BC-001: Removed `EricksonLopez.DomainPrimitives.Mapster` and `EricksonLopez.DomainPrimitives.Mapster.SourceGenerators` packages**
  - **Component**: The dedicated Mapster integration package and its companion source generator have been removed from the repository.
  - **Previous State**: Projects could reference `EricksonLopez.DomainPrimitives.Mapster` to generate `IRegister` TypeAdapterConfigs automatically.
  - **Current State**: The packages are discontinued and deleted.
  - **Impact**: Any project referencing `EricksonLopez.DomainPrimitives.Mapster` or `EricksonLopez.DomainPrimitives.Mapster.SourceGenerators`.
  - **Migration**: Mapster natively resolves the `explicit operator` generated on all scalar domain primitives without extra packages. Remove package references and rely on standard Mapster type mapping or manual configurations for composite types ([adr-017](docs/adr/adr-017-mapster-integration-rationale.md), [adr-030](docs/adr/adr-030-reject-automapper-integration.md)).

- **BC-002: Removed transitive testing dependencies (`NSubstitute`, `xunit`, `xunit.core`, `xunit.assert`, `xunit.extensibility.core`) from `EricksonLopez.DomainPrimitives.Testing`**
  - **Component**: Removed transitive test framework and mocking packages from `EricksonLopez.DomainPrimitives.Testing.csproj`.
  - **Previous State**: Referencing the testing package implicitly provided `NSubstitute` and `xunit` assertion APIs.
  - **Current State**: Transitive dependencies were stripped to prevent dependency pollution. Only `AwesomeAssertions` and `Verify.Xunit` remain referenced.
  - **Impact**: Downstream test projects that relied on transitive `NSubstitute` or `xunit` package imports.
  - **Migration**: Add explicit `<PackageReference Include="NSubstitute" />` and `<PackageReference Include="xunit" />` to test projects.

- **BC-003: Removed transitive `Swashbuckle.AspNetCore` dependency from `EricksonLopez.DomainPrimitives.AspNetCore`**
  - **Component**: Removed `Swashbuckle.AspNetCore` package reference from `EricksonLopez.DomainPrimitives.AspNetCore.csproj`.
  - **Previous State**: Installing `AspNetCore` package transitively brought in Swashbuckle OpenAPI tooling.
  - **Current State**: The dependency was removed to keep `AspNetCore` Native AOT trim-safe and decoupled.
  - **Impact**: Projects relying on transitive Swashbuckle imports from `EricksonLopez.DomainPrimitives.AspNetCore`.
  - **Migration**: Install `EricksonLopez.DomainPrimitives.OpenApi` or reference `Swashbuckle.AspNetCore` directly.

- **BC-004: Strict domain invariant validation enforced during `System.Text.Json` deserialization for `[ValueObject]`**
  - **Component**: `ValueObjectJsonConverter` now constructs instances via `Create(...)`, actively executing the `Validate` partial hook during JSON deserialization.
  - **Previous State**: Deserialization bypassed `Create(...)` and invariant validation.
  - **Current State**: Invalid payloads that fail composite value object validation throw `DomainPrimitiveValidationException` (or configured custom exception) during `JsonSerializer.Deserialize<T>()`.
  - **Impact**: Systems receiving and deserializing payloads with invalid composite value object state.
  - **Migration**: Ensure incoming JSON payloads conform to value object domain validation invariants, or catch validation exceptions during deserialization.

- **BC-005: Configurable validation exception throw sites via `[assembly: DomainPrimitivesDefaults(ExceptionType = ...)]`**
  - **Component**: When `ExceptionType` is set at the assembly level, all generated `Create()` methods throw the configured exception instead of `DomainPrimitiveValidationException`.
  - **Previous State**: Generated validation failure throw sites always emitted `DomainPrimitiveValidationException` (or `ArgumentException` for SmartEnum).
  - **Current State**: Generated throw sites instantiate and throw the user-specified exception type.
  - **Impact**: Codebases that opt into assembly-level `ExceptionType`.
  - **Migration**: Catch blocks expecting `DomainPrimitiveValidationException` must be updated to catch the specified custom exception type or `System.Exception`.

- **BC-006: Removed all root-level static fake data properties from `DomainPrimitiveFakeFactory`**
  - **Component**: All root-level static properties (`ValidEmails`, `InvalidEmails`, `ValidPhones`, `ValidUrls`, `ValidSlugs`, `ValidCountryCodes`, `ValidGuids`, `ValidMoneyAmounts`, `ValidAges`, `ValidLatitudes`, `ValidLongitudes`, `ValidPercentages`, `ValidWeights`, `ValidHeights`, `ValidDistances`, `ValidTemperatures`, `ValidScores`, `ValidQuantities`, `ValidPrices`, `ValidTaxRates`, `ValidDiscounts`, `ValidCurrencyCodes`, `ValidIBANs`, `ValidISBNs`, `ValidVINs`, `ValidHexColors`, `ValidRatings`, `Today`, `ValidBirthDate`, `PastDate`, `FutureDate`, `ValidExpirationDates`, `ValidBusinessDates`, `ValidFiscalYears`) were removed from `DomainPrimitiveFakeFactory`.
  - **Previous State**: Test suites accessed fake data directly through `DomainPrimitiveFakeFactory.<PropertyName>`.
  - **Current State**: Fake data is strictly organized under categorized nested classes: `Strings`, `Numerics`, `Identifiers`, `Dates`, and `Shortcuts`.
  - **Impact**: Any downstream test projects referencing root-level `DomainPrimitiveFakeFactory` static properties.
  - **Migration**: Update member access to use domain-specific nested classes (e.g. `DomainPrimitiveFakeFactory.Strings.ValidEmails`, `DomainPrimitiveFakeFactory.Numerics.ValidPrices`, `DomainPrimitiveFakeFactory.Identifiers.ValidGuids`, `DomainPrimitiveFakeFactory.Dates.ValidBirthDate`, `DomainPrimitiveFakeFactory.Shortcuts.ValidIBANs`).

- **BC-007: SmartEnum `FromName` binary signature modified with optional parameter**
  - **Component**: Generated `FromName(string name)` method signature now includes `bool ignoreCase = false`.
  - **Previous State**: Emitted method signature was `public static T FromName(string name)`.
  - **Current State**: Emitted method signature is `public static T FromName(string name, bool ignoreCase = false)`.
  - **Impact**: External pre-compiled binaries referencing SmartEnum types compiled against v1.0.0 without recompilation.
  - **Migration**: Recompile consumer projects against v2.0.0. For source code consumers, no changes are required as the call syntax remains backward-compatible at compile time.

- **BC-008: Removed deprecated `PrimitiveBuilder<TPrimitive, TValue>.BuildResult()` method**
  - **Component**: The deprecated `BuildResult()` method on `PrimitiveBuilder<TPrimitive, TValue>` was removed from `EricksonLopez.DomainPrimitives.Abstractions`.
  - **Previous State**: In v1.0.0, `BuildResult()` was restored as an `[Obsolete(error: false)]` stub returning `object` (throwing `NotSupportedException` when called) intended for removal in v3.0.
  - **Current State**: The method is completely removed from the assembly public API surface.
  - **Impact**: Code compiled against v1.0.0 referencing `PrimitiveBuilder.BuildResult()`.
  - **Migration**: Migrate to `Build(out TPrimitive result)` for non-throwing instantiation or `BuildOrThrow()` to throw `DomainPrimitiveValidationException` on invalid values.

### Added

- **`EricksonLopez.DomainPrimitives.NewtonsoftJson` package** (NOW-002 / GAP-002): `DomainPrimitiveNewtonsoftJsonConverter<TPrimitive, TValue>`, non-generic universal converter, `DomainPrimitivesContractResolver`, and `AddDomainPrimitives()` extension. `[RequiresDynamicCode]` annotated — intentionally not AOT-compatible. [adr-026](docs/adr/adr-026-newtonsoft-json-gap-plan.md).
- **`[assembly: DomainPrimitivesDefaults]` global configuration** (NEXT-001 / GAP-011): `DomainPrimitivesDefaultsAttribute` provides assembly-level defaults for `Trim`, `NotEmpty`, `MaxLength`, and `ExceptionType`. All 5 generators read assembly-level defaults; per-type attribute takes precedence. [adr-033](docs/adr/adr-033-global-assembly-configuration.md).
- **Configurable exception type + analyzer DP0017** (NEXT-002 / GAP-003): `ExceptionType` property on defaults attribute. Generator emits custom throw site. DP0017 validates the type at compile time. [adr-034](docs/adr/adr-034-configurable-exception-type.md).
- **SmartEnum exhaustive `Match<TResult>`, `Map<TResult>`, `Switch` methods** (NEXT-003 / GAP-006): Zero-allocation compiler-enforced exhaustive matching. [adr-035](docs/adr/adr-035-smartenum-exhaustive-switch-map.md).
- **SmartEnum case-insensitive `TryFromName(string, bool, out T)` / `FromName(string, bool)`** (NEXT-004 / GAP-007). [adr-036](docs/adr/adr-036-smartenum-case-insensitive-parsing.md).
- **ValueObject BCL parsing & formatting interfaces**: `[ValueObject]` generated types now implement `IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`, `IUtf8SpanFormattable`, `IFormattable`, `ISpanFormattable`, and `IDomainPrimitive<T>`.
- **ASP.NET Core Model Binding**: `DomainPrimitivesMvcBuilderExtensions.AddDomainPrimitivesModelBinding()` and `DomainPrimitiveModelBinder<T>` for dynamic MVC model binding.
- Migration guides: `docs/migration/from-vogen.md` and `docs/migration/from-stronglytypedid.md` (NOW-003 / GAP-010).
- Documentation updates: Tech-debt, ROADMAP, feature-gaps, positioning, competitive-analysis, competitive-evidence, differentiation all updated to reflect post-consolidation implementation state.

## [1.0.0] - 2026-08-10

This is the initial 1.0.0 release of the `EricksonLopez.DomainPrimitives` ecosystem.

### Added

- Core abstractions and marker attributes for Domain Primitives.
- Source Generators for Strongly-Typed IDs and String Primitives.
- ASP.NET Core integrations (Model Binders, JSON configs).
- Entity Framework Core Value Converters integration.
- Dapper Type Handlers integration.
- Mapster integration for automatic mapping.
- OpenAPI/Swagger support for Domain Primitives.
- Bogus and AutoFixture testing helpers.
- Roslyn Analyzers to enforce strict usage of Domain Primitives.
- `LengthAttribute.ErrorCode` and `LengthAttribute.ErrorMessage` properties for consistent error customization.
- `PrimitiveError.Create(string code, string message)` static factory method for clarity.
- `PrimitiveBuilder<T,V>.For()` static factory. `BuildOrThrow()` now explicitly throws `DomainPrimitiveValidationException`. `Build()` now returns `bool` with `out` parameter.
- `PrimitiveBuilder<T,V>.BuildResult()` restored as deprecated `[Obsolete]` stub for binary compatibility.
- Created RFC 0001 for `StrongId<T>` factory naming standardization.
- Nested `DebugView` class and `[DebuggerTypeProxy]` attribute in generated types for better debugging.
- All 6 source generators migrated from `CreateSyntaxProvider` + `IsCandidateRecordStruct` to `ForAttributeWithMetadataName`. FQNs centralized in `GeneratorShared`. `IsReadonlyRecordStruct` predicate is O(1). Multi-FQN generators use Collect+SelectMany deduplication to prevent duplicate hintNames. Closes R02 in `planning-risks.md`.
- Dedicated CI step "API Surface Budget Gate (P2 Gate)" added to `dotnet-build-test.yml` filtering on `[Trait("Category", "ApiSurfaceBudget")]`. Closes R06 in `planning-risks.md`.
- `DatePrimitive_ApiSurface_IsWithinBudget` test added for `RegistrationTimestamp` (budget ≤ 37). `DatePrimitive` added to the API surface census inventory.
- Filed rfc-0006 (`docs/rfcs/rfc-0006-valueobject-iparsable.md`) defining the design for `ValueObject IParsable<T>` implementation in v2.0.0.
- All 14 previously-unshipped API members promoted to `PublicAPI.Shipped.txt`. `PublicAPI.Unshipped.txt` is now empty. `PackageValidationBaselineVersion` bumped to 1.2.0.

### Changed

- **Pre-release Design Decisions**:
  - **[rfc-0003]** `Parse()` now throws `System.FormatException` instead of `DomainPrimitiveFormatException` to align with BCL standards. `DomainPrimitiveFormatException` is deprecated with `[Obsolete(error: false)]`.
  - **[rfc-0004]** Removed `EricksonLopez.DomainPrimitives.FluentValidation` integration package.
  - **[rfc-0002]** `StrongIdAttribute.RejectEmpty` is now `true` by default. `Guid.Empty` is rejected by `Create()` unless opted out.
  - **[rfc-0001]** Renamed `StrongId<T>` factory methods `New()` and `From()` to `Create()`. `New()` and `From()` are restored as `[Obsolete(error: false)]` bridges.
  - `ArithmeticPolicy` enum and `Policy` property on `NumericPrimitiveAttribute<T>` restored as `[Obsolete(error: false)]` aliases for `NumericOperations` and `Operations` respectively, scheduled for removal in 3.0.0.
  - **[Diagnostics move — adr-015]** `DomainPrimitivesMetrics`, `DomainPrimitivesDiagnostics`, `DomainPrimitiveEventSource` moved from `Abstractions.dll` to `Core.dll`.
- `TryParse(ReadOnlySpan<char>)` fast path (no case normalization) now NFC-normalizes before calling `TryValidateSpan` per SEC-004.
- `TryParse(ReadOnlySpan<char>)` with case normalization now uses `MemoryExtensions.ToLowerInvariant/ToUpperInvariant` in-place, reducing intermediate allocations from 3 to 1.
- `EmbedUntrackedSources` is now unconditionally `true` in `Directory.Build.props` (was CI-conditional, violating determinism spec).
- Generator `LangVersion` pinned to `14` (was `latest` — not reproducible across SDK versions).
- Generator no longer suppresses CS8600–CS8625 nullable warnings. Generator code is now fully null-safe.
- Normalization attribute matching in generator now guards by `EricksonLopez.DomainPrimitives` namespace to prevent false matches from user-defined attributes with the same names.
- `PrimitiveError.Code` and `PrimitiveError.Message` now declared as `string?` to accurately reflect that `PrimitiveError.None` has `null` Code and Message.
- `System.Diagnostics.DiagnosticSource` removed from `Abstractions.csproj` netstandard2.0 target. Diagnostics types were already moved to Core.
- `PublicAPI.Shipped.txt` regenerated to fix mojibake encoding (garbled Spanish locale entries), correct `IStrongId.New()` → `IStrongId.Create()`, and add correct `PrimitiveBuilder` API surface.
- URL validation dead code `#if NET10_0_OR_GREATER` block removed (both branches were identical).
- Unified `COMPATIBILITY_MATRIX.md` framework targets.
- Improved `IsCandidateRecordStruct` string matching performance (now superseded by `ForAttributeWithMetadataName` migration).
- Optimized `EquatableArray<T>.GetHashCode()` to avoid boxing.
- Restructured string-backed ID `TryParse` to remove dead code.

### Fixed

- Fixed pre-existing `ReadOnlySpan<TValue>` build failure on `netstandard2.0` in `PrimitiveCollectionExtensions.cs` by wrapping the span overload in `#if NET7_0_OR_GREATER`.
- Fixed bug where `IsDefault` was true for `Guid.Empty` even if it was explicitly created.
- Added `ArgumentNullException.ThrowIfNull(value)` in `Create()` and `TryCreate()` to prevent NRE.
- Analyzers now use syntax filter before semantic model lookup for performance.
- Removed duplicated Sonar Analysis step in CI.

[Unreleased]: https://github.com/ericksonlopezf/dotnet-domain-primitives/compare/v4.0.0...HEAD
[4.0.0]: https://github.com/ericksonlopezf/dotnet-domain-primitives/compare/v3.0.0...v4.0.0
[3.0.0]: https://github.com/ericksonlopezf/dotnet-domain-primitives/compare/v2.0.0...v3.0.0
[2.0.0]: https://github.com/ericksonlopezf/dotnet-domain-primitives/compare/v1.0.0...v2.0.0
[1.0.0]: https://github.com/ericksonlopezf/dotnet-domain-primitives/releases/tag/v1.0.0

