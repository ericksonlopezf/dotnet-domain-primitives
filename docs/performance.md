# Performance & Allocation Benchmarks

This document captures the verified **BenchmarkDotNet v0.15.8** measurements and memory layout architecture for `EricksonLopez.DomainPrimitives`.

> **Environment (Verified On Disk):** Windows 11 (10.0.26300.9974), AMD Ryzen 7 9800X3D 4.70GHz (1 CPU, 8 logical and 8 physical cores), .NET SDK 10.0.403, .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4, BenchmarkDotNet v0.15.8 (`InProcessEmitToolchain`, `IterationCount=3`, `WarmupCount=2`).
>
> **Authoritative Raw Artifacts:** [`benchmarks/results/results/`](../benchmarks/results/results/) and [`benchmarks/results/baseline.json`](../benchmarks/results/baseline.json).

---

## 1. BenchmarkDotNet Results (.NET 10.0.14)

### Core Primitive Hot Paths (`DomainPrimitiveBenchmarks` & `ComparativeBenchmarks`)

| Benchmark | Operation / Interface | Mean | Error | Gen0 | Allocated |
|---|---|---:|---:|:---:|---:|
| `RawGuid_Create` | Raw `Guid` baseline | 0.0017 ns | 0.0133 ns | - | **0 B** |
| `DomainPrimitives_Create` | `[StrongId<Guid>]` `Create(Guid)` | 0.3872 ns | 0.1233 ns | - | **0 B** |
| `DomainPrimitives_EqualityCheck` | `[StrongId<Guid>]` `Equals(...)` | 0.5787 ns | 0.1264 ns | - | **0 B** |
| `DomainPrimitives_TryParse` | `IParsable<T>.TryParse(string, ...)` | 13.2729 ns | 0.8455 ns | - | **0 B** |
| `DomainPrimitives_SpanParse` | `ISpanParsable<T>.TryParse(ReadOnlySpan<char>, ...)` | 14.2871 ns | 0.8169 ns | - | **0 B** |
| `DomainPrimitives_Utf8SpanParse` | `IUtf8SpanParsable<T>.TryParse(ReadOnlySpan<byte>, ...)` | 13.7491 ns | 0.7558 ns | - | **0 B** |
| `DomainPrimitives_SpanFormat` | `ISpanFormattable.TryFormat(Span<char>, ...)` | 2.3129 ns | 0.1336 ns | - | **0 B** |
| `DomainPrimitives_Utf8SpanFormat` | `IUtf8SpanFormattable.TryFormat(Span<byte>, ...)` | 2.1295 ns | 0.2245 ns | - | **0 B** |
| `PrimitiveEmail_Create` | `[Email]` `Create("user@example.com")` | 57.5701 ns | 3.7457 ns | - | **0 B*** |
| `StringPrimitive_Email_Create` | `[Email]` `Create("user.name+tag@domain.example.com")` | 85.8371 ns | 5.5647 ns | - | **0 B*** |
| `NumericPrimitive_Money_Create` | `[Money]` `Create(decimal)` | 1.3570 ns | 0.1582 ns | - | **0 B** |
| `NumericPrimitive_Money_Add` | `[Money]` checked operator `+` | 3.8935 ns | 0.1277 ns | - | **0 B** |
| `ValueObject_Create` | `[ValueObject]` `Create(street, city)` | 0.0019 ns | 0.0297 ns | - | **0 B** |
| `SmartEnum_FromValue` | `[SmartEnum<int>]` `FromValue(1)` (`FrozenDictionary`) | 1.3592 ns | 0.1129 ns | - | **0 B** |
| `PrimitiveEmail_JsonSerialize` | `System.Text.Json` serialize | 115.0044 ns | 12.1085 ns | 0.0012 | 64 B |
| `PrimitiveEmail_JsonDeserialize` | `System.Text.Json` deserialize | 112.9006 ns | 3.6018 ns | 0.0024 | 120 B |

*\*String Normalization Trade-Off (`SEC-004` / [ADR-027](adr/adr-027-positioning-zero-allocation-correction.md)): When an input string is already trimmed, lowercased, and in Unicode Normalization Form C (NFC), `StringPrimitive` validation avoids creating a new normalized string (`0 B`). Non-NFC or unnormalized strings allocate 1 canonicalized `string` via `string.Normalize(NormalizationForm.FormC)` (using `stackalloc char[256]` or `ArrayPool<char>.Shared` with `clearArray: true` on span/UTF-8 paths per `SEC-006`).*

### Integration Overhead (`Dapper` & `EF Core`)

| Benchmark | Integration Layer | Mean | Error | Allocated |
|---|---|---:|---:|---:|
| `Dapper_TypeHandler_SetValue` | Dapper parameter binding (`SetValue`) | 1.5402 ns | 0.1076 ns | **0 B** |
| `Dapper_TypeHandler_Parse` | Dapper reader materialization (`Parse`) | 0.5897 ns | 0.1698 ns | **0 B** |
| `EFCore_ValueConverter_ConvertToProvider` | EF Core write conversion | 1.5502 ns | 0.0942 ns | **0 B** |
| `EFCore_ValueConverter_ConvertFromProvider` | EF Core read conversion | 0.5747 ns | 0.1187 ns | **0 B** |

### Running Benchmarks Locally

```bash
dotnet run --project benchmarks/EricksonLopez.DomainPrimitives.Benchmarks/EricksonLopez.DomainPrimitives.Benchmarks.csproj \
  --configuration Release --framework net10.0 -- --filter "*" --exporters json markdown
```

---

## 2. Struct Layout & Memory Footprint

To achieve **100% invariant safety** and eliminate uninitialized struct vulnerabilities (`default(T)`), generated primitives incorporate a dedicated `private readonly bool _isInitialized;` field (e.g. in `StrongId<T>`, `NumericPrimitive`, and `DatePrimitive`).

### Alignment & Padding Trade-off (64-bit Architecture)
* **`StrongId<Guid>` Layout:**
  - Backing `System.Guid`: 16 bytes.
  - Initialized flag `bool _isInitialized`: 1 byte.
  - Alignment padding (to 8-byte boundary on 64-bit CLR): 7 bytes.
  - Total struct size (`Unsafe.SizeOf<T>()`): **24 bytes**.
* **Measured Iteration Throughput (`StructLayoutBenchmark`, .NET 10.0.14):**
  - `IterateDefault` (`ArraySize=10000`): `11.11 μs`, **0 B** allocated.
  - `IterateDefault` (`ArraySize=100000`): `111.42 μs`, **0 B** allocated.
* **Architectural Rationale:**
  - The 7 bytes of internal padding are a deliberate, zero-allocation trade-off on modern 64-bit runtimes that prevents invalid default instances from accessing `.Value` or corrupting domain logic.
  - Equality and comparison operations use hardware-accelerated comparisons without boxing or heap allocations.
  - Collections of primitives benefit from contiguous stack and memory cache locality with zero GC pressure.
