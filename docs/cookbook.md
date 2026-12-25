# Cookbook — `EricksonLopez.DomainPrimitives`

Production-ready recipes built exclusively from verified compile-time and runtime contracts in [`docs/showcase/api-inventory.md`](showcase/api-inventory.md). Every snippet compiles under **.NET 10 LTS** (`net10.0`, C# 14) with `<ImplicitUsings>disable</ImplicitUsings>`.

---

## Recipe 1: Eliminate Primitive Obsession on Identifiers (`[StrongId<T>]`)

### Problem
Passing raw `Guid`, `int`, `long`, or `string` parameters across services allows parameter transposition bugs (e.g., passing `orderId` into a `customerId` parameter) and unvalidated `Guid.Empty` identifiers.

### Solution
Declare `readonly partial record struct` types annotated with `[StrongId<T>]`. Use `UuidVersion.V7` for time-ordered database clustered index keys, or `RejectEmpty = false` when an empty sentinel is valid.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;

namespace Cookbook.Identifiers;

[StrongId<Guid>]
public readonly partial record struct CustomerId;

[StrongId<Guid>(UuidVersion = UuidVersion.V7)]
public readonly partial record struct EventStreamId;

[StrongId<Guid>(RejectEmpty = false)]
public readonly partial record struct CorrelationId;

public static class IdentifierUsage
{
    public static (CustomerId Customer, EventStreamId Stream, CorrelationId Correlation) CreateOrderContext()
    {
        var customerId = CustomerId.Create();
        var streamId = EventStreamId.Create(DateTimeOffset.UtcNow);
        var correlationId = CorrelationId.Empty;

        return (customerId, streamId, correlationId);
    }
}
```

### Explanation
The Roslyn `StrongIdGenerator` emits `IStrongId<TSelf, TValue>` (and `IGuidStrongId<TSelf>` for `Guid`-backed IDs) along with `Create()`, `Create(TValue)`, `TryCreate(TValue, out TSelf, out PrimitiveError)`, `Empty`, `IsDefault`, `IParsable<TSelf>`, `ISpanParsable<TSelf>`, `IUtf8SpanParsable<TSelf>`, and an inline `JsonConverter`.

### Best Practices
- Prefer `[StrongId<Guid>(UuidVersion = UuidVersion.V7)]` for primary keys stored in B-Tree clustered indexes (PostgreSQL / SQL Server) to eliminate page splits.
- Use `TId.Empty` (from `IStrongId<TSelf, TValue>`) instead of `default(TId)` so analyzer rule `DP0007` is satisfied.

### Common Pitfalls
- Calling `CustomerId.New()` — generated `Guid` strong IDs expose `IGuidStrongId<TSelf>.Create()`, not `New()`.
- Accessing `.Value` on `default(CustomerId)` where `IsDefault == true` throws `InvalidOperationException`.

---

## Recipe 2: Zero-Boilerplate Semantic Strings and Numerics (`39` Shortcut Attributes)

### Problem
Hand-writing validation logic, regex patterns, casing normalizers, and checked arithmetic for emails, ISO codes, slugs, monetary values, and percentages leads to inconsistent error handling and ReDoS vulnerabilities.

### Solution
Apply the built-in semantic shortcut attributes (`15` string shortcuts, `15` numeric shortcuts, `9` date shortcuts) onto `readonly partial record struct` declarations.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;

namespace Cookbook.Shortcuts;

[Email(MaxLength = 254)]
public readonly partial record struct CustomerEmail;

[CurrencyCode]
public readonly partial record struct CurrencyIsoCode;

[Money("USD", 0, 1_000_000)]
public readonly partial record struct OrderAmount;

[NumericPrimitive<decimal>(Operations = NumericOperations.Additive)]
[PrimitiveRange("0.00", "100000.00", ErrorCode = "BUDGET_RANGE", ErrorMessage = "Budget out of bounds.")]
public readonly partial record struct AdditiveBudget;

public static class ShortcutUsage
{
    public static OrderAmount CalculateTotal(string rawEmail, string rawCurrency, decimal unitPrice)
    {
        var email = CustomerEmail.Create(rawEmail);
        var currency = CurrencyIsoCode.Create(rawCurrency);
        var budget = AdditiveBudget.Create(unitPrice) + AdditiveBudget.Create(25.00m);

        Console.WriteLine($"Email={email.Value}, Currency={currency.Value}, Budget={budget.Value}");
        return OrderAmount.Create(budget.Value);
    }
}
```

### Explanation
Shortcut attributes emit NFC-normalized (`FormC`) string validation with `RegexOptions.NonBacktracking` (`SEC-002`) and checked arithmetic operators controlled by `NumericOperations`. Setting `Operations = NumericOperations.Additive` generates `+` and `-` while omitting `*` and `/`.

### Best Practices
- Use exact decimal string bounds (`[PrimitiveRange("0.00", "100000.00")]`) for `decimal` primitives so IEEE-754 `double` rounding never corrupts financial limits.
- Use `[PasswordHash]` for secret hashes so `ToString()` and `DebuggerDisplay` redact the backing value (`SEC-005`).

### Common Pitfalls
- Applying `[Weight]`, `[Height]`, `[Distance]`, or `[Temperature]` in the same assembly as `Dapper.SourceGenerators` or `EFCore.SourceGenerators` (`NumericPrimitiveGenerator` emits `double` while `GeneratorSharedCatalog` maps those four shortcut names to `decimal`); use `[NumericPrimitive<double>]` with `[PrimitiveRange]` instead when those generators are attached.

---

## Recipe 3: Non-Throwing Validation at Application Perimeters (`TryCreate` & `PrimitiveError`)

### Problem
Throwing exceptions on expected malformed HTTP payloads or batch CSV imports degrades throughput and forces exception-based control flow.

### Solution
Invoke `TryCreate(value, out var primitive, out var error)` at API or ingestion boundaries and inspect the stack-allocated `PrimitiveError` struct (`Code`, `Message`, `IsError`).

### Complete Code
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace Cookbook.PerimeterValidation;

[Email]
public readonly partial record struct ContactEmail;

public static class PerimeterHandler
{
    public static (bool IsValid, string Output) ValidateEmailInput(string? rawInput)
    {
        if (ContactEmail.TryCreate(rawInput, out var email, out PrimitiveError error))
        {
            return (true, $"Accepted: {email.Value}");
        }

        var (code, message) = error;
        return (false, $"Rejected [{code}]: {message}");
    }
}
```

### Explanation
`TryCreate` accepts `null` safely without throwing `ArgumentNullException`, runs the full normalization and validation pipeline, and returns `PrimitiveError.None` (`IsError == false`) on success or a descriptive `PrimitiveError` without allocating exceptions on the heap.

### Best Practices
- Always prefer `TryCreate` / `TryParse` at untrusted system borders (HTTP controllers, message consumers, file parsers) and reserve `Create` for domain invariants that must fail fast.
- Deconstruct `PrimitiveError` (`var (code, message) = error;`) when mapping validation failures to ProblemDetails or `EricksonLopez.Result.Error`.

### Common Pitfalls
- Calling `Create(null!)` expecting a `false` return — `Create` throws `ArgumentNullException` on `null` input.

---

## Recipe 4: Cross-Property Composite `[ValueObject]` and Reference `ValueObject` Equality

### Problem
Single-field primitives cannot enforce invariants spanning two or more fields (such as a currency code paired with a settlement label), and C# `record class` types with collection properties compare references instead of sequence contents.

### Solution
Use `[ValueObject]` on a `readonly partial record struct` with `static partial void Validate(ref T value, ref PrimitiveError error)` for multi-property structs, or inherit from `ValueObject` and use `SequenceEqual` / `SequenceHashCode` for reference classes holding collections.

### Complete Code
```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace Cookbook.CompositeValues;

[ValueObject]
public readonly partial record struct MoneyLine
{
    public required string Label { get; init; }
    public required string Currency { get; init; }

    static partial void Validate(ref MoneyLine value, ref PrimitiveError error)
    {
        if (string.IsNullOrWhiteSpace(value.Label))
        {
            error = PrimitiveError.Create("MONEYLINE_LABEL", "Label cannot be empty.");
        }
        else if (string.IsNullOrWhiteSpace(value.Currency) || value.Currency.Trim().Length != 3)
        {
            error = PrimitiveError.Create("MONEYLINE_CURRENCY", "Currency must be a 3-letter ISO code.");
        }
    }
}

public sealed record class TagBundle : ValueObject
{
    public IReadOnlyList<string> Tags { get; }

    public TagBundle(IReadOnlyList<string> tags)
        => Tags = tags ?? throw new ArgumentNullException(nameof(tags));

    public bool Equals(TagBundle? other)
        => other is not null && SequenceEqual(Tags, other.Tags);

    public override int GetHashCode()
        => SequenceHashCode(Tags);
}
```

### Explanation
`ValueObjectGenerator` generates `Create(...)`, `TryCreate(...)`, and a re-validating copy constructor `public MoneyLine(MoneyLine original)` so C# `with` expressions cannot produce an invalid composite state. Meanwhile, `TagBundle` derives from `ValueObject` to compare ordered sequences deterministically.

### Best Practices
- Use `required` `init` properties on `[ValueObject]` structs so `DP0008` and `DP0018` analyzer invariants pass cleanly.
- If a `[ValueObject]` uses `DapperValueObjectGenerator` (`[GenerateValueObjectHandler]`), keep nested primitive fields in a separate domain assembly or validate scalar properties inside `Validate` so concurrent source generators see complete type metadata.

### Common Pitfalls
- Omitting `ref` on `Validate(ref MoneyLine value, ref PrimitiveError error)` or marking `ValueObject` properties `set;` instead of `init;` (flagged by `DP0008`).

---

## Recipe 5: Exhaustive Domain State Dispatch with `[SmartEnum<T>]`

### Problem
Standard C# `enum` types allow undefined integer casts (`(OrderStatus)999`), lack behavior attachment, and easily drift out of sync across `switch` statements when new members are added.

### Solution
Declare a `[SmartEnum<T>]` `readonly partial record struct` (`int` or `string`) and dispatch via compiler-generated exhaustive `Match`, `Map`, and `Switch` methods backed by O(1) `FrozenDictionary` lookups.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;

namespace Cookbook.SmartEnums;

[SmartEnum<int>]
public readonly partial record struct OrderStatus
{
    public static readonly OrderStatus Pending = new(1, nameof(Pending));
    public static readonly OrderStatus Confirmed = new(2, nameof(Confirmed));
    public static readonly OrderStatus Shipped = new(3, nameof(Shipped));
}

public static class SmartEnumWorkflow
{
    public static string Describe(string rawStatusName, string orderCode)
    {
        var status = OrderStatus.FromName(rawStatusName, ignoreCase: true);

        string summary = status.Match(
            whenPending: static () => "Awaiting payment",
            whenConfirmed: static () => "Inventory reserved",
            whenShipped: static () => "Dispatched to carrier");

        return status.Map(
            (Code: orderCode, Summary: summary),
            whenPending: static (s, ctx) => $"{ctx.Code}:{s.Name}({s.Value})-{ctx.Summary}",
            whenConfirmed: static (s, ctx) => $"{ctx.Code}:{s.Name}({s.Value})-{ctx.Summary}",
            whenShipped: static (s, ctx) => $"{ctx.Code}:{s.Name}({s.Value})-{ctx.Summary}");
    }
}
```

### Explanation
`SmartEnumGenerator` indexes all `public static readonly` fields into `All`, `FromValue`, `TryFromValue`, `FromName`, and `TryFromName` using `FrozenDictionary`. Whenever a new status field is added, missing delegate parameters in `Match`/`Map`/`Switch` immediately become compile errors.

### Best Practices
- Pass state via the `Map<TState>(TState state, ...)` and `Switch<TState>(...)` overloads with `static` lambdas to guarantee zero closure heap allocations.
- Use `[SmartEnum<string>]` when persisting human-readable invariant codes directly across databases and OpenAPI contracts.

### Common Pitfalls
- Calling `default(OrderStatus).Match(...)` without validating `!status.IsDefault` throws `InvalidOperationException`.

---

## Recipe 6: High-Throughput Batch Collection Materialization (`PrimitiveCollectionExtensions`)

### Problem
Converting incoming arrays, lists, or contiguous `ReadOnlySpan<T>` buffers of raw values into validated domain collections manually introduces boilerplate loops and unnecessary list resizing.

### Solution
Use `ToDomainPrimitiveList` and `ToDomainPrimitiveArray` extension methods from `EricksonLopez.DomainPrimitives.Abstractions`, including the allocation-free `ReadOnlySpan<TValue>` overload and custom projection factory overloads.

### Complete Code
```csharp
using System;
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives;

namespace Cookbook.Collections;

[Email]
public readonly partial record struct MemberEmail;

public static class BatchImporter
{
    public static (List<MemberEmail> List, MemberEmail[] Array, MemberEmail[] SpanArray) ImportBatch()
    {
        string[] rawEmails = ["alice@example.com", "bob@example.com"];

        List<MemberEmail> emailList = rawEmails.ToDomainPrimitiveList<MemberEmail, string>();
        MemberEmail[] customArray = rawEmails.ToDomainPrimitiveArray(static s => MemberEmail.Create(s));
        MemberEmail[] spanArray = ((ReadOnlySpan<string>)rawEmails).ToDomainPrimitiveArray<MemberEmail, string>();

        return (emailList, customArray, spanArray);
    }
}
```

### Explanation
`ToDomainPrimitiveArray(this ReadOnlySpan<TValue>)` pre-allocates the exact target array without creating an `IEnumerator<TValue>`, while `ToDomainPrimitiveList` and `ToDomainPrimitiveArray` wrap invalid element creation errors into an `ArgumentException` detailing the failing item index.

### Best Practices
- Pass `ReadOnlySpan<TValue>` when slicing arrays or pooled buffers in ingestion pipelines.
- Supply an explicit `Func<TValue, TPrimitive>` factory when extra context or custom normalization must wrap standard creation.

### Common Pitfalls
- Catching `DomainPrimitiveValidationException` directly around `ToDomainPrimitiveList` — the collection extension throws `ArgumentException` with the validation exception as its `InnerException`.

---

## Recipe 7: Custom Normalization Pipelines (`INormalizer<T>` and `[Normalize<T>]`)

### Problem
Domain codes (such as SKUs, bank account numbers, or license plates) frequently require custom character stripping or canonical formatting before length or pattern checks execute.

### Solution
Implement `INormalizer<T>` (`static abstract T Normalize(T value)`) and attach `[Normalize<TNormalizer>]` alongside `[StringPrimitive]`.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;

namespace Cookbook.Normalization;

public sealed class SkuNormalizer : INormalizer<string>
{
    public static string Normalize(string value)
        => value?.Replace(" ", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant() ?? string.Empty;
}

[StringPrimitive]
[Normalize<SkuNormalizer>]
[ExactLength(8, ErrorCode = "SKU_LEN", ErrorMessage = "Normalized SKU must be 8 characters.")]
public readonly partial record struct NormalizedSku;

public static class NormalizationDemo
{
    public static NormalizedSku ParseDirtySku(string input)
        => NormalizedSku.Create(input); // e.g., " prd 1001 " -> "PRD10001"
}
```

### Explanation
The generated `TryCreate` method runs `INormalizer<T>.Normalize` first (after null and DoS cap checks), then applies built-in `[Trim]` / `[UpperCase]` and Unicode NFC normalization, before executing constraint rules.

### Best Practices
- Keep `INormalizer<T>.Normalize` pure, deterministic, and culture-invariant (`ToUpperInvariant()`, `StringComparison.Ordinal`).

### Common Pitfalls
- Writing `public string Normalize(string value)` as an instance method — `INormalizer<T>` defines a C# `static abstract` member requiring `public static string Normalize(string value)`.

---

## Recipe 8: Custom Algorithmic Validation (`ICustomValidator<T>` & `[CustomValidator<T>]`)

### Problem
Regular expressions cannot enforce algorithmic domain invariants such as check digits (Luhn/Mod-97), cross-field prefixes, or dynamic checksum rules.

### Solution
Implement `ICustomValidator<T>` (`static abstract PrimitiveError Validate(T value)`) and attach `[CustomValidator<TValidator>]`.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace Cookbook.CustomValidation;

public sealed class SkuValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith("PRD-", StringComparison.Ordinal))
        {
            return PrimitiveError.Create("SKU_PREFIX", "SKU must start with 'PRD-'.");
        }

        return PrimitiveError.None;
    }
}

[StringPrimitive]
[Trim]
[UpperCase]
[CustomValidator<SkuValidator>]
public readonly partial record struct ProductSku;
```

### Explanation
`ICustomValidator<T>.Validate` runs after built-in normalization and constraint guards pass, returning `PrimitiveError.None` for valid values or a structured `PrimitiveError` for failure.

### Best Practices
- Never allocate or throw exceptions inside `ICustomValidator<T>.Validate`; return `PrimitiveError.Create(...)` so both `TryCreate` and `Create` share the same rule path cleanly.

### Common Pitfalls
- Forgetting `static` on `public static PrimitiveError Validate(string value)`, or assuming `Validate` runs before normalization (`INormalizer` and `[UpperCase]` always run first).

---

## Recipe 9: Zero-Allocation UTF-8 & `Span<char>` Parsing (`ISpanParsable` & `IUtf8SpanParsable`)

### Problem
Parsing incoming HTTP headers, network frames, or telemetry lines by allocating intermediate `string` instances increases Gen 0 GC pressure under high throughput.

### Solution
Invoke `TryParse(ReadOnlySpan<char>, IFormatProvider?, out T)` or `TryParse(ReadOnlySpan<byte>, IFormatProvider?, out T)` directly on generated primitives, and format via `TryFormat`.

### Complete Code
```csharp
using System;
using System.Globalization;
using System.Text;
using EricksonLopez.DomainPrimitives;

namespace Cookbook.ZeroAllocParsing;

[CurrencyCode]
public readonly partial record struct CurrencyCode;

public static class SpanPipeline
{
    public static bool TryEchoUtf8Currency(ReadOnlySpan<byte> utf8Bytes, Span<char> outputBuffer, out int charsWritten)
    {
        charsWritten = 0;
        if (!CurrencyCode.TryParse(utf8Bytes, CultureInfo.InvariantCulture, out var currency))
        {
            return false;
        }

        return currency.TryFormat(outputBuffer, out charsWritten, ReadOnlySpan<char>.Empty, CultureInfo.InvariantCulture);
    }
}
```

### Explanation
Generated primitives implement `IParsable<TSelf>`, `ISpanParsable<TSelf>`, `IUtf8SpanParsable<TSelf>`, `IFormattable`, `ISpanFormattable`, and `IUtf8SpanFormattable`, using stack-allocated or pooled UTF-8 decoding with `ArrayPool<char>.Shared` (`clearArray: true`) when spans exceed stack buffer thresholds.

### Best Practices
- Combine `IUtf8SpanParsable<T>` with ASP.NET Core Minimal APIs or `PipeReader` network parsers to eliminate temporary string allocations completely.

### Common Pitfalls
- Calling `Parse(span, CultureInfo.InvariantCulture)` on untrusted external bytes when expecting boolean validation; `Parse` throws `FormatException` (`SEC-005` redacted), whereas `TryParse` returns `false`.

---

## Recipe 10: Compile-Time EF Core Conventions (`ConfigureDomainPrimitives`)

### Problem
Manually registering `HasConversion(...)` and `ValueComparer<T>` for dozens of domain primitives inside `OnModelCreating` is tedious, error-prone, and relies on reflection if automated naively.

### Solution
Reference `EricksonLopez.DomainPrimitives.EFCore` (which bundles `EFCore.SourceGenerators`) and call `configurationBuilder.ConfigureDomainPrimitives()` inside `DbContext.ConfigureConventions`.

### Complete Code
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using Microsoft.EntityFrameworkCore;

namespace Cookbook.EntityFrameworkCore;

[StrongId<Guid>]
public readonly partial record struct InvoiceId;

[Email(MaxLength = 254)]
public readonly partial record struct BillingEmail;

public sealed class InvoiceRecord
{
    public InvoiceId Id { get; set; }
    public BillingEmail Email { get; set; }
}

public sealed class BillingDbContext : DbContext
{
    public DbSet<InvoiceRecord> Invoices => Set<InvoiceRecord>();

    public BillingDbContext(DbContextOptions<BillingDbContext> options) : base(options) { }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureDomainPrimitives();
    }
}
```

### Explanation
`EFCoreValueConverterGenerator` discovers all domain primitives in the compilation and emits sealed `{Type}ValueConverter`, `{Type}ValueComparer`, and `DomainPrimitivesEFCoreExtensions.ConfigureDomainPrimitives(this ModelConfigurationBuilder)`, automatically applying column `MaxLength` and decimal `Precision`/`Scale` from primitive attributes.

### Best Practices
- Keep `ConfigureDomainPrimitives()` in `ConfigureConventions` rather than per-entity `HasConversion` loops so new primitives are wired automatically at compile time.

### Common Pitfalls
- Expecting `ConfigureDomainPrimitives()` to discover primitives from referenced external assemblies without calling their respective generated extension or registering external types explicitly.

---

## Recipe 11: Reflection-Free Dapper Persistence (`RegisterAll` & `[GenerateValueObjectHandler]`)

### Problem
Dapper requires explicit `SqlMapper.TypeHandler<T>` registrations for non-primitive structs and boilerplate mapping code when binding or reading composite value objects.

### Solution
Reference `EricksonLopez.DomainPrimitives.Dapper` and `Dapper.SourceGenerators`, invoke `DapperDomainPrimitivesRegistration.RegisterAll()` once at startup, and annotate composite structs with `[GenerateValueObjectHandler]`.

### Complete Code
```csharp
using System;
using System.Data;
using Dapper;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Dapper.Generated;
using EricksonLopez.DomainPrimitives.Validation;

namespace Cookbook.DapperPersistence;

[StrongId<Guid>]
public readonly partial record struct LedgerId;

[ValueObject]
[GenerateValueObjectHandler]
public readonly partial record struct SettlementLine
{
    public required string Description { get; init; }
    public required string Currency { get; init; }

    static partial void Validate(ref SettlementLine value, ref PrimitiveError error)
    {
        if (string.IsNullOrWhiteSpace(value.Description))
        {
            error = PrimitiveError.Create("LINE_DESC", "Description is required.");
        }
    }
}

public static class DapperSetup
{
    public static void InitializeAndBind(LedgerId id, SettlementLine line)
    {
        DapperDomainPrimitivesRegistration.RegisterAll();

        var parameters = new DynamicParameters();
        parameters.Add("Id", id);
        line.AddParameters(parameters, prefix: "Line");
    }
}
```

### Explanation
`DapperTypeHandlerGenerator` emits a sealed `SqlMapper.TypeHandler<T>` per discovered primitive plus `DapperDomainPrimitivesRegistration.RegisterAll()`. `DapperValueObjectGenerator` emits `{Type}DapperExtensions.AddParameters(...)` and `Parse{Type}(IDataRecord)` (plus `ParseValueObject` when exactly one `[ValueObject]` exists).

### Best Practices
- Call `DapperDomainPrimitivesRegistration.RegisterAll()` once in application startup / module initialization; the generated implementation is thread-safe and idempotent.
- Subclass `DomainPrimitiveTypeHandler<TPrimitive, TValue>` directly only when mapping primitives defined in a third-party assembly where source generation did not run.

### Common Pitfalls
- Returning `DBNull` into a non-nullable domain primitive column — `DomainPrimitiveTypeHandler<TPrimitive, TValue>` throws `DomainPrimitiveValidationException` and generated handlers throw `DataException` on unexpected `DBNull`.

---

## Recipe 12: ASP.NET Core Model Binding, `IsDefault` Guard Filter & `:guid` Route Fix

### Problem
Invalid route parameters on `/:guid` routes return `404 Not Found` instead of `400 Bad Request`, and omitted non-nullable `readonly record struct` primitives on JSON DTOs default silently to `default(T)` (`IsDefault == true`).

### Solution
Wire `AddDomainPrimitivesModelBinding()` (plus `AddGeneratedDomainPrimitivesModelBinding()` when using `AspNetCore.SourceGenerators`) to install `DomainPrimitiveFallbackModelBinderProvider`, `DefaultDomainPrimitiveActionFilter`, and `RemoveGuidRouteConstraintConvention`.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.AspNetCore;
using EricksonLopez.DomainPrimitives.AspNetCore.Generated;
using Microsoft.Extensions.DependencyInjection;

namespace Cookbook.AspNetCoreSetup;

[StrongId<Guid>]
public readonly partial record struct AccountId;

public static class ApiRegistration
{
    public static void ConfigureServices(IServiceCollection services)
    {
        services
            .AddControllers()
            .AddDomainPrimitivesModelBinding();

        services.AddGeneratedDomainPrimitivesModelBinding();
    }
}
```

### Explanation
`AddDomainPrimitivesModelBinding()` configures `MvcOptions` with `RemoveGuidRouteConstraints()` (converting malformed route GUIDs into `400 Bad Request` model state failures), registers `DefaultDomainPrimitiveActionFilter` (`Order = -2100`) to reject any non-nullable argument where `IsDefault == true`, and installs model binders.

### Best Practices
- Attach `[DefaultDomainPrimitiveActionFilter]` / `DefaultDomainPrimitiveActionFilter` to Minimal API route groups via `.AddEndpointFilter<DefaultDomainPrimitiveActionFilter>()` as well as MVC controllers.

### Common Pitfalls
- Defining two sibling controller routes `{id:guid}` and `{id}` that differ only by `:guid`; `RemoveGuidRouteConstraintConvention` safely skips stripping `:guid` when removal would cause route ambiguity.

---

## Recipe 13: Native AOT JSON Serialization (`JsonSerializerContext`) & OpenAPI Schemas

### Problem
Reflection-based `System.Text.Json` serialization breaks under `<PublishAot>true</PublishAot>`, and Swagger/OpenAPI generators treat value-type primitive structs as complex `{ "value": ... }` objects instead of scalar schemas.

### Solution
Register generated primitives inside a `[JsonSerializable]` `JsonSerializerContext`, and attach `DomainPrimitivesSchemaFilter` (Swashbuckle) or `DomainPrimitivesOpenApiSchemaTransformer` (`Microsoft.AspNetCore.OpenApi`).

### Complete Code
```csharp
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.OpenApi.Generated;
using Microsoft.Extensions.DependencyInjection;

namespace Cookbook.AotAndOpenApi;

[StrongId<Guid>]
public readonly partial record struct TenantId;

[Email(MaxLength = 254)]
public readonly partial record struct TenantEmail;

public sealed record CreateTenantRequest(TenantId Id, TenantEmail Email);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CreateTenantRequest))]
[JsonSerializable(typeof(TenantId))]
[JsonSerializable(typeof(TenantEmail))]
public partial class AppJsonContext : JsonSerializerContext;

public static class AotOpenApiDemo
{
    public static string SerializeRequest(CreateTenantRequest request)
        => JsonSerializer.Serialize(request, AppJsonContext.Default.CreateTenantRequest);

    public static void ConfigureSwagger(IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SchemaFilter<DomainPrimitivesSchemaFilter>();
        });
    }
}
```

### Explanation
Each generated primitive includes a nested sealed `JsonConverter<T>` registered via `[JsonConverter(typeof(...))]`, so `AppJsonContext` emits 100% reflection-free serialization code for Native AOT. `DomainPrimitivesSchemaFilter` maps `TenantId` to `string` (`format: uuid`) and `TenantEmail` to `string` (`format: email`, `maxLength: 254`).

### Best Practices
- Call `DomainPrimitivesJsonRegistration.RegisterAll(options)` if serializing convention-discovered external ID types that use `Dapper.SourceGenerators` STJ support.

### Common Pitfalls
- Calling `JsonSerializer.Serialize(request)` without passing `AppJsonContext.Default.CreateTenantRequest` (or configuring `TypeInfoResolver`) fails under `<PublishAot>true</PublishAot>`.

---

## Recipe 14: Deterministic Temporal Logic (`TimeProvider`) & Persistence Hydration (`Reconstitute`)

### Problem
Unit testing `[BirthDate]`, `[ExpirationDate]`, or `[DatePrimitive(PastOnly = true)]` against `DateTimeOffset.UtcNow` causes flaky tests, while loading historical expired records from persistence fails if routed through wall-clock validation.

### Solution
Inject `TimeProvider` into `Create(value, timeProvider)` / `TryCreate(value, timeProvider, out result, out error)` for domain boundaries, and call `Reconstitute(value)` when hydrating trusted persistence rows.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;

namespace Cookbook.Temporal;

[DatePrimitive(Kind = DatePrimitiveKind.DateOnly, PastOnly = true)]
public readonly partial record struct HistoricalAuditDate;

[ExpirationDate]
public readonly partial record struct ContractExpirationDate;

public sealed class FixedTimeProvider(DateTimeOffset fixedUtcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => fixedUtcNow;
}

public static class TemporalUsage
{
    public static (HistoricalAuditDate Past, ContractExpirationDate LegacyExpired) RunWithFakeClock()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 0, 0, 0, TimeSpan.Zero));
        var auditDate = HistoricalAuditDate.Create(new DateOnly(2026, 6, 10), clock);

        // Historical row from 2020 would fail wall-clock ExpirationDate.Create, so hydrate with Reconstitute:
        var legacyExpired = ContractExpirationDate.Reconstitute(new DateOnly(2020, 12, 31));
        return (auditDate, legacyExpired);
    }
}
```

### Explanation
`DatePrimitiveGenerator` emits `TimeProvider`-aware overloads whenever a primitive enables `PastOnly`, `FutureOnly`, `[BirthDate]`, or `[ExpirationDate]`. `Reconstitute(T)` bypasses relative wall-clock checks while keeping structural type safety (`IsDefault == false`).

### Best Practices
- Never call `Reconstitute` on untrusted HTTP or external message inputs; reserve it strictly for trusted database/snapshot hydration.

### Common Pitfalls
- Passing `DateTime` with `DateTimeKind.Unspecified` expecting local time semantics — `[DatePrimitive(Kind = DatePrimitiveKind.DateTime)]` treats `Unspecified` as UTC (`SpecifyKind(..., DateTimeKind.Utc)`).

---

## Recipe 15: Deterministic Amortization Schedules (`AmortizationScheduleCalculator`)

### Problem
Splitting SaaS subscriptions, prepaid expenses, or loan principals across months or partial day boundaries frequently accumulates rounding drift where the sum of period slices differs from the original principal by several cents.

### Solution
Use `AmortizationScheduleCalculator.TryCalculate`, `TryCalculateLinear`, or `TryCalculateProportional` from `EricksonLopez.DomainPrimitives.Financial`, which guarantee exact penny reconciliation on the final slice.

### Complete Code
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using EricksonLopez.DomainPrimitives.Financial;
using EricksonLopez.DomainPrimitives.Validation;

namespace Cookbook.FinancialSchedules;

public static class ScheduleService
{
    public static IReadOnlyList<AmortizationSlice> BuildQuarterlyAccrual(decimal principal, DateOnly start, DateOnly end)
    {
        if (!AmortizationScheduleCalculator.TryCalculate(
                principal,
                start,
                end,
                AmortizationMode.Proportional,
                out IReadOnlyList<AmortizationSlice> slices,
                out PrimitiveError error,
                decimals: 2))
        {
            throw new InvalidOperationException($"Schedule rejected [{error.Code}]: {error.Message}");
        }

        decimal reconciledTotal = slices.Sum(static s => s.Amount);
        Console.WriteLine($"Slices={slices.Count}, Principal={principal}, Reconciled={reconciledTotal}");
        return slices;
    }
}
```

### Explanation
Both `AmortizationMode.Linear` (equal periods) and `AmortizationMode.Proportional` (exact day-count ratio per calendar month) compute rounded `AmortizationSlice` records (`PeriodNumber`, `Amount`, `AccumulatedAmount`, `RemainingAmount`) and assign any rounding residual to the final period so `RemainingAmount == 0m`.

### Best Practices
- Validate user-entered principals using `TryCalculate*` before committing ledger entries so invalid bounds (`principal <= 0`, `months > 1200`, `endDate <= startDate`) return structured `PrimitiveError` codes without exceptions.

### Common Pitfalls
- Computing `principal / months` manually across billing cycles instead of relying on `AmortizationScheduleCalculator` final-period reconciliation.

---

## Recipe 16: Production Telemetry & Zero-Cost Validation Diagnostics (`DomainPrimitivesMetrics`)

### Problem
Monitoring validation rejection spikes (e.g., broken client integrations sending invalid emails or IDs) without injecting `ILogger` into lightweight `readonly record struct` methods requires decoupled, zero-allocation instrumentation.

### Solution
Invoke `DomainPrimitivesMetrics.TryCreateWithTelemetry<TPrimitive, TValue>` or `CreateWithTelemetry<TPrimitive, TValue>`, observe OpenTelemetry counters on `DomainPrimitivesDiagnostics.Meter`, and subscribe to `DomainPrimitiveEventSource.OnValidationFailed` when lightweight callbacks are needed.

### Complete Code
```csharp
using System;
using System.Diagnostics;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Diagnostics;
using EricksonLopez.DomainPrimitives.Validation;

namespace Cookbook.Observability;

[Email]
public readonly partial record struct CustomerContact;

public static class TelemetryRunner
{
    public static void ExecuteWithObservability(string rawEmail)
    {
        using var listener = new ActivityListener();
        EventHandler<ValidationFailureEventArgs> handler = (_, args) =>
            Console.WriteLine($"Event: {args.PrimitiveName} -> {args.ErrorType}: {args.ErrorMessage}");

        DomainPrimitiveEventSource.OnValidationFailed += handler;
        try
        {
            DomainPrimitivesMetrics.IsEnabled = true;
            bool ok = DomainPrimitivesMetrics.TryCreateWithTelemetry<CustomerContact, string>(
                rawEmail,
                out var email,
                out PrimitiveError error);

            Console.WriteLine($"MetricsEnabled={DomainPrimitivesMetrics.IsEnabled}, Success={ok}, Email={email}, Error={error.Code}");
        }
        finally
        {
            DomainPrimitiveEventSource.ClearSubscribers();
        }
    }
}
```

### Explanation
`DomainPrimitivesMetrics` emits OpenTelemetry `Counter<long>` instruments (`domain_primitive.creation`, `domain_primitive.validation.success`, `domain_primitive.validation.failure`) under `DomainPrimitivesMetrics.MeterName`, while `DomainPrimitivesDiagnostics` forwards payloads to subscribed `DiagnosticListener` consumers only when enabled.

### Best Practices
- Call `DomainPrimitiveEventSource.ClearSubscribers()` in test teardown and host shutdown hooks to prevent static delegate memory retention leaks.

### Common Pitfalls
- Forgetting to unsubscribe handlers attached to `DomainPrimitiveEventSource.OnValidationFailed` in long-running processes or test fixtures.

---

## Recipe 17: Fluent Testing, Dirty-Data Reconstruction & Snapshot Verification (`Testing`)

### Problem
Unit tests verifying domain primitive boundaries often duplicate try-catch assertions, hand-craft invalid test strings, and fail to simulate corrupted legacy database values.

### Solution
Use `EricksonLopez.DomainPrimitives.Testing` (`DomainPrimitiveTestBuilder`, `DomainPrimitiveAssertionsExtensions`, `DomainPrimitiveFakeFactory`, `DomainPrimitiveScenarios`, and `DomainPrimitiveVerifyExtensions.Initialize()`).

### Complete Code
```csharp
using System;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Testing;

namespace Cookbook.TestingHelpers;

[Email]
public readonly partial record struct UserEmail;

public static class TestingExamples
{
    public static void VerifyDomainPrimitiveContracts()
    {
        DomainPrimitiveVerifyExtensions.Initialize();

        var built = DomainPrimitiveTestBuilder
            .For<UserEmail, string>()
            .WithValue("  Alice@Example.com  ")
            .Must(static raw => raw.Contains("@example.com", StringComparison.OrdinalIgnoreCase), "DOMAIN_REQ", "Must use example.com.")
            .BuildOrThrow();

        ((object)built).Should().HavePrimitiveValue<UserEmail, string>("alice@example.com");

        // Assert creation failures cleanly using AwesomeAssertions helpers
        DomainPrimitiveAssertionsExtensions.ShouldFailCreationWith<UserEmail, string>("invalid-email", "FORMAT");

        // Test helper datasets for xUnit [Theory]
        int validCount = DomainPrimitiveFakeFactory.Strings.ValidEmails.Count;
        int scenarioCount = Enumerable.Count(DomainPrimitiveScenarios.ValidEmailInputs);
        Console.WriteLine($"Built-in valid email samples={validCount}, Scenarios={scenarioCount}");
    }
}
```

### Explanation
`DomainPrimitiveTestBuilder.For<TPrimitive, TValue>` chains `WithValue`, custom predicate `Must(...)`, and `BuildOrThrow` / `Build`, while `CreateUnvalidated<TPrimitive, TValue>` constructs instances for legacy dirty-data testing without running production validators.

### Best Practices
- Never reference `EricksonLopez.DomainPrimitives.Testing` in production application assemblies; restrict it to `tests/` projects.
- Call `DomainPrimitiveVerifyExtensions.Initialize()` once in a `[ModuleInitializer]` when using Verify snapshot tests.

### Common Pitfalls
- Using `CreateUnvalidated<TPrimitive, TValue>` in production hydration paths — `CreateUnvalidated` uses test-oriented unvalidated boxing/rehydration and is intended strictly for test harnesses.

---

## Recipe 18: Migrating Legacy `Newtonsoft.Json` Hosts (`NewtonsoftJson`)

### Problem
Existing .NET services still dependent on `Newtonsoft.Json` cannot migrate overnight to `System.Text.Json`, yet still require strong domain primitive serialization and null-safety invariants.

### Solution
Reference `EricksonLopez.DomainPrimitives.NewtonsoftJson` and register `settings.AddDomainPrimitives()` or `DomainPrimitivesContractResolver`.

### Complete Code
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.NewtonsoftJson;
using Newtonsoft.Json;

namespace Cookbook.LegacyJson;

[StrongId<Guid>]
public readonly partial record struct LegacyOrderId;

public static class NewtonsoftBridge
{
    public static LegacyOrderId RoundTrip(LegacyOrderId id)
    {
        var settings = new JsonSerializerSettings().AddDomainPrimitives();
        settings.ContractResolver = new DomainPrimitivesContractResolver();

        string json = JsonConvert.SerializeObject(id, settings);
        return JsonConvert.DeserializeObject<LegacyOrderId>(json, settings);
    }
}
```

### Explanation
`AddDomainPrimitives()` registers `DomainPrimitiveUniversalNewtonsoftJsonConverter`, which serializes primitives as scalar tokens and rejects `null` tokens for non-nullable value-type primitives by throwing `JsonSerializationException`.

### Best Practices
- Treat `EricksonLopez.DomainPrimitives.NewtonsoftJson` strictly as a migration bridge; methods are annotated `[RequiresDynamicCode]` and are intentionally incompatible with Native AOT (`<PublishAot>true</PublishAot>`).

### Common Pitfalls
- Enabling `<PublishAot>true</PublishAot>` in an assembly using `AddDomainPrimitives()` from `NewtonsoftJson` — migrate to `System.Text.Json` `JsonSerializerContext` (Recipe 13) for AOT deployment.
