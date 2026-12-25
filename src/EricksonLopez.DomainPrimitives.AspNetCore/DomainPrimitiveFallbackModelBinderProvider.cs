// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EricksonLopez.DomainPrimitives.AspNetCore;

/// <summary>
/// Provides a runtime fallback <see cref="IModelBinderProvider"/> that binds domain primitive parameters
/// (including <see cref="Nullable{T}"/> domain primitives) when a source-generated provider is not registered ahead of it.
/// </summary>
public sealed class DomainPrimitiveFallbackModelBinderProvider : IModelBinderProvider
{
    private static readonly ConcurrentDictionary<Type, IModelBinder?> BinderCache = new();

    /// <summary>
    /// Returns a <see cref="DomainPrimitiveModelBinder{T}"/> when the model metadata represents a domain primitive value type; otherwise, <see langword="null"/>.
    /// </summary>
    /// <param name="context">The <see cref="ModelBinderProviderContext"/> describing the model to bind.</param>
    /// <returns>An <see cref="IModelBinder"/> for the target domain primitive type, or <see langword="null"/> if the type is not a domain primitive.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var targetType = context.Metadata.UnderlyingOrModelType;
        if (!targetType.IsValueType)
        {
            return null;
        }

        return BinderCache.GetOrAdd(targetType, CreateBinderForType);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2055", Justification = "Fallback runtime model binder provider; NativeAOT apps use GeneratedDomainPrimitiveModelBinderProvider.")]
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Fallback runtime model binder provider; NativeAOT apps use GeneratedDomainPrimitiveModelBinderProvider.")]
    [UnconditionalSuppressMessage("Trimming", "IL2071", Justification = "Fallback runtime model binder provider; NativeAOT apps use GeneratedDomainPrimitiveModelBinderProvider.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Fallback runtime model binder provider; NativeAOT apps use GeneratedDomainPrimitiveModelBinderProvider.")]
    private static IModelBinder? CreateBinderForType(Type t)
    {
        bool isPrimitive = t.GetInterfaces().Any(static i =>
                i.Name.StartsWith("IDomainPrimitive", StringComparison.Ordinal) &&
                i.Namespace == "EricksonLopez.DomainPrimitives")
            || Attribute.GetCustomAttributes(t).Any(static a =>
            {
                var ns = a.GetType().Namespace;
                return ns is not null &&
                       ns.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal) &&
                       a.GetType().Name is not "AspNetCoreAttribute"
                           and not "EFCoreAttribute"
                           and not "DapperAttribute"
                           and not "OpenApiAttribute"
                           and not "DomainPrimitivesDefaultsAttribute";
            });

        if (!isPrimitive)
        {
            return null;
        }

        var binderType = typeof(DomainPrimitiveModelBinder<>).MakeGenericType(t);
        return (IModelBinder)Activator.CreateInstance(binderType)!;
    }
}
