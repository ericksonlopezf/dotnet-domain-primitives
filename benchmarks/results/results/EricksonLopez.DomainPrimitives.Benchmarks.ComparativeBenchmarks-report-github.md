```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4

Job=.NET 10.0  Runtime=.NET 10.0  Toolchain=net10.0  

```
| Method                                    | Mean        | Error     | StdDev    | Median      | Ratio     | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------ |------------:|----------:|----------:|------------:|----------:|--------:|-----:|-------:|----------:|------------:|
| RawGuid_Create                            |   0.0209 ns | 0.0035 ns | 0.0031 ns |   0.0211 ns |     1.020 |    0.20 |    3 |      - |         - |          NA |
| DomainPrimitives_Create                   |   0.1874 ns | 0.0039 ns | 0.0035 ns |   0.1877 ns |     9.132 |    1.28 |    4 |      - |         - |          NA |
| Vogen_Create                              |   0.0138 ns | 0.0012 ns | 0.0011 ns |   0.0135 ns |     0.671 |    0.11 |    2 |      - |         - |          NA |
| StronglyTypedId_Create                    |   0.0000 ns | 0.0000 ns | 0.0000 ns |   0.0000 ns |     0.001 |    0.00 |    1 |      - |         - |          NA |
| ValueOf_Create                            |   6.5560 ns | 0.0862 ns | 0.0807 ns |   6.5773 ns |   319.443 |   44.47 |   12 | 0.0004 |      32 B |          NA |
| Meziantou_Create                          |   0.0153 ns | 0.0026 ns | 0.0021 ns |   0.0155 ns |     0.744 |    0.14 |    2 |      - |         - |          NA |
| TinyTypes_Create                          |   0.0000 ns | 0.0001 ns | 0.0001 ns |   0.0000 ns |     0.002 |    0.00 |    1 |      - |         - |          NA |
| RawGuid_Parse                             |  15.7007 ns | 0.0380 ns | 0.0336 ns |  15.6856 ns |   765.025 |  106.13 |   14 |      - |         - |          NA |
| DomainPrimitives_Parse                    |  16.7458 ns | 0.0477 ns | 0.0447 ns |  16.7256 ns |   815.949 |  113.19 |   15 |      - |         - |          NA |
| Vogen_Parse                               |  16.2166 ns | 0.0504 ns | 0.0447 ns |  16.1949 ns |   790.161 |  109.63 |   14 |      - |         - |          NA |
| StronglyTypedId_Parse                     |  15.9540 ns | 0.1526 ns | 0.1427 ns |  16.0221 ns |   777.368 |  108.03 |   14 |      - |         - |          NA |
| ValueOf_Parse                             |  19.8514 ns | 0.0718 ns | 0.0672 ns |  19.8368 ns |   967.270 |  134.19 |   17 | 0.0004 |      32 B |          NA |
| Meziantou_Parse                           |  24.8167 ns | 0.0560 ns | 0.0523 ns |  24.8143 ns | 1,209.208 |  167.73 |   18 |      - |         - |          NA |
| TinyTypes_Parse                           |  15.7857 ns | 0.0333 ns | 0.0295 ns |  15.7828 ns |   769.165 |  106.71 |   14 |      - |         - |          NA |
| DomainPrimitives_EqualityCheck            |   0.3380 ns | 0.0050 ns | 0.0044 ns |   0.3378 ns |    16.471 |    2.29 |    6 |      - |         - |          NA |
| RawGuid_ToString                          |  13.8194 ns | 0.3247 ns | 0.4552 ns |  13.7744 ns |   673.355 |   95.85 |   14 | 0.0011 |      96 B |          NA |
| DomainPrimitives_ToString                 |  14.6620 ns | 0.3288 ns | 0.3376 ns |  14.6741 ns |   714.415 |  100.36 |   14 | 0.0011 |      96 B |          NA |
| Vogen_ToString                            |  15.0892 ns | 0.3221 ns | 0.3013 ns |  15.0388 ns |   735.227 |  102.98 |   14 | 0.0011 |      96 B |          NA |
| StronglyTypedId_ToString                  |  13.5883 ns | 0.3217 ns | 0.7831 ns |  13.5976 ns |   662.095 |   99.32 |   14 | 0.0011 |      96 B |          NA |
| ValueOf_ToString                          |  12.3919 ns | 0.2984 ns | 0.6358 ns |  12.2191 ns |   603.804 |   89.17 |   13 | 0.0011 |      96 B |          NA |
| Meziantou_ToString                        |  30.8568 ns | 0.6664 ns | 0.8184 ns |  30.7936 ns | 1,503.515 |  212.06 |   19 | 0.0029 |     248 B |          NA |
| TinyTypes_ToString                        |   6.5481 ns | 0.1811 ns | 0.1860 ns |   6.5511 ns |   319.061 |   45.12 |   12 | 0.0004 |      32 B |          NA |
| DomainPrimitives_TryParse                 |  16.2677 ns | 0.0413 ns | 0.0386 ns |  16.2614 ns |   792.652 |  109.95 |   14 |      - |         - |          NA |
| DomainPrimitives_SpanParse                |  16.2227 ns | 0.0750 ns | 0.0702 ns |  16.2289 ns |   790.457 |  109.68 |   14 |      - |         - |          NA |
| DomainPrimitives_Utf8SpanParse            |  18.9193 ns | 0.0479 ns | 0.0448 ns |  18.9193 ns |   921.850 |  127.87 |   16 |      - |         - |          NA |
| DomainPrimitives_SpanFormat               |   2.1176 ns | 0.0071 ns | 0.0055 ns |   2.1170 ns |   103.183 |   14.32 |    9 |      - |         - |          NA |
| DomainPrimitives_Utf8SpanFormat           |   2.2951 ns | 0.0721 ns | 0.0674 ns |   2.2841 ns |   111.832 |   15.84 |   10 |      - |         - |          NA |
| StringPrimitive_Email_Create              | 112.3714 ns | 0.2399 ns | 0.2004 ns | 112.3121 ns | 5,475.353 |  759.74 |   22 |      - |         - |          NA |
| StringPrimitive_Email_TryParse            | 114.2806 ns | 0.2128 ns | 0.1991 ns | 114.2174 ns | 5,568.381 |  772.36 |   22 |      - |         - |          NA |
| NumericPrimitive_Money_Create             |   1.3611 ns | 0.0039 ns | 0.0030 ns |   1.3606 ns |    66.321 |    9.20 |    7 |      - |         - |          NA |
| NumericPrimitive_Money_Add                |   4.3735 ns | 0.0126 ns | 0.0112 ns |   4.3724 ns |   213.102 |   29.57 |   11 |      - |         - |          NA |
| ValueObject_Create                        |   0.1788 ns | 0.0035 ns | 0.0031 ns |   0.1789 ns |     8.714 |    1.22 |    4 |      - |         - |          NA |
| SmartEnum_FromValue                       |   0.3252 ns | 0.0017 ns | 0.0015 ns |   0.3255 ns |    15.844 |    2.20 |    6 |      - |         - |          NA |
| RawGuid_JsonSerialize                     |  62.0135 ns | 0.3186 ns | 0.2824 ns |  62.0709 ns | 3,021.641 |  419.37 |   20 | 0.0012 |     104 B |          NA |
| RawGuid_JsonDeserialize                   |  68.7067 ns | 0.1592 ns | 0.1490 ns |  68.6805 ns | 3,347.770 |  464.37 |   21 |      - |         - |          NA |
| DomainPrimitives_JsonSerialize            |  62.3361 ns | 0.2336 ns | 0.2071 ns |  62.3023 ns | 3,037.356 |  421.45 |   20 | 0.0012 |     104 B |          NA |
| DomainPrimitives_JsonDeserialize          |  69.6822 ns | 0.1895 ns | 0.1772 ns |  69.6574 ns | 3,395.298 |  470.98 |   21 |      - |         - |          NA |
| Dapper_TypeHandler_SetValue               |   1.4771 ns | 0.0031 ns | 0.0029 ns |   1.4757 ns |    71.974 |    9.98 |    8 |      - |         - |          NA |
| Dapper_TypeHandler_Parse                  |   0.2804 ns | 0.0022 ns | 0.0017 ns |   0.2809 ns |    13.660 |    1.90 |    5 |      - |         - |          NA |
| EFCore_ValueConverter_ConvertToProvider   |   1.4824 ns | 0.0042 ns | 0.0037 ns |   1.4827 ns |    72.233 |   10.02 |    8 |      - |         - |          NA |
| EFCore_ValueConverter_ConvertFromProvider |   0.2844 ns | 0.0076 ns | 0.0071 ns |   0.2831 ns |    13.856 |    1.95 |    5 |      - |         - |          NA |
