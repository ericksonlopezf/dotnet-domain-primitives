// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EricksonLopez.DomainPrimitives.NewtonsoftJson;

/// <summary>
/// Converts any domain primitive type using a non-generic Newtonsoft.Json <see cref="JsonConverter"/>.
/// </summary>
[RequiresDynamicCode("Newtonsoft.Json uses reflection and is not compatible with NativeAOT.")]
public class DomainPrimitiveUniversalNewtonsoftJsonConverter : JsonConverter
{
    private static readonly ConcurrentDictionary<Type, PrimitiveTypeMetadata?> Cache = new();

    internal static void ClearCache() => Cache.Clear();

    private sealed record PrimitiveTypeMetadata(
        Type PrimitiveType,
        Type? ValueType,
        PropertyInfo? ValueProperty,
        PropertyInfo? IsDefaultProperty,
        MethodInfo? TryCreateMethod,
        MethodInfo? CreateMethod,
        MethodInfo? ParseMethod,
        PropertyInfo[] ValueObjectProperties,
        MethodInfo? ValidateMethod,
        bool IsValueObject);

    /// <summary>
    /// Determines whether <paramref name="objectType"/> is a domain primitive or value object supported by this converter.
    /// </summary>
    /// <param name="objectType">The CLR type (or nullable wrapper type) to inspect.</param>
    /// <returns><see langword="true"/> if <paramref name="objectType"/> can be converted by this instance; otherwise, <see langword="false"/>.</returns>
    public override bool CanConvert(Type objectType)
    {
        return GetMetadata(objectType) is not null;
    }

    /// <summary>
    /// Writes the JSON representation of a domain primitive or composite value object to <paramref name="writer"/>.
    /// </summary>
    /// <param name="writer">The <see cref="JsonWriter"/> to write to.</param>
    /// <param name="value">The domain primitive or value object instance to serialize, or <see langword="null"/>.</param>
    /// <param name="serializer">The calling <see cref="JsonSerializer"/>.</param>
    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        if (value is null)
        {
            writer.WriteNull();
            return;
        }

        var meta = GetMetadata(value.GetType());
        if (meta is null)
        {
            writer.WriteNull();
            return;
        }

        if (meta.IsValueObject)
        {
            var jo = new JObject();
            foreach (var prop in meta.ValueObjectProperties)
            {
                if (prop.Name is "IsDefault") continue;
                var propVal = prop.GetValue(value);
                jo.Add(prop.Name, propVal is null ? JValue.CreateNull() : JToken.FromObject(propVal, serializer));
            }
            jo.WriteTo(writer);
            return;
        }

        if (meta.IsDefaultProperty is not null)
        {
            var isDefault = (bool)meta.IsDefaultProperty.GetValue(value)!;
            if (isDefault)
            {
                writer.WriteNull();
                return;
            }
        }

        if (meta.ValueProperty is not null)
        {
            var rawValue = meta.ValueProperty.GetValue(value);
            if (rawValue is null)
            {
                writer.WriteNull();
            }
            else if (rawValue is DateOnly dateOnly)
            {
                writer.WriteValue(dateOnly.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            else if (rawValue is TimeOnly timeOnly)
            {
                writer.WriteValue(timeOnly.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }
            else
            {
                writer.WriteValue(rawValue);
            }
            return;
        }

        writer.WriteNull();
    }

    /// <summary>
    /// Reads the JSON representation of a domain primitive or value object and reconstructs a validated instance.
    /// </summary>
    /// <param name="reader">The <see cref="JsonReader"/> to read from.</param>
    /// <param name="objectType">The target domain primitive, nullable wrapper, or value object type.</param>
    /// <param name="existingValue">The existing value of the object being read.</param>
    /// <param name="serializer">The calling <see cref="JsonSerializer"/>.</param>
    /// <returns>The deserialized and validated instance, or <see langword="null"/> when deserializing JSON <c>null</c> into a nullable target type.</returns>
    /// <exception cref="JsonSerializationException">
    /// A JSON <c>null</c> token is encountered for a non-nullable value type, validation fails, or no compatible factory method is found on the target type.
    /// </exception>
    public override object? ReadJson(
        JsonReader reader,
        Type objectType,
        object? existingValue,
        JsonSerializer serializer)
    {
        bool isNullableWrapper = Nullable.GetUnderlyingType(objectType) is not null;

        if (reader.TokenType == JsonToken.Null)
        {
            if (objectType.IsValueType && !isNullableWrapper)
            {
                throw new JsonSerializationException($"Cannot deserialize null into non-nullable domain primitive '{objectType.Name}'.");
            }
            return null;
        }

        var meta = GetMetadata(objectType);
        if (meta is null)
        {
            return serializer.Deserialize(reader, objectType);
        }

        var targetType = meta.PrimitiveType;

        if (meta.IsValueObject)
        {
            var jo = JObject.Load(reader);
            var json = jo.ToString(Formatting.None);

            if (meta.ParseMethod is not null)
            {
                try
                {
                    var parseParams = meta.ParseMethod.GetParameters();
                    if (parseParams.Length == 2)
                    {
                        return meta.ParseMethod.Invoke(null, new object?[] { json, null });
                    }
                    return meta.ParseMethod.Invoke(null, new object?[] { json });
                }
                catch (TargetInvocationException ex) when (ex.InnerException is not null)
                {
                    throw new JsonSerializationException($"Invalid {targetType.Name}: {ex.InnerException.Message}", ex.InnerException);
                }
            }

            // Fallback: populate object via property matching
            var instance = Activator.CreateInstance(targetType);
            foreach (var prop in meta.ValueObjectProperties)
            {
                if (prop.Name is "IsDefault" || !prop.CanWrite) continue;
                var token = jo.GetValue(prop.Name, StringComparison.OrdinalIgnoreCase);
                if (token is not null)
                {
                    var propVal = token.ToObject(prop.PropertyType, serializer);
                    prop.SetValue(instance, propVal);
                }
            }

            // Enforce cross-property invariant validation
            var validateMethod = meta.ValidateMethod;
            if (validateMethod is not null)
            {
                try
                {
                    var valParams = validateMethod.GetParameters();
                    if (valParams.Length == 2)
                    {
                        var errorType = valParams[1].ParameterType.GetElementType() ?? valParams[1].ParameterType;
                        var errorObj = Activator.CreateInstance(errorType);
                        var invokeArgs = new object?[] { instance, errorObj };
                        validateMethod.Invoke(null, invokeArgs);
                        var errorProp = invokeArgs[1]?.GetType().GetProperty("IsError");
                        if (errorProp?.GetValue(invokeArgs[1]) is true)
                        {
                            var msgProp = invokeArgs[1]?.GetType().GetProperty("Message");
                            throw new JsonSerializationException($"Invalid {targetType.Name}: {msgProp?.GetValue(invokeArgs[1])}");
                        }
                    }
                }
                catch (TargetInvocationException ex) when (ex.InnerException is not null)
                {
                    throw new JsonSerializationException($"Invalid {targetType.Name}: {ex.InnerException.Message}", ex.InnerException);
                }
            }

            return instance;
        }

        var valueType = meta.ValueType ?? typeof(string);
        object? rawValue = valueType == typeof(DateOnly)
            ? (reader.TokenType == JsonToken.Date && reader.Value is DateTime dt
                ? DateOnly.FromDateTime(dt)
                : reader.TokenType == JsonToken.Date && reader.Value is DateTimeOffset dto
                    ? DateOnly.FromDateTime(dto.DateTime)
                    : reader.Value is string dateStr && DateOnly.TryParse(dateStr, CultureInfo.InvariantCulture, out var parsedDate)
                        ? parsedDate
                        : serializer.Deserialize(reader, valueType))
            : valueType == typeof(TimeOnly)
                ? (reader.TokenType == JsonToken.Date && reader.Value is DateTime dtTime
                    ? TimeOnly.FromDateTime(dtTime)
                    : reader.Value is string timeStr && TimeOnly.TryParse(timeStr, CultureInfo.InvariantCulture, out var parsedTime)
                        ? parsedTime
                        : serializer.Deserialize(reader, valueType))
                : serializer.Deserialize(reader, valueType);

        if (rawValue is null)
        {
            if (objectType.IsValueType && !isNullableWrapper)
            {
                throw new JsonSerializationException($"Cannot deserialize null into non-nullable domain primitive '{targetType.Name}'.");
            }
            return isNullableWrapper ? null : Activator.CreateInstance(targetType);
        }

        if (meta.TryCreateMethod is not null)
        {
            var parameters = new object?[] { rawValue, null, null };
            var success = (bool)meta.TryCreateMethod.Invoke(null, parameters)!;
            if (success)
            {
                return parameters[1];
            }

            var error = (Validation.PrimitiveError)parameters[2]!;
            throw new JsonSerializationException($"Invalid {targetType.Name}: {error.Message}");
        }

        if (meta.CreateMethod is not null)
        {
            try
            {
                return meta.CreateMethod.Invoke(null, new object?[] { rawValue });
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                throw new JsonSerializationException($"Invalid {targetType.Name}: {ex.InnerException.Message}", ex.InnerException);
            }
        }

        throw new JsonSerializationException($"Type {targetType.Name} does not define a suitable Create or TryCreate factory method.");
    }

    private static PrimitiveTypeMetadata? GetMetadata(Type type)
    {
        return Cache.GetOrAdd(type, static t =>
        {
            var target = Nullable.GetUnderlyingType(t) ?? t;
            if (!target.IsValueType) return null;

            var customAttrs = Attribute.GetCustomAttributes(target);
            var isValueObject = customAttrs.Any(static a => a.GetType().Name == "ValueObjectAttribute");
            var isPrimitive = isValueObject
                || customAttrs.Any(static a =>
                {
                    var attrType = a.GetType();
                    var ns = attrType.Namespace;
                    if (ns is null || !ns.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal))
                        return false;
                    return attrType.Name is not "DomainPrimitivesDefaultsAttribute"
                        and not "EFCoreAttribute"
                        and not "DapperAttribute"
                        and not "OpenApiAttribute"
                        and not "AspNetCoreAttribute";
                })
                || target.GetInterfaces().Any(static i => i.Name.StartsWith("IDomainPrimitive", StringComparison.Ordinal));

            if (!isPrimitive) return null;

            var valProp = target.GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
            var valType = valProp?.PropertyType;
            var isDefaultProp = target.GetProperty("IsDefault", BindingFlags.Public | BindingFlags.Instance);

            var tryCreate = valType is not null
                ? target.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "TryCreate" && m.GetParameters().Length == 3)
                : null;

            var create = valType is not null
                ? (target.GetMethod("Create", BindingFlags.Public | BindingFlags.Static, null, new[] { valType }, null)
                   ?? target.GetMethod("FromValue", BindingFlags.Public | BindingFlags.Static, null, new[] { valType }, null))
                : null;

            var parse = target.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "Parse" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType == typeof(string));

            var voProps = isValueObject
                ? target.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                : Array.Empty<PropertyInfo>();

            var validateMethod = isValueObject
                ? target.GetMethod("Validate", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                : null;

            return new PrimitiveTypeMetadata(target, valType, valProp, isDefaultProp, tryCreate, create, parse, voProps, validateMethod, isValueObject);
        });
    }
}
