// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Dapper;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Dapper.Tests;

public sealed class DapperTypeHandlerCoverageTests
{
    private readonly struct GenericStub<T>(T value) : IDomainPrimitive<GenericStub<T>, T>
        where T : notnull
    {
        public T Value { get; } = value;
        public static string PrimitiveName => $"Stub_{typeof(T).Name}";
        public bool IsDefault => false;
        public static GenericStub<T> Create(T value) => new(value);
        public static bool TryCreate(T value, out GenericStub<T> result, out PrimitiveError validationError)
        {
            validationError = PrimitiveError.None;
            result = new GenericStub<T>(value);
            return true;
        }
    }

    private sealed class CapturingDbParameter : IDbDataParameter
    {
        public DbType DbType { get; set; }
        public ParameterDirection Direction { get; set; }
        public bool IsNullable => false;
        [System.Diagnostics.CodeAnalysis.AllowNull]
        public string ParameterName { get; set; } = string.Empty;
        [System.Diagnostics.CodeAnalysis.AllowNull]
        public string SourceColumn { get; set; } = string.Empty;
        public DataRowVersion SourceVersion { get; set; }
        public object? Value { get; set; }
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public int Size { get; set; }
    }

    private static DbType CaptureDbType<T>(T val) where T : notnull
    {
        var handler = new DomainPrimitiveTypeHandler<GenericStub<T>, T>();
        var param = new CapturingDbParameter();
        handler.SetValue(param, GenericStub<T>.Create(val));
        param.Value.Should().Be(val);
        return param.DbType;
    }

    [Fact]
    public void DomainPrimitiveTypeHandler_ResolveDbType_MapsAllPrimitiveTypes()
    {
        CaptureDbType(Guid.NewGuid()).Should().Be(DbType.Guid);
        CaptureDbType("abc").Should().Be(DbType.String);
        CaptureDbType(1).Should().Be(DbType.Int32);
        CaptureDbType(1L).Should().Be(DbType.Int64);
        CaptureDbType((short)1).Should().Be(DbType.Int16);
        CaptureDbType((byte)1).Should().Be(DbType.Byte);
        CaptureDbType((sbyte)1).Should().Be(DbType.SByte);
        CaptureDbType((ushort)1).Should().Be(DbType.UInt16);
        CaptureDbType(1U).Should().Be(DbType.UInt32);
        CaptureDbType(1UL).Should().Be(DbType.UInt64);
        CaptureDbType(1.5m).Should().Be(DbType.Decimal);
        CaptureDbType(1.5d).Should().Be(DbType.Double);
        CaptureDbType(1.5f).Should().Be(DbType.Single);
        CaptureDbType(true).Should().Be(DbType.Boolean);
        CaptureDbType(DateTime.UtcNow).Should().Be(DbType.DateTime);
        CaptureDbType(DateTimeOffset.UtcNow).Should().Be(DbType.DateTimeOffset);
        CaptureDbType(new DateOnly(2026, 1, 1)).Should().Be(DbType.Date);
        CaptureDbType(new TimeOnly(12, 30)).Should().Be(DbType.Time);
        CaptureDbType(new Uri("https://ericksonlopez.dev")).Should().Be(DbType.Object);
    }

    [Fact]
    public void DomainPrimitiveTypeHandler_ParseGuidBytes_Handles16BytesAndRejectsInvalidLength()
    {
        var handler = new DomainPrimitiveTypeHandler<GenericStub<Guid>, Guid>();
        var g = Guid.NewGuid();
        handler.Parse(g.ToByteArray()).Value.Should().Be(g);

        Action badBytes = () => handler.Parse(new byte[8]);
        badBytes.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Fact]
    public void DomainPrimitiveTypeHandler_ParseDateOnly_HandlesDateTimeDateTimeOffsetAndString()
    {
        var handler = new DomainPrimitiveTypeHandler<GenericStub<DateOnly>, DateOnly>();
        var dt = new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc);
        var dto = new DateTimeOffset(2026, 6, 16, 12, 0, 0, TimeSpan.FromHours(2));

        handler.Parse(dt).Value.Should().Be(new DateOnly(2026, 6, 15));
        handler.Parse(dto).Value.Should().Be(new DateOnly(2026, 6, 16));
        handler.Parse("2026-06-17").Value.Should().Be(new DateOnly(2026, 6, 17));

        Action invalid = () => handler.Parse("not-a-date");
        invalid.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Fact]
    public void DomainPrimitiveTypeHandler_ParseTimeOnly_HandlesDateTimeTimeSpanAndString()
    {
        var handler = new DomainPrimitiveTypeHandler<GenericStub<TimeOnly>, TimeOnly>();
        var dt = new DateTime(2026, 6, 15, 14, 30, 15, DateTimeKind.Utc);
        var ts = new TimeSpan(9, 15, 0);

        handler.Parse(dt).Value.Should().Be(new TimeOnly(14, 30, 15));
        handler.Parse(ts).Value.Should().Be(new TimeOnly(9, 15, 0));
        handler.Parse("08:45:00").Value.Should().Be(new TimeOnly(8, 45, 0));

        Action invalid = () => handler.Parse("not-a-time");
        invalid.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Fact]
    public void DomainPrimitiveTypeHandler_ParseDateTimeOffset_HandlesDateTimeKindsAndString()
    {
        var previousTz = Environment.GetEnvironmentVariable("TZ");
        try
        {
            Environment.SetEnvironmentVariable("TZ", "Etc/GMT+4");
            TimeZoneInfo.ClearCachedData();

            var handler = new DomainPrimitiveTypeHandler<GenericStub<DateTimeOffset>, DateTimeOffset>();
            var dtUnspecified = new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Unspecified);
            var dtUtc = new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc);
            var dtLocal = new DateTime(2026, 6, 15, 6, 0, 0, DateTimeKind.Local);
            var expectedLocalOffset = TimeZoneInfo.Local.GetUtcOffset(dtLocal);

            var parsedUnspecified = handler.Parse(dtUnspecified).Value;
            parsedUnspecified.Offset.Should().Be(TimeSpan.Zero);
            parsedUnspecified.UtcDateTime.Should().Be(dtUtc);

            var parsedLocal = handler.Parse(dtLocal).Value;
            parsedLocal.Offset.Should().Be(expectedLocalOffset);
            parsedLocal.DateTime.Should().Be(dtLocal);

            handler.Parse(dtUtc).Value.Should().Be(new DateTimeOffset(dtUtc));
            handler.Parse("2026-06-15T10:00:00Z").Value.Should().Be(new DateTimeOffset(dtUtc));

            var parsedOffsetString = handler.Parse("2026-06-15T12:00:00+02:00").Value;
            parsedOffsetString.Offset.Should().Be(TimeSpan.Zero);
            parsedOffsetString.UtcDateTime.Should().Be(dtUtc);

            var parsedOffsetlessString = handler.Parse("2026-06-15T10:00:00").Value;
            parsedOffsetlessString.Offset.Should().Be(TimeSpan.Zero);
            parsedOffsetlessString.UtcDateTime.Should().Be(dtUtc);

            Action invalid = () => handler.Parse("not-a-dto");
            invalid.Should().Throw<DomainPrimitiveValidationException>();
        }
        finally
        {
            Environment.SetEnvironmentVariable("TZ", previousTz);
            TimeZoneInfo.ClearCachedData();
        }
    }
}
