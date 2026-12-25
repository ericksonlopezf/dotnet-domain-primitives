// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Testing;
using VerifyXunit;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Testing.UnitTests;

public class DomainPrimitiveVerifyExtensionsTests
{
    private readonly record struct VerifyTestPrimitive(string Value) : IDomainPrimitive<VerifyTestPrimitive, string>
    {
        public static string PrimitiveName => "VerifyTestPrimitive";
        public bool IsDefault => false;
        public static VerifyTestPrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out VerifyTestPrimitive result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError) { result = new VerifyTestPrimitive(value); validationError = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None; return true; }
    }

    public DomainPrimitiveVerifyExtensionsTests()
    {
        DomainPrimitiveVerifyExtensions.Initialize();
    }

    [Fact]
    public Task DomainPrimitiveVerifyConverter_WriteJson_SerializesAsInnerValue()
    {
        var primitive = VerifyTestPrimitive.Create("HelloVerify");
        // Verify will serialize it. The converter should output just the string.
        return Verifier.Verify(primitive).UseMethodName("Verify_ShouldSerializeAsInnerValue");
    }

    [Fact]
    public void Initialize_CanBeCalledMultipleTimes_BehavesAsExpected()
    {
        // Act
        var action = () => DomainPrimitiveVerifyExtensions.Initialize();
        action();

        // Assert
        action.Should().NotThrow();
    }

    private readonly struct ValueTypeWithoutValueProperty;

    [Fact]
    public void DomainPrimitiveVerifyJsonConverter_DirectContract_ShouldBehaveAsExpected()
    {
        var converter = new DomainPrimitiveVerifyJsonConverter();

        converter.CanRead.Should().BeFalse();
        converter.CanConvert(typeof(string)).Should().BeFalse();
        converter.CanConvert(typeof(int)).Should().BeFalse();
        converter.CanConvert(typeof(System.Collections.Generic.KeyValuePair<int, int>)).Should().BeFalse();
        converter.CanConvert(typeof(VerifyTestPrimitive)).Should().BeTrue();

        var sw = new System.IO.StringWriter();
        using (var writer = new Argon.JsonTextWriter(sw))
        {
            converter.WriteJson(writer, VerifyTestPrimitive.Create("abc"), new Argon.JsonSerializer());
        }
        sw.ToString().Should().Be("\"abc\"");

        var swNoProp = new System.IO.StringWriter();
        using (var writerNoProp = new Argon.JsonTextWriter(swNoProp))
        {
            converter.WriteJson(writerNoProp, new ValueTypeWithoutValueProperty(), new Argon.JsonSerializer());
        }
        swNoProp.ToString().Should().Be("null");

        using var reader = new Argon.JsonTextReader(new System.IO.StringReader("\"abc\""));
        Action readAct = () => converter.ReadJson(reader, typeof(VerifyTestPrimitive), null, new Argon.JsonSerializer());
        readAct.Should().Throw<NotSupportedException>();
    }
}







