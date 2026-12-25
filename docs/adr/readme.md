# Architectural Decision Records (ADRs)

This directory documents all architectural decision records for `EricksonLopez.DomainPrimitives`.

---

## 📜 Index of Decisions

| ADR | Title | Status |
|---|---|---|
| [ADR-000](adr-000-use-markdown-anywhere-architecture-decision-records.md) | Use Markdown Anywhere Architecture Decision Records | Accepted |
| [ADR-001](adr-001-record-structs-for-domain-primitives.md) | Record Structs for Domain Primitives | Accepted |
| [ADR-002](adr-002-use-source-generators-for-domain-primitives.md) | Roslyn Source Generators for Domain Primitives | Accepted |
| [ADR-003](adr-003-trycreate-result-pattern.md) | TryCreate and Result Pattern Synergy | Accepted |
| [ADR-004](adr-004-factory-naming.md) | Factory Method Naming Conventions | Accepted |
| [ADR-005](adr-005-parse-iformatprovider-signature.md) | Parse with IFormatProvider Alignment | Accepted |
| [ADR-006](adr-006-use-validation-error-instead-of-result.md) | ValidationError Design | Accepted |
| [ADR-007](adr-007-zero-allocation-error-model.md) | Zero-Allocation Error Models | Accepted |
| [ADR-008](adr-008-domain-primitive-format-exception.md) | DomainPrimitiveFormatException Design | Deprecated (Superseded by RFC-0003) |
| [ADR-009](adr-009-error-codes-canonicalization.md) | Canonical Error Code Taxonomy | Accepted |
| [ADR-010](adr-010-strict-bcl-alignment.md) | Strict BCL Interface Alignment | Accepted |
| [ADR-011](adr-011-json-inline-generation.md) | Inline JSON Converter Generation | Accepted |
| [ADR-012](adr-012-security-gates.md) | DevSecOps Quality Gates | Accepted |
| [ADR-013](adr-013-static-abstract-interfaces.md) | Static Abstract Generic Interfaces | Accepted |
| [ADR-014](adr-014-mapster-integration.md) | Mapster Compile-Time Mapping Integration | Superseded by ADR-043 |
| [ADR-015](adr-015-meta-package-target-frameworks.md) | Meta-Package Target Frameworks | Accepted |
| [ADR-016](adr-016-target-runtime-primary-vs-minimum.md) | Target Runtime Primary vs Minimum Strategy | Accepted |
| [ADR-017](adr-017-mapster-integration-rationale.md) | Mapster Integration Rationale | Accepted |
| [ADR-018](adr-018-reject-class-based-primitives.md) | Rejection of Class-Based Primitives | Accepted |
| [ADR-019](adr-019-reject-implicit-conversions.md) | Rejection of Implicit Conversions to Underlying Type | Accepted |
| [ADR-020](adr-020-reject-async-validation.md) | Rejection of Async Validation in Domain Primitives | Accepted |
| [ADR-021](adr-021-reject-reflection-getall.md) | Rejection of Reflection-Based GetAll in SmartEnum | Accepted |
| [ADR-022](adr-022-reject-aggregate-entity-support.md) | Rejection of Aggregate/Entity Support | Accepted |
| [ADR-023](adr-023-reject-xml-serialization.md) | Rejection of XML Serialization | Accepted |
| [ADR-024](adr-024-reject-mutable-primitives.md) | Rejection of Mutable Primitives | Accepted |
| [ADR-025](adr-025-reject-result-as-primary-api.md) | Result Pattern Secondary Integration | Accepted |
| [ADR-026](adr-026-newtonsoft-json-gap-plan.md) | Newtonsoft.Json Compatibility Strategy | Accepted |
| [ADR-027](adr-027-positioning-zero-allocation-correction.md) | Positioning & Zero-Allocation Invariant | Accepted |
| [ADR-028](adr-028-differentiation-strategy.md) | Competitive Differentiation Strategy | Accepted |
| [ADR-029](adr-029-defer-discriminated-unions.md) | Deferral of Discriminated Unions | Accepted |
| [ADR-030](adr-030-reject-automapper-integration.md) | Rejection of AutoMapper Integration | Accepted |
| [ADR-031](adr-031-reject-per-property-validation-on-valueobject.md) | Rejection of Per-Property Validation on Complex Value Objects | Accepted |
| [ADR-032](adr-032-exclude-source-generators-mutation-testing.md) | Mutation Testing Policy for Source Generators | Accepted |
| [ADR-033](adr-033-global-assembly-configuration.md) | Global Assembly Generator Configuration | Accepted |
| [ADR-034](adr-034-configurable-exception-type.md) | Configurable Exception Types | Accepted |
| [ADR-035](adr-035-smartenum-exhaustive-switch-map.md) | SmartEnum Exhaustive Switch & Map | Accepted |
| [ADR-036](adr-036-smartenum-case-insensitive-parsing.md) | SmartEnum Case-Insensitive Parsing | Accepted |
| [ADR-037](adr-037-osherove-test-naming-convention-and-ide1006-suppression.md) | Method_Scenario_Result Naming Convention | Accepted |
| [ADR-038](adr-038-smartflagenum-decision.md) | SmartFlagEnum Bitwise Integration | Accepted |
| [ADR-039](adr-039-abstractions-net8-package-strategy.md) | Abstractions Package Strategy | Superseded in v4.0.0 (`net10.0`) |
| [ADR-040](adr-040-dual-paradigm-declarative-generators-vs-prepackaged-catalog.md) | Declarative Generators vs Prepackaged Primitives | Accepted |
| [ADR-041](adr-041-publicapi-shipped-maintenance-policy.md) | PublicAPI Shipped Maintenance Policy | Accepted |
| [ADR-042](adr-042-valueobject-dual-paradigm-documentation.md) | ValueObject Ecosystem Taxonomy | Accepted |
| [ADR-043](adr-043-discontinue-mapster-package.md) | Discontinuation and Removal of Dedicated Mapster Packages | Accepted |
| [ADR-044](adr-044-dapper-sourcegen-referenced-assembly-discovery-and-deny-list.md) | Dapper Source Generator Referenced Assembly Discovery & Deny-List | Accepted |
| [ADR-045](adr-045-analyzer-dp0018-valueobject-collection-immutability.md) | Roslyn Analyzer DP0018 for ValueObject Collection Immutability | Accepted |
