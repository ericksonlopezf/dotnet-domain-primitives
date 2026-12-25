; Shipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 1.0.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DP0001 | Correctness | Error | Domain primitive must be partial
DP0002 | Correctness | Error | Domain primitive must be readonly
DP0003 | Correctness | Error | Domain primitive must be a record struct
DP0004 | Correctness | Error | Invalid Regex Pattern
DP0005 | Correctness | Error | Conflicting normalization attributes
DP0006 | Correctness | Error | Invalid constraint bounds
DP0007 | Design | Warning | Avoid uninitialized domain primitive
DP0008 | Correctness | Error | Value object properties must use 'init'
DP0009 | Design | Warning | Missing validation
DP0010 | Performance | Warning | String compared directly with domain primitive
DP0011 | Performance | Warning | String assigned directly from domain primitive without accessing .Value
DP0012 | Design | Warning | Public constructor bypasses domain primitive validation
DP0013 | Design | Info | Possible duplicate domain primitive logic detected

## Release 1.1.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DP0014 | ApiReview | Warning | API Surface Budget Exceeded
DP0015 | ApiReview | Warning | Missing XML Documentation
DP0016 | ApiReview | Warning | Invalid Factory Method Name

## Release 4.0.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DP0017 | Correctness | Error | Invalid DomainPrimitivesDefaults ExceptionType
DP0018 | Design | Warning | ValueObjectMutableCollection
