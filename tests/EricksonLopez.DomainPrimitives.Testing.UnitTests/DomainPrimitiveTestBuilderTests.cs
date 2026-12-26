// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Testing;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Testing.UnitTests;

public class DomainPrimitiveTestBuilderTests
{
    private readonly record struct ValidTestPrimitive : IDomainPrimitive<ValidTestPrimitive, int>
    {
        public int Value { get; }

        // Private constructor for unvalidated path
        private ValidTestPrimitive(int value) => Value = value;

        public static string PrimitiveName => "ValidTestPrimitive";
        public bool IsDefault => false;

        public static ValidTestPrimitive Create(int value)
        {
            if (value < 0) throw new DomainPrimitiveValidationException(new EricksonLopez.DomainPrimitives.Validation.PrimitiveError("ValidTestPrimitive", "Must be positive"));
            return new ValidTestPrimitive(value);
        }


        public static bool TryCreate(int value, out ValidTestPrimitive result, out EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError) { validationError = EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None; if (value < 0) { result = default; return false; } result = new ValidTestPrimitive(value); return true; }
    }

    private readonly record struct NoPrivateConstructorPrimitive : IDomainPrimitive<NoPrivateConstructorPrimitive, int>
    {
        public int Value { get; }

        // Public constructor (should cause Unvalidated to fail)
        public NoPrivateConstructorPrimitive(int value) => Value = value;

        public static string PrimitiveName => "NoPrivateConstructorPrimitive";
        public bool IsDefault => false;

        public static NoPrivateConstructorPrimitive Create(int value) => new(value);

        public static bool TryCreate(int value, out NoPrivateConstructorPrimitive result, out EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError) { validationError = EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None; result = new NoPrivateConstructorPrimitive(value); return true; }
    }

    [Fact]
    public void Create_WhenValid_ShouldReturnPrimitive()
    {
        var primitive = DomainPrimitiveTestBuilder.Create<ValidTestPrimitive, int>(42);
        primitive.Value.Should().Be(42);
    }

    [Fact]
    public void AssertCreationFails_WhenFails_ShouldReturnException()
    {
        var ex = DomainPrimitiveTestBuilder.AssertCreationFails<ValidTestPrimitive, int>(-1);
        ex.Should().NotBeNull();
        ex.Message.Should().Contain("Must be positive");
    }

    [Fact]
    public void AssertCreationFails_WhenSucceeds_ShouldThrowInvalidOperationException()
    {
        Action act = () => DomainPrimitiveTestBuilder.AssertCreationFails<ValidTestPrimitive, int>(42);
        act.Should().Throw<InvalidOperationException>().WithMessage("*Expected creation of*to fail*");
    }

    [Fact]
    public void CreateUnvalidated_WhenPrivateConstructorExists_ShouldCreate()
    {
        // -1 would normally fail validation in Create, but CreateUnvalidated bypasses it.
        var primitive = DomainPrimitiveTestBuilder.CreateUnvalidated<ValidTestPrimitive, int>(-1);
        primitive.Value.Should().Be(-1);
    }

    [Fact]
    public void CreateUnvalidated_WhenPrivateConstructorDoesNotExist_ShouldThrow()
    {
        Action act = () => DomainPrimitiveTestBuilder.CreateUnvalidated<NoPrivateConstructorPrimitive, int>(42);
        act.Should().Throw<InvalidOperationException>().WithMessage("*does not have a private constructor taking*Is it a valid domain primitive*");
    }

    [Fact]
    public void FluentBuilder_WithValidValueAndPassingRule_ShouldReturnPrimitive()
    {
        var primitive = DomainPrimitiveTestBuilder.For<ValidTestPrimitive, int>()
            .WithValue(40)
            .Must(x => x % 5 == 0, "NOT_MULTIPLE", "Value must be divisible by 5.")
            .BuildOrThrow();

        primitive.Value.Should().Be(40);
    }

    [Fact]
    public void FluentBuilder_WithFailingCustomRule_ShouldThrowAndExposeError()
    {
        var builder = DomainPrimitiveTestBuilder.For<ValidTestPrimitive, int>()
            .WithValue(42)
            .Must(x => x % 5 == 0, "NOT_MULTIPLE", "Value must be divisible by 5.");

        Action act = () => builder.BuildOrThrow();

        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.ParamName == "value" && e.Error.Code == "NOT_MULTIPLE");

        var ok = builder.Build(out var result, out var error);
        ok.Should().BeFalse();
        result.Should().Be(default(ValidTestPrimitive));
        error.Code.Should().Be("NOT_MULTIPLE");
    }

    [Fact]
    public void FluentBuilder_WithoutWithValueOnValueType_ShouldRejectDefaultValue()
    {
        var builder = DomainPrimitiveTestBuilder.For<ValidTestPrimitive, int>();

        Action act = () => builder.BuildOrThrow();
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "NULL_INPUT");

        builder.Build(out _, out var error).Should().BeFalse();
        error.Code.Should().Be("NULL_INPUT");
    }

    [Fact]
    public void FluentBuilder_WithNullPredicate_ShouldThrowArgumentNullException()
    {
        var builder = DomainPrimitiveTestBuilder.For<ValidTestPrimitive, int>().WithValue(10);

        Action act = () => builder.Must(null!, "ERR", "Msg");
        act.Should().Throw<ArgumentNullException>();
    }

    private readonly record struct SmartEnumLikePrimitive : IDomainPrimitive<SmartEnumLikePrimitive, int>
    {
        public int Value { get; }
        public string Name { get; }
        private SmartEnumLikePrimitive(int value, string name) { Value = value; Name = name; }
        public static string PrimitiveName => "SmartEnumLikePrimitive";
        public bool IsDefault => false;
        public static SmartEnumLikePrimitive Create(int value) => new(value, value.ToString());
        public static bool TryCreate(int value, out SmartEnumLikePrimitive result, out EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError) { result = Create(value); validationError = default; return true; }
    }

    private readonly record struct StringTestPrimitive : IDomainPrimitive<StringTestPrimitive, string>
    {
        public string Value { get; }
        private StringTestPrimitive(string value) => Value = value;
        public static string PrimitiveName => "StringTestPrimitive";
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static StringTestPrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out StringTestPrimitive result, out EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError) { result = new(value); validationError = default; return true; }
    }

    [Fact]
    public void CreateUnvalidated_SmartEnumTwoArgPrivateConstructor_ShouldCreateInstance()
    {
        var item = DomainPrimitiveTestBuilder.CreateUnvalidated<SmartEnumLikePrimitive, int>(7);
        item.Value.Should().Be(7);
        item.Name.Should().Be("7");
    }

    [Fact]
    public void FluentBuilder_WithNullReferenceValue_ShouldClearHasValueAndReportExactMessage()
    {
        var builder = DomainPrimitiveTestBuilder.For<StringTestPrimitive, string>()
            .WithValue("abc")
            .WithValue(null!);

        Action act = () => builder.BuildOrThrow();
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.ParamName == "value"
                && e.Error.Code == "NULL_INPUT"
                && e.Error.Message == "Value was not provided to DomainPrimitiveTestBuilder.");

        builder.Build(out _, out var error).Should().BeFalse();
        error.Code.Should().Be("NULL_INPUT");
        error.Message.Should().Be("Value was not provided to DomainPrimitiveTestBuilder.");
    }
}








