// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.AspNetCore;
using EricksonLopez.DomainPrimitives.AspNetCore.Generated;
using EricksonLopez.DomainPrimitives.AspNetCore.Routing;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 04 - Advanced Integration: ASP.NET Core model binders, action/endpoint filters, DataAnnotations, and route conventions.
/// </summary>
public sealed class Level04_AdvancedIntegration : ILevel
{
    public int LevelNumber => 4;
    public string Title => "Advanced Integration (ASP.NET Core & Generators)";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 04: ADVANCED INTEGRATION (ASP.NET CORE & SOURCE GENERATORS)");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. ServiceCollection, IMvcBuilder & MvcOptions Registration:");
        var services = new ServiceCollection();
        services.AddDomainPrimitivesModelBinding();
        services.AddGeneratedDomainPrimitivesModelBinding();
        var mvcBuilder = services.AddControllers();
        mvcBuilder.AddDomainPrimitivesModelBinding();

        var mvcOptions = new MvcOptions();
        mvcOptions.AddDomainPrimitivesModelBinding();
        mvcOptions.RemoveGuidRouteConstraints();
        Console.WriteLine($"   ModelBinderProviders={mvcOptions.ModelBinderProviders.Count}, Filters={mvcOptions.Filters.Count}, Conventions={mvcOptions.Conventions.Count}");

        Console.WriteLine("\n2. Source-Generated & Fallback IModelBinderProvider + DomainPrimitiveModelBinder<T>:");
        var metadataProvider = new EmptyModelMetadataProvider();
        var generatedProvider = new GeneratedDomainPrimitiveModelBinderProvider();
        var fallbackProvider = new DomainPrimitiveFallbackModelBinderProvider();
        var ctx = new TestModelBinderProviderContext(metadataProvider.GetMetadataForType(typeof(CustomerEmail)));
        IModelBinder? genBinder = generatedProvider.GetBinder(ctx);
        IModelBinder? fbBinder = fallbackProvider.GetBinder(ctx);
        Console.WriteLine($"   GeneratedBinder={genBinder?.GetType().Name}, FallbackBinder={fbBinder?.GetType().Name}");

        var bindingContext = new DefaultModelBindingContext
        {
            ModelMetadata = metadataProvider.GetMetadataForType(typeof(CustomerEmail)),
            ModelName = "email",
            ModelState = new ModelStateDictionary(),
            ValueProvider = new SimpleTestValueProvider("email", "  API.User@Enterprise.COM ")
        };
        await (genBinder ?? fbBinder!).BindModelAsync(bindingContext);
        Console.WriteLine($"   BindModelAsync IsModelSet={bindingContext.Result.IsModelSet}, Value={bindingContext.Result.Model}");

        Console.WriteLine("\n3. DefaultDomainPrimitiveActionFilter (MVC IActionFilter + Minimal API IEndpointFilter):");
        var filter = new DefaultDomainPrimitiveActionFilter();
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        var executingContext = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?> { ["customerId"] = CustomerId.Empty },
            controller: new object());
        filter.OnActionExecuting(executingContext);
        filter.OnActionExecuted(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
        Console.WriteLine($"   ActionFilter Order={filter.Order}, Default-ID ModelState.IsValid={executingContext.ModelState.IsValid}");

        var endpointCtx = EndpointFilterInvocationContext.Create(new DefaultHttpContext(), CustomerEmail.Create("ok@example.com"));
        object? endpointResult = await filter.InvokeAsync(endpointCtx, _ => ValueTask.FromResult<object?>("OK"));
        Console.WriteLine($"   EndpointFilter InvokeAsync result={endpointResult}");

        Console.WriteLine("\n4. RemoveGuidRouteConstraintConvention & DataAnnotations Validation:");
        var appModel = new ApplicationModel();
        var controllerModel = new ControllerModel(typeof(SampleOrdersController).GetTypeInfo(), Array.Empty<object>());
        var actionModel = new ActionModel(typeof(SampleOrdersController).GetMethod(nameof(SampleOrdersController.GetById))!, Array.Empty<object>());
        actionModel.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel(new RouteAttribute("orders/{id:guid}"))
        });
        controllerModel.Actions.Add(actionModel);
        appModel.Controllers.Add(controllerModel);
        var routeConvention = new RemoveGuidRouteConstraintConvention();
        routeConvention.Apply(appModel);
        Console.WriteLine($"   Stripped route template='{actionModel.Selectors[0].AttributeRouteModel!.Template}'");

        var dto = new CreateCustomerDto { Email = "bad-email", Amount = 10m };
        var validationResults = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), validationResults, validateAllProperties: true);
        var singleCheck = DomainPrimitiveValidator.ValidateSingle<CustomerEmail, string>("user@example.com", nameof(CreateCustomerDto.Email));
        var enumerableChecks = DomainPrimitiveValidator.Validate<CustomerEmail, string>("invalid", nameof(CreateCustomerDto.Email));
        Console.WriteLine($"   DataAnnotations invalid count={validationResults.Count}, ValidateSingle={singleCheck == ValidationResult.Success}, Validate={System.Linq.Enumerable.Count(enumerableChecks)}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 04 Advanced Integration completed successfully.");
        Console.ResetColor();
    }

    private sealed class CreateCustomerDto
    {
        [DomainPrimitiveValidation<CustomerEmail, string>]
        public string Email { get; set; } = string.Empty;

        [DomainPrimitiveValidation<OrderAmount, decimal>]
        public decimal Amount { get; set; }
    }

    private sealed class SampleOrdersController
    {
        private readonly string _routePrefix = "orders";

        public string GetById(OrderId id) => $"{_routePrefix}/{id}";
    }

    private sealed class TestModelBinderProviderContext : ModelBinderProviderContext
    {
        public TestModelBinderProviderContext(ModelMetadata metadata) => Metadata = metadata;
        public override BindingInfo BindingInfo => new();
        public override ModelMetadata Metadata { get; }
        public override IModelMetadataProvider MetadataProvider => new EmptyModelMetadataProvider();
        public override IModelBinder CreateBinder(ModelMetadata metadata) => throw new NotSupportedException();
    }

    private sealed class SimpleTestValueProvider : IValueProvider
    {
        private readonly string _key;
        private readonly string _value;
        public SimpleTestValueProvider(string key, string value) { _key = key; _value = value; }
        public bool ContainsPrefix(string prefix) => string.Equals(prefix, _key, StringComparison.OrdinalIgnoreCase);
        public ValueProviderResult GetValue(string key)
            => string.Equals(key, _key, StringComparison.OrdinalIgnoreCase)
                ? new ValueProviderResult(_value, CultureInfo.InvariantCulture)
                : ValueProviderResult.None;
    }
}
