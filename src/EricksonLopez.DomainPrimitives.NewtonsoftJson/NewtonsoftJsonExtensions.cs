// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

namespace EricksonLopez.DomainPrimitives.NewtonsoftJson;

/// <summary>
/// Provides extension methods for configuring Newtonsoft.Json with <see cref="DomainPrimitiveUniversalNewtonsoftJsonConverter"/>.
/// </summary>
[RequiresDynamicCode("Newtonsoft.Json uses reflection and is not compatible with NativeAOT.")]
public static class NewtonsoftJsonExtensions
{
    /// <summary>
    /// Adds the universal domain primitive JSON converter to the specified serializer settings.
    /// </summary>
    /// <param name="settings">The <see cref="JsonSerializerSettings"/> to configure.</param>
    /// <returns>The same <paramref name="settings"/> instance for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public static JsonSerializerSettings AddDomainPrimitives(this JsonSerializerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        settings.Converters.Add(new DomainPrimitiveUniversalNewtonsoftJsonConverter());
        return settings;
    }

    /// <summary>
    /// Adds the universal domain primitive JSON converter to the specified serializer.
    /// </summary>
    /// <param name="serializer">The <see cref="JsonSerializer"/> to configure.</param>
    /// <returns>The same <paramref name="serializer"/> instance for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="serializer"/> is <see langword="null"/>.</exception>
    public static JsonSerializer AddDomainPrimitives(this JsonSerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(serializer);

        serializer.Converters.Add(new DomainPrimitiveUniversalNewtonsoftJsonConverter());
        return serializer;
    }
}
