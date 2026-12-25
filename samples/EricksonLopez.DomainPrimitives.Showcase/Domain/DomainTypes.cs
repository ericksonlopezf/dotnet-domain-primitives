// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Showcase.Domain;

/// <summary>Strongly-typed customer identifier (RFC 9562 V4).</summary>
[StrongId<Guid>]
public readonly partial record struct CustomerId;

/// <summary>Strongly-typed order identifier.</summary>
[StrongId<Guid>]
public readonly partial record struct OrderId;

/// <summary>Time-ordered monotonic RFC 9562 V7 stream identifier.</summary>
[StrongId<Guid>(UuidVersion = UuidVersion.V7)]
public readonly partial record struct EventStreamId;

/// <summary>Optional correlation identifier allowing empty GUID sentinel.</summary>
[StrongId<Guid>(RejectEmpty = false)]
public readonly partial record struct OptionalCorrelationId;

/// <summary>Integer-backed product code identifier.</summary>
[StrongId<int>]
public readonly partial record struct ProductCodeId;

/// <summary>64-bit integer ledger entry identifier.</summary>
[StrongId<long>]
public readonly partial record struct LedgerEntryId;

/// <summary>String-backed tenant key identifier.</summary>
[StrongId<string>]
public readonly partial record struct TenantKeyId;

/// <summary>Validated customer email address.</summary>
[Email(MaxLength = 254)]
public readonly partial record struct CustomerEmail;

/// <summary>Non-negative monetary order amount in USD.</summary>
[Money("USD", 0, 1_000_000)]
public readonly partial record struct OrderAmount;

/// <summary>Default USD money primitive.</summary>
[Money]
public readonly partial record struct DefaultMoneyAmount;

/// <summary>Currency-specific EUR money primitive.</summary>
[Money("EUR")]
public readonly partial record struct EuroMoneyAmount;

/// <summary>Additive-only numeric primitive.</summary>
[NumericPrimitive<decimal>(Operations = NumericOperations.Additive)]
[PrimitiveRange(0, 100000)]
public readonly partial record struct AdditiveBudget;

/// <summary>Hexadecimal brand color token.</summary>
[HexColor]
public readonly partial record struct BrandColor;

/// <summary>Normalized URL product slug.</summary>
[Slug(MaxLength = 120)]
public readonly partial record struct ProductSlug;

/// <summary>Normalized currency code (ISO 4217).</summary>
[CurrencyCode]
public readonly partial record struct CurrencyIsoCode;

/// <summary>Normalized country code (ISO 3166-1 alpha-2).</summary>
[CountryCode]
public readonly partial record struct CountryIsoCode;

/// <summary>Custom normalizer for SKU codes.</summary>
public sealed class SkuNormalizer : INormalizer<string>
{
    public static string Normalize(string value)
        => value?.Trim().ToUpperInvariant() ?? string.Empty;
}

/// <summary>Custom validator enforcing the PRD- prefix invariant.</summary>
public sealed class SkuValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith("PRD-", StringComparison.Ordinal))
        {
            return PrimitiveError.Create("SKU_INVALID", "SKU must start with 'PRD-'.");
        }

        return PrimitiveError.None;
    }
}

/// <summary>SKU code combining custom normalizer, custom validator, and length constraints.</summary>
[StringPrimitive]
[Normalize<SkuNormalizer>]
[CustomValidator<SkuValidator>]
[Length(6, 24, ErrorCode = "SKU_LENGTH", ErrorMessage = "SKU length must be between 6 and 24.")]
public readonly partial record struct SkuCode;

/// <summary>Validated invoice code demonstrating regex, trimming, uppercase, and exact length.</summary>
[StringPrimitive]
[TrimStart]
[TrimEnd]
[UpperCase]
[NotEmpty(ErrorCode = "INV_EMPTY", ErrorMessage = "Invoice code is required.")]
[ExactLength(10, ErrorCode = "INV_LEN", ErrorMessage = "Invoice code must be 10 characters.")]
[Regex(@"^INV-[0-9]{6}$", ErrorCode = "INV_FMT", ErrorMessage = "Invoice code must match INV-000000.")]
public readonly partial record struct InvoiceCode;

/// <summary>Bounded summary text demonstrating whitespace normalization and min/max length.</summary>
[StringPrimitive]
[NormalizeWhitespace]
[LowerCase]
[MinLength(3, ErrorCode = "NOTE_MIN", ErrorMessage = "Note must be at least 3 characters.")]
[MaxLength(140, ErrorCode = "NOTE_MAX", ErrorMessage = "Note must be at most 140 characters.")]
public readonly partial record struct SummaryNote;

/// <summary>High-precision decimal amount with all arithmetic operations and exact string range bounds.</summary>
[NumericPrimitive<decimal>(Operations = NumericOperations.All)]
[PrimitiveRange("0.00", "1000000.00", MinExclusive = false, MaxExclusive = false, ErrorCode = "LEDGER_RANGE", ErrorMessage = "Ledger amount out of range.")]
public readonly partial record struct LedgerAmount;

/// <summary>Strictly positive exclusive-bound scale factor.</summary>
[NumericPrimitive<double>(Operations = NumericOperations.Multiplicative)]
[PrimitiveRange(0.0, 100.0, MinExclusive = true, MaxExclusive = true)]
public readonly partial record struct ScaleFactor;

/// <summary>UTC audit date backed by DateOnly in the past.</summary>
[DatePrimitive(Kind = DatePrimitiveKind.DateOnly, PastOnly = true)]
public readonly partial record struct AuditDate;

/// <summary>UTC timestamp backed by DateTime.</summary>
[DatePrimitive(Kind = DatePrimitiveKind.DateTime)]
public readonly partial record struct UtcTimestamp;

/// <summary>Timezone-aware timestamp backed by DateTimeOffset.</summary>
[DatePrimitive(Kind = DatePrimitiveKind.DateTimeOffset)]
public readonly partial record struct OffsetTimestamp;

/// <summary>Daily cutoff time backed by TimeOnly.</summary>
[DatePrimitive(Kind = DatePrimitiveKind.TimeOnly)]
public readonly partial record struct CutoffTime;

/// <summary>Order lifecycle smart enum backed by int.</summary>
[SmartEnum<int>]
public readonly partial record struct OrderStatus
{
    /// <summary>Order awaiting confirmation.</summary>
    public static readonly OrderStatus Pending = new(1, nameof(Pending));

    /// <summary>Order confirmed for fulfillment.</summary>
    public static readonly OrderStatus Confirmed = new(2, nameof(Confirmed));

    /// <summary>Order dispatched to carrier.</summary>
    public static readonly OrderStatus Shipped = new(3, nameof(Shipped));
}

/// <summary>Geographic region smart enum backed by string.</summary>
[SmartEnum<string>]
public readonly partial record struct RegionCode
{
    /// <summary>North America region.</summary>
    public static readonly RegionCode NorthAmerica = new("NA", nameof(NorthAmerica));

    /// <summary>Europe, Middle East, and Africa region.</summary>
    public static readonly RegionCode Emea = new("EMEA", nameof(Emea));
}

/// <summary>Composite billing currency label value object with cross-property invariant and Dapper handler generation.</summary>
[ValueObject]
[GenerateValueObjectHandler]
public readonly partial record struct MoneyLine
{
    /// <summary>Gets the line label.</summary>
    public required string Label { get; init; }

    /// <summary>Gets the 3-letter ISO currency code.</summary>
    public required string Currency { get; init; }

    static partial void Validate(ref MoneyLine value, ref PrimitiveError error)
    {
        if (string.IsNullOrWhiteSpace(value.Label))
        {
            error = PrimitiveError.Create("MONEYLINE_LABEL", "MoneyLine label cannot be empty.");
        }
        else if (string.IsNullOrWhiteSpace(value.Currency) || value.Currency.Trim().Length != 3)
        {
            error = PrimitiveError.Create("MONEYLINE_CURRENCY", "MoneyLine currency must be a 3-letter ISO code.");
        }
    }
}

/// <summary>Custom reference-type ValueObject subclass demonstrating structural sequence equality.</summary>
public sealed record class TagBundle : ValueObject
{
    public IReadOnlyList<string> Tags { get; }

    public TagBundle(IReadOnlyList<string> tags)
    {
        Tags = tags;
    }

    public bool Equals(TagBundle? other)
        => other is not null && SequenceEqual(Tags, other.Tags);

    public override int GetHashCode()
        => SequenceHashCode(Tags);
}

/// <summary>External convention-based StrongId implementing IStrongId directly for Dapper/STJ registration generation.</summary>
public readonly record struct ExternalAccountId : IStrongId<ExternalAccountId, Guid>
{
    private readonly Guid _value;

    private ExternalAccountId(Guid value) => _value = value;

    public static string PrimitiveName => nameof(ExternalAccountId);
    public static ExternalAccountId Empty => new(Guid.Empty);
    public bool IsDefault => _value == Guid.Empty;
    public Guid Value => IsDefault ? throw new InvalidOperationException("Default ExternalAccountId.") : _value;

    public static ExternalAccountId Create(Guid value)
        => TryCreate(value, out var res, out var err) ? res : throw new DomainPrimitiveValidationException(err);

    public static bool TryCreate(Guid value, out ExternalAccountId result, out PrimitiveError validationError)
    {
        if (value == Guid.Empty)
        {
            result = Empty;
            validationError = PrimitiveError.Create("EMPTY", "ExternalAccountId cannot be empty.");
            return false;
        }

        result = new ExternalAccountId(value);
        validationError = PrimitiveError.None;
        return true;
    }

    public override string ToString() => IsDefault ? string.Empty : _value.ToString();
}

// ── Remaining Semantic Shortcut Catalog Types (15 String + 15 Numeric + 9 Date) ──

/// <summary>E.164 phone number.</summary>
[Phone]
public readonly partial record struct ContactPhone;

/// <summary>HTTP/HTTPS endpoint URL.</summary>
[Url(AllowedSchemes = ["https", "http"])]
public readonly partial record struct WebhookUrl;

/// <summary>Validated username.</summary>
[Username(MinLength = 3, MaxLength = 30)]
public readonly partial record struct AccountUsername;

/// <summary>Opaque password hash with PII-redacted formatting.</summary>
[PasswordHash]
public readonly partial record struct UserPasswordHash;

/// <summary>BCP 47 / ISO 639-1 language code.</summary>
[LanguageCode]
public readonly partial record struct PreferredLanguage;

/// <summary>International Bank Account Number.</summary>
[IBAN]
public readonly partial record struct BankIban;

/// <summary>International Standard Book Number.</summary>
[ISBN]
public readonly partial record struct BookIsbn;

/// <summary>Vehicle Identification Number.</summary>
[VIN]
public readonly partial record struct VehicleVin;

/// <summary>IPv4 or IPv6 network address.</summary>
[IPAddress]
public readonly partial record struct ClientIpAddress;

/// <summary>Hardware MAC address.</summary>
[MacAddress]
public readonly partial record struct DeviceMacAddress;

/// <summary>Percentage value.</summary>
[Percentage(Min = 0, Max = 100)]
public readonly partial record struct CompletionPercentage;

/// <summary>Geographic latitude.</summary>
[Latitude]
public readonly partial record struct GeoLatitude;

/// <summary>Geographic longitude.</summary>
[Longitude]
public readonly partial record struct GeoLongitude;

/// <summary>Human age in years.</summary>
[Age]
public readonly partial record struct PersonAge;

/// <summary>Bounded score (0-100).</summary>
[Score(Min = 0, Max = 100)]
public readonly partial record struct QualityScore;

/// <summary>Non-negative item quantity.</summary>
[Quantity(Min = 1, Max = 10_000)]
public readonly partial record struct LineQuantity;

/// <summary>Unit price in decimal.</summary>
[Price(Min = 0.01, Max = 1_000_000)]
public readonly partial record struct UnitPrice;

/// <summary>Tax rate percentage.</summary>
[TaxRate(Min = 0, Max = 100)]
public readonly partial record struct SalesTaxRate;

/// <summary>Discount percentage.</summary>
[Discount(Min = 0, Max = 100)]
public readonly partial record struct PromoDiscount;

/// <summary>Star rating with scale precision.</summary>
[Rating(Min = 0, Max = 5, Scale = 1)]
public readonly partial record struct ProductRating;

/// <summary>Human birth date.</summary>
[BirthDate(MaxAge = 150)]
public readonly partial record struct CustomerBirthDate;

/// <summary>Future expiration date.</summary>
[ExpirationDate]
public readonly partial record struct CardExpirationDate;

/// <summary>Weekday business settlement date.</summary>
[BusinessDate(AllowWeekends = false)]
public readonly partial record struct SettlementDate;

/// <summary>Fiscal year date.</summary>
[FiscalYear(MinYear = 1900)]
public readonly partial record struct AccountingFiscalYear;

/// <summary>Normalized calendar month.</summary>
[Month]
public readonly partial record struct BillingMonth;

/// <summary>Normalized calendar quarter.</summary>
[Quarter]
public readonly partial record struct FiscalQuarter;

/// <summary>Normalized ISO week.</summary>
[Week(IsoWeekNumbering = true)]
public readonly partial record struct PlanningWeek;

/// <summary>Date range primitive.</summary>
[DateRange]
public readonly partial record struct ReportingDate;

/// <summary>Operating time window primitive.</summary>
[TimeRange]
public readonly partial record struct OperatingTime;
