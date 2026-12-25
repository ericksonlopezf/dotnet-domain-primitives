// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.UnitTests.TestTypes;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace EricksonLopez.DomainPrimitives.UnitTests;

/// <summary>
/// Adversarial stress tests for StrongIdGenerator custom validation:
/// - Rejection of invalid inputs and creation of valid instances
/// - RejectEmpty = false vs RejectEmpty = true
/// - Multiple chained custom validators
/// - Guid-backed StrongIds with custom validators
/// </summary>
public sealed class StrongIdAdversarialTests
{

    [Fact]
    public void StrictOrder_Create_WithNull_ThrowsArgumentNullException()
    {
        Action act = () => StrictOrderStrongId.Create(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void StrictOrder_TryCreate_WithNull_ReturnsFalseWithNullInputError()
    {
        bool success = StrictOrderStrongId.TryCreate(null!, out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("NULL_INPUT");
    }

    [Fact]
    public void StrictOrder_Create_WithEmptyString_FailsWithEmptyError()
    {
        Action act = () => StrictOrderStrongId.Create(string.Empty);
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "EMPTY" && e.Error.Message == "StrictOrderStrongId must not be empty.");
    }

    [Fact]
    public void StrictOrder_TryCreate_WithEmptyString_ReturnsFalseWithEmptyError()
    {
        bool success = StrictOrderStrongId.TryCreate(string.Empty, out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("EMPTY");
    }

    [Fact]
    public void StrictOrder_Create_WithWhitespace_FailsWithEmptyError()
    {
        Action act = () => StrictOrderStrongId.Create("    ");
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "EMPTY");
    }

    [Fact]
    public void StrictOrder_Create_WithInvalidPrefix_FailsWithCustomError()
    {
        Action act = () => StrictOrderStrongId.Create("INVALID-12345");
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "INVALID_ORDER_PREFIX" && e.Error.Message == "Order ID must begin with 'ORD-'.");
    }

    [Fact]
    public void StrictOrder_TryCreate_WithInvalidPrefix_ReturnsFalseWithCustomError()
    {
        bool success = StrictOrderStrongId.TryCreate("INVALID-12345", out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("INVALID_ORDER_PREFIX");
        error.Message.Should().Be("Order ID must begin with 'ORD-'.");
    }

    [Fact]
    public void StrictOrder_Create_WithValidPrefix_CreatesValidInstance()
    {
        var id = StrictOrderStrongId.Create("ORD-54321");
        id.IsDefault.Should().BeFalse();
        id.Value.Should().Be("ORD-54321");
    }

    [Fact]
    public void StrictOrder_TryCreate_WithValidPrefix_ReturnsTrue()
    {
        bool success = StrictOrderStrongId.TryCreate("ORD-98765", out var id, out var error);
        success.Should().BeTrue();
        id.IsDefault.Should().BeFalse();
        id.Value.Should().Be("ORD-98765");
        error.Should().Be(PrimitiveError.None);
    }

    [Fact]
    public void StrictOrder_EmptySentinel_HasIsDefaultTrue_AndValueThrows()
    {
        var empty = StrictOrderStrongId.Empty;
        empty.IsDefault.Should().BeTrue();
        Action act = () => _ = empty.Value;
        act.Should().Throw<InvalidOperationException>();
    }


    [Fact]
    public void LenientOrder_Create_WithNull_ThrowsArgumentNullException()
    {
        Action act = () => LenientOrderStrongId.Create(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void LenientOrder_TryCreate_WithNull_ReturnsFalseWithNullInputError()
    {
        bool success = LenientOrderStrongId.TryCreate(null!, out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("NULL_INPUT");
    }

    [Fact]
    public void LenientOrder_Create_WithEmptyString_SucceedsBecauseValidatorAllowsEmpty()
    {
        var id = LenientOrderStrongId.Create(string.Empty);
        id.Value.Should().Be(string.Empty);
        id.IsDefault.Should().BeFalse();
    }

    [Fact]
    public void LenientOrder_TryCreate_WithEmptyString_ReturnsTrue()
    {
        bool success = LenientOrderStrongId.TryCreate(string.Empty, out var id, out var error);
        success.Should().BeTrue();
        id.Value.Should().Be(string.Empty);
        error.Should().Be(PrimitiveError.None);
    }

    [Fact]
    public void LenientOrder_EmptySentinel_ReturnsInitializedEmptyStringInstance()
    {
        var empty = LenientOrderStrongId.Empty;
        empty.IsDefault.Should().BeFalse();
        empty.Value.Should().Be(string.Empty);
    }

    [Fact]
    public void LenientOrder_Create_WithWhitespace_FailsCustomValidator()
    {
        Action act = () => LenientOrderStrongId.Create("   ");
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "INVALID_ORDER_PATTERN");
    }

    [Fact]
    public void LenientOrder_Create_WithInvalidPrefix_FailsCustomValidator()
    {
        Action act = () => LenientOrderStrongId.Create("BAD-001");
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "INVALID_ORDER_PATTERN");
    }

    [Fact]
    public void LenientOrder_Create_WithValidPrefix_Succeeds()
    {
        var id = LenientOrderStrongId.Create("ORD-999");
        id.Value.Should().Be("ORD-999");
    }


    [Fact]
    public void MultiValidator_WhenFailsFirstValidator_ReturnsFirstValidatorError()
    {
        // "DOC-" prefix missing -> fails MultiPrefixDocValidator
        bool success = MultiValidatorStrongId.TryCreate("BAD-1234", out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("DOC_PREFIX_REQUIRED");
    }

    [Fact]
    public void MultiValidator_WhenPassesFirstButFailsSecond_ReturnsSecondValidatorError()
    {
        // Starts with "DOC-" (passes first), but length is 5 != 8 -> fails MultiLengthDocValidator
        bool success = MultiValidatorStrongId.TryCreate("DOC-1", out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("DOC_LENGTH_REQUIRED");
    }

    [Fact]
    public void MultiValidator_WhenPassesAllValidators_CreatesInstance()
    {
        // Starts with "DOC-" and length is exactly 8 ("DOC-1234") -> passes all
        var id = MultiValidatorStrongId.Create("DOC-1234");
        id.Value.Should().Be("DOC-1234");
        id.IsDefault.Should().BeFalse();

        bool success = MultiValidatorStrongId.TryCreate("DOC-5678", out var id2, out var error);
        success.Should().BeTrue();
        id2.Value.Should().Be("DOC-5678");
        error.Should().Be(PrimitiveError.None);
    }


    [Fact]
    public void StrictGuid_Create_WithGuidEmpty_FailsWithEmptyError()
    {
        Action act = () => StrictGuidCustomStrongId.Create(Guid.Empty);
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "EMPTY" && e.Error.Message == "StrictGuidCustomStrongId must not be empty.");
    }

    [Fact]
    public void StrictGuid_TryCreate_WithGuidEmpty_ReturnsFalseWithEmptyError()
    {
        bool success = StrictGuidCustomStrongId.TryCreate(Guid.Empty, out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("EMPTY");
    }

    [Fact]
    public void StrictGuid_Create_WithBlockedGuid_FailsCustomValidator()
    {
        Action act = () => StrictGuidCustomStrongId.Create(GuidConstants.BlockedGuid);
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "BLOCKED_GUID" && e.Error.Message == "This specific Guid is blocked by custom validator.");
    }

    [Fact]
    public void StrictGuid_TryCreate_WithBlockedGuid_ReturnsFalseWithCustomError()
    {
        bool success = StrictGuidCustomStrongId.TryCreate(GuidConstants.BlockedGuid, out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("BLOCKED_GUID");
        error.Message.Should().Be("This specific Guid is blocked by custom validator.");
    }

    [Fact]
    public void StrictGuid_Create_WithAllowedGuid_Succeeds()
    {
        var id = StrictGuidCustomStrongId.Create(GuidConstants.AllowedGuid);
        id.Value.Should().Be(GuidConstants.AllowedGuid);
        id.IsDefault.Should().BeFalse();

        bool success = StrictGuidCustomStrongId.TryCreate(GuidConstants.AllowedGuid, out var id2, out var error);
        success.Should().BeTrue();
        id2.Value.Should().Be(GuidConstants.AllowedGuid);
        error.Should().Be(PrimitiveError.None);
    }

    // ─── 5. Guid-Backed StrongId with RejectEmpty = false & CustomValidator ──

    [Fact]
    public void LenientGuid_Create_WithGuidEmpty_SucceedsBecauseRejectEmptyIsFalse()
    {
        var id = LenientGuidCustomStrongId.Create(Guid.Empty);
        id.Value.Should().Be(Guid.Empty);
        id.IsDefault.Should().BeFalse();
    }

    [Fact]
    public void LenientGuid_TryCreate_WithGuidEmpty_ReturnsTrue()
    {
        bool success = LenientGuidCustomStrongId.TryCreate(Guid.Empty, out var id, out var error);
        success.Should().BeTrue();
        id.Value.Should().Be(Guid.Empty);
        error.Should().Be(PrimitiveError.None);
    }

    [Fact]
    public void LenientGuid_Create_WithBlockedGuid_FailsCustomValidator()
    {
        Action act = () => LenientGuidCustomStrongId.Create(GuidConstants.BlockedGuid);
        act.Should().Throw<DomainPrimitiveValidationException>()
            .Where(e => e.Error.Code == "BLOCKED_GUID");
    }

    [Fact]
    public void LenientGuid_TryCreate_WithBlockedGuid_ReturnsFalseWithCustomError()
    {
        bool success = LenientGuidCustomStrongId.TryCreate(GuidConstants.BlockedGuid, out var id, out var error);
        success.Should().BeFalse();
        id.IsDefault.Should().BeTrue();
        error.Code.Should().Be("BLOCKED_GUID");
    }

    [Fact]
    public void LenientGuid_Create_WithAllowedGuid_Succeeds()
    {
        var id = LenientGuidCustomStrongId.Create(GuidConstants.AllowedGuid);
        id.Value.Should().Be(GuidConstants.AllowedGuid);
        id.IsDefault.Should().BeFalse();
    }
}
