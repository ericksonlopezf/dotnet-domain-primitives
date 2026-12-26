# Migration Guide: Upgrading to `EricksonLopez.DomainPrimitives` v4.0.0

This guide consolidates all breaking changes, behavioral hardenings, and migration steps when upgrading from **`v3.0.0`** (the published NuGet baseline) or earlier versions to **`v4.0.0`**, as well as migrating from manual DDD wrapper classes to compile-time source-generated primitives.

---

## 1. Breaking Changes (`v3.0.0` → `v4.0.0`, Verified by `ApiCompat`)

### 1.0 Pure `.NET 10 LTS` (`net10.0`) Runtime Floor

- **Packages Affected**: All 8 runtime and testing packages (`EricksonLopez.DomainPrimitives`, `Abstractions`, `AspNetCore`, `EFCore`, `Dapper`, `OpenApi`, `NewtonsoftJson`, `Testing`).
- **What Changed**: Consolidated all runtime and testing packages onto pure `.NET 10 LTS` (`net10.0`) with C# 14 (`LangVersion=14.0`) and dropped `net8.0`, `net9.0`, and `Abstractions` `netstandard2.0` multi-targeting along with legacy `#if` runtime polyfills. The 6 compile-time Roslyn analyzer and source-generator packages continue to target `netstandard2.0` as required by Roslyn IDE and compiler hosts.
- **Migration**: Target `net10.0` across consuming services and domain libraries.

### 1.1 `IStrongId` Segregation (`IGuidStrongId<TSelf>`) & `struct` Generic Constraints

- **Contracts Affected**: `EricksonLopez.DomainPrimitives.IStrongId<TSelf, TValue>`, `IDomainPrimitive<TSelf>`, `IDomainPrimitive<TSelf, TValue>`, `IGuidStrongId<TSelf>`.
- **What Changed**:
  - Removed parameterless `static abstract TSelf Create()` from `IStrongId<TSelf, TValue>`. Parameterless `Create()` is now segregated into `IGuidStrongId<TSelf> : IStrongId<TSelf, Guid>` (implemented exclusively by `Guid`-backed StrongIds).
  - Enforced the `struct` constraint on `TSelf` (`where TSelf : struct`) on `IDomainPrimitive<TSelf>`, `IDomainPrimitive<TSelf, TValue>`, and `IStrongId<TSelf, TValue>`.
- **Migration**:
  ```csharp
  using System;
  using EricksonLopez.DomainPrimitives;

  // Before (v3.0.0):
  public static TId NewId<TId>() where TId : IStrongId<TId, Guid> => TId.Create();

  // After (v4.0.0):
  public static TId NewId<TId>() where TId : struct, IGuidStrongId<TId> => TId.Create();
  ```

### 1.2 Removal of `PrimitiveBuilder<TPrimitive, TValue>`

- **Contracts Affected**: `EricksonLopez.DomainPrimitives.Advanced.PrimitiveBuilder<TPrimitive, TValue>`.
- **What Changed**: `PrimitiveBuilder<TPrimitive, TValue>` has been removed from `EricksonLopez.DomainPrimitives.Abstractions` in favor of compile-time generated `Create(...)` and `TryCreate(...)` factory methods.
- **Migration**: Replace `PrimitiveBuilder<T, V>.For()` chains with direct calls to `T.TryCreate(value, out var primitive, out var error)` or `T.Create(value)`.

### 1.3 Attribute Property Setter Standardization (`init` → `set`) & `[Email]` 254-Char Cap

- **Contracts Affected**: Attribute properties in `EricksonLopez.DomainPrimitives.Abstractions` (`EmailAttribute`, `MoneyAttribute`, `PriceAttribute`, `DistanceAttribute`, `DatePrimitiveAttribute`, `NumericPrimitiveAttribute<TValue>`, etc.).
- **What Changed**:
  - Unified attribute optional named-argument properties from `init` to `set` accessors so `net10.0` runtime attributes inspect cleanly across Roslyn `netstandard2.0` analyzer/generator hosts (binary ABI change on setter `modreq(IsExternalInit)`).
  - Reduced `EmailAttribute.MaxLength` default from `320` to `254` (RFC 5321).
- **Migration**: Attribute declaration syntax (`[Money(Min = 0, Max = 100)]`) remains source-compatible; recompile downstream binaries that inspect or set attribute properties and pass explicit `MaxLength = 320` on `[Email]` only when legacy 320-character limits are required.

### 1.4 `Generators` NuGet Packaging Layout (`analyzers/dotnet/cs/`) & Runtime Bundling

- **Packages Affected**: `EricksonLopez.DomainPrimitives.Generators`, `EricksonLopez.DomainPrimitives`, `AspNetCore`, `EFCore`, `Dapper`, `OpenApi`.
- **What Changed**:
  - `EricksonLopez.DomainPrimitives.Generators` now packs strictly under `analyzers/dotnet/cs/` (`IncludeBuildOutput=false`, `DevelopmentDependency=true`) with zero `lib/` runtime assembly leakage.
  - Runtime packages (`DomainPrimitives`, `AspNetCore`, `EFCore`, `Dapper`, `OpenApi`) now bundle their companion Roslyn analyzers and source generators directly under `analyzers/dotnet/cs/`, automatically activating `DP0001`–`DP0018` and `DP1001`–`DP1005` during compilation.
- **Migration**: Remove any manual reflection/reference assumptions expecting `EricksonLopez.DomainPrimitives.Generators.dll` in `lib/`, and address any `DP0001`–`DP0018` analyzer warnings surfaced under `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.

### 1.5 Active Generator Validation, `[ValueObject]` `with`-Cloning, `SmartEnum` & `PrimitiveError` Invariants

- **`[CustomValidator<T>]`, `[Normalize<T>]`, and Checksum Enforcement**: `StringPrimitiveGenerator`, `NumericPrimitiveGenerator`, and `DatePrimitiveGenerator` actively emit validation and normalization pipelines for `[CustomValidator<T>]`, `[Normalize<T>]`, `[IBAN]` (ISO 13616 Mod-97), `[ISBN]` (ISBN-10/13), `[VIN]` (ISO 3779 Mod-11), 13+ shortcut attributes, and the RFC 5321 254-character `[Email]` cap. Ensure test fixtures satisfy algorithmic checksums.
- **`[ValueObject]` `with`-Expression Re-Validation**: Generated copy constructors (`public T(T original)`) re-run `Validate(...)` on C# `with` cloning and reject literal `"null"` strings in `IParsable<T>` / `JsonConverter<T>`.
- **`SmartEnum` `FromName(string, bool ignoreCase = true)`, `default.Name`, & `TryCreate`**: `FromName(string name, bool ignoreCase = true)` now defaults `ignoreCase` to `true` (previously `false`), `default(TSmartEnum).Name` returns `string.Empty`, and `TryCreate(null!, ...)` returns `false` without throwing. Pass `ignoreCase: false` explicitly when strict case-sensitive lookup is required.
- **`PrimitiveError` Non-Error Sentinel & Null Guards**: `PrimitiveError.Create(code, message)` guards `null` via `ArgumentNullException.ThrowIfNull`, constructor inputs with empty/whitespace `Code` and `Message` normalize to non-error state (`IsError == false`, equal to `PrimitiveError.None`), and `IsError` requires non-whitespace content (`!string.IsNullOrWhiteSpace(_code) || !string.IsNullOrWhiteSpace(_message)`).

### 1.6 `EricksonLopez.DomainPrimitives.Testing` (`Verify.Xunit` → `Verify`) & Dapper `ADR-058`

- **Testing Package**: `EricksonLopez.DomainPrimitives.Testing` replaced its `Verify.Xunit` dependency with framework-agnostic `Verify`.
- **Dapper & `System.Text.Json` Source Generation (`ADR-058`)**: `[GenerateValueObjectHandler]` (`EricksonLopez.DomainPrimitives`) opts single-column scalar value objects into both `SqlMapper.TypeHandler<T>` and `JsonConverter<T>` generation, and opts compound multi-property value objects into `DynamicParameters` / `IDataRecord` extensions.

---

## 2. Migrating from Manual DDD Wrapper Classes

### Before: Verbose Manual DDD Class Implementation

```csharp
using System;

public sealed class CustomerEmail : IEquatable<CustomerEmail>
{
    public string Value { get; }

    private CustomerEmail(string value) => Value = value;

    public static CustomerEmail Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Email is empty");
        if (!value.Contains('@')) throw new ArgumentException("Invalid email");
        return new CustomerEmail(value.Trim().ToLowerInvariant());
    }

    public bool Equals(CustomerEmail? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => obj is CustomerEmail other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode();
    public override string ToString() => Value;
}
```

### After: Compile-Time Generated Domain Primitive

```csharp
using EricksonLopez.DomainPrimitives;

[Email]
public readonly partial record struct CustomerEmail;
```

---

## 3. Removed & Replaced Patterns

| Legacy Component / Attribute | Status | Official Replacement | Rationale |
|:---|:---|:---|:---|
| `PrimitiveBuilder<TPrimitive, TValue>` | **Removed (`v4.0.0`)** | `T.Create(...)` / `T.TryCreate(...)` | Eliminates heap builder overhead in favor of stack-allocated factories. |
| `IStrongId<TSelf, TValue>.Create()` (non-Guid) | **Removed (`v4.0.0`)** | `IGuidStrongId<TSelf>.Create()` / `T.Create(value)` | Segregates parameterless Guid creation from value-required IDs. |
| `EricksonLopez.DomainPrimitives.Mapster` | **Removed** | Native `explicit operator` | Object mappers map scalar primitives natively ([adr-043](adr/adr-043-discontinue-mapster-package.md)). |
| `[FluentValidation]` | **Removed** | `TryCreate` at application boundary | Decouples domain invariants from third-party libraries (RFC-0004). |
| Per-type integration attributes (`[EFCore]`, `[Dapper]`, `[AspNetCore]`, `[OpenApi]`) | **Superseded** | `ConfigureDomainPrimitives()`, `RegisterAll()`, `AddDomainPrimitivesModelBinding()`, `DomainPrimitivesSchemaFilter` | Centralized zero-contamination registration and compile-time discovery. |
| `DomainPrimitiveFormatException` | **Superseded** | `System.FormatException` | Alignment with .NET BCL `IParsable<T>` / `ISpanParsable<T>` (RFC-0003). |
| `ArithmeticPolicy` | **Superseded** | `NumericOperations` | Standardized bitwise flags for numeric operators. |

See also: [Migrating from Vogen](migration/from-vogen.md) and [Migrating from StronglyTypedId](migration/from-stronglytypedid.md).
