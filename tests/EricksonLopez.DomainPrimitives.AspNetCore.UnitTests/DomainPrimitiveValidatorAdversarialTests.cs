// Copyright © Erickson Lopez. MIT License.
using System.ComponentModel.DataAnnotations;
using System.Linq;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.AspNetCore;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace EricksonLopez.DomainPrimitives.AspNetCore.UnitTests;

/// <summary>
/// Adversarial stress tests for DomainPrimitiveValidator and DomainPrimitiveValidationAttribute.
/// Tests error message edge cases: null message, empty string, whitespace, and custom message preservation.
/// </summary>
public sealed class DomainPrimitiveValidatorAdversarialTests
{

    private readonly record struct NullMessagePrimitive(string Value) : IDomainPrimitive<NullMessagePrimitive, string>
    {
        public static string PrimitiveName => nameof(NullMessagePrimitive);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static NullMessagePrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out NullMessagePrimitive result, out PrimitiveError validationError)
        {
            result = default;
            // Explicitly set Message to null via init property to stress-test literal null
            validationError = new PrimitiveError { Code = "NULL_MSG", Message = null };
            return false;
        }
    }

    private readonly record struct EmptyStringMessagePrimitive(string Value) : IDomainPrimitive<EmptyStringMessagePrimitive, string>
    {
        public static string PrimitiveName => nameof(EmptyStringMessagePrimitive);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static EmptyStringMessagePrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out EmptyStringMessagePrimitive result, out PrimitiveError validationError)
        {
            result = default;
            // Empty string error message
            validationError = new PrimitiveError("EMPTY_MSG", string.Empty);
            return false;
        }
    }

    private readonly record struct WhitespaceMessagePrimitive(string Value) : IDomainPrimitive<WhitespaceMessagePrimitive, string>
    {
        public static string PrimitiveName => nameof(WhitespaceMessagePrimitive);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static WhitespaceMessagePrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out WhitespaceMessagePrimitive result, out PrimitiveError validationError)
        {
            result = default;
            // Whitespace string error message
            validationError = new PrimitiveError("WHITESPACE_MSG", "   ");
            return false;
        }
    }

    private readonly record struct CustomMessagePrimitive(string Value) : IDomainPrimitive<CustomMessagePrimitive, string>
    {
        public static string PrimitiveName => nameof(CustomMessagePrimitive);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static CustomMessagePrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out CustomMessagePrimitive result, out PrimitiveError validationError)
        {
            result = default;
            // Custom descriptive error message
            validationError = new PrimitiveError("CUSTOM_ERR", "Field failed proprietary business rule XYZ-99.");
            return false;
        }
    }

    private readonly record struct SuccessPrimitive(string Value) : IDomainPrimitive<SuccessPrimitive, string>
    {
        public static string PrimitiveName => nameof(SuccessPrimitive);
        public bool IsDefault => string.IsNullOrEmpty(Value);
        public static SuccessPrimitive Create(string value) => new(value);
        public static bool TryCreate(string value, out SuccessPrimitive result, out PrimitiveError validationError)
        {
            result = new(value);
            validationError = PrimitiveError.None;
            return true;
        }
    }


    [Fact]
    public void Validate_WhenMessageIsStrictlyNull_FallbackMessageTriggered()
    {
        var results = DomainPrimitiveValidator
            .Validate<NullMessagePrimitive, string>("any", "MemberA")
            .ToList();

        results.Should().HaveCount(1);
        results[0].MemberNames.Should().Contain("MemberA");
        results[0].ErrorMessage.Should().Be("The value is not a valid NullMessagePrimitive.");
    }

    [Fact]
    public void Validate_WhenMessageIsEmptyString_FallbackMessageTriggered()
    {
        var results = DomainPrimitiveValidator
            .Validate<EmptyStringMessagePrimitive, string>("any", "MemberB")
            .ToList();

        results.Should().HaveCount(1);
        results[0].MemberNames.Should().Contain("MemberB");
        results[0].ErrorMessage.Should().Be("The value is not a valid EmptyStringMessagePrimitive.");
    }

    [Fact]
    public void Validate_WhenMessageIsWhitespace_PreservesWhitespaceMessage()
    {
        var results = DomainPrimitiveValidator
            .Validate<WhitespaceMessagePrimitive, string>("any", "MemberC")
            .ToList();

        results.Should().HaveCount(1);
        results[0].MemberNames.Should().Contain("MemberC");
        // string.IsNullOrEmpty("   ") is false, so whitespace custom message is preserved
        results[0].ErrorMessage.Should().Be("   ");
    }

    [Fact]
    public void Validate_WhenMessageIsCustom_PreservesCustomMessage()
    {
        var results = DomainPrimitiveValidator
            .Validate<CustomMessagePrimitive, string>("any", "MemberD")
            .ToList();

        results.Should().HaveCount(1);
        results[0].MemberNames.Should().Contain("MemberD");
        results[0].ErrorMessage.Should().Be("Field failed proprietary business rule XYZ-99.");
    }

    [Fact]
    public void Validate_WhenValidationSucceeds_ReturnsEmptySequence()
    {
        var results = DomainPrimitiveValidator
            .Validate<SuccessPrimitive, string>("valid", "MemberE")
            .ToList();

        results.Should().BeEmpty();
    }


    [Fact]
    public void ValidateSingle_WhenMessageIsStrictlyNull_FallbackMessageTriggered()
    {
        var result = DomainPrimitiveValidator
            .ValidateSingle<NullMessagePrimitive, string>("any", "MemberA");

        result.Should().NotBeNull();
        result.Should().NotBe(ValidationResult.Success);
        result!.MemberNames.Should().Contain("MemberA");
        result.ErrorMessage.Should().Be("The value is not a valid NullMessagePrimitive.");
    }

    [Fact]
    public void ValidateSingle_WhenMessageIsEmptyString_FallbackMessageTriggered()
    {
        var result = DomainPrimitiveValidator
            .ValidateSingle<EmptyStringMessagePrimitive, string>("any", "MemberB");

        result.Should().NotBeNull();
        result.Should().NotBe(ValidationResult.Success);
        result!.MemberNames.Should().Contain("MemberB");
        result.ErrorMessage.Should().Be("The value is not a valid EmptyStringMessagePrimitive.");
    }

    [Fact]
    public void ValidateSingle_WhenMessageIsWhitespace_PreservesWhitespaceMessage()
    {
        var result = DomainPrimitiveValidator
            .ValidateSingle<WhitespaceMessagePrimitive, string>("any", "MemberC");

        result.Should().NotBeNull();
        result.Should().NotBe(ValidationResult.Success);
        result!.MemberNames.Should().Contain("MemberC");
        result.ErrorMessage.Should().Be("   ");
    }

    [Fact]
    public void ValidateSingle_WhenMessageIsCustom_PreservesCustomMessage()
    {
        var result = DomainPrimitiveValidator
            .ValidateSingle<CustomMessagePrimitive, string>("any", "MemberD");

        result.Should().NotBeNull();
        result.Should().NotBe(ValidationResult.Success);
        result!.MemberNames.Should().Contain("MemberD");
        result.ErrorMessage.Should().Be("Field failed proprietary business rule XYZ-99.");
    }

    [Fact]
    public void ValidateSingle_WhenValidationSucceeds_ReturnsSuccess()
    {
        var result = DomainPrimitiveValidator
            .ValidateSingle<SuccessPrimitive, string>("valid", "MemberE");

        result.Should().Be(ValidationResult.Success);
    }

    // ─── Adversarial Tests: DomainPrimitiveValidationAttribute Integration ──

    [Fact]
    public void ValidationAttribute_WhenMessageIsEmptyString_UsesFallbackMessage()
    {
        var attribute = new DomainPrimitiveValidationAttribute<EmptyStringMessagePrimitive, string>();
        var context = new ValidationContext(new object()) { MemberName = "FieldEmpty" };

        var result = attribute.GetValidationResult("bad", context);

        result.Should().NotBeNull();
        result.Should().NotBe(ValidationResult.Success);
        result!.MemberNames.Should().Contain("FieldEmpty");
        result.ErrorMessage.Should().Be("The value is not a valid EmptyStringMessagePrimitive.");
    }

    [Fact]
    public void ValidationAttribute_WhenMessageIsCustom_PreservesCustomMessage()
    {
        var attribute = new DomainPrimitiveValidationAttribute<CustomMessagePrimitive, string>();
        var context = new ValidationContext(new object()) { MemberName = "FieldCustom" };

        var result = attribute.GetValidationResult("bad", context);

        result.Should().NotBeNull();
        result.Should().NotBe(ValidationResult.Success);
        result!.MemberNames.Should().Contain("FieldCustom");
        result.ErrorMessage.Should().Be("Field failed proprietary business rule XYZ-99.");
    }
}
