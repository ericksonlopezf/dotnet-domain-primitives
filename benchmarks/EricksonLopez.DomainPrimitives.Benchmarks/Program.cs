// Copyright © Erickson Lopez. MIT License.
using System;
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.Benchmarks;

/// <summary>
/// Represents a strongly-typed customer identifier backed by a <see cref="Guid"/>.
/// </summary>
[StrongId<Guid>]
public readonly partial record struct CustomerId;

/// <summary>
/// Represents an email address primitive validated by email domain rules.
/// </summary>
[StringPrimitive]
[Email]
public readonly partial record struct EmailAddress;

/// <summary>
/// Benchmarks creation, parsing, and serialization performance of domain primitives.
/// </summary>
[MemoryDiagnoser]
public class DomainPrimitiveBenchmarks
{
    private static readonly Guid _rawGuid = Guid.NewGuid();
    private static readonly string _rawEmail = "user@example.com";
    private static readonly string _rawGuidString = _rawGuid.ToString();

    /// <summary>
    /// Measures baseline retrieval of a raw <see cref="Guid"/> value.
    /// </summary>
    /// <returns>The raw test <see cref="Guid"/>.</returns>
    [Benchmark(Baseline = true)]
    public Guid RawGuid()
    {
        return _rawGuid;
    }

    /// <summary>
    /// Measures factory creation of a strongly-typed <see cref="CustomerId"/> from a raw <see cref="Guid"/>.
    /// </summary>
    /// <returns>A new <see cref="CustomerId"/> instance.</returns>
    [Benchmark]
    public CustomerId PrimitiveGuid()
    {
        return CustomerId.Create(_rawGuid);
    }

    /// <summary>
    /// Measures string parsing of a strongly-typed <see cref="CustomerId"/>.
    /// </summary>
    /// <returns>The parsed <see cref="CustomerId"/> instance.</returns>
    [Benchmark]
    public CustomerId PrimitiveGuid_TryParse()
    {
        CustomerId.TryParse(_rawGuidString, null, out var result);
        return result;
    }

    /// <summary>
    /// Measures validated factory creation of an <see cref="EmailAddress"/> primitive.
    /// </summary>
    /// <returns>A new <see cref="EmailAddress"/> instance.</returns>
    [Benchmark]
    public EmailAddress PrimitiveEmail_Create()
    {
        return EmailAddress.Create(_rawEmail);
    }

    /// <summary>
    /// Measures JSON serialization of an <see cref="EmailAddress"/> primitive.
    /// </summary>
    /// <returns>The JSON string representation.</returns>
    [Benchmark]
    public string PrimitiveEmail_JsonSerialize()
    {
        return System.Text.Json.JsonSerializer.Serialize(EmailAddress.Create(_rawEmail));
    }

    /// <summary>
    /// Measures JSON deserialization into an <see cref="EmailAddress"/> primitive.
    /// </summary>
    /// <returns>The deserialized <see cref="EmailAddress"/> instance.</returns>
    [Benchmark]
    public EmailAddress PrimitiveEmail_JsonDeserialize()
    {
        return System.Text.Json.JsonSerializer.Deserialize<EmailAddress>($"\"{_rawEmail}\"");
    }
}

/// <summary>
/// Represents a 17-byte layout strongly-typed identifier for cache line alignment benchmarks.
/// </summary>
[StrongId<Guid>]
public readonly partial record struct Size17LayoutId;

/// <summary>
/// Benchmarks iteration and default state checking over contiguous arrays of strongly-typed identifiers.
/// </summary>
[MemoryDiagnoser]
public class StructLayoutBenchmark
{
    private CustomerId[] _defaultArray = null!;
    private Size17LayoutId[] _size17Array = null!;

    /// <summary>
    /// Gets or sets the array size evaluated during benchmark iterations.
    /// </summary>
    [Params(10_000, 100_000)]
    public int ArraySize { get; set; }

    /// <summary>
    /// Initializes contiguous arrays populated with customer and layout identifiers.
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _defaultArray = new CustomerId[ArraySize];
        _size17Array = new Size17LayoutId[ArraySize];

        for (int i = 0; i < ArraySize; i++)
        {
            var guid = Guid.NewGuid();
            _defaultArray[i] = CustomerId.Create(guid);
            _size17Array[i] = Size17LayoutId.Create(guid);
        }
    }

    /// <summary>
    /// Measures baseline sequential traversal over the default layout array.
    /// </summary>
    /// <returns>The count of uninitialized elements observed.</returns>
    [Benchmark(Baseline = true)]
    public int IterateDefault()
    {
        int count = 0;
        foreach (var id in _defaultArray)
        {
            if (id.IsDefault) count++;
        }
        return count;
    }

    /// <summary>
    /// Measures sequential traversal over the 17-byte layout array.
    /// </summary>
    /// <returns>The count of uninitialized elements observed.</returns>
    [Benchmark]
    public int IterateSize17()
    {
        int count = 0;
        foreach (var id in _size17Array)
        {
            if (id.IsDefault) count++;
        }
        return count;
    }
}

/// <summary>
/// Provides the entry point for domain primitive benchmarks.
/// </summary>
public class Program
{
    /// <summary>
    /// Executes benchmark suites selected via command-line arguments.
    /// </summary>
    /// <param name="args">The command-line arguments passed to BenchmarkDotNet.</param>
    public static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}

