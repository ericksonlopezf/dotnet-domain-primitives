```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
AMD Ryzen 7 9800X3D 4.70GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.403
  [Host]     : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4
  Job-GVLOGS : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4

EnvironmentVariables=DOTNET_TieredCompilation=0  IterationCount=3  WarmupCount=4  

```
| Method         | ArraySize | Mean      | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------- |---------- |----------:|----------:|---------:|------:|--------:|----------:|------------:|
| **IterateDefault** | **10000**     |  **11.11 μs** |  **4.736 μs** | **0.260 μs** |  **1.00** |    **0.03** |         **-** |          **NA** |
| IterateSize17  | 10000     |  11.17 μs |  4.527 μs | 0.248 μs |  1.01 |    0.03 |         - |          NA |
|                |           |           |           |          |       |         |           |             |
| **IterateDefault** | **100000**    | **111.42 μs** | **43.212 μs** | **2.369 μs** |  **1.00** |    **0.03** |         **-** |          **NA** |
| IterateSize17  | 100000    | 110.27 μs | 18.088 μs | 0.991 μs |  0.99 |    0.02 |         - |          NA |
