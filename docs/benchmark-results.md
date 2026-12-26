# Benchmark Results

> **Baseline captured:** 2026-12-08 (`baseline.json`) / Latest run: .NET 10.0.14  
> **Hardware:** AMD Ryzen 7 9800X3D 4.70GHz, 1 CPU, 8 logical and 8 physical cores (Windows 11)  
> **Runtime:** .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4  
> **BenchmarkDotNet:** v0.15.8  
> **Raw results:** [`DomainPrimitiveBenchmarks-report-github.md`](../benchmarks/results/results/EricksonLopez.DomainPrimitives.Benchmarks.DomainPrimitiveBenchmarks-report-github.md) · [`ComparativeBenchmarks-report-github.md`](../benchmarks/results/results/EricksonLopez.DomainPrimitives.Benchmarks.ComparativeBenchmarks-report-github.md) · [`StructLayoutBenchmark-report-github.md`](../benchmarks/results/results/EricksonLopez.DomainPrimitives.Benchmarks.StructLayoutBenchmark-report-github.md)

---

## Key Performance Results

### Hot Path Benchmark Summary

| Benchmark | Mean | Allocated | Zero-alloc? |
|-----------|------|-----------|-------------|
| `RawGuid` (baseline — no wrapper) | 0.0049 ns | 0 B | ✅ |
| `PrimitiveGuid.Create(Guid)` | 0.5808 ns | 0 B | ✅ **Zero allocation** |
| `PrimitiveGuid.TryParse(string)` | 13.0801 ns | 0 B | ✅ **Zero allocation** |
| `EmailAddress.Create(string)` (pre-normalized ASCII) | 57.5701 ns | 0 B | ✅ (1 alloc on non-NFC input per ADR-027) |
| `EmailAddress` JSON serialize | 115.0044 ns | 64 B | ⚠️ JSON writer string output |
| `EmailAddress` JSON deserialize | 112.9006 ns | 120 B | ⚠️ JSON deserializer string allocation |

> **Note:** JSON allocation is from the `Utf8JsonReader`/`Utf8JsonWriter` infrastructure, not from the domain primitive itself. The `TryParse` hot path (called internally during deserialization) is zero-allocation. `EmailAddress.Create` incurs 1 allocation for `string.Normalize(NormalizationForm.FormC)` per SEC-004. See [adr-027](adr/adr-027-positioning-zero-allocation-correction.md).

### Key Claims Verified

| Claim | Status | Evidence |
|-------|--------|---------|
| `Create(Guid)` — **zero allocation** | ✅ VERIFIED | `Allocated: -` |
| `TryParse(string)` — **zero allocation** | ✅ VERIFIED | `Allocated: -` |
| `Create(string)` with NFC normalization — **1 alloc** (Email) | ✅ EXPECTED per [ADR-027](adr/adr-027-positioning-zero-allocation-correction.md) | `string.Normalize(FormC)` allocates |
| Comparable to raw primitive performance | ✅ VERIFIED | PrimitiveGuid ≈ RawGuid |

---

## Running Benchmarks

```bash
cd benchmarks/EricksonLopez.DomainPrimitives.Benchmarks
dotnet run -c Release --framework net10.0 -- --filter "*" --exporters json markdown
```

Results are written to `BenchmarkDotNet.Artifacts/results/`. Copy them to `benchmarks/results/` for archival.

---

## Comparative Results vs. Competitors

The following results compare `[StrongId<Guid>]` against raw `System.Guid` and popular industry alternatives.

### Creation and Parsing

| Method | Create (Mean) | Parse (Mean) | Allocated |
|--------|--------------:|-------------:|----------:|
| **Raw Guid** (baseline) | 0.0017 ns | 12.6555 ns | **0 B** |
| **DomainPrimitives** | **0.3872 ns** | **13.1783 ns** | **0 B** |
| StronglyTypedId | 0.0000 ns | 12.5268 ns | **0 B** |
| Vogen | 0.1932 ns | 13.3755 ns | **0 B** |
| Meziantou | 0.0090 ns | 33.2477 ns | **0 B** |
| TinyTypes | 0.0092 ns | 13.5017 ns | **0 B** |
| ValueOf | 3.8261 ns | 16.8202 ns | 32 B |

### `ToString()` Performance

| Method | Mean | Allocated |
|--------|-----:|----------:|
| **Raw Guid** (baseline) | 4.5096 ns | 96 B |
| **DomainPrimitives** | **6.1125 ns** | **96 B** |
| Vogen | 4.7076 ns | 96 B |
| StronglyTypedId | 4.7204 ns | 96 B |
| ValueOf | 4.8222 ns | 96 B |
| Meziantou | 23.4462 ns | 248 B |
| TinyTypes | 2.2511 ns | 32 B |

### BCL Span & UTF-8 Zero-Allocation Paths

| Benchmark | Interface | Mean | Allocated | Zero-alloc? |
|---|---|---:|---:|:---:|
| `DomainPrimitives_TryParse` | `IParsable<T>` | 13.2729 ns | **0 B** | ✅ |
| `DomainPrimitives_SpanParse` | `ISpanParsable<T>` | 14.2871 ns | **0 B** | ✅ |
| `DomainPrimitives_Utf8SpanParse` | `IUtf8SpanParsable<T>` | 13.7491 ns | **0 B** | ✅ |
| `DomainPrimitives_SpanFormat` | `ISpanFormattable` | 2.3129 ns | **0 B** | ✅ |
| `DomainPrimitives_Utf8SpanFormat` | `IUtf8SpanFormattable` | 2.1295 ns | **0 B** | ✅ |

### Domain Primitives & Operations

| Benchmark | Scenario | Mean | Allocated |
|---|---|---:|---:|
| `StringPrimitive_Email_Create` | Normalization + Validation | 85.8371 ns | **0 B** |
| `StringPrimitive_Email_TryParse` | Fast try parse | 89.6123 ns | **0 B** |
| `NumericPrimitive_Money_Create` | Range validation | 1.3570 ns | **0 B** |
| `NumericPrimitive_Money_Add` | Operator `+` | 3.8935 ns | **0 B** |
| `ValueObject_Create` | Composite (2 strings) | 0.0019 ns | **0 B** |
| `SmartEnum_FromValue` | Static lookup | 1.3592 ns | **0 B** |

### Integration Overhead (EF Core & Dapper)

| Benchmark | Layer | Mean | Allocated |
|---|---|---:|---:|
| `Dapper_TypeHandler_SetValue` | Dapper parameter set | 1.5402 ns | **0 B** |
| `Dapper_TypeHandler_Parse` | Dapper reader materialization | 0.5897 ns | **0 B** |
| `EFCore_ValueConverter_ConvertToProvider` | EF Core write conversion | 1.5502 ns | **0 B** |
| `EFCore_ValueConverter_ConvertFromProvider` | EF Core read conversion | 0.5747 ns | **0 B** |

**Takeaways:**
- Struct-based generators (DomainPrimitives, Vogen, StronglyTypedId) achieve zero heap allocation in `Create` and `Parse`.
- Class-based wrappers like `ValueOf` incur heap allocations (32 B per instance).
- Span-based and UTF-8-based parsing/formatting achieve true zero-allocation (0 bytes allocated).
- EF Core ValueConverters and Dapper TypeHandlers add ~0.57–1.55 ns overhead with zero heap allocation.

---

## Expected Allocations by Scenario

Per the engineering spec §ZERO ALLOCATION IN HOT PATH:

| Scenario | Expected | Pass/Fail |
|----------|---------|-----------|
| `Create(T)` with validation | **0 B** | ✅ Verified (PrimitiveGuid, EmailAddress) |
| `TryCreate(T, ...)` success | **0 B** | ✅ Verified (PrimitiveGuid) |
| `TryParse(string, ...)` success | **0 B** | ✅ Verified |
| `TryParse(ReadOnlySpan<char>)` ≤256 chars | **0 B** (stackalloc) | ✅ Per code review |
| `TryParse(ReadOnlySpan<char>)` >256 chars | **0 B** (ArrayPool) | ✅ Per code review |
| `TryParse(ReadOnlySpan<byte>)` ≤256 chars | **0 B** (stackalloc) | ✅ Per code review |
| `TryFormat(Span<char>)` | **0 B** | ✅ Per code review |
| JSON serialize | **64 B** | ✅ Expected (JSON infra) |
| JSON deserialize | **120 B** | ✅ Expected (JSON infra) |

---

## Regression Gate

Enforced automatically in CI via `.github/workflows/benchmark-regression-gate.yml` and `scripts/verify-benchmark-gate.ps1`:
- **Zero-Allocation Invariant:** Hot-path combinators listed in `ZeroAllocPattern` (`benchmarks/results/baseline.json`) must allocate **0 B**.
- **Latency Threshold:** Mean latency regression must not exceed **5%** relative to `benchmarks/results/baseline.json`.

---

## Historical Results

| Date | Runtime | Hardware | Report |
|------|---------|----------|--------|
| 2026-12-08 | .NET 10.0.14 | AMD Ryzen 7 9800X3D | [Latest Reports](../benchmarks/results/results/) |
