# EricksonLopez.DomainPrimitives.NewtonsoftJson

Legacy compatibility `Newtonsoft.Json` converters and contract resolver for `EricksonLopez.DomainPrimitives` (`IsAotCompatible=false`, `IsTrimmable=false`). For Native AOT and modern `.NET 10` services, use the source-generated `System.Text.Json` converters bundled in `EricksonLopez.DomainPrimitives`.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-domain-primitives#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-domain-primitives/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/domain-primitives)

> [!WARNING]
> **Native AOT & Trimming Incompatibility:** `Newtonsoft.Json` and this compatibility package rely on runtime reflection (`[RequiresDynamicCode]`, `IsAotCompatible=false`). See [ADR-026](https://github.com/ericksonlopezf/dotnet-domain-primitives/blob/main/docs/adr/adr-026-newtonsoft-json-gap-plan.md).

## Installation

```bash
dotnet add package EricksonLopez.DomainPrimitives.NewtonsoftJson
```

## Quick Start

```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.NewtonsoftJson;
using Newtonsoft.Json;

var settings = new JsonSerializerSettings().AddDomainPrimitives();

CustomerEmail email = CustomerEmail.Create("user@example.com");
string json = JsonConvert.SerializeObject(email, settings);
CustomerEmail? restored = JsonConvert.DeserializeObject<CustomerEmail>(json, settings);

[Email]
public readonly partial record struct CustomerEmail;
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|:---:|
| `NewtonsoftJsonExtensions.AddDomainPrimitives(...)` | Registers `DomainPrimitiveUniversalNewtonsoftJsonConverter` on `JsonSerializerSettings` or `JsonSerializer` | ❌ |
| `DomainPrimitiveUniversalNewtonsoftJsonConverter` | Reflection-based `JsonConverter` handling all `IDomainPrimitive<TSelf, TValue>` types via `TryCreate` / `Value` | ❌ |
| `DomainPrimitiveNewtonsoftJsonConverter<TPrimitive, TValue>` | Typed `JsonConverter<TPrimitive>` for explicit converter registration | ❌ |
| `DomainPrimitivesContractResolver` | `DefaultContractResolver` automatically binding `DomainPrimitiveNewtonsoftJsonConverter<,>` for primitive types | ❌ |
