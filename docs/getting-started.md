# Getting Started Guide — `EricksonLopez.DomainPrimitives`

## 1. Prerequisites & Toolchain

- **.NET 10 SDK** (`10.0.100` or later, pinned in [`global.json`](../global.json) with `rollForward: latestFeature`).
- C# 14 (`<LangVersion>14.0</LangVersion>`) with `<Nullable>enable</Nullable>` and `<ImplicitUsings>disable</ImplicitUsings>`.

## 2. Package Selection

Choose only the packages required by each layer of your Clean Architecture solution:

- **Domain Layer (no source generation needed):** install `EricksonLopez.DomainPrimitives.Abstractions` (zero dependencies, interfaces and attributes only).
- **Domain / Application Layer (recommended core):** install `EricksonLopez.DomainPrimitives` (bundles `Abstractions`, `Generators`, and `Analyzers`).
- **Presentation / Persistence Adapters:** install `AspNetCore`, `EFCore`, `Dapper`, `OpenApi`, or legacy `NewtonsoftJson` (`EX-AOT-PARTIAL`) only in Infrastructure/API projects.
- **Test Projects:** install `EricksonLopez.DomainPrimitives.Testing` (`EX-AOT-PARTIAL`, test-only assertions, `DomainPrimitiveTestBuilder`, and `DomainPrimitiveFakeFactory`).

```bash
dotnet add package EricksonLopez.DomainPrimitives
```

## 3. Defining Strongly-Typed Domain Primitives

Declare a `readonly partial record struct` decorated with any built-in domain primitive attribute:

```csharp
using System;
using EricksonLopez.DomainPrimitives;

namespace MyApp.Domain;

[Email]
public readonly partial record struct CustomerEmail;

[StrongId<Guid>]
public readonly partial record struct OrderId;

[Money]
public readonly partial record struct InvoiceTotal;
```

## 4. Validating and Instantiating Primitives

```csharp
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

// Non-throwing validation at application boundaries
if (CustomerEmail.TryCreate("  alice@example.com ", out CustomerEmail email, out PrimitiveError error))
{
    Console.WriteLine(email.Value); // "alice@example.com"
}
else
{
    Console.WriteLine($"{error.Code}: {error.Message}");
}

// Generating a new strongly-typed ID
OrderId orderId = OrderId.Create();
```

## 5. Ecosystem Integrations & Lifetimes

- **ASP.NET Core (`Singleton` / `Scoped` MVC & Minimal APIs):** `builder.Services.AddDomainPrimitivesModelBinding();` registers stateless model binder providers and validation filters.
- **EF Core (`Scoped` `DbContext`):** Call `configurationBuilder.ConfigureDomainPrimitives();` inside `DbContext.ConfigureConventions`.
- **Dapper (Process-wide startup):** Call `DapperDomainPrimitivesRegistration.RegisterAll();` once at startup (idempotent and thread-safe).
- **OpenAPI:** Register `options.SchemaFilter<DomainPrimitivesSchemaFilter>();` in `AddSwaggerGen(...)` or `DomainPrimitivesOpenApiSchemaTransformer` in Microsoft OpenAPI.

## 6. Running the Interactive Showcase

Verify every feature end-to-end by running the executable showcase across Levels `00`–`11`:

```bash
dotnet run --project samples/EricksonLopez.DomainPrimitives.Showcase/EricksonLopez.DomainPrimitives.Showcase.csproj -c Release -- --all
```
