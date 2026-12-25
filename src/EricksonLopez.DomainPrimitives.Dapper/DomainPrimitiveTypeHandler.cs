// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.DomainPrimitives.Dapper;

using System.Data;

/// <summary>
/// Provides a base Dapper <see cref="global::Dapper.SqlMapper.TypeHandler{T}"/> that maps domain primitives
/// to and from database column values using the primitive's backing value.
/// </summary>
/// <remarks>
/// Default (<see cref="IDomainPrimitive{TSelf}.IsDefault"/>) primitive instances are persisted as <see cref="DBNull.Value"/>.
/// Reading <see langword="null"/>, <see cref="DBNull.Value"/>, or an unconvertible database value throws <see cref="DomainPrimitiveValidationException"/>.
/// </remarks>
/// <typeparam name="TPrimitive">The domain primitive struct type to handle.</typeparam>
/// <typeparam name="TValue">The backing value type that maps to the database column type.</typeparam>
public class DomainPrimitiveTypeHandler<TPrimitive, TValue> : global::Dapper.SqlMapper.TypeHandler<TPrimitive>
    where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
    where TValue : notnull
{
    /// <summary>
    /// Assigns the database parameter type and underlying primitive value, or <see cref="DBNull.Value"/> when <paramref name="value"/> is <see langword="default"/>.
    /// </summary>
    /// <param name="parameter">The database parameter to configure.</param>
    /// <param name="value">The domain primitive value to assign.</param>
    public override void SetValue(IDbDataParameter parameter, TPrimitive value)
    {
        parameter.DbType = ResolveDbType();

        if (value.IsDefault)
        {
            parameter.Value = DBNull.Value;
            return;
        }

        parameter.Value = value.Value;
    }

    private static DbType ResolveDbType()
    {
        var t = typeof(TValue);
        if (t == typeof(Guid)) return DbType.Guid;
        if (t == typeof(string)) return DbType.String;
        if (t == typeof(int)) return DbType.Int32;
        if (t == typeof(long)) return DbType.Int64;
        if (t == typeof(short)) return DbType.Int16;
        if (t == typeof(byte)) return DbType.Byte;
        if (t == typeof(sbyte)) return DbType.SByte;
        if (t == typeof(ushort)) return DbType.UInt16;
        if (t == typeof(uint)) return DbType.UInt32;
        if (t == typeof(ulong)) return DbType.UInt64;
        if (t == typeof(decimal)) return DbType.Decimal;
        if (t == typeof(double)) return DbType.Double;
        if (t == typeof(float)) return DbType.Single;
        if (t == typeof(bool)) return DbType.Boolean;
        if (t == typeof(DateTime)) return DbType.DateTime;
        if (t == typeof(DateTimeOffset)) return DbType.DateTimeOffset;
        if (t == typeof(DateOnly)) return DbType.Date;
        if (t == typeof(TimeOnly)) return DbType.Time;
        return DbType.Object;
    }

    /// <summary>
    /// Parses a database column value into a validated <typeparamref name="TPrimitive"/> instance.
    /// </summary>
    /// <param name="value">The raw database column value to convert.</param>
    /// <returns>A validated <typeparamref name="TPrimitive"/> instance constructed from <paramref name="value"/>.</returns>
    /// <exception cref="DomainPrimitiveValidationException">
    /// <paramref name="value"/> is <see langword="null"/>, <see cref="DBNull.Value"/>, cannot be converted to <typeparamref name="TValue"/>, or fails domain primitive validation.
    /// </exception>
    public override TPrimitive Parse(object value)
    {
        if (value is null or DBNull)
        {
            throw new DomainPrimitiveValidationException(new EricksonLopez.DomainPrimitives.Validation.PrimitiveError("NULL_INPUT", $"Cannot parse null database value into primitive '{typeof(TPrimitive).Name}'."));
        }

        if (value is TValue typedValue)
        {
            return TPrimitive.Create(typedValue);
        }

        if (typeof(TValue) == typeof(Guid))
        {
            if (value is string stringValue && Guid.TryParse(stringValue, out var parsedGuid))
            {
                return TPrimitive.Create((TValue)(object)parsedGuid);
            }
            if (value is byte[] bytes && bytes.Length == 16)
            {
                return TPrimitive.Create((TValue)(object)new Guid(bytes));
            }
        }
        else if (typeof(TValue) == typeof(DateOnly))
        {
            if (value is DateTime dt)
            {
                return TPrimitive.Create((TValue)(object)DateOnly.FromDateTime(dt));
            }
            if (value is DateTimeOffset dto)
            {
                return TPrimitive.Create((TValue)(object)DateOnly.FromDateTime(dto.UtcDateTime));
            }
            if (value is string sDate && DateOnly.TryParse(sDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var parsedDate))
            {
                return TPrimitive.Create((TValue)(object)parsedDate);
            }
        }
        else if (typeof(TValue) == typeof(TimeOnly))
        {
            if (value is DateTime dtTime)
            {
                return TPrimitive.Create((TValue)(object)TimeOnly.FromDateTime(dtTime));
            }
            if (value is TimeSpan tsTime)
            {
                return TPrimitive.Create((TValue)(object)TimeOnly.FromTimeSpan(tsTime));
            }
            if (value is string sTime && TimeOnly.TryParse(sTime, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var parsedTime))
            {
                return TPrimitive.Create((TValue)(object)parsedTime);
            }
        }
        else if (typeof(TValue) == typeof(DateTimeOffset))
        {
            if (value is DateTime dtDto)
            {
                var utcDt = dtDto.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dtDto, DateTimeKind.Utc) : dtDto;
                return TPrimitive.Create((TValue)(object)new DateTimeOffset(utcDt));
            }
            if (value is string sDto && DateTimeOffset.TryParse(sDto, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var parsedDto))
            {
                return TPrimitive.Create((TValue)(object)parsedDto);
            }
        }

        try
        {
            if (value is IConvertible convertible)
            {
                var converted = (TValue)convertible.ToType(typeof(TValue), System.Globalization.CultureInfo.InvariantCulture);
                return TPrimitive.Create(converted);
            }
            throw new InvalidCastException();
        }
        catch (Exception ex) when (ex is not DomainPrimitiveValidationException)
        {
            throw new DomainPrimitiveValidationException(new EricksonLopez.DomainPrimitives.Validation.PrimitiveError("INVALID_CAST", $"Failed to convert database value of type '{value.GetType().Name}' to {typeof(TValue).Name} for primitive '{TPrimitive.PrimitiveName}'."));
        }
    }
}


