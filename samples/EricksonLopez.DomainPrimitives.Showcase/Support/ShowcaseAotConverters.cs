// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Showcase.Support;

/// <summary>
/// Zero-reflection Native AOT converters bridging same-compilation source-generated primitives
/// with <see cref="JsonSerializerContext"/> when Roslyn generators execute concurrently.
/// </summary>
internal static class ShowcaseAotConverters
{
    public static void RegisterSameAssemblyConverters(JsonSerializerOptions options)
    {
        options.Converters.Add(new GuidPrimitiveConverter<CustomerId>());
        options.Converters.Add(new StringPrimitiveConverter<CustomerEmail>());
        options.Converters.Add(new StringPrimitiveConverter<BrandColor>());
        options.Converters.Add(new DecimalPrimitiveConverter<OrderAmount>());
        options.Converters.Add(new OrderStatusJsonConverter());
    }

    private sealed class GuidPrimitiveConverter<TPrimitive> : JsonConverter<TPrimitive>
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, Guid>
    {
        public override TPrimitive Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String || !reader.TryGetGuid(out Guid raw))
            {
                throw new JsonException($"Expected UUID string for {TPrimitive.PrimitiveName}.");
            }

            if (!TPrimitive.TryCreate(raw, out TPrimitive result, out PrimitiveError error))
            {
                throw new JsonException($"Invalid {TPrimitive.PrimitiveName}: {error.Code}.");
            }

            return result;
        }

        public override void Write(Utf8JsonWriter writer, TPrimitive value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }

    private sealed class StringPrimitiveConverter<TPrimitive> : JsonConverter<TPrimitive>
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, string>
    {
        public override TPrimitive Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? raw = reader.GetString();
            if (!TPrimitive.TryCreate(raw!, out TPrimitive result, out PrimitiveError error))
            {
                throw new JsonException($"Invalid {TPrimitive.PrimitiveName}: {error.Code}.");
            }

            return result;
        }

        public override void Write(Utf8JsonWriter writer, TPrimitive value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.Value);
    }

    private sealed class DecimalPrimitiveConverter<TPrimitive> : JsonConverter<TPrimitive>
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, decimal>
    {
        public override TPrimitive Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            decimal raw = reader.TokenType == JsonTokenType.Number
                ? reader.GetDecimal()
                : decimal.Parse(reader.GetString()!, CultureInfo.InvariantCulture);

            if (!TPrimitive.TryCreate(raw, out TPrimitive result, out PrimitiveError error))
            {
                throw new JsonException($"Invalid {TPrimitive.PrimitiveName}: {error.Code}.");
            }

            return result;
        }

        public override void Write(Utf8JsonWriter writer, TPrimitive value, JsonSerializerOptions options)
            => writer.WriteNumberValue(value.Value);
    }

    private sealed class OrderStatusJsonConverter : JsonConverter<OrderStatus>
    {
        public override OrderStatus Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.Number => OrderStatus.FromValue(reader.GetInt32()),
                JsonTokenType.String => OrderStatus.FromName(reader.GetString()!, ignoreCase: true),
                _ => throw new JsonException("Expected numeric or string OrderStatus.")
            };
        }

        public override void Write(Utf8JsonWriter writer, OrderStatus value, JsonSerializerOptions options)
            => writer.WriteNumberValue(value.Value);
    }
}
