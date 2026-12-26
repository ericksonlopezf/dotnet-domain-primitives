# Level 02 — Configuration, Assembly Defaults & Native AOT Serialization

> **Executable Source:** [`Level02_Configuration.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level02_Configuration.cs)  
> **Assembly Defaults:** [`AssemblyDefaults.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/AssemblyDefaults.cs)  
> **AOT JSON Context:** [`DomainPrimitivesShowcaseJsonContext.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/DomainPrimitivesShowcaseJsonContext.cs)

## 1. Purpose & Invariant
Configure assembly-wide defaults with `[assembly: DomainPrimitivesDefaults(Trim = true, NotEmpty = false, MaxLength = 4096)]`, serialize primitives cleanly under Native AOT via `System.Text.Json` `JsonSerializerContext`, register generated converters via `DomainPrimitivesJsonRegistration.RegisterAll(options)` for external convention-based IDs, and verify legacy opt-in `NewtonsoftJson` interop.

## 2. Executed Walkthrough
```csharp
using System.Text.Json;
using EricksonLopez.DomainPrimitives.Dapper.Generated;
using EricksonLopez.DomainPrimitives.NewtonsoftJson;
using EricksonLopez.DomainPrimitives.Showcase;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Showcase.Support;
using Newtonsoft.Json;

var payload = new ShowcaseCustomerPayload(
    CustomerId.Create(),
    CustomerEmail.Create("dev@example.com"),
    BrandColor.Create("#00FF88"),
    OrderAmount.Create(125.50m),
    OrderStatus.Confirmed,
    MoneyLine.Create("Primary Settlement", "USD"));

// 1. Native AOT System.Text.Json source-generated context
var aotOptions = new JsonSerializerOptions { WriteIndented = true };
ShowcaseAotConverters.RegisterSameAssemblyConverters(aotOptions);
var aotContext = new DomainPrimitivesShowcaseJsonContext(aotOptions);
string json = System.Text.Json.JsonSerializer.Serialize(
    payload,
    aotContext.ShowcaseCustomerPayload);

// 2. Convention-based external ID System.Text.Json registration
var stjOptions = new JsonSerializerOptions();
DomainPrimitivesJsonRegistration.RegisterAll(stjOptions);

// 3. Legacy non-AOT Newtonsoft.Json bridge
var settings = new JsonSerializerSettings().AddDomainPrimitives();
settings.ContractResolver = new DomainPrimitivesContractResolver();
```

---
[Previous: Level 01](level-01-quickstart.md) | [Index](readme.md) | [Next: Level 03 — Real-World Scenarios](level-03-real-use-cases.md)
