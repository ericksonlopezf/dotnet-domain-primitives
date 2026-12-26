```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.9974)
AMD Ryzen 7 9800X3D 4.70GHz, 1 CPU, 8 logical and 8 physical cores
.NET SDK 10.0.403
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v4

Toolchain=InProcessEmitToolchain  IterationCount=3  WarmupCount=2  

```
| Method                                    | Mean       | Error     | StdDev    | Median     | Ratio      | RatioSD   | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|-----------:|-----------:|----------:|-----:|-------:|----------:|------------:|
| RawGuid_Create                            |  0.0017 ns | 0.0133 ns | 0.0007 ns |  0.0014 ns |      1.124 |      0.58 |    2 |      - |         - |          NA |
| DomainPrimitives_Create                   |  0.3872 ns | 0.1233 ns | 0.0068 ns |  0.3838 ns |    261.406 |     87.59 |    6 |      - |         - |          NA |
| Vogen_Create                              |  0.1932 ns | 0.1020 ns | 0.0056 ns |  0.1906 ns |    130.474 |     43.80 |    5 |      - |         - |          NA |
| StronglyTypedId_Create                    |  0.0000 ns | 0.0000 ns | 0.0000 ns |  0.0000 ns |      0.000 |      0.00 |    1 |      - |         - |          NA |
| ValueOf_Create                            |  3.8261 ns | 0.6977 ns | 0.0382 ns |  3.8312 ns |  2,583.307 |    864.93 |   10 | 0.0006 |      32 B |          NA |
| Meziantou_Create                          |  0.0090 ns | 0.0291 ns | 0.0016 ns |  0.0088 ns |      6.054 |      2.25 |    4 |      - |         - |          NA |
| TinyTypes_Create                          |  0.0092 ns | 0.1279 ns | 0.0070 ns |  0.0094 ns |      6.243 |      4.78 |    4 |      - |         - |          NA |
| RawGuid_Parse                             | 12.6555 ns | 0.3941 ns | 0.0216 ns | 12.6498 ns |  8,544.621 |  2,859.85 |   12 |      - |         - |          NA |
| DomainPrimitives_Parse                    | 13.1783 ns | 1.3208 ns | 0.0724 ns | 13.2027 ns |  8,897.652 |  2,978.30 |   12 |      - |         - |          NA |
| Vogen_Parse                               | 13.3755 ns | 0.6741 ns | 0.0369 ns | 13.3601 ns |  9,030.767 |  3,022.61 |   12 |      - |         - |          NA |
| StronglyTypedId_Parse                     | 12.5268 ns | 0.3841 ns | 0.0211 ns | 12.5154 ns |  8,457.719 |  2,830.76 |   12 |      - |         - |          NA |
| ValueOf_Parse                             | 16.8202 ns | 2.2308 ns | 0.1223 ns | 16.7798 ns | 11,356.532 |  3,801.68 |   12 | 0.0006 |      32 B |          NA |
| Meziantou_Parse                           | 33.2477 ns | 1.3506 ns | 0.0740 ns | 33.2464 ns | 22,447.941 |  7,513.28 |   14 |      - |         - |          NA |
| TinyTypes_Parse                           | 13.5017 ns | 0.9597 ns | 0.0526 ns | 13.5073 ns |  9,115.988 |  3,051.22 |   12 |      - |         - |          NA |
| DomainPrimitives_EqualityCheck            |  0.5787 ns | 0.1264 ns | 0.0069 ns |  0.5826 ns |    390.720 |    130.84 |    7 |      - |         - |          NA |
| RawGuid_ToString                          |  4.5096 ns | 0.1950 ns | 0.0107 ns |  4.5155 ns |  3,044.735 |  1,019.07 |   10 | 0.0019 |      96 B |          NA |
| DomainPrimitives_ToString                 |  6.1125 ns | 1.5513 ns | 0.0850 ns |  6.0888 ns |  4,126.958 |  1,382.24 |   11 | 0.0019 |      96 B |          NA |
| Vogen_ToString                            |  4.7076 ns | 2.0676 ns | 0.1133 ns |  4.7711 ns |  3,178.448 |  1,066.07 |   10 | 0.0019 |      96 B |          NA |
| StronglyTypedId_ToString                  |  4.7204 ns | 0.4433 ns | 0.0243 ns |  4.7182 ns |  3,187.112 |  1,066.80 |   10 | 0.0019 |      96 B |          NA |
| ValueOf_ToString                          |  4.8222 ns | 1.2216 ns | 0.0670 ns |  4.8300 ns |  3,255.798 |  1,090.46 |   10 | 0.0019 |      96 B |          NA |
| Meziantou_ToString                        | 23.4462 ns | 5.8850 ns | 0.3226 ns | 23.4339 ns | 15,830.195 |  5,301.93 |   13 | 0.0049 |     248 B |          NA |
| TinyTypes_ToString                        |  2.2511 ns | 0.5638 ns | 0.0309 ns |  2.2446 ns |  1,519.860 |    509.04 |    9 | 0.0006 |      32 B |          NA |
| DomainPrimitives_TryParse                 | 13.2729 ns | 0.8455 ns | 0.0463 ns | 13.2578 ns |  8,961.496 |  2,999.48 |   12 |      - |         - |          NA |
| DomainPrimitives_SpanParse                | 14.2871 ns | 0.8169 ns | 0.0448 ns | 14.2988 ns |  9,646.270 |  3,228.65 |   12 |      - |         - |          NA |
| DomainPrimitives_Utf8SpanParse            | 13.7491 ns | 0.7558 ns | 0.0414 ns | 13.7557 ns |  9,283.023 |  3,107.06 |   12 |      - |         - |          NA |
| DomainPrimitives_SpanFormat               |  2.3129 ns | 0.1336 ns | 0.0073 ns |  2.3154 ns |  1,561.632 |    522.68 |    9 |      - |         - |          NA |
| DomainPrimitives_Utf8SpanFormat           |  2.1295 ns | 0.2245 ns | 0.0123 ns |  2.1239 ns |  1,437.794 |    481.28 |    9 |      - |         - |          NA |
| StringPrimitive_Email_Create              | 85.8371 ns | 5.5647 ns | 0.3050 ns | 85.8633 ns | 57,954.853 | 19,397.93 |   16 |      - |         - |          NA |
| StringPrimitive_Email_TryParse            | 89.6123 ns | 7.6509 ns | 0.4194 ns | 89.6138 ns | 60,503.744 | 20,251.75 |   16 |      - |         - |          NA |
| NumericPrimitive_Money_Create             |  1.3570 ns | 0.1582 ns | 0.0087 ns |  1.3546 ns |    916.240 |    306.70 |    8 |      - |         - |          NA |
| NumericPrimitive_Money_Add                |  3.8935 ns | 0.1277 ns | 0.0070 ns |  3.8951 ns |  2,628.811 |    879.85 |   10 |      - |         - |          NA |
| ValueObject_Create                        |  0.0019 ns | 0.0297 ns | 0.0016 ns |  0.0026 ns |      1.257 |      1.08 |    3 |      - |         - |          NA |
| SmartEnum_FromValue                       |  1.3592 ns | 0.1129 ns | 0.0062 ns |  1.3570 ns |    917.716 |    307.18 |    8 |      - |         - |          NA |
| RawGuid_JsonSerialize                     | 53.1511 ns | 2.3218 ns | 0.1273 ns | 53.1041 ns | 35,886.128 | 12,011.05 |   15 | 0.0020 |     104 B |          NA |
| RawGuid_JsonDeserialize                   | 48.9643 ns | 2.0037 ns | 0.1098 ns | 48.9693 ns | 33,059.371 | 11,064.91 |   15 |      - |         - |          NA |
| DomainPrimitives_JsonSerialize            | 54.6146 ns | 1.3081 ns | 0.0717 ns | 54.6427 ns | 36,874.265 | 12,341.60 |   15 | 0.0020 |     104 B |          NA |
| DomainPrimitives_JsonDeserialize          | 50.8153 ns | 2.5751 ns | 0.1412 ns | 50.8920 ns | 34,309.081 | 11,483.30 |   15 |      - |         - |          NA |
| Dapper_TypeHandler_SetValue               |  1.5402 ns | 0.1076 ns | 0.0059 ns |  1.5415 ns |  1,039.889 |    348.06 |    8 |      - |         - |          NA |
| Dapper_TypeHandler_Parse                  |  0.5897 ns | 0.1698 ns | 0.0093 ns |  0.5950 ns |    398.126 |    133.37 |    7 |      - |         - |          NA |
| EFCore_ValueConverter_ConvertToProvider   |  1.5502 ns | 0.0942 ns | 0.0052 ns |  1.5484 ns |  1,046.619 |    350.31 |    8 |      - |         - |          NA |
| EFCore_ValueConverter_ConvertFromProvider |  0.5747 ns | 0.1187 ns | 0.0065 ns |  0.5757 ns |    388.009 |    129.92 |    7 |      - |         - |          NA |
