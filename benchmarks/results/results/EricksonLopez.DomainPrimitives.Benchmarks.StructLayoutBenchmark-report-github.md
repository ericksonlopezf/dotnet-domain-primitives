```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method         | ArraySize | Mean      | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|--------------- |---------- |----------:|---------:|---------:|------:|----------:|------------:|
| **IterateDefault** | **10000**     |  **10.42 μs** | **0.013 μs** | **0.011 μs** |  **1.00** |         **-** |          **NA** |
| IterateSize17  | 10000     |  10.41 μs | 0.008 μs | 0.007 μs |  1.00 |         - |          NA |
|                |           |           |          |          |       |           |             |
| **IterateDefault** | **100000**    | **105.60 μs** | **0.110 μs** | **0.098 μs** |  **1.00** |         **-** |          **NA** |
| IterateSize17  | 100000    | 105.48 μs | 0.066 μs | 0.055 μs |  1.00 |         - |          NA |
