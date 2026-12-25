// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;
using EricksonLopez.DomainPrimitives.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.DomainPrimitives.AspNetCore;

/// <summary>
/// Provides extension methods for registering domain primitive model binders, validation filters, and routing conventions in ASP.NET Core MVC.
/// </summary>
public static class DomainPrimitivesMvcBuilderExtensions
{
    /// <summary>
    /// Adds custom model binder support, default-value validation filtering, and route constraint cleanup for domain primitives to MVC options.
    /// </summary>
    /// <param name="options">The <see cref="MvcOptions"/> instance to configure.</param>
    /// <returns>The same <paramref name="options"/> instance for chaining additional configuration.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public static MvcOptions AddDomainPrimitivesModelBinding(this MvcOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!options.ModelBinderProviders.OfType<DomainPrimitiveFallbackModelBinderProvider>().Any())
        {
            options.ModelBinderProviders.Insert(0, new DomainPrimitiveFallbackModelBinderProvider());
        }

        if (!options.Filters.OfType<DefaultDomainPrimitiveActionFilter>().Any())
        {
            options.Filters.Add(new DefaultDomainPrimitiveActionFilter());
        }

        options.RemoveGuidRouteConstraints();
        return options;
    }

    /// <summary>
    /// Registers <see cref="RemoveGuidRouteConstraintConvention"/> on <paramref name="options"/> if not already present.
    /// </summary>
    /// <param name="options">The <see cref="MvcOptions"/> instance to configure.</param>
    /// <returns>The same <paramref name="options"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public static MvcOptions RemoveGuidRouteConstraints(this MvcOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!options.Conventions.OfType<RemoveGuidRouteConstraintConvention>().Any())
        {
            options.Conventions.Add(new RemoveGuidRouteConstraintConvention());
        }

        return options;
    }

    /// <summary>
    /// Configures MVC options on the service collection to register domain primitive model binding, validation filtering, and route conventions.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to configure.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddDomainPrimitivesModelBinding(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.Configure<MvcOptions>(static options => options.AddDomainPrimitivesModelBinding());
    }

    /// <summary>
    /// Adds domain primitive model binding, validation filters, and route conventions to the <see cref="IMvcBuilder"/>.
    /// </summary>
    /// <param name="builder">The <see cref="IMvcBuilder"/> to configure.</param>
    /// <returns>The same <see cref="IMvcBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static IMvcBuilder AddDomainPrimitivesModelBinding(this IMvcBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddDomainPrimitivesModelBinding();
        return builder;
    }
}
