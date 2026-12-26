# API Reference — `EricksonLopez.DomainPrimitives`

Authoritative Microsoft Learn-style specification for the public contracts in [`docs/showcase/api-inventory.md`](showcase/api-inventory.md). All members compile under **.NET 10 LTS** (`net10.0`, C# 14) with `<ImplicitUsings>disable</ImplicitUsings>`.

---

## `EricksonLopez.DomainPrimitives.IDomainPrimitive<TSelf, TValue>.Create`

### 1. Signature
```csharp
static abstract TSelf Create(TValue value);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `TValue` | Raw scalar backing value to normalize and validate. | For string-backed primitives, `null` raises `ArgumentNullException`. | Required |

### 3. Returns
`TSelf` — An immutable `readonly partial record struct` instance guaranteed to satisfy all configured normalization, range, regex, and custom validation rules (`IsDefault == false`).

### 4. Exceptions & Failure Contracts
- `ArgumentNullException` when `value` is `null` on reference-backed primitives.
- `DomainPrimitiveValidationException` (a `System.ArgumentException` subclass carrying `.Error` of type `PrimitiveError`), or the custom exception configured via `[assembly: DomainPrimitivesDefaults(ExceptionType = ...)]`, when any domain invariant fails.
- No `PrimitiveError` return path; use `TryCreate` for non-throwing validation.

### 5. Remarks
- Generated at compile time by `Generators` (`StringPrimitiveGenerator`, `NumericPrimitiveGenerator`, `DatePrimitiveGenerator`, `StrongIdGenerator`).
- Thread-safe, stateless, and 100% Native AOT compatible with zero runtime reflection.
- For `[DatePrimitive]` types with relative clock constraints (`PastOnly`, `FutureOnly`, `[BirthDate]`, `[ExpirationDate]`), an additional overload `Create(TValue value, TimeProvider? timeProvider)` is emitted.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives;

CustomerEmail email = CustomerEmail.Create("  Alice@Example.com ");
// email.Value == "alice@example.com", email.IsDefault == false

[Email(MaxLength = 254)]
public readonly partial record struct CustomerEmail;
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

var clock = new FixedClock(new DateTimeOffset(2026, 6, 15, 0, 0, 0, TimeSpan.Zero));
AuditDate auditDate = AuditDate.Create(new DateOnly(2026, 6, 10), clock);

public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

[DatePrimitive(Kind = DatePrimitiveKind.DateOnly, PastOnly = true)]
public readonly partial record struct AuditDate;
```

### 8. Best Practices
- Call `Create` inside domain factories, aggregate constructors, and internal service boundaries where invalid values represent programmer or contract breaches.
- Pair with `[assembly: DomainPrimitivesDefaults(...)]` when customizing organization-wide validation exceptions.

### 9. Performance Profile
- Stack-allocated return struct (`O(1)` time for numeric/GUID primitives; `O(n)` bounded by `4096` chars for strings using `stackalloc char[256]` or `ArrayPool<char>.Shared` with `clearArray: true`).

### 10. Common Errors
- Passing `null` to `Create(string)` expecting `DomainPrimitiveValidationException` — `null` raises `ArgumentNullException` immediately.
- Failing to catch `DomainPrimitiveValidationException` on untrusted HTTP boundaries; use `TryCreate` at external perimeters.

### 11. When to Use
- Trusted domain core constructors, aggregate state transitions, and unit test setup where invalid values must fail immediately.

### 12. When NOT to Use
- Untrusted HTTP API payloads, bulk CSV ingestion, or high-volume message validation where malformed inputs are expected; use `TryCreate` instead.

---

## `EricksonLopez.DomainPrimitives.IDomainPrimitive<TSelf, TValue>.TryCreate`

### 1. Signature
```csharp
static abstract bool TryCreate(TValue? value, out TSelf result, out PrimitiveError error);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `TValue?` | Raw input value to validate. | Null inputs are accepted gracefully without throwing exceptions. | Required |
| `result` | `out TSelf` | Validated primitive on `true`, or `default(TSelf)` (`IsDefault == true`) on `false`. | Reading `.Value` when `IsDefault == true` throws `InvalidOperationException`. | Output (`out`) |
| `error` | `out PrimitiveError` | `PrimitiveError.None` on `true`, or a non-empty `(Code, Message)` failure descriptor on `false`. | Stack-allocated `readonly record struct`; zero heap allocation. | Output (`out`) |

### 3. Returns
`bool` — `true` if normalization and all validation rules passed; otherwise `false`.

### 4. Exceptions & Failure Contracts
- Never throws exceptions for `null` inputs, range violations, regex mismatches, or `ICustomValidator<T>` rejections.
- Outputs structured stack-allocated `PrimitiveError` (`NULL_INPUT`, rule-specific `ErrorCode`, and `ErrorMessage`).

### 5. Remarks
- Primary perimeter parsing contract for railway-oriented error handling and `EricksonLopez.Result` integration.
- When `TryCreate` returns `false`, callers must not access `result.Value` (reading `.Value` on `IsDefault == true` throws `InvalidOperationException`).

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

if (ContactEmail.TryCreate("user@example.com", out var email, out PrimitiveError error))
{
    var accepted = email.Value;
}

[Email]
public readonly partial record struct ContactEmail;
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

[Money("USD", 0, 10000)]
public readonly partial record struct PaymentAmount;

public static class PaymentBinder
{
    public static (bool Ok, string Code, decimal Value) TryBindAmount(decimal raw)
    {
        if (!PaymentAmount.TryCreate(raw, out var amount, out PrimitiveError err))
        {
            var (code, _) = err;
            return (false, code ?? "ERR", 0m);
        }

        return (true, string.Empty, amount.Value);
    }
}
```

### 8. Best Practices
- Always prefer `TryCreate` at REST endpoints, gRPC interceptors, and batch file parsers to avoid exception overhead.
- Deconstruct `PrimitiveError` (`var (code, message) = error;`) when mapping to `ProblemDetails` or `Result.Failure`.

### 9. Performance Profile
- Zero exception allocations on the failure path (`0 B` error overhead because `PrimitiveError` is a `readonly record struct`).

### 10. Common Errors
- Ignoring the boolean return value and reading `result.Value` when `TryCreate` returned `false`, triggering `InvalidOperationException`.

### 11. When to Use
- Application boundaries, API request validators, and loops validating untrusted batches.

### 12. When NOT to Use
- When reading trusted historical rows from a database whose wall-clock rules may have expired; use `Reconstitute` instead.

---

## `EricksonLopez.DomainPrimitives.IGuidStrongId<TSelf>.Create`

### 1. Signature
```csharp
static abstract TSelf Create();
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `None` | — | Parameterless factory generating a fresh RFC 9562 identifier. | Emitted exclusively on `[StrongId<Guid>]` types. | N/A |

### 3. Returns
`TSelf` — A newly generated `Guid`-backed strongly-typed identifier (`UuidVersion.V4` random by default, or `UuidVersion.V7` monotonic Unix-epoch ordered when configured).

### 4. Exceptions & Failure Contracts
- Never throws on normal generation.
- For `[StrongId<Guid>(UuidVersion = UuidVersion.V7)]`, an additional overload `Create(DateTimeOffset timestamp)` validates/generates a V7 UUID for the specified timestamp (`ArgumentOutOfRangeException` if `timestamp` is invalid for `Guid.CreateVersion7`).

### 5. Remarks
- Generated strictly on `[StrongId<Guid>]` types (separate from `IStrongId<TSelf, TValue>` per Interface Segregation Principle, so `int`/`long`/`string` IDs do not expose invalid parameterless auto-generation).
- Note that `Create()` replaces any legacy `New()` naming pattern.

### 6. Basic Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;

CustomerId id = CustomerId.Create();

[StrongId<Guid>]
public readonly partial record struct CustomerId;
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;

var t1 = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
var t2 = t1.AddMilliseconds(50);
EventStreamId first = EventStreamId.Create(t1);
EventStreamId second = EventStreamId.Create(t2);
bool monotonic = first.Value.CompareTo(second.Value) < 0;

[StrongId<Guid>(UuidVersion = UuidVersion.V7)]
public readonly partial record struct EventStreamId;
```

### 8. Best Practices
- Use `UuidVersion = UuidVersion.V7` for database primary keys inserted into clustered B-Tree indexes.
- Reference `TId.Empty` rather than `default(TId)` when representing an explicitly empty identifier (`DP0007`).

### 9. Performance Profile
- `O(1)` lock-free execution delegating directly to `Guid.NewGuid()` (`V4`) or `Guid.CreateVersion7()` (`V7`).

### 10. Common Errors
- Attempting to call `CustomerId.New()` — the generated factory method is named `Create()`.
- Expecting `Create()` on `[StrongId<int>]` or `[StrongId<long>]` (numeric IDs require an explicit sequence/DB value via `Create(int)`).

### 11. When to Use
- Generating new aggregate root, entity, or event stream IDs in application commands and handlers.

### 12. When NOT to Use
- Identifiers backed by database auto-increment `int`/`long` sequences or external deterministic codes (`[StrongId<string>]`).

---

## `EricksonLopez.DomainPrimitives.ISpanParsable & IUtf8SpanParsable`

### 1. Signature
```csharp
static TSelf Parse(ReadOnlySpan<char> s, IFormatProvider? provider);
static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TSelf result);
static TSelf Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider);
static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out TSelf result);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `s` / `utf8Text` | `ReadOnlySpan<char>` / `ReadOnlySpan<byte>` | Contiguous UTF-16 character span or UTF-8 byte sequence to parse. | Must satisfy all normalization and validation invariants of `TSelf`. | Required |
| `provider` | `IFormatProvider?` | Culture formatting provider. | Pass `CultureInfo.InvariantCulture` for deterministic parsing. | `null` |
| `result` | `out TSelf` | Validated primitive on `true`, or `default(TSelf)` on `false`. | Only populated with a valid instance when `TryParse` returns `true`. | Output (`out`) |

### 3. Returns
`TSelf` (for `Parse`) or `bool` (for `TryParse`).

### 4. Exceptions & Failure Contracts
- `Parse(...)` throws `System.FormatException` (per RFC-0003) on invalid syntax or domain rule failure, never echoing raw input values (`SEC-005`).
- `TryParse(...)` never throws and returns `false` on malformed or out-of-range spans.

### 5. Remarks
- Emitted on generated primitives alongside `IFormattable`, `ISpanFormattable`, and `IUtf8SpanFormattable` for direct interop with .NET 10 Minimal APIs, `System.Text.Json`, and span-based parsers.

### 6. Basic Example
```csharp
using System;
using System.Globalization;
using EricksonLopez.DomainPrimitives;

ReadOnlySpan<char> span = "usd".AsSpan();
bool parsed = CurrencyCode.TryParse(span, CultureInfo.InvariantCulture, out var code);

[CurrencyCode]
public readonly partial record struct CurrencyCode;
```

### 7. Advanced Example
```csharp
using System;
using System.Globalization;
using EricksonLopez.DomainPrimitives;

ReadOnlySpan<byte> utf8 = "11111111-1111-1111-1111-111111111111"u8;
OrderId id = OrderId.Parse(utf8, CultureInfo.InvariantCulture);

Span<byte> outUtf8 = stackalloc byte[36];
bool formatted = id.TryFormat(outUtf8, out int bytesWritten, ReadOnlySpan<char>.Empty, CultureInfo.InvariantCulture);

[StrongId<Guid>]
public readonly partial record struct OrderId;
```

### 8. Best Practices
- Pass `CultureInfo.InvariantCulture` consistently across numeric, decimal, and date primitives to prevent server locale drift.

### 9. Performance Profile
- `0 B` managed heap allocations for UTF-8 and span operations on `Guid`, numeric, and date primitives; stack/pooled char buffers (`ArrayPool<char>.Shared`) for UTF-8 string decoding.

### 10. Common Errors
- Relying on `Parse` catching `DomainPrimitiveValidationException` — BCL `IParsable.Parse` strictly throws `FormatException`.

### 11. When to Use
- Zero-allocation network protocols, `PipeReader` streams, Minimal APIs, and `Span<T>` transformation pipelines.

### 12. When NOT to Use
- When callers require the structured `PrimitiveError` `(Code, Message)` payload on failure; use `TryCreate` instead.

---

## `EricksonLopez.DomainPrimitives.PrimitiveCollectionExtensions`

### 1. Signature
```csharp
public static List<TPrimitive> ToDomainPrimitiveList<TPrimitive, TValue>(
    this IEnumerable<TValue> values)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

public static List<TPrimitive> ToDomainPrimitiveList<TPrimitive, TValue>(
    this IEnumerable<TValue> values,
    Func<TValue, TPrimitive> factory);

public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
    this IEnumerable<TValue> values)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
    this IEnumerable<TValue> values,
    Func<TValue, TPrimitive> factory);

public static TPrimitive[] ToDomainPrimitiveArray<TPrimitive, TValue>(
    this ReadOnlySpan<TValue> values)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `values` | `IEnumerable<TValue>` / `ReadOnlySpan<TValue>` | Sequence or span of raw backing values. | Must be non-null (`ArgumentNullException`); every item must pass validation. | Required |
| `factory` | `Func<TValue, TPrimitive>` | Custom projection delegate used to convert each item. | Must be non-null (`ArgumentNullException`) on custom-factory overloads. | Required (`factory` overloads) |

### 3. Returns
`List<TPrimitive>` or `TPrimitive[]` — Pre-sized validated domain primitive collections.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException` when `values` or `factory` is `null`.
- `ArgumentException` wrapping the underlying validation error when any element fails validation.

### 5. Remarks
- `ToDomainPrimitiveList` returns `List<TPrimitive>` (implementing `IReadOnlyList<TPrimitive>`).
- Uses `TryGetNonEnumeratedCount` to pre-allocate list/array capacity when the underlying collection count is known.

### 6. Basic Example
```csharp
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives;

string[] raw = ["a@example.com", "b@example.com"];
List<MemberEmail> emails = raw.ToDomainPrimitiveList<MemberEmail, string>();

[Email]
public readonly partial record struct MemberEmail;
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;

ReadOnlySpan<string> span = ["usd", "eur"];
CurrencyCode[] arrayFromSpan = span.ToDomainPrimitiveArray<CurrencyCode, string>();
CurrencyCode[] arrayWithFactory = new[] { "usd" }.ToDomainPrimitiveArray(static c => CurrencyCode.Create(c));

[CurrencyCode]
public readonly partial record struct CurrencyCode;
```

### 8. Best Practices
- Prefer the `ReadOnlySpan<TValue>` overload when materializing contiguous arrays to skip `IEnumerator<T>` allocation.

### 9. Performance Profile
- `O(n)` single-pass validation with upfront capacity sizing (`List<T>(count)` / `new T[count]`).

### 10. Common Errors
- Catching only `DomainPrimitiveValidationException` around `ToDomainPrimitiveList` — the method throws `ArgumentException` containing item index context.

### 11. When to Use
- Bulk DTO mapping, seeders, and array/span conversion pipelines where every element must be valid.

### 12. When NOT to Use
- Partial-success batch ingestion where valid items must be kept alongside per-row error reports; iterate and invoke `TryCreate` instead.

---

## `EricksonLopez.DomainPrimitives.ValueObject.SequenceEqual & SequenceHashCode`

### 1. Signature
```csharp
protected static bool SequenceEqual<T>(IEnumerable<T>? left, IEnumerable<T>? right);
protected static int SequenceHashCode<T>(IEnumerable<T>? items);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `left` / `right` | `IEnumerable<T>?` | Sequences to compare in exact element order. | `null == null` evaluates to `true`; never throws on null items. | Required |
| `items` | `IEnumerable<T>?` | Sequence whose ordered elements contribute to the deterministic hash code. | Returns `0` when `items` is `null`. | Required |

### 3. Returns
`bool` for `SequenceEqual`; `int` deterministic hash code for `SequenceHashCode`.

### 4. Exceptions & Failure Contracts
- Never throws on `null` collections or `null` elements inside collections.

### 5. Remarks
- Provided on the `abstract record ValueObject` base class in `EricksonLopez.DomainPrimitives.Abstractions` for reference-type composite value objects containing collections (where C#'s synthesized record `Equals` would perform reference equality on `IReadOnlyList<T>`).

### 6. Basic Example
```csharp
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives;

public sealed record class TagBundle(IReadOnlyList<string> Tags) : ValueObject
{
    public bool Equals(TagBundle? other)
        => other is not null && SequenceEqual(Tags, other.Tags);

    public override int GetHashCode()
        => SequenceHashCode(Tags);
}
```

### 7. Advanced Example
```csharp
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives;

[CurrencyCode]
public readonly partial record struct IsoCurrency;

public sealed record class MultiCurrencyBasket : ValueObject
{
    public string Owner { get; }
    public IReadOnlyList<IsoCurrency> Currencies { get; }

    public MultiCurrencyBasket(string owner, IReadOnlyList<IsoCurrency> currencies)
        => (Owner, Currencies) = (owner, currencies);

    public bool Equals(MultiCurrencyBasket? other)
        => other is not null && Owner == other.Owner && SequenceEqual(Currencies, other.Currencies);

    public override int GetHashCode()
        => System.HashCode.Combine(Owner, SequenceHashCode(Currencies));
}
```

### 8. Best Practices
- Always override both `Equals(DerivedRecord?)` and `GetHashCode()` together to preserve hash-collection invariants.

### 9. Performance Profile
- `O(n)` single pass using `Enumerable.SequenceEqual` and `HashCode.Add` accumulation.

### 10. Common Errors
- Deriving from `ValueObject` without overriding `Equals` and `GetHashCode` — C# synthesized `record` equality still compares collection properties by reference unless delegated explicitly.

### 11. When to Use
- Reference-type `record class` composite domain models containing ordered lists or arrays.

### 12. When NOT to Use
- Fixed-field value objects without collections; prefer `[ValueObject] public readonly partial record struct` for stack allocation and generated validation.

---

## `EricksonLopez.DomainPrimitives.Financial.AmortizationScheduleCalculator`

### 1. Signature
```csharp
public static bool TryCalculate(
    decimal principal,
    DateOnly startDate,
    DateOnly endDate,
    AmortizationMode mode,
    out IReadOnlyList<AmortizationSlice> slices,
    out PrimitiveError error,
    int decimals = 2);

public static bool TryCalculateLinear(
    decimal principal,
    int months,
    DateOnly startDate,
    out IReadOnlyList<AmortizationSlice> slices,
    out PrimitiveError error,
    int decimals = 2);

public static bool TryCalculateProportional(
    decimal principal,
    DateOnly startDate,
    DateOnly endDate,
    out IReadOnlyList<AmortizationSlice> slices,
    out PrimitiveError error,
    int decimals = 2);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `principal` | `decimal` | Total amount to amortize across periods. | Must be strictly positive (`> 0`). | Required |
| `startDate` / `endDate` | `DateOnly` | Inclusive accrual window bounds. | `endDate > startDate`. | Required |
| `months` | `int` | Fixed month count (`TryCalculateLinear` overload). | Must lie in `[1, 1200]`. | Required (`TryCalculateLinear`) |
| `mode` | `AmortizationMode` | Schedule weighting strategy (`Linear` or `Proportional`). | Must be a defined `AmortizationMode` value. | Required (`TryCalculate`) |
| `decimals` | `int` | Decimal rounding precision. | Must lie in `[0, 6]`. | `2` |
| `slices` | `out IReadOnlyList<AmortizationSlice>` | Ordered schedule slices with final-period penny reconciliation. | Empty array `[]` when returning `false`. | Output (`out`) |
| `error` | `out PrimitiveError` | `PrimitiveError.None` on `true`, or descriptive validation error on `false`. | Non-empty `(Code, Message)` on failure. | Output (`out`) |

### 3. Returns
`bool` — `true` if schedule parameters are valid and `slices` was computed; otherwise `false`.

### 4. Exceptions & Failure Contracts
- Pure non-throwing `Try*` contract; invalid principals, dates, month counts, precision bounds, or undefined `AmortizationMode` return `false` with `PrimitiveError`.

### 5. Remarks
- Guarantees exact financial conservation: `Sum(slice.Amount) == Math.Round(principal, decimals, MidpointRounding.AwayFromZero)` by assigning rounding residuals to the final `AmortizationSlice` (`RemainingAmount == 0m`).

### 6. Basic Example
```csharp
using System;
using EricksonLopez.DomainPrimitives.Financial;

var start = new DateOnly(2026, 1, 1);
if (AmortizationScheduleCalculator.TryCalculateLinear(1000.00m, 3, start, out var slices, out _))
{
    var finalRemaining = slices[^1].RemainingAmount; // 0.00m
}
```

### 7. Advanced Example
```csharp
using System;
using System.Linq;
using EricksonLopez.DomainPrimitives.Financial;
using EricksonLopez.DomainPrimitives.Validation;

var start = new DateOnly(2026, 1, 15);
var end = new DateOnly(2026, 4, 14);
if (AmortizationScheduleCalculator.TryCalculate(
        1000.00m,
        start,
        end,
        AmortizationMode.Proportional,
        out var slices,
        out PrimitiveError err,
        decimals: 2))
{
    decimal total = slices.Sum(static s => s.Amount); // 1000.00m exactly
}
```

### 8. Best Practices
- Use `AmortizationMode.Proportional` for mid-month SaaS subscriptions and accrual accounting under IFRS/GAAP.

### 9. Performance Profile
- `O(months)` single allocation for the result array (`<= 1200` slices) with stack arithmetic and zero intermediate heap objects.

### 10. Common Errors
- Passing `endDate <= startDate` or `months > 1200` and ignoring the `false` return / `PrimitiveError`.

### 11. When to Use
- Subscription deferred revenue, prepaid expense amortization, and fixed-term installment breakdowns.

### 12. When NOT to Use
- Compound interest schedules with variable rates or balloon fees; those require specialized loan-pricing engines.

---

## `EricksonLopez.DomainPrimitives.Diagnostics.DomainPrimitivesMetrics & EventSource`

### 1. Signature
```csharp
public static bool IsEnabled { get; set; }
public static void RecordCreation(string primitiveName);
public static void RecordValidationSuccess(string primitiveName);
public static void RecordValidationFailure(string primitiveName, string errorType, string errorMessage);

public static bool TryCreateWithTelemetry<TPrimitive, TValue>(
    TValue? value,
    out TPrimitive result,
    out PrimitiveError error)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

public static TPrimitive CreateWithTelemetry<TPrimitive, TValue>(TValue value)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

// DomainPrimitiveEventSource:
public static event EventHandler<ValidationFailureEventArgs>? OnValidationFailed;
public static void ClearSubscribers();
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `primitiveName` | `string` | Primitive type identifier (`TPrimitive.PrimitiveName`). | Must be non-null (`ArgumentNullException`). | Required |
| `errorType` / `errorMessage` | `string` | Structured error code and diagnostic message. | Must be non-null (`ArgumentNullException`) and PII-free (`SEC-005`). | Required |
| `value` | `TValue?` / `TValue` | Raw value forwarded to `TPrimitive.TryCreate` or `TPrimitive.Create`. | Must satisfy `TValue : notnull` constraint on generic wrappers. | Required |

### 3. Returns
`bool` / `TPrimitive` for the `WithTelemetry` wrappers; `void` for explicit metric recorders and `ClearSubscribers()`.

### 4. Exceptions & Failure Contracts
- `Record*` helpers validate non-null strings with `ArgumentNullException.ThrowIfNull`.
- `CreateWithTelemetry` propagates `DomainPrimitiveValidationException` (after recording failure telemetry) when validation fails.
- `TryCreateWithTelemetry` catches/records failure without throwing.

### 5. Remarks
- Emits OpenTelemetry `Counter<long>` instruments on `DomainPrimitivesDiagnostics.Meter` (`domain_primitive.creation`, `domain_primitive.validation.success`, `domain_primitive.validation.failure`) and forwards events to `DomainPrimitivesDiagnostics.Source` (`DiagnosticListener`).
- `DomainPrimitiveEventSource.ClearSubscribers()` clears static event delegates deterministically to prevent memory leaks in test suites and long-lived hosts.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Diagnostics;

bool ok = DomainPrimitivesMetrics.TryCreateWithTelemetry<CustomerEmail, string>(
    "alice@example.com",
    out var email,
    out var error);

[Email]
public readonly partial record struct CustomerEmail;
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Diagnostics;

EventHandler<ValidationFailureEventArgs> subscriber = (_, e) =>
    Console.WriteLine($"[{e.PrimitiveName}] {e.ErrorType}: {e.ErrorMessage}");

DomainPrimitiveEventSource.OnValidationFailed += subscriber;
try
{
    DomainPrimitivesMetrics.IsEnabled = true;
    var created = DomainPrimitivesMetrics.CreateWithTelemetry<BillingEmail, string>("ok@example.com");
    DomainPrimitivesMetrics.RecordValidationFailure(BillingEmail.PrimitiveName, "CUSTOM_WARN", "Simulated failure");
}
finally
{
    DomainPrimitiveEventSource.ClearSubscribers();
}

[Email]
public readonly partial record struct BillingEmail;
```

### 8. Best Practices
- Always invoke `DomainPrimitiveEventSource.ClearSubscribers()` inside test teardown or `finally` blocks.

### 9. Performance Profile
- `0 B` diagnostic allocation when `DomainPrimitivesMetrics.IsEnabled` is `false` and no `DiagnosticListener` is subscribed.

### 10. Common Errors
- Attaching lambdas to `DomainPrimitiveEventSource.OnValidationFailed` across repeated test runs without clearing subscribers.

### 11. When to Use
- Perimeter ingestion monitoring, SLA failure dashboards, and OpenTelemetry metric collection.

### 12. When NOT to Use
- Inside ultra-hot tight inner loops parsing millions of internal primitives where meter recording overhead is unnecessary.

---

## `EricksonLopez.DomainPrimitives.AspNetCore.DomainPrimitivesMvcBuilderExtensions & Components`

### 1. Signature
```csharp
public static IServiceCollection AddDomainPrimitivesModelBinding(this IServiceCollection services);
public static IMvcBuilder AddDomainPrimitivesModelBinding(this IMvcBuilder builder);
public static MvcOptions AddDomainPrimitivesModelBinding(this MvcOptions options);
public static MvcOptions RemoveGuidRouteConstraints(this MvcOptions options);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `services` / `builder` / `options` | `IServiceCollection` / `IMvcBuilder` / `MvcOptions` | Target ASP.NET Core service collection, MVC builder, or MVC options instance. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
The chained `IServiceCollection`, `IMvcBuilder`, or `MvcOptions` instance for fluent configuration.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException` if `services`, `builder`, or `options` is `null`.
- Runtime `DefaultDomainPrimitiveActionFilter` (`Order = -2100`) short-circuits requests with `400 Bad Request` (`ValidationProblemDetails`) when a non-nullable primitive argument has `IsDefault == true`.

### 5. Remarks
- `AddDomainPrimitivesModelBinding(this MvcOptions)` idempotently installs `DomainPrimitiveFallbackModelBinderProvider` (`DomainPrimitiveModelBinder<T>`), `DefaultDomainPrimitiveActionFilter` (`IActionFilter` + `IEndpointFilter`), and `RemoveGuidRouteConstraintConvention` (preventing `404` on invalid `:guid` route inputs unless ambiguous with an adjacent route).
- Also pairs with `DomainPrimitiveValidator` (`Validate` / `ValidateSingle`) and `[DomainPrimitiveValidation<TPrimitive, TValue>]` for DataAnnotations validation.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives.AspNetCore;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddControllers().AddDomainPrimitivesModelBinding();
```

### 7. Advanced Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.AspNetCore;
using EricksonLopez.DomainPrimitives.AspNetCore.Generated;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddGeneratedDomainPrimitivesModelBinding();
services.AddControllers(options =>
{
    options.AddDomainPrimitivesModelBinding();
    options.RemoveGuidRouteConstraints();
});

[Email]
public readonly partial record struct ContactEmail;

public sealed record CreateLeadRequest(
    [property: DomainPrimitiveValidation<ContactEmail, string>] string RawEmail);
```

### 8. Best Practices
- Pair `AspNetCore` with `AspNetCore.SourceGenerators` (`AddGeneratedDomainPrimitivesModelBinding`) for reflection-free dictionary binder lookup under Native AOT.

### 9. Performance Profile
- Source-generated dictionary lookup is `O(1)`; `DefaultDomainPrimitiveActionFilter` inspects action arguments without reflection when types implement `IDomainPrimitive<TSelf>`.

### 10. Common Errors
- Omitting `DefaultDomainPrimitiveActionFilter` on Minimal API endpoints — attach `.AddEndpointFilter<DefaultDomainPrimitiveActionFilter>()` explicitly for non-MVC routes.

### 11. When to Use
- Every ASP.NET Core MVC controller or Minimal API application accepting domain primitives in routes, queries, forms, or JSON request bodies.

### 12. When NOT to Use
- Non-HTTP console/worker services that do not reference `Microsoft.AspNetCore.App`.

---

## `EricksonLopez.DomainPrimitives.EFCore.Generated.DomainPrimitivesEFCoreExtensions.ConfigureDomainPrimitives`

### 1. Signature
```csharp
public static ModelConfigurationBuilder ConfigureDomainPrimitives(
    this ModelConfigurationBuilder configurationBuilder);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `configurationBuilder` | `ModelConfigurationBuilder` | EF Core model configuration builder passed to `DbContext.ConfigureConventions`. | Must be non-null (`ArgumentNullException`). | Required |

### 3. Returns
`ModelConfigurationBuilder` — The configured builder for fluent chaining.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException` if `configurationBuilder` is `null`.

### 5. Remarks
- Generated at compile time by `EricksonLopez.DomainPrimitives.EFCore.SourceGenerators` (bundled via `EricksonLopez.DomainPrimitives.EFCore`).
- Emits sealed `{Type}ValueConverter` and `{Type}ValueComparer` types per discovered primitive and automatically applies `HaveMaxLength(...)` and `HavePrecision(...)` metadata from attributes.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext : DbContext
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.ConfigureDomainPrimitives();
}
```

### 7. Advanced Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using Microsoft.EntityFrameworkCore;

[StrongId<Guid>]
public readonly partial record struct OrderId;

[Money("USD", 0, 100000)]
public readonly partial record struct OrderTotal;

public sealed class OrderEntity
{
    public OrderId Id { get; set; }
    public OrderTotal Total { get; set; }
}

public sealed class SalesDbContext(DbContextOptions<SalesDbContext> options) : DbContext(options)
{
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureDomainPrimitives();
    }
}
```

### 8. Best Practices
- Place `configurationBuilder.ConfigureDomainPrimitives()` in every `DbContext.ConfigureConventions` override so new primitives require zero manual EF Core configuration.

### 9. Performance Profile
- `O(1)` static `ValueConverter` delegate setup at EF Core model build time with zero runtime reflection scanning.

### 10. Common Errors
- Using `[Weight]`, `[Height]`, `[Distance]`, or `[Temperature]` with `EFCore.SourceGenerators` in the same compilation (`GeneratorSharedCatalog` currently maps those 4 shortcut names to `decimal` rather than `double`); use `[NumericPrimitive<double>]` instead.

### 11. When to Use
- Any EF Core persistence layer storing domain primitives directly on entity models.

### 12. When NOT to Use
- Dapper or raw ADO.NET persistence layers without EF Core; use `DapperDomainPrimitivesRegistration.RegisterAll()` instead.

---

## `EricksonLopez.DomainPrimitives.Dapper.Generated.DapperDomainPrimitivesRegistration.RegisterAll`

### 1. Signature
```csharp
public static void RegisterAll();
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `None` | — | Parameterless idempotent registration entrypoint. | Thread-safe; safe to call repeatedly at startup. | N/A |

### 3. Returns
`void`.

### 4. Exceptions & Failure Contracts
- Generated `SqlMapper.TypeHandler<T>` instances throw `DataException` if a non-nullable primitive column reads `DBNull` from `IDataReader`.
- Manual base class `DomainPrimitiveTypeHandler<TPrimitive, TValue>` throws `DomainPrimitiveValidationException` on `DBNull`.

### 5. Remarks
- Generated at compile time by `EricksonLopez.DomainPrimitives.Dapper.SourceGenerators`.
- Safe to call repeatedly across threads or module initializers; skips duplicate registration using an idempotent guard.
- Also generates `{Type}DapperExtensions.AddParameters`, `Parse{Type}(IDataRecord)`, and `DomainPrimitivesJsonRegistration.RegisterAll(JsonSerializerOptions)`.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives.Dapper.Generated;

DapperDomainPrimitivesRegistration.RegisterAll();
```

### 7. Advanced Example
```csharp
using Dapper;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Dapper.Generated;
using EricksonLopez.DomainPrimitives.Validation;

DapperDomainPrimitivesRegistration.RegisterAll();
var parameters = new DynamicParameters();
MoneyLine.Create("Settlement", "USD").AddParameters(parameters, prefix: "Line");

[ValueObject]
[GenerateValueObjectHandler]
public readonly partial record struct MoneyLine
{
    public required string Label { get; init; }
    public required string Currency { get; init; }

    static partial void Validate(ref MoneyLine value, ref PrimitiveError error)
    {
        if (string.IsNullOrWhiteSpace(value.Label))
        {
            error = PrimitiveError.Create("LABEL", "Label required.");
        }
    }
}
```

### 8. Best Practices
- Invoke `DapperDomainPrimitivesRegistration.RegisterAll()` once during startup before executing Dapper queries.

### 9. Performance Profile
- Direct ADO.NET value assignment with zero runtime reflection; uses `IDataRecord.GetValue` / typed casts inside generated handlers.

### 10. Common Errors
- Reading nullable SQL columns into non-nullable primitive properties without handling `null` (`TPrimitive?`).

### 11. When to Use
- High-throughput PostgreSQL/SQLite/SQL Server queries using Dapper and `DynamicParameters`.

### 12. When NOT to Use
- Entity Framework Core repositories configured via `ConfigureDomainPrimitives()`.

---

## `EricksonLopez.DomainPrimitives.OpenApi.Generated.DomainPrimitivesSchemaFilter`

### 1. Signature
```csharp
public sealed class DomainPrimitivesSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context);
}
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `schema` | `OpenApiSchema` | Swashbuckle schema object mutated to match the primitive's scalar backing schema. | Must be non-null. | Required |
| `context` | `SchemaFilterContext` | Swashbuckle filter context exposing `Type`. | Must be non-null. | Required |

### 3. Returns
`void`.

### 4. Exceptions & Failure Contracts
- Standard `ISchemaFilter` behavior; does not throw on unrecognized types.

### 5. Remarks
- Generated by `EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators` (bundled via `EricksonLopez.DomainPrimitives.OpenApi`).
- Maps `[Email]` to `string` (`format: "email"`), `[StrongId<Guid>]` to `string` (`format: "uuid"`), `[Money]` to `number` (`format: "decimal"`), and `[SmartEnum<T>]` to enumerated OpenAPI values. When `Microsoft.AspNetCore.OpenApi` is referenced, `DomainPrimitivesOpenApiSchemaTransformer` is also generated.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives.OpenApi.Generated;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSwaggerGen(options => options.SchemaFilter<DomainPrimitivesSchemaFilter>());
```

### 7. Advanced Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.OpenApi.Generated;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

// Programmatic verification outside HTTP host:
var filter = new DomainPrimitivesSchemaFilter();
// SwaggerGen invokes filter.Apply(schema, context) during OpenAPI document generation.

[Email(MaxLength = 254)]
public readonly partial record struct ClientEmail;
```

### 8. Best Practices
- Combine `DomainPrimitivesSchemaFilter` with `JsonSerializerContext` so OpenAPI schemas and wire JSON formats agree 100%.

### 9. Performance Profile
- `O(1)` switch dispatch on compiled primitive types at Swagger schema generation time (startup / doc request only).

### 10. Common Errors
- Forgetting to register `DomainPrimitivesSchemaFilter`, causing Swagger UI to render `"email": {}` instead of `"email": { "type": "string", "format": "email" }`.

### 11. When to Use
- Swashbuckle (`ISchemaFilter`) or native .NET 10 OpenAPI (`IOpenApiSchemaTransformer`) services exposing domain primitives in HTTP contracts.

### 12. When NOT to Use
- Internal workers or gRPC services that do not emit OpenAPI documents.

---

## `EricksonLopez.DomainPrimitives.NewtonsoftJson.NewtonsoftJsonExtensions`

### 1. Signature
```csharp
[RequiresDynamicCode("Uses reflection and MakeGenericType. Prefer System.Text.Json for Native AOT.")]
public static JsonSerializerSettings AddDomainPrimitives(this JsonSerializerSettings settings);

[RequiresDynamicCode("Uses reflection and MakeGenericType. Prefer System.Text.Json for Native AOT.")]
public static JsonSerializer AddDomainPrimitives(this JsonSerializer serializer);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `settings` / `serializer` | `JsonSerializerSettings` / `JsonSerializer` | Target Newtonsoft.Json settings or serializer instance. | Must be non-null (`ArgumentNullException`); marked `[RequiresDynamicCode]`. | Required |

### 3. Returns
The updated `JsonSerializerSettings` or `JsonSerializer` instance with `DomainPrimitiveUniversalNewtonsoftJsonConverter` installed.

### 4. Exceptions & Failure Contracts
- `ArgumentNullException` if `settings` or `serializer` is `null`.
- Deserialization throws `JsonSerializationException` when JSON `null` is supplied for a non-nullable value-type domain primitive.

### 5. Remarks
- Legacy migration adapter marked `[RequiresDynamicCode]` (non-AOT). Also provides `DomainPrimitivesContractResolver` and typed `DomainPrimitiveNewtonsoftJsonConverter<TPrimitive, TValue>`.

### 6. Basic Example
```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.NewtonsoftJson;
using Newtonsoft.Json;

var settings = new JsonSerializerSettings().AddDomainPrimitives();
string json = JsonConvert.SerializeObject(CustomerId.Create(), settings);

[StrongId<Guid>]
public readonly partial record struct CustomerId;
```

### 7. Advanced Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.NewtonsoftJson;
using Newtonsoft.Json;

var settings = new JsonSerializerSettings().AddDomainPrimitives();
settings.ContractResolver = new DomainPrimitivesContractResolver();

string json = JsonConvert.SerializeObject(AccountEmail.Create("ops@example.com"), settings);
AccountEmail parsed = JsonConvert.DeserializeObject<AccountEmail>(json, settings);

[Email]
public readonly partial record struct AccountEmail;
```

### 8. Best Practices
- Use solely as a transitional bridge in existing Newtonsoft.Json services while migrating toward `System.Text.Json` `JsonSerializerContext`.

### 9. Performance Profile
- Caches converter instances per primitive type after initial reflection lookup (`MakeGenericType`).

### 10. Common Errors
- Attempting to compile with `<PublishAot>true</PublishAot>` while calling `AddDomainPrimitives()` from `NewtonsoftJson` (`IL3050`).

### 11. When to Use
- Legacy .NET hosts that depend on `Newtonsoft.Json` contracts.

### 12. When NOT to Use
- New services or Native AOT binaries; use the generated inline `System.Text.Json` converters + `JsonSerializerContext`.

---

## `EricksonLopez.DomainPrimitives.Testing.DomainPrimitiveTestBuilder<TPrimitive, TValue>`

### 1. Signature
```csharp
public static DomainPrimitiveTestBuilder<TPrimitive, TValue> For<TPrimitive, TValue>()
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

public static TPrimitive Create<TPrimitive, TValue>(TValue value)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

public static DomainPrimitiveValidationException AssertCreationFails<TPrimitive, TValue>(TValue value)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

public static TPrimitive CreateUnvalidated<TPrimitive, TValue>(TValue value)
    where TPrimitive : IDomainPrimitive<TPrimitive, TValue>;

public DomainPrimitiveTestBuilder<TPrimitive, TValue> WithValue(TValue value);
public DomainPrimitiveTestBuilder<TPrimitive, TValue> Must(Func<TValue, bool> predicate, string errorCode, string errorMessage);
public TPrimitive BuildOrThrow();
public bool Build(out TPrimitive result);
public bool Build(out TPrimitive result, out PrimitiveError error);
```

### 2. Parameters
| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `value` | `TValue` | Candidate backing value for fixture construction. | Tested against primitive rules in `Build*` / `Create*`. | Required |
| `predicate` | `Func<TValue, bool>` | Pre-validation test assertion predicate over the raw backing value. | Must be non-null (`ArgumentNullException`) when calling `Must(...)`. | Required (`Must`) |
| `errorCode` / `errorMessage` | `string` | Structured error code and message emitted when `predicate` returns `false`. | Non-empty strings recommended for diagnostic clarity. | Required (`Must`) |

### 3. Returns
Builder instance for fluent chaining, `TPrimitive` from `BuildOrThrow` / `CreateUnvalidated` / `Create`, `DomainPrimitiveValidationException` from `AssertCreationFails`, or `bool` from `Build`.

### 4. Exceptions & Failure Contracts
- `BuildOrThrow()` throws `DomainPrimitiveValidationException` when built-in rules or custom `Must(...)` predicates fail.
- `Build(...)` returns `false` with `PrimitiveError` instead of throwing.

### 5. Remarks
- Part of `EricksonLopez.DomainPrimitives.Testing` alongside `DomainPrimitiveAssertionsExtensions` (`AwesomeAssertions`), `DomainPrimitiveFakeFactory`, `DomainPrimitiveScenarios`, and `DomainPrimitiveVerifyExtensions.Initialize()`.
- `CreateUnvalidated` uses private constructor / boxing helper logic intended strictly for simulating corrupt legacy rows inside unit tests.

### 6. Basic Example
```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Testing;

TestEmail built = DomainPrimitiveTestBuilder
    .For<TestEmail, string>()
    .WithValue("alice@example.com")
    .BuildOrThrow();

[Email]
public readonly partial record struct TestEmail;
```

### 7. Advanced Example
```csharp
using System;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Testing;

DomainPrimitiveVerifyExtensions.Initialize();

OrderBudget budget = DomainPrimitiveTestBuilder
    .For<OrderBudget, decimal>()
    .WithValue(499.95m)
    .Must(static v => v < 1000m, "EXPRESS_CAP", "Must fit express tier")
    .BuildOrThrow();

((object)budget).Should().HavePrimitiveValue<OrderBudget, decimal>(499.95m);
DomainPrimitiveAssertionsExtensions.ShouldFailCreationWith<OrderBudget, decimal>(-10m, "RANGE");

[Money("USD", 0, 5000)]
public readonly partial record struct OrderBudget;
```

### 8. Best Practices
- Combine `DomainPrimitiveFakeFactory` datasets with xUnit `[Theory]` for deterministic edge-case coverage.

### 9. Performance Profile
- Test-time helper; `CreateUnvalidated` uses reflection (`RuntimeHelpers` / private field mutation) and is intentionally restricted to test projects.

### 10. Common Errors
- Shipping `EricksonLopez.DomainPrimitives.Testing` as a dependency of production domain or API packages.

### 11. When to Use
- Unit, integration, snapshot (`Verify`), and property-style domain invariant test suites.

### 12. When NOT to Use
- Production code paths — use `TryCreate`, `Create`, or `Reconstitute` directly.

---

## Additional Public Contracts & Satellite Types

### Core Abstractions (`EricksonLopez.DomainPrimitives.Abstractions`)

#### `IDomainPrimitive<TSelf>` & `IDomainPrimitive<TSelf, TValue>`
```csharp
public interface IDomainPrimitive<TSelf> where TSelf : struct, IDomainPrimitive<TSelf>
{
    static abstract string PrimitiveName { get; }
    bool IsDefault { get; }
}

public interface IDomainPrimitive<TSelf, TValue> : IDomainPrimitive<TSelf>
    where TSelf : struct, IDomainPrimitive<TSelf, TValue>
    where TValue : notnull
{
    TValue Value { get; }
    static abstract TSelf Create(TValue value);
    static abstract bool TryCreate(TValue value, out TSelf result, out PrimitiveError validationError);
}
```
- `IStrongId<TSelf, TValue>` extends `IDomainPrimitive<TSelf, TValue>` with `static abstract TSelf Empty { get; }`.
- `IGuidStrongId<TSelf>` extends `IStrongId<TSelf, Guid>` with `static abstract TSelf Create();`.
- `ValueObject` (`public abstract record class ValueObject`) provides `protected static bool SequenceEqual<T>(IEnumerable<T>? left, IEnumerable<T>? right)` and `protected static int SequenceHashCode<T>(IEnumerable<T>? items)`.

#### `PrimitiveError` & `DomainPrimitiveValidationException`
```csharp
public readonly record struct PrimitiveError
{
    public string? Code { get; init; }
    public string? Message { get; init; }
    public bool IsError { get; }
    public static PrimitiveError None { get; }
    public PrimitiveError(string? Code, string? Message);
    public void Deconstruct(out string? Code, out string? Message);
    public static PrimitiveError Create(string code, string message);
}

public sealed class DomainPrimitiveValidationException : ArgumentException
{
    public PrimitiveError Error { get; }
    public DomainPrimitiveValidationException(PrimitiveError error);
    public DomainPrimitiveValidationException(PrimitiveError error, string paramName);
    public DomainPrimitiveValidationException(PrimitiveError error, Exception? innerException);
    public DomainPrimitiveValidationException(PrimitiveError error, Exception? innerException, string paramName);
}
```

| Parameter | Type | Description | Invariants / Constraints | Default |
|---|---|---|---|---|
| `Code` / `code` | `string?` / `string` | Machine-readable error code. | `Create` rejects `null` (`ArgumentNullException`); constructor defaults whitespace to `"VALIDATION_ERROR"` when `Message` is non-whitespace. | Required |
| `Message` / `message` | `string?` / `string` | Human-readable error message. | `Create` rejects `null` (`ArgumentNullException`); PII-free (`SEC-005`). | Required |
| `error` | `PrimitiveError` | Structured error carried by `DomainPrimitiveValidationException.Error`. | Populated on exception construction. | Required |
| `paramName` | `string` | Parameter name forwarded to `ArgumentException`. | Passed to base `ArgumentException` constructor. | `"value"` |
| `innerException` | `Exception?` | Optional inner exception cause. | Forwarded to base `ArgumentException`. | `null` |

#### Generator Configuration, Normalization & Validation Contracts
- `DomainPrimitivesDefaultsAttribute` (`[assembly: DomainPrimitivesDefaults]`): properties `bool Trim`, `bool NotEmpty`, `int MaxLength = 4096`, `Type? ExceptionType`.
- `GenerateValueObjectHandlerAttribute`: marks a `[ValueObject]` for Dapper `SqlMapper.TypeHandler<T>` generation.
- `UuidVersion` (`V4`, `V7`), `DatePrimitiveKind` (`DateOnly`, `DateTime`, `DateTimeOffset`, `TimeOnly`), `NumericOperations` (`None`, `Addition`, `Subtraction`, `ScalarMultiplication`, `ScalarDivision`, `Negation`, `Additive`, `Multiplicative`, `All`).
- `INormalizer<T>` (`static abstract T Normalize(T value)`) & `NormalizeAttribute<TNormalizer>`.
- Built-in normalization attributes: `TrimAttribute`, `TrimStartAttribute`, `TrimEndAttribute`, `LowerCaseAttribute`, `UpperCaseAttribute`, `NormalizeWhitespaceAttribute`.
- `ICustomValidator<in T>` (`static abstract PrimitiveError Validate(T value)`) & `CustomValidatorAttribute<TValidator>`.
- Core primitive & constraint attributes: `StringPrimitiveAttribute`, `NumericPrimitiveAttribute<TValue>`, `DatePrimitiveAttribute`, `StrongIdAttribute<TValue>`, `SmartEnumAttribute<TValue>`, `ValueObjectAttribute`, `NotEmptyAttribute`, `LengthAttribute(int min, int max)`, `MinLengthAttribute(int length)`, `MaxLengthAttribute(int length)`, `ExactLengthAttribute(int length)`, `RegexAttribute(string pattern)`, `PrimitiveRangeAttribute(double min, double max)` / `(string stringMin, string stringMax)`.

#### 39 Pre-Configured Semantic Shortcut Attributes
- **15 String Shortcuts**: `EmailAttribute`, `PhoneAttribute`, `UrlAttribute`, `SlugAttribute`, `CountryCodeAttribute`, `CurrencyCodeAttribute`, `LanguageCodeAttribute`, `IBANAttribute`, `IPAddressAttribute`, `ISBNAttribute`, `MacAddressAttribute`, `HexColorAttribute`, `UsernameAttribute`, `PasswordHashAttribute`, `VINAttribute`.
- **15 Numeric Shortcuts**: `MoneyAttribute`, `PriceAttribute`, `TaxRateAttribute`, `PercentageAttribute`, `DiscountAttribute`, `QuantityAttribute`, `AgeAttribute`, `ScoreAttribute`, `RatingAttribute`, `LatitudeAttribute`, `LongitudeAttribute`, `WeightAttribute`, `HeightAttribute`, `DistanceAttribute`, `TemperatureAttribute`.
- **9 Date / Time Shortcuts**: `BirthDateAttribute`, `ExpirationDateAttribute`, `BusinessDateAttribute`, `DateRangeAttribute`, `TimeRangeAttribute`, `FiscalYearAttribute`, `QuarterAttribute`, `MonthAttribute`, `WeekAttribute`.

### Financial, Diagnostics & Satellite Adapter Types
- **Financial (`EricksonLopez.DomainPrimitives.Financial`)**: `AmortizationMode` (`Linear`, `Proportional`), `AmortizationSlice` (`PeriodNumber`, `PeriodYear`, `PeriodMonth`, `PeriodStart`, `PeriodEnd`, `DaysInPeriod`, `Amount`, `AccumulatedAmount`, `RemainingAmount`).
- **Diagnostics (`EricksonLopez.DomainPrimitives.Diagnostics`)**: `DomainPrimitivesDiagnostics` (`ListenerName`, `Source`, `Meter`, `ValidationFailurePayload`, `ValidationSuccessPayload`, `WriteValidationSuccess`, `WriteValidationFailure`), `DomainPrimitiveEventSource`, `ValidationFailureEventArgs`.
- **ASP.NET Core (`EricksonLopez.DomainPrimitives.AspNetCore`)**: `DefaultDomainPrimitiveActionFilter` (`Order = -2100`), `DomainPrimitiveFallbackModelBinderProvider`, `DomainPrimitiveModelBinder<T>`, `DomainPrimitiveValidationAttribute<TPrimitive, TValue>`, `DomainPrimitiveValidator` (`Validate`, `ValidateSingle`), `RemoveGuidRouteConstraintConvention`.
- **Dapper (`EricksonLopez.DomainPrimitives.Dapper`)**: `DomainPrimitiveTypeHandler<TPrimitive, TValue>`.
- **Newtonsoft.Json (`EricksonLopez.DomainPrimitives.NewtonsoftJson`)**: `DomainPrimitiveNewtonsoftJsonConverter<TPrimitive, TValue>`, `DomainPrimitiveUniversalNewtonsoftJsonConverter`, `DomainPrimitivesContractResolver`.
- **Testing (`EricksonLopez.DomainPrimitives.Testing`)**: `DomainPrimitiveAssertionsExtensions`, `DomainPrimitiveFakeFactory` (`Strings`, `Numerics`, `Dates`, `Guids`), `DomainPrimitiveScenarios`, `DomainPrimitiveTestBuilder`, `DomainPrimitiveVerifyExtensions`.
- **Roslyn Analyzers (`EricksonLopez.DomainPrimitives.Analyzers`)**: `ApiReviewAnalyzer`, `ApiReviewCodeFixProvider`, `AttributeValidationAnalyzer`, `DuplicatePrimitiveLogicAnalyzer`, `MissingValidationAnalyzer`, `MissingValidationCodeFixProvider`, `PrimitiveUsageAnalyzer`, `PrimitiveUsageCodeFixProvider`, `PublicConstructorBypassAnalyzer`, `StringComparisonAnalyzer`, `StringComparisonCodeFixProvider`, `StructDeclarationAnalyzer`, `StructDeclarationCodeFixProvider`, `ValueObjectAnalyzer`.
