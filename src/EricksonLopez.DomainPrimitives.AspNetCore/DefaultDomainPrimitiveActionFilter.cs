// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EricksonLopez.DomainPrimitives.AspNetCore;

/// <summary>
/// Validates bound MVC action arguments and Minimal API endpoint parameters to reject uninitialized
/// (<c>IsDefault == true</c>) non-nullable domain primitives omitted from incoming request payloads.
/// </summary>
public sealed class DefaultDomainPrimitiveActionFilter : IActionFilter, IOrderedFilter, IEndpointFilter
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo?> PrimitiveIsDefaultCache = new();
    private static readonly ConcurrentDictionary<Type, (PropertyInfo DtoProperty, PropertyInfo IsDefaultProperty)[]> DtoInspectionCache = new();

    /// <summary>
    /// Gets the filter execution order, scheduled prior to ASP.NET Core's built-in <c>ModelStateInvalidFilter</c> (<c>-2000</c>)
    /// so <c>[ApiController]</c> endpoints automatically emit a <c>400 Bad Request</c> problem response.
    /// </summary>
    /// <value>The constant order value <c>-2100</c>.</value>
    public int Order => -2100;

    /// <summary>
    /// Validates bound MVC action arguments prior to action execution and records model errors for uninitialized non-nullable domain primitives.
    /// </summary>
    /// <param name="context">The <see cref="ActionExecutingContext"/> for the current MVC action invocation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public void OnActionExecuting(ActionExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var kvp in context.ActionArguments)
        {
            if (kvp.Value is null)
            {
                continue;
            }

            ValidateArgument(kvp.Key, kvp.Value, context.ModelState);
        }
    }

    /// <summary>
    /// Performs post-action processing after an MVC action executes. This implementation is a no-op.
    /// </summary>
    /// <param name="context">The <see cref="ActionExecutedContext"/> for the completed MVC action invocation.</param>
    public void OnActionExecuted(ActionExecutedContext context)
    {
    }

    /// <summary>
    /// Validates Minimal API endpoint arguments for uninitialized non-nullable domain primitives before invoking <paramref name="next"/>.
    /// </summary>
    /// <param name="context">The <see cref="EndpointFilterInvocationContext"/> for the current endpoint invocation.</param>
    /// <param name="next">The delegate representing the remainder of the endpoint filter pipeline.</param>
    /// <returns>
    /// A <see cref="ValueTask{TResult}"/> representing the asynchronous (or synchronously completed) filter execution.
    /// The result contains a validation problem result when uninitialized primitives are detected, or the response produced by <paramref name="next"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> or <paramref name="next"/> is <see langword="null"/>.</exception>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        Dictionary<string, string[]>? errors = null;

        for (int i = 0; i < context.Arguments.Count; i++)
        {
            var arg = context.Arguments[i];
            if (arg is null)
            {
                continue;
            }

            var modelState = new ModelStateDictionary();
            ValidateArgument($"arg{i}", arg, modelState);
            if (!modelState.IsValid)
            {
                errors ??= new Dictionary<string, string[]>(StringComparer.Ordinal);
                foreach (var entry in modelState)
                {
                    if (entry.Value.Errors.Count > 0)
                    {
                        errors[entry.Key] = entry.Value.Errors.Select(static e => e.ErrorMessage).ToArray();
                    }
                }
            }
        }

        if (errors is not null)
        {
            return Results.ValidationProblem(errors);
        }

        return await next(context).ConfigureAwait(false);
    }

    private static void ValidateArgument(string parameterName, object argument, ModelStateDictionary modelState)
    {
        var argType = argument.GetType();
        if (argType == typeof(string) || argType.IsPrimitive ||
            argType.Namespace?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true ||
            argType.Namespace?.StartsWith("System.", StringComparison.Ordinal) == true)
        {
            return;
        }

        var directIsDefault = GetPrimitiveIsDefaultProperty(argType);
        if (directIsDefault is not null)
        {
            if (directIsDefault.GetValue(argument) is true)
            {
                modelState.TryAddModelError(parameterName, $"The {parameterName} value is required and must be a valid {argType.Name}.");
            }
            return;
        }

        var dtoProps = DtoInspectionCache.GetOrAdd(argType, InspectDtoProperties);

        foreach (var (dtoProp, isDefProp) in dtoProps)
        {
            var val = dtoProp.GetValue(argument);
            if (val is not null && isDefProp.GetValue(val) is true)
            {
                modelState.TryAddModelError(dtoProp.Name, $"The {dtoProp.Name} field is required and must be a valid {dtoProp.PropertyType.Name}.");
            }
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Inspects public properties on bound request DTOs for uninitialized non-nullable domain primitives; NativeAOT apps use generated binders.")]
    private static (PropertyInfo DtoProperty, PropertyInfo IsDefaultProperty)[] InspectDtoProperties(Type t)
    {
        var list = new List<(PropertyInfo, PropertyInfo)>();
        foreach (var prop in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead || prop.GetIndexParameters().Length > 0)
                continue;

            var isDefProp = GetPrimitiveIsDefaultProperty(prop.PropertyType);
            if (isDefProp is not null)
            {
                list.Add((prop, isDefProp));
            }
        }
        return list.ToArray();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Inspects interfaces and custom attributes on value-type primitive arguments; NativeAOT apps use generated binders.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Inspects IsDefault property on domain primitive types; NativeAOT apps use generated binders.")]
    private static PropertyInfo? GetPrimitiveIsDefaultProperty(Type type)
    {
        if (!type.IsValueType || Nullable.GetUnderlyingType(type) is not null)
            return null;

        return PrimitiveIsDefaultCache.GetOrAdd(type, static t =>
        {
            bool isDomainPrimitive = t.GetInterfaces().Any(static i =>
                    i.Name.StartsWith("IDomainPrimitive", StringComparison.Ordinal) &&
                    i.Namespace == "EricksonLopez.DomainPrimitives")
                || Attribute.GetCustomAttributes(t).Any(static a =>
                    a.GetType().Name == "ValueObjectAttribute" &&
                    a.GetType().Namespace == "EricksonLopez.DomainPrimitives");

            return isDomainPrimitive
                ? t.GetProperty("IsDefault", BindingFlags.Public | BindingFlags.Instance)
                : null;
        });
    }
}
