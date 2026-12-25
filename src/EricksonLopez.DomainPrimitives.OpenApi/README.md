# EricksonLopez.DomainPrimitives.OpenApi

OpenAPI and Swashbuckle schema integration for `EricksonLopez.DomainPrimitives`, bundling `EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators` to emit zero-reflection, Native AOT-compatible schema filters and transformers at compile time.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-domain-primitives#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-domain-primitives/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/domain-primitives)

## Installation

```bash
dotnet add package EricksonLopez.DomainPrimitives.OpenApi
```

## Quick Start

Register the source-generated `DomainPrimitivesSchemaFilter` with Swashbuckle (or `DomainPrimitivesOpenApiSchemaTransformer` when `Microsoft.AspNetCore.OpenApi` is referenced) so primitives serialize as scalar OpenAPI types with length, pattern, range, and enum metadata:

```csharp
using EricksonLopez.DomainPrimitives.OpenApi.Generated;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSwaggerGen(options =>
{
    options.SchemaFilter<DomainPrimitivesSchemaFilter>();
});

// Or, when using Microsoft.AspNetCore.OpenApi:
// builder.Services.AddOpenApi(options =>
// {
//     options.AddSchemaTransformer<DomainPrimitivesOpenApiSchemaTransformer>();
// });
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|:---:|
| `DomainPrimitivesSchemaFilter` | Source-generated Swashbuckle `ISchemaFilter` mapping primitives to scalar OpenAPI `type`, `format`, `minLength`/`maxLength`, `pattern`, `minimum`/`maximum`, and `enum` | ✅ |
| `DomainPrimitivesOpenApiSchemaTransformer` | Source-generated `IOpenApiSchemaTransformer` emitted when `Microsoft.AspNetCore.OpenApi` is present in compilation | ✅ |
| `OpenApiSchemaFilterGenerator` | Bundled Roslyn incremental source generator (`EricksonLopez.DomainPrimitives.OpenApi.SourceGenerators`) emitting schema mappings at compile time | ✅ (Compile-Time) |
