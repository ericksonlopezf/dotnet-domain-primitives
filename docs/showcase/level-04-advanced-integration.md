# Level 04 — Advanced Integration (`AspNetCore` & Source Generators)

> **Executable Source:** [`Level04_AdvancedIntegration.cs`](../../samples/EricksonLopez.DomainPrimitives.Showcase/Levels/Level04_AdvancedIntegration.cs)

## 1. Purpose & Invariant
Exercise the complete ASP.NET Core HTTP boundary stack without reflection:
- `AddDomainPrimitivesModelBinding` overloads (`IServiceCollection`, `IMvcBuilder`, `MvcOptions`) and `RemoveGuidRouteConstraints`.
- Source-generated `GeneratedDomainPrimitiveModelBinderProvider` + fallback `DomainPrimitiveFallbackModelBinderProvider` and `DomainPrimitiveModelBinder<T>`.
- `DefaultDomainPrimitiveActionFilter` guarding both MVC actions (`IActionFilter`) and Minimal APIs (`IEndpointFilter`) against `IsDefault == true`.
- `RemoveGuidRouteConstraintConvention` converting invalid route GUID inputs into `400 Bad Request` instead of `404`.
- `DomainPrimitiveValidator` (`Validate`, `ValidateSingle`) and `[DomainPrimitiveValidation<TPrimitive, TValue>]`.

## 2. Executed Walkthrough
```csharp
using EricksonLopez.DomainPrimitives.AspNetCore;
using EricksonLopez.DomainPrimitives.AspNetCore.Generated;
using EricksonLopez.DomainPrimitives.AspNetCore.Routing;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddDomainPrimitivesModelBinding();
services.AddGeneratedDomainPrimitivesModelBinding();
services.AddControllers().AddDomainPrimitivesModelBinding();

var mvcOptions = new MvcOptions();
mvcOptions.AddDomainPrimitivesModelBinding();
mvcOptions.RemoveGuidRouteConstraints();

var validationErrors = DomainPrimitiveValidator.Validate<CustomerEmail, string>("bad-email", "Email");
bool singleValid = DomainPrimitiveValidator.ValidateSingle<CustomerEmail, string>("ok@example.com", "Email") is null;
```

---
[Previous: Level 03](level-03-real-use-cases.md) | [Index](readme.md) | [Next: Level 05 — Execution Mechanics & Batching](level-05-processing.md)
