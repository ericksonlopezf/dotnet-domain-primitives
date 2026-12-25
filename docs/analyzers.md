# Roslyn Diagnostic Analyzers & Source Generator Diagnostics Reference

`EricksonLopez.DomainPrimitives` ships **18 Roslyn diagnostic analyzers and 5 automated CodeFix providers** (covering 9 rules) in `EricksonLopez.DomainPrimitives.Analyzers`, plus **5 source generator configuration diagnostics** in `EricksonLopez.DomainPrimitives.Generators`.

---

## Diagnostic Rules Summary

| Diagnostic ID | Package | Category | Default Severity | Summary | CodeFix |
|---|---|---|---:|---|---:|
| [`DP0001`](rules/dp0001.md) | `Analyzers` | Correctness | **Error** | Domain primitive type must be declared as `partial` | Yes |
| [`DP0002`](rules/dp0002.md) | `Analyzers` | Correctness | **Error** | Domain primitive type must be declared as `readonly` | Yes |
| [`DP0003`](rules/dp0003.md) | `Analyzers` | Correctness | **Error** | Domain primitive type must be declared as `record struct` | Yes |
| [`DP0004`](rules/dp0004.md) | `Analyzers` | Correctness | **Error** | Invalid regular expression pattern in `[Regex]` attribute | No |
| [`DP0005`](rules/dp0005.md) | `Analyzers` | Correctness | **Error** | Conflicting normalization attributes (e.g., `[LowerCase]` and `[UpperCase]`) | No |
| [`DP0006`](rules/dp0006.md) | `Analyzers` | Correctness | **Error** | Invalid constraint bounds (`Min` cannot be greater than `Max`) | No |
| [`DP0007`](rules/dp0007.md) | `Analyzers` | Design | Warning | Avoid uninitialized domain primitive via `default` constructor | Yes |
| [`DP0008`](rules/dp0008.md) | `Analyzers` | Correctness | **Error** | `[ValueObject]` properties must declare `init` accessors | No |
| [`DP0009`](rules/dp0009.md) | `Analyzers` | Design | Warning | Domain primitive lacks validation rules | Yes |
| [`DP0010`](rules/dp0010.md) | `Analyzers` | Performance | Warning | Raw `string` compared directly with domain primitive using `==` | Yes |
| [`DP0011`](rules/dp0011.md) | `Analyzers` | Performance | Warning | `string` assigned directly from domain primitive without `.Value` | Yes |
| [`DP0012`](rules/dp0012.md) | `Analyzers` | Design | Warning | Public constructor bypasses source-generated domain primitive validation | No |
| [`DP0013`](rules/dp0013.md) | `Analyzers` | Design | Info | Possible duplicate domain primitive logic detected | No |
| [`DP0014`](rules/dp0014.md) | `Analyzers` | ApiReview | Warning | API surface budget exceeded on domain primitive | No |
| [`DP0015`](rules/dp0015.md) | `Analyzers` | ApiReview | Warning | Public member on domain primitive is missing XML documentation | Yes |
| [`DP0016`](rules/dp0016.md) | `Analyzers` | ApiReview | Warning | Custom factory method must be named `Create`, `TryCreate`, `Parse`, or `TryParse` | Yes |
| [`DP0017`](rules/dp0017.md) | `Analyzers` | Correctness | **Error** | Invalid custom exception type in `[DomainPrimitivesDefaults]` | No |
| [`DP0018`](rules/dp0018.md) | `Analyzers` | Design | Warning | `[ValueObject]` property should not use a mutable collection or array | No |
| [`DP1001`](rules/dp1001.md) | `Generators` | Generator | **Error** | Domain primitive type must be declared as `partial` | No |
| [`DP1002`](rules/dp1002.md) | `Generators` | Generator | **Error** | Domain primitive type must be declared as `readonly partial record struct` | No |
| [`DP1003`](rules/dp1003.md) | `Generators` | Generator | **Error** | Unsupported backing type specified for primitive attribute | No |
| [`DP1004`](rules/dp1004.md) | `Generators` | Generator | **Error** | Conflicting attributes combined on domain primitive type | No |
| [`DP1005`](rules/dp1005.md) | `Generators` | Generator | **Error** | Invalid attribute parameter supplied to source generator | No |

---

## CodeFix Providers

Five `CodeFixProvider` classes ship in `EricksonLopez.DomainPrimitives.Analyzers`:
- `StructDeclarationCodeFixProvider`: `DP0001`, `DP0002`, `DP0003`
- `PrimitiveUsageCodeFixProvider`: `DP0007`
- `MissingValidationCodeFixProvider`: `DP0009`
- `StringComparisonCodeFixProvider`: `DP0010`, `DP0011`
- `ApiReviewCodeFixProvider`: `DP0015`, `DP0016`
