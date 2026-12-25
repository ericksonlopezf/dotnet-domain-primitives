# Architecture Review & Governance Checklist

---

## 1. Governance Review Checklist

- [x] Zero functional dependencies in core `EricksonLopez.DomainPrimitives.Abstractions`.
- [x] All primitives implemented as `readonly partial struct` for zero GC allocations.
- [x] All converters and analyzers isolated in dedicated satellite packages.
- [x] Pure `.NET 10 LTS` (`net10.0`) runtime baseline with full NativeAOT compatibility (`netstandard2.0` exclusively for Roslyn analyzers and source generators).
- [x] 100% English documentation with kebab-case naming.
