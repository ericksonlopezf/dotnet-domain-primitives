```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
AMD Ryzen 7 9800X3D 4.70GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.403
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=3  WarmupCount=2  

```
| Method                         | Mean        | Error      | StdDev    | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |------------:|-----------:|----------:|------------:|------:|--------:|-------:|----------:|------------:|
| RawGuid                        |   0.0049 ns |  0.1492 ns | 0.0082 ns |   0.0004 ns |     ? |       ? |      - |         - |           ? |
| PrimitiveGuid                  |   0.5808 ns |  0.1684 ns | 0.0092 ns |   0.5828 ns |     ? |       ? |      - |         - |           ? |
| PrimitiveGuid_TryParse         |  13.0801 ns |  1.0473 ns | 0.0574 ns |  13.0478 ns |     ? |       ? |      - |         - |           ? |
| PrimitiveEmail_Create          |  57.5701 ns |  3.7457 ns | 0.2053 ns |  57.5313 ns |     ? |       ? |      - |         - |           ? |
| PrimitiveEmail_JsonSerialize   | 115.0044 ns | 12.1085 ns | 0.6637 ns | 114.7226 ns |     ? |       ? | 0.0012 |      64 B |           ? |
| PrimitiveEmail_JsonDeserialize | 112.9006 ns |  3.6018 ns | 0.1974 ns | 112.9503 ns |     ? |       ? | 0.0024 |     120 B |           ? |
