// Copyright © Erickson Lopez. MIT License.
using System.Text.Json.Serialization;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Showcase.Levels;

namespace EricksonLopez.DomainPrimitives.Showcase;

/// <summary>
/// Source-generated JsonSerializerContext providing Native AOT-safe compile-time serialization.
/// Uses the inline JsonConverter implementations emitted by EricksonLopez.DomainPrimitives.Generators.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Level02_Configuration.ShowcaseCustomerPayload))]
[JsonSerializable(typeof(CustomerId))]
[JsonSerializable(typeof(CustomerEmail))]
[JsonSerializable(typeof(BrandColor))]
[JsonSerializable(typeof(OrderAmount))]
[JsonSerializable(typeof(OrderStatus))]
[JsonSerializable(typeof(MoneyLine))]
internal sealed partial class DomainPrimitivesShowcaseJsonContext : JsonSerializerContext
{
}
