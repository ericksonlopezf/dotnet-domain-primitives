// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using EricksonLopez.DomainPrimitives;
using StronglyTypedIds;
using ValueOf;

namespace EricksonLopez.DomainPrimitives.Benchmarks;


/// <summary>
/// Represents a strongly-typed user identifier backed by a <see cref="Guid"/> for DomainPrimitives benchmarks.
/// </summary>
[StrongId<Guid>]
public readonly partial record struct DPUserId;

/// <summary>
/// Represents a Vogen value object user identifier for comparative benchmarks.
/// </summary>
[Vogen.ValueObject(typeof(Guid))]
public partial struct VogenUserId { }

/// <summary>
/// Represents a StronglyTypedId user identifier for comparative benchmarks.
/// </summary>
[global::StronglyTypedIds.StronglyTypedId]
public partial struct StronglyTypedUserId { }

/// <summary>
/// Represents a ValueOf user identifier for comparative benchmarks.
/// </summary>
public class ValueOfUserId : ValueOf<Guid, ValueOfUserId> { }

/// <summary>
/// Represents a Meziantou strongly-typed user identifier for comparative benchmarks.
/// </summary>
[global::Meziantou.Framework.Annotations.StronglyTypedId(typeof(Guid))]
public readonly partial struct MeziantouUserId { }

/// <summary>
/// Represents a tiny-type struct user identifier for comparative benchmarks.
/// </summary>
public readonly struct TinyTypeUserId : IEquatable<TinyTypeUserId>
{
    /// <summary>
    /// Gets the backing unique identifier.
    /// </summary>
    public Guid Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TinyTypeUserId"/> struct.
    /// </summary>
    /// <param name="value">The underlying unique identifier value.</param>
    public TinyTypeUserId(Guid value) => Value = value;

    /// <summary>
    /// Determines whether this instance equals another <see cref="TinyTypeUserId"/> instance.
    /// </summary>
    /// <param name="other">The other instance to compare.</param>
    /// <returns><see langword="true"/> if both instances have equal values; otherwise, <see langword="false"/>.</returns>
    public bool Equals(TinyTypeUserId other) => Value.Equals(other.Value);

    /// <summary>
    /// Determines whether this instance equals the specified object.
    /// </summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns><see langword="true"/> if the object is an equal <see cref="TinyTypeUserId"/>; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object? obj) => obj is TinyTypeUserId other && Equals(other);

    /// <summary>
    /// Returns the hash code for this instance.
    /// </summary>
    /// <returns>A 32-bit signed integer hash code.</returns>
    public override int GetHashCode() => Value.GetHashCode();
}


/// <summary>
/// Represents an email address domain primitive for string benchmarks.
/// </summary>
[Email]
public readonly partial record struct DPEmailAddress;

/// <summary>
/// Represents a monetary value domain primitive for numeric benchmarks.
/// </summary>
[Money(Min = 0)]
public readonly partial record struct DPMoney;

/// <summary>
/// Represents a composite address value object for comparative benchmarks.
/// </summary>
[ValueObject]
public readonly partial record struct DPAddress
{
    /// <summary>
    /// Gets the street line of the address.
    /// </summary>
    public string Street { get; init; }

    /// <summary>
    /// Gets the city of the address.
    /// </summary>
    public string City { get; init; }
}

/// <summary>
/// Represents an order status smart enumeration for comparative benchmarks.
/// </summary>
[SmartEnum<int>]
public readonly partial record struct DPOrderStatus
{
    /// <summary>
    /// Specifies the pending order status.
    /// </summary>
    public static readonly DPOrderStatus Pending = new(1, "Pending");

    /// <summary>
    /// Specifies the shipped order status.
    /// </summary>
    public static readonly DPOrderStatus Shipped = new(2, "Shipped");
}


/// <summary>
/// Benchmarks execution latency, memory allocation, and parsing efficiency across strongly-typed identifier libraries.
/// </summary>
[MemoryDiagnoser]
[RankColumn]
public class ComparativeBenchmarks
{
    private Guid _testGuid = Guid.NewGuid();
    private string _testGuidString = string.Empty;
    private byte[] _testGuidUtf8 = Array.Empty<byte>();
    private DPUserId _dpUserId;
    private VogenUserId _vogenUserId;
    private StronglyTypedUserId _stronglyTypedUserId;
    private ValueOfUserId _valueOfUserId = null!;
    private MeziantouUserId _meziantouUserId;
    private TinyTypeUserId _tinyTypeUserId;
    private string _jsonSerializedGuid = string.Empty;
    private string _jsonSerializedDPUserId = string.Empty;
    private char[] _formatBuffer = new char[36]; // Guid-sized output buffer
    private byte[] _utf8Buffer = new byte[36];   // UTF-8 Guid-sized output buffer

    private string _testEmailString = "user.name+tag@domain.example.com";
    private decimal _testMoneyValue = 199.99m;
    private DPEmailAddress _dpEmailAddress;
    private DPMoney _dpMoney1;
    private DPMoney _dpMoney2;
    private DPAddress _dpAddress;
    private DPOrderStatus _dpOrderStatus;

    /// <summary>
    /// Initializes baseline identifiers, serialized buffers, and test primitives for benchmark execution.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _testGuidString = _testGuid.ToString();
        _testGuidUtf8 = System.Text.Encoding.UTF8.GetBytes(_testGuidString);
        _dpUserId = DPUserId.Create(_testGuid);
        _vogenUserId = VogenUserId.From(_testGuid);
        _stronglyTypedUserId = new StronglyTypedUserId(_testGuid);
        _valueOfUserId = ValueOfUserId.From(_testGuid);
        _meziantouUserId = MeziantouUserId.FromGuid(_testGuid);
        _tinyTypeUserId = new TinyTypeUserId(_testGuid);
        _jsonSerializedGuid = System.Text.Json.JsonSerializer.Serialize(_testGuid);
        _jsonSerializedDPUserId = System.Text.Json.JsonSerializer.Serialize(_dpUserId);

        _dpEmailAddress = DPEmailAddress.Create(_testEmailString);
        _dpMoney1 = DPMoney.Create(100.50m);
        _dpMoney2 = DPMoney.Create(99.49m);
        _dpAddress = DPAddress.Create("123 Main St", "Metropolis");
        _dpOrderStatus = DPOrderStatus.Pending;
    }


    /// <summary>
    /// Measures baseline instantiation of a raw unique identifier.
    /// </summary>
    /// <returns>The test unique identifier.</returns>
    [Benchmark(Baseline = true)]
    public Guid RawGuid_Create()
    {
        return _testGuid;
    }

    /// <summary>
    /// Measures factory instantiation of a DomainPrimitives strongly-typed identifier.
    /// </summary>
    /// <returns>A new <see cref="DPUserId"/> instance.</returns>
    [Benchmark]
    public DPUserId DomainPrimitives_Create()
    {
        return DPUserId.Create(_testGuid);
    }

    /// <summary>
    /// Measures factory instantiation of a Vogen value object identifier.
    /// </summary>
    /// <returns>A new <see cref="VogenUserId"/> instance.</returns>
    [Benchmark]
    public VogenUserId Vogen_Create()
    {
        return VogenUserId.From(_testGuid);
    }

    /// <summary>
    /// Measures constructor instantiation of a StronglyTypedId identifier.
    /// </summary>
    /// <returns>A new <see cref="StronglyTypedUserId"/> instance.</returns>
    [Benchmark]
    public StronglyTypedUserId StronglyTypedId_Create()
    {
        return new StronglyTypedUserId(_testGuid);
    }

    /// <summary>
    /// Measures factory instantiation of a ValueOf identifier.
    /// </summary>
    /// <returns>A new <see cref="ValueOfUserId"/> instance.</returns>
    [Benchmark]
    public ValueOfUserId ValueOf_Create()
    {
        return ValueOfUserId.From(_testGuid);
    }

    /// <summary>
    /// Measures factory instantiation of a Meziantou strongly-typed identifier.
    /// </summary>
    /// <returns>A new <see cref="MeziantouUserId"/> instance.</returns>
    [Benchmark]
    public MeziantouUserId Meziantou_Create()
    {
        return MeziantouUserId.FromGuid(_testGuid);
    }

    /// <summary>
    /// Measures constructor instantiation of a tiny-type struct identifier.
    /// </summary>
    /// <returns>A new <see cref="TinyTypeUserId"/> instance.</returns>
    [Benchmark]
    public TinyTypeUserId TinyTypes_Create()
    {
        return new TinyTypeUserId(_testGuid);
    }

    /// <summary>
    /// Measures string parsing of a raw unique identifier.
    /// </summary>
    /// <returns>The parsed <see cref="Guid"/>.</returns>
    [Benchmark]
    public Guid RawGuid_Parse()
    {
        return Guid.Parse(_testGuidString);
    }

    /// <summary>
    /// Measures string parsing of a DomainPrimitives strongly-typed identifier.
    /// </summary>
    /// <returns>The parsed <see cref="DPUserId"/>.</returns>
    [Benchmark]
    public DPUserId DomainPrimitives_Parse()
    {
        return DPUserId.Parse(_testGuidString);
    }

    /// <summary>
    /// Measures string parsing of a Vogen value object identifier.
    /// </summary>
    /// <returns>The parsed <see cref="VogenUserId"/>.</returns>
    [Benchmark]
    public VogenUserId Vogen_Parse()
    {
        return VogenUserId.From(Guid.Parse(_testGuidString));
    }

    /// <summary>
    /// Measures string parsing of a StronglyTypedId identifier.
    /// </summary>
    /// <returns>The parsed <see cref="StronglyTypedUserId"/>.</returns>
    [Benchmark]
    public StronglyTypedUserId StronglyTypedId_Parse()
    {
        return new StronglyTypedUserId(Guid.Parse(_testGuidString));
    }

    /// <summary>
    /// Measures string parsing of a ValueOf identifier.
    /// </summary>
    /// <returns>The parsed <see cref="ValueOfUserId"/>.</returns>
    [Benchmark]
    public ValueOfUserId ValueOf_Parse()
    {
        return ValueOfUserId.From(Guid.Parse(_testGuidString));
    }

    /// <summary>
    /// Measures string parsing of a Meziantou identifier.
    /// </summary>
    /// <returns>The parsed <see cref="MeziantouUserId"/>.</returns>
    [Benchmark]
    public MeziantouUserId Meziantou_Parse()
    {
        return MeziantouUserId.Parse(_testGuidString);
    }

    /// <summary>
    /// Measures string parsing of a tiny-type identifier.
    /// </summary>
    /// <returns>The parsed <see cref="TinyTypeUserId"/>.</returns>
    [Benchmark]
    public TinyTypeUserId TinyTypes_Parse()
    {
        return new TinyTypeUserId(Guid.Parse(_testGuidString));
    }

    /// <summary>
    /// Measures equality comparison performance for DomainPrimitives identifiers.
    /// </summary>
    /// <returns><see langword="true"/> if both instances are equal; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool DomainPrimitives_EqualityCheck()
    {
        return _dpUserId.Equals(DPUserId.Create(_testGuid));
    }

    /// <summary>
    /// Measures string formatting of a raw unique identifier.
    /// </summary>
    /// <returns>The string representation of the raw identifier.</returns>
    [Benchmark]
    public string RawGuid_ToString()
    {
        return _testGuid.ToString();
    }

    /// <summary>
    /// Measures string formatting of a DomainPrimitives strongly-typed identifier.
    /// </summary>
    /// <returns>The string representation of the identifier.</returns>
    [Benchmark]
    public string DomainPrimitives_ToString()
    {
        return _dpUserId.ToString();
    }

    /// <summary>
    /// Measures string formatting of a Vogen value object identifier.
    /// </summary>
    /// <returns>The string representation of the identifier.</returns>
    [Benchmark]
    public string Vogen_ToString()
    {
        return _vogenUserId.ToString();
    }

    /// <summary>
    /// Measures string formatting of a StronglyTypedId identifier.
    /// </summary>
    /// <returns>The string representation of the identifier.</returns>
    [Benchmark]
    public string StronglyTypedId_ToString()
    {
        return _stronglyTypedUserId.ToString();
    }

    /// <summary>
    /// Measures string formatting of a ValueOf identifier.
    /// </summary>
    /// <returns>The string representation of the identifier.</returns>
    [Benchmark]
    public string ValueOf_ToString()
    {
        return _valueOfUserId.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Measures string formatting of a Meziantou identifier.
    /// </summary>
    /// <returns>The string representation of the identifier.</returns>
    [Benchmark]
    public string Meziantou_ToString()
    {
        return _meziantouUserId.ToString();
    }

    /// <summary>
    /// Measures string formatting of a tiny-type identifier.
    /// </summary>
    /// <returns>The string representation of the identifier.</returns>
    [Benchmark]
    public string TinyTypes_ToString()
    {
        return _tinyTypeUserId.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Attempts to parse a string into a DomainPrimitives identifier.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool DomainPrimitives_TryParse()
    {
        return DPUserId.TryParse(_testGuidString, null, out _);
    }

    /// <summary>
    /// Attempts to parse a character span without memory allocations into a DomainPrimitives identifier.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool DomainPrimitives_SpanParse()
    {
        // ISpanParsable<T>.TryParse(ReadOnlySpan<char>): avoids string allocation entirely.
        return DPUserId.TryParse(_testGuidString.AsSpan(), null, out _);
    }

    /// <summary>
    /// Attempts to parse UTF-8 bytes without memory allocations into a DomainPrimitives identifier.
    /// </summary>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool DomainPrimitives_Utf8SpanParse()
    {
        // IUtf8SpanParsable<T>.TryParse(ReadOnlySpan<byte>): zero-copy parse from pre-encoded UTF-8 bytes.
        return DPUserId.TryParse(_testGuidUtf8, null, out _);
    }

    /// <summary>
    /// Formats the DomainPrimitives identifier directly into a character buffer.
    /// </summary>
    /// <returns><see langword="true"/> if formatting succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool DomainPrimitives_SpanFormat()
    {
        // ISpanFormattable.TryFormat(): writes directly into a char buffer, no string allocation.
        return _dpUserId.TryFormat(_formatBuffer, out _, default, null);
    }

    /// <summary>
    /// Formats the DomainPrimitives identifier directly into a UTF-8 byte buffer.
    /// </summary>
    /// <returns><see langword="true"/> if formatting succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool DomainPrimitives_Utf8SpanFormat()
    {
        // IUtf8SpanFormattable.TryFormat(): writes directly into a byte buffer.
        return _dpUserId.TryFormat(_utf8Buffer, out _, default, null);
    }


    /// <summary>
    /// Measures factory creation and validation of an email domain primitive.
    /// </summary>
    /// <returns>A new <see cref="DPEmailAddress"/> instance.</returns>
    [Benchmark]
    public DPEmailAddress StringPrimitive_Email_Create()
    {
        return DPEmailAddress.Create(_testEmailString);
    }

    /// <summary>
    /// Attempts to parse and validate an email string into a domain primitive.
    /// </summary>
    /// <returns><see langword="true"/> if parsing and validation succeeded; otherwise, <see langword="false"/>.</returns>
    [Benchmark]
    public bool StringPrimitive_Email_TryParse()
    {
        return DPEmailAddress.TryParse(_testEmailString, null, out _);
    }


    /// <summary>
    /// Measures factory creation and boundary validation of a money domain primitive.
    /// </summary>
    /// <returns>A new <see cref="DPMoney"/> instance.</returns>
    [Benchmark]
    public DPMoney NumericPrimitive_Money_Create()
    {
        return DPMoney.Create(_testMoneyValue);
    }

    /// <summary>
    /// Measures operator addition performance across two money domain primitives.
    /// </summary>
    /// <returns>A new <see cref="DPMoney"/> instance representing the sum.</returns>
    [Benchmark]
    public DPMoney NumericPrimitive_Money_Add()
    {
        return _dpMoney1 + _dpMoney2;
    }

    /// <summary>
    /// Measures factory creation of a multi-property address value object.
    /// </summary>
    /// <returns>A new <see cref="DPAddress"/> instance.</returns>
    [Benchmark]
    public DPAddress ValueObject_Create()
    {
        return DPAddress.Create("123 Main St", "Metropolis");
    }

    /// <summary>
    /// Measures constant-time lookup of a smart enum instance from its underlying integer value.
    /// </summary>
    /// <returns>The matching <see cref="DPOrderStatus"/> instance.</returns>
    [Benchmark]
    public DPOrderStatus SmartEnum_FromValue()
    {
        return DPOrderStatus.FromValue(1);
    }


    /// <summary>
    /// Measures JSON serialization of a raw unique identifier.
    /// </summary>
    /// <returns>The JSON string representation.</returns>
    [Benchmark]
    public string RawGuid_JsonSerialize()
    {
        return System.Text.Json.JsonSerializer.Serialize(_testGuid);
    }

    /// <summary>
    /// Measures JSON deserialization of a raw unique identifier.
    /// </summary>
    /// <returns>The deserialized <see cref="Guid"/>.</returns>
    [Benchmark]
    public Guid RawGuid_JsonDeserialize()
    {
        return System.Text.Json.JsonSerializer.Deserialize<Guid>(_jsonSerializedGuid);
    }

    /// <summary>
    /// Measures JSON serialization of a DomainPrimitives strongly-typed identifier.
    /// </summary>
    /// <returns>The JSON string representation.</returns>
    [Benchmark]
    public string DomainPrimitives_JsonSerialize()
    {
        return System.Text.Json.JsonSerializer.Serialize(_dpUserId);
    }

    /// <summary>
    /// Measures JSON deserialization of a DomainPrimitives strongly-typed identifier.
    /// </summary>
    /// <returns>The deserialized <see cref="DPUserId"/>.</returns>
    [Benchmark]
    public DPUserId DomainPrimitives_JsonDeserialize()
    {
        return System.Text.Json.JsonSerializer.Deserialize<DPUserId>(_jsonSerializedDPUserId);
    }

    // These benchmarks measure the cost of the Dapper TypeHandler wrapper vs. raw primitive access.
    // They do NOT require an actual DB connection — they benchmark the type conversion layer only.

    private DPUserIdTypeHandler? _typeHandler;

    /// <summary>
    /// Initializes Dapper TypeHandler simulators for benchmark targets.
    /// </summary>
    [GlobalSetup(Targets = new[] { nameof(Dapper_TypeHandler_SetValue), nameof(Dapper_TypeHandler_Parse) })]
    public void SetupTypeHandler()
    {
        Setup();
        _typeHandler = new DPUserIdTypeHandler();
    }

    /// <summary>
    /// Measures type conversion overhead during Dapper parameter setting.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Integration")]
    public void Dapper_TypeHandler_SetValue()
    {
        // Simulates the Dapper TypeHandler.SetValue() path (primitive → DB parameter).
        // This is called for every parameter in an INSERT/UPDATE statement.
        _typeHandler!.SimulateSetValue(_dpUserId);
    }

    /// <summary>
    /// Measures type conversion overhead during Dapper data reader parsing.
    /// </summary>
    /// <returns>The parsed <see cref="DPUserId"/>.</returns>
    [Benchmark]
    [BenchmarkCategory("Integration")]
    public DPUserId Dapper_TypeHandler_Parse()
    {
        // Simulates the Dapper TypeHandler.Parse() path (DB reader → domain primitive).
        // This is called for every row returned from a SELECT.
        return _typeHandler!.SimulateParse(_testGuid);
    }

    private DPUserIdValueConverter? _valueConverter;

    /// <summary>
    /// Initializes EF Core ValueConverter simulators for benchmark targets.
    /// </summary>
    [GlobalSetup(Targets = new[] { nameof(EFCore_ValueConverter_ConvertToProvider), nameof(EFCore_ValueConverter_ConvertFromProvider) })]
    public void SetupValueConverter()
    {
        Setup();
        _valueConverter = new DPUserIdValueConverter();
    }

    /// <summary>
    /// Measures EF Core conversion overhead from domain primitive to database provider format.
    /// </summary>
    /// <returns>The underlying provider <see cref="Guid"/>.</returns>
    [Benchmark]
    [BenchmarkCategory("Integration")]
    public Guid EFCore_ValueConverter_ConvertToProvider()
    {
        return _valueConverter!.SimulateConvertToProvider(_dpUserId);
    }

    /// <summary>
    /// Measures EF Core conversion overhead from database provider format to domain primitive.
    /// </summary>
    /// <returns>The instantiated <see cref="DPUserId"/>.</returns>
    [Benchmark]
    [BenchmarkCategory("Integration")]
    public DPUserId EFCore_ValueConverter_ConvertFromProvider()
    {
        return _valueConverter!.SimulateConvertFromProvider(_testGuid);
    }
}

/// <summary>
/// Minimal Dapper TypeHandler simulator for benchmarking type conversion overhead.
/// Does not require a live database connection.
/// </summary>
internal sealed class DPUserIdTypeHandler
{
    // Simulates TypeHandler.SetValue(): extracts the backing value from the primitive.
    public object SimulateSetValue(DPUserId id) => id.Value;

    // Simulates TypeHandler.Parse(): wraps a raw DB value into a domain primitive.
    public DPUserId SimulateParse(Guid raw) => DPUserId.Create(raw);
}

/// <summary>
/// Minimal EF Core ValueConverter simulator for benchmarking type conversion overhead.
/// Does not require a live database connection.
/// </summary>
internal sealed class DPUserIdValueConverter
{
    public Guid SimulateConvertToProvider(DPUserId id) => id.Value;
    public DPUserId SimulateConvertFromProvider(Guid raw) => DPUserId.Create(raw);
}



