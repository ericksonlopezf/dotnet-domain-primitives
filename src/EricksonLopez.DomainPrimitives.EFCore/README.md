# EricksonLopez.DomainPrimitives.EFCore

Entity Framework Core compile-time integration for `EricksonLopez.DomainPrimitives`, bundling `EricksonLopez.DomainPrimitives.EFCore.SourceGenerators` to emit Native AOT-safe `ValueConverter`, `ValueComparer`, and `ConfigureDomainPrimitives()` convention extensions with zero runtime reflection.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-domain-primitives#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-domain-primitives/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/domain-primitives)

## Installation

```bash
dotnet add package EricksonLopez.DomainPrimitives.EFCore
```

## Quick Start

Invoke the source-generated `ConfigureDomainPrimitives()` extension inside `DbContext.ConfigureConventions` to register all discovered domain primitives (including `MaxLength` and `Precision`/`Scale` facets):

```csharp
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using Microsoft.EntityFrameworkCore;

[StrongId<System.Guid>]
public readonly partial record struct OrderId;

[Email]
public readonly partial record struct CustomerEmail;

public sealed class Order
{
    public OrderId Id { get; init; }
    public CustomerEmail Email { get; init; }
}

public sealed class AppDbContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.ConfigureDomainPrimitives();
    }
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|:---:|
| `DomainPrimitivesEFCoreExtensions.ConfigureDomainPrimitives(...)` | Source-generated `ModelConfigurationBuilder` extension configuring `ValueConverter`, `ValueComparer`, max lengths, and decimal precision | ✅ |
| `{Primitive}ValueConverter` | Source-generated `ValueConverter<TPrimitive, TProvider>` mapping between primitives and underlying database column types | ✅ |
| `{Primitive}ValueComparer` | Source-generated `ValueComparer<TPrimitive>` implementing structural equality change tracking | ✅ |
| `EFCoreValueConverterGenerator` | Bundled Roslyn incremental source generator (`EricksonLopez.DomainPrimitives.EFCore.SourceGenerators`) emitting converters at compile time | ✅ (Compile-Time) |
