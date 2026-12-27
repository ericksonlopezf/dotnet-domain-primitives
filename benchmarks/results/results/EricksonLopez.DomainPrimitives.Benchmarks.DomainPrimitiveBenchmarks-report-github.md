```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                         | Mean        | Error     | StdDev    | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |------------:|----------:|----------:|---------:|--------:|-------:|----------:|------------:|
| RawGuid                        |   0.1479 ns | 0.0018 ns | 0.0017 ns |     1.00 |    0.02 |      - |         - |          NA |
| PrimitiveGuid                  |   0.2324 ns | 0.0192 ns | 0.0180 ns |     1.57 |    0.12 |      - |         - |          NA |
| PrimitiveGuid_TryParse         |  17.0221 ns | 0.0437 ns | 0.0409 ns |   115.10 |    1.28 |      - |         - |          NA |
| PrimitiveEmail_Create          |  70.7324 ns | 0.2044 ns | 0.1911 ns |   478.27 |    5.34 |      - |         - |          NA |
| PrimitiveEmail_JsonSerialize   | 138.1089 ns | 0.3005 ns | 0.2811 ns |   933.85 |   10.30 | 0.0007 |      64 B |          NA |
| PrimitiveEmail_JsonDeserialize | 152.3901 ns | 0.3420 ns | 0.3199 ns | 1,030.42 |   11.38 | 0.0014 |     120 B |          NA |
