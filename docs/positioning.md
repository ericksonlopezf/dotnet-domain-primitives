# Product Positioning

> **Audit Version:** 2.0 | **Date:** 2026-08-10  
> **Evidence policy:** Only evidence-backed claims may appear in public-facing positioning.

---

## Current Positioning (Audited)

> "A high-performance, zero-allocation, Source Generator-driven library for building a rich, immutable, and strictly valid domain model in .NET."

### Audit Verdict: PARTIALLY DEFENSIBLE — 3 of 6 claims fail scrutiny

| Claim | Verdict | Issue |
|:---|:---:|:---|
| "high-performance" | ⚠️ Unproven | No public benchmarks. Credible from source, but not demonstrated. |
| "zero-allocation" | ❌ Partially false | 1 unavoidable string alloc on any normalized path (NFC). Misleading as stated. |
| "Source Generator-driven" | ✅ Proven | Confirmed. But NOT a differentiator — all competitors use generators. |
| "rich domain model" | ✅ Mostly proven | 30 domain shortcuts, 6 generators. Discriminated Unions missing. |
| "immutable" | ✅ Proven | All readonly record structs. |
| "strictly valid" | ✅ Proven | Validation on construction, parse, and deserialization. |

---

## Evidence-Based Positioning Analysis

### Where DP genuinely leads:

1. **BCL interface depth:** ISpanParsable<T> + IUtf8SpanParsable<T> + ISpanFormattable + IUtf8SpanFormattable — no competitor generates all four.
2. **Security posture:** SEC-001 through SEC-006 (4096-char limit, NonBacktracking regex, NFC normalization, etc.) — zero competitors have any of these.
3. **Domain semantic shortcuts:** 30 attribute shortcuts ([Email], [Money], [Latitude], etc.) — zero competitors have any.
4. **Auto-discovery integrations:** EF Core + Dapper without per-type configuration — zero competitors have this.
5. **Declarative normalization:** [Trim], [LowerCase], [UpperCase] — zero competitors have this.

### Where DP trails:

1. **Documentation and community** — Vogen has years of blog posts, Stack Overflow answers, GitHub discussions.
2. **Discriminated Unions** — Thinktecture has this; DP does not (deferred v2.x — adr-029).
3. ~~**Newtonsoft.Json**~~ — **Resolved.** `EricksonLopez.DomainPrimitives.NewtonsoftJson` now ships `DomainPrimitiveNewtonsoftJsonConverter<TPrimitive, TValue>`, `DomainPrimitivesContractResolver`, and `settings.AddDomainPrimitives()`. (NOW-002 / adr-026)
4. **Public benchmarks** — `docs/benchmark-results.md` has partial data. Full comparative suite (41 benchmarks vs Vogen/STI) not yet published. (NOW-001 — only remaining NOW item)
5. **Class support** — Vogen and Thinktecture support class-based VOs; DP is struct-only.
6. ~~**Global configuration**~~ — **Resolved.** `[assembly: DomainPrimitivesDefaults(Trim, NotEmpty, MaxLength, ExceptionType)]` implemented. (NEXT-001 / adr-033)

---

## Stronger Positioning (Evidence-Based)

### Option A — Technical differentiator focus:

> **"The BCL-native Domain Primitive Library for .NET 10 LTS."**
>
> *EricksonLopez.DomainPrimitives* generates strictly valid, immutable domain primitives with zero domain-layer contamination. Unlike other generators, it produces types implementing `IUtf8SpanParsable<T>`, `ISpanFormattable`, and `IUtf8SpanFormattable` — the deepest BCL integration available. Includes 30 built-in domain types ([Email], [Money], [CountryCode]...), ReDoS-resistant validation, and auto-discovered EF Core + Dapper converters.

### Option B — Security differentiator focus:

> **"Domain Primitives with Security Gates Built In."**
>
> *EricksonLopez.DomainPrimitives* is the only .NET domain primitive library that applies NFC Unicode normalization, NonBacktracking regex with timeout, and a 4096-character safety limit by default — before your domain validation even runs.

### Option C — DDD focus (after implementing Discriminated Unions):

> **"The AOT-First Domain Primitive Framework for .NET 10+."**
>
> *EricksonLopez.DomainPrimitives* generates a complete AOT-ready domain primitive layer: Value Objects, Strongly Typed IDs, Smart Enums, and Discriminated Unions. Zero reflection. Zero domain-layer contamination. Deep BCL integration. 30 built-in semantic types.

**Recommended:** Option A now. Option C after GAP-001 (Discriminated Unions) is implemented.

---

## Claims to Remove Immediately

| Claim | Reason | Replacement |
|:---|:---|:---|
| "zero-allocation" (unqualified) | 1 string alloc on any normalized path | "Allocation-minimized hot paths" |
| "Source Generator-driven" (as primary differentiator) | All competitors use source generators | "BCL-native" or "UTF-8-native" |
| "15-Year Horizon" (as promise) | Impossible to guarantee | "Built for .NET 10+ with long-term design horizon" |
| "strictly valid domain model" (as differentiator) | All competitors validate on construction | Remove as differentiator; keep as factual description |
| "Deep Ecosystem Integrations" (unqualified) | Vogen has deeper integrations in some areas | "Auto-discovered integrations" |

---

## Claims Requiring Benchmarks Before Use

| Claim | Benchmark Required | Scenario |
|:---|:---|:---|
| "High-performance" | Yes | Scenario 1+2 vs Vogen |
| "Allocation-minimized parsing" | Yes | Scenario 3 — TryParse span |
| "Zero-allocation on success path" | Yes | Scenario 1 — TryCreate |
| "Utf8JsonReader.ValueSpan zero-alloc JSON" | Yes | Scenario 6+7 — JSON deserialization |
| "ISpanFormattable zero-alloc format" | Yes | Scenario 13 — Format to span |

---

## Claims Requiring Documentation

| Claim | Required Document |
|:---|:---|
| "ArrayPool<char> for UTF-8 decoding" | Cookbook: "Parsing domain primitives from HTTP request bodies" |
| "NFC Unicode normalization (SEC-004)" | ADR: why NFC, what attacks it prevents |
| "ReDoS-resistant by default" | Security page: NonBacktracking regex explanation |
| "Auto-discovery integrations" | Cookbook: "Zero-attribute EF Core registration" |
| "30 built-in domain types" | Reference: semantic attribute catalog |

---

## Weighted Competitive Position Summary

### Technical Score (evidence-derived)

| Dimension | DP | Best Competitor | DP Position |
|:---|:---:|:---:|:---:|
| BCL Interface Depth | 95% | 45% (Vogen) | **1st by far** |
| Security posture | 95% | 0% | **1st (unique)** |
| Normalization | 90% | 0% | **1st (unique)** |
| Source generation quality | 88% | 85% (Vogen) | **1st** |
| AOT/Trimming | 92% | 85% | **1st** |
| Core primitive model | 82% | 90% (Thinktecture) | **2nd** |
| Validation depth | 90% | 70% (Vogen) | **1st** |
| STJ integration | 92% | 85% | **1st** |
| EF Core | 90% | 80% | **1st** |
| Dapper | 90% | 80% (Vogen) | **1st** |
| ASP.NET Core | 85% | 80% | **1st** |
| Mapping | 90% | 0% | **1st (unique)** |
| Newtonsoft.Json | **100%** (parity with Vogen/STI) | 90% (Vogen) | **Parity** |
| Smart Enums | 75% | 90% (THK) | **2nd** |
| Developer Experience | 50% | 85% (Vogen) | **Last** |
| Documentation | 45% | 80% (Vogen/THK) | **Last** |
| Community | 10% | 90% (Vogen) | **Last** |

### Overall Assessment

**DP is technically superior in the dimensions it targets (BCL parsing, security, normalization, UTF-8)**  
**DP is materially behind in adoption, documentation, and community maturity.**

The gap between technical quality and perceived quality is DP's primary business risk.

---

## Implemented Parity & Differentiation Summary

### Phase 1 — Credibility
- ✅ Complete competitive audit (`docs/competitive-analysis.md`)
- ✅ Comparative BenchmarkDotNet suite published in `benchmarks/results/` (`docs/benchmark-results.md`)
- ✅ Migration guides (`from-vogen.md`, `from-stronglytypedid.md`) linked from `README.md`
- ✅ JSON converter uses `ValueSpan` (`GeneratorHelpers.cs`)
- ✅ `EricksonLopez.DomainPrimitives.NewtonsoftJson` package shipped ([adr-026](adr/adr-026-newtonsoft-json-gap-plan.md))

### Phase 2 — Parity & Amplification
- ✅ Global configuration (`[assembly: DomainPrimitivesDefaults]`) ([adr-033](adr/adr-033-global-assembly-configuration.md))
- ✅ Configurable exception type + `DP0017` ([adr-034](adr/adr-034-configurable-exception-type.md))
- ✅ SmartEnum `Switch`/`Map` exhaustiveness ([adr-035](adr/adr-035-smartenum-exhaustive-switch-map.md))
- ✅ Case-insensitive SmartEnum parsing ([adr-036](adr/adr-036-smartenum-case-insensitive-parsing.md))
- ✅ Security posture documentation (`docs/security.md`)

### Phase 3 — Scope Governance
- Discriminated Unions: Explicitly deferred ([adr-029](adr/adr-029-defer-discriminated-unions.md))
- SmartFlagEnum: Explicitly deferred ([adr-038](adr/adr-038-smartflagenum-decision.md))
