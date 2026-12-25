// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives;

/// <summary>
/// Marks a value-object struct for explicit Dapper TypeHandler/extension and <c>System.Text.Json</c> converter source generation.
/// </summary>
/// <remarks>
/// <para>
/// When applied to a single-column scalar value object (exposing a <c>Value</c> property of a scalar type
/// and a static <c>Create(TValue)</c> factory method), the Dapper source generators emit a
/// <c>SqlMapper.TypeHandler&lt;T&gt;</c> and a <c>JsonConverter&lt;T&gt;</c>.
/// </para>
/// <para>
/// When applied to a compound (multi-property) value object, the Dapper source generators emit
/// <c>DynamicParameters</c> and <c>IDataRecord</c> mapping extensions.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
public sealed class GenerateValueObjectHandlerAttribute : Attribute
{
}
