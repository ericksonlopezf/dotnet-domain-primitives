// Copyright © Erickson Lopez. MIT License.
using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EricksonLopez.DomainPrimitives.AspNetCore;

/// <summary>
/// Provides an ASP.NET Core <see cref="IModelBinder"/> for domain primitives that binds values from HTTP route, query, or form parameters.
/// </summary>
/// <typeparam name="T">The domain primitive type.</typeparam>
public sealed class DomainPrimitiveModelBinder<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] T> : IModelBinder
{
    private static readonly Func<string, IFormatProvider?, T>? CompiledParse2 = CreateParse2Delegate();
    private static readonly Func<string, T>? CompiledParse1 = CreateParse1Delegate();
    private static readonly Func<string, T>? CompiledCreate = CreateCreateDelegate();

    private static Func<string, IFormatProvider?, T>? CreateParse2Delegate()
    {
        var m = typeof(T).GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(IFormatProvider) }, null);
        return m is null ? null : (Func<string, IFormatProvider?, T>)Delegate.CreateDelegate(typeof(Func<string, IFormatProvider?, T>), m);
    }

    private static Func<string, T>? CreateParse1Delegate()
    {
        var m = typeof(T).GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
        return m is null ? null : (Func<string, T>)Delegate.CreateDelegate(typeof(Func<string, T>), m);
    }

    private static Func<string, T>? CreateCreateDelegate()
    {
        var m = typeof(T).GetMethod("Create", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
        return m is null ? null : (Func<string, T>)Delegate.CreateDelegate(typeof(Func<string, T>), m);
    }

    /// <summary>
    /// Attempts to bind the request value for <paramref name="bindingContext"/> into an instance of <typeparamref name="T"/>,
    /// recording validation or format errors in <see cref="ModelBindingContext.ModelState"/> on failure.
    /// </summary>
    /// <param name="bindingContext">The <see cref="ModelBindingContext"/> for the current binding operation.</param>
    /// <returns>A completed <see cref="Task"/> representing the synchronous model binding operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bindingContext"/> is <see langword="null"/>.</exception>
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var modelName = bindingContext.ModelName;
        var valueProviderResult = bindingContext.ValueProvider.GetValue(modelName);

        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(modelName, valueProviderResult);

        var rawValue = valueProviderResult.FirstValue;

        if (rawValue is null)
        {
            return Task.CompletedTask;
        }

        try
        {
            if (CompiledParse2 != null)
            {
                var result = CompiledParse2(rawValue, valueProviderResult.Culture);
                bindingContext.Result = ModelBindingResult.Success(result);
                return Task.CompletedTask;
            }

            if (CompiledParse1 != null)
            {
                var result = CompiledParse1(rawValue);
                bindingContext.Result = ModelBindingResult.Success(result);
                return Task.CompletedTask;
            }

            if (CompiledCreate != null)
            {
                var result = CompiledCreate(rawValue);
                bindingContext.Result = ModelBindingResult.Success(result);
                return Task.CompletedTask;
            }

            if (TryConvertViaTypeDescriptor(rawValue, valueProviderResult.Culture, out var converted))
            {
                bindingContext.Result = ModelBindingResult.Success(converted);
                return Task.CompletedTask;
            }

            bindingContext.ModelState.TryAddModelError(modelName, $"The provided value is not valid for {typeof(T).Name}.");
        }
        catch (Exception ex)
        {
            bindingContext.ModelState.TryAddModelError(modelName, ex.Message);
        }

        return Task.CompletedTask;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Fallback reflection TypeDescriptor conversion for non-generated primitive model binding; NativeAOT apps use GeneratedDomainPrimitiveModelBinderProvider.")]
    [UnconditionalSuppressMessage("Trimming", "IL2087", Justification = "Fallback reflection TypeDescriptor conversion for non-generated primitive model binding; NativeAOT apps use GeneratedDomainPrimitiveModelBinderProvider.")]
    private static bool TryConvertViaTypeDescriptor(string rawValue, System.Globalization.CultureInfo culture, out T result)
    {
        var converter = TypeDescriptor.GetConverter(typeof(T));
        if (converter.CanConvertFrom(typeof(string)))
        {
            result = (T)converter.ConvertFrom(null, culture, rawValue)!;
            return true;
        }

        result = default!;
        return false;
    }
}





