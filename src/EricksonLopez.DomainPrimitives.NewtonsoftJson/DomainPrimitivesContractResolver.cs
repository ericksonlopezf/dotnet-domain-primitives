// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json.Serialization;

namespace EricksonLopez.DomainPrimitives.NewtonsoftJson;

/// <summary>
/// Resolves contracts by automatically attaching domain primitive JSON converters
/// to all types decorating or implementing domain primitives.
/// </summary>
[RequiresDynamicCode("Newtonsoft.Json uses reflection and is not compatible with NativeAOT.")]
public class DomainPrimitivesContractResolver : DefaultContractResolver
{
    private static readonly DomainPrimitiveUniversalNewtonsoftJsonConverter UniversalConverter = new();

    /// <summary>
    /// Creates a <see cref="JsonContract"/> for <paramref name="objectType"/> and assigns <see cref="DomainPrimitiveUniversalNewtonsoftJsonConverter"/> when supported.
    /// </summary>
    /// <param name="objectType">The type to resolve a JSON contract for.</param>
    /// <returns>The resolved <see cref="JsonContract"/> for <paramref name="objectType"/>.</returns>
    protected override JsonContract CreateContract(Type objectType)
    {
        var contract = base.CreateContract(objectType);

        if (UniversalConverter.CanConvert(objectType))
        {
            contract.Converter = UniversalConverter;
        }

        return contract;
    }
}
