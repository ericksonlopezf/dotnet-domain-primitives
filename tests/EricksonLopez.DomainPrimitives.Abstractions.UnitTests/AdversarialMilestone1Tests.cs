// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Abstractions.UnitTests;

/// <summary>
/// Adversarial challenge test suite for Milestone 1:
/// - Stress-tests PrimitiveError constructors, normalization, and null guards.
/// - Stress-tests PrimitiveCollectionExtensions exception wrapping and delegate overloads.
/// - Tests IGuidStrongId contract conformance.
/// </summary>
public class AdversarialMilestone1Tests
{
    // 1. PrimitiveError Stress Tests

    [Fact]
    public void PrimitiveError_BothNull_ShouldNotBeError()
    {
        var error = new PrimitiveError(null, null);

        error.IsError.Should().BeFalse();
        error.Code.Should().BeNull();
        error.Message.Should().BeNull();
    }

    [Fact]
    public void PrimitiveError_BothEmptyStrings_ShouldNotBeError()
    {
        var error = new PrimitiveError("", "");

        error.IsError.Should().BeFalse();
        error.Code.Should().Be(string.Empty);
        error.Message.Should().Be(string.Empty);
    }

    [Fact]
    public void PrimitiveError_BothWhitespace_ShouldNotBeError()
    {
        var error = new PrimitiveError("   ", "   ");

        error.IsError.Should().BeFalse();
        error.Code.Should().Be(string.Empty);
        error.Message.Should().Be(string.Empty);
    }

    [Fact]
    public void PrimitiveError_NullCodeWithValidMessage_ShouldBeErrorWithDefaultCode()
    {
        var error = new PrimitiveError(null, "some message");

        error.IsError.Should().BeTrue();
        error.Code.Should().Be("VALIDATION_ERROR");
        error.Message.Should().Be("some message");

        // Verify no NullReferenceException when dereferencing properties
        int codeLength = error.Code.Length;
        int messageLength = error.Message.Length;
        codeLength.Should().Be(16);
        messageLength.Should().Be(12);
    }

    [Fact]
    public void PrimitiveError_WhitespaceCodeWithValidMessage_ShouldBeErrorWithDefaultCode()
    {
        var error = new PrimitiveError("   ", "some message");

        error.IsError.Should().BeTrue();
        error.Code.Should().Be("VALIDATION_ERROR");
        error.Message.Should().Be("some message");
    }

    [Fact]
    public void PrimitiveError_ValidCodeWithNullMessage_ShouldBeErrorWithEmptyMessage()
    {
        var error = new PrimitiveError("CODE", null);

        error.IsError.Should().BeTrue();
        error.Code.Should().Be("CODE");
        error.Message.Should().Be(string.Empty);

        // Verify no NullReferenceException when dereferencing properties
        int codeLength = error.Code.Length;
        int messageLength = error.Message.Length;
        codeLength.Should().Be(4);
        messageLength.Should().Be(0);
    }

    [Fact]
    public void PrimitiveError_Deconstruct_ShouldReturnAssignedValues()
    {
        var error = new PrimitiveError(null, "some message");
        var (code, message) = error;

        code.Should().Be("VALIDATION_ERROR");
        message.Should().Be("some message");
    }

    [Fact]
    public void PrimitiveError_Create_NullCode_ShouldThrowArgumentNullException()
    {
        Action act = () => PrimitiveError.Create(null!, "some message");

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("code");
    }

    [Fact]
    public void PrimitiveError_Create_NullMessage_ShouldThrowArgumentNullException()
    {
        Action act = () => PrimitiveError.Create("CODE", null!);

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("message");
    }

    // 2. PrimitiveCollectionExtensions Stress Tests

    [Fact]
    public void ToDomainPrimitiveArray_ICollection_InvalidInMiddle_ShouldThrowWithExactIndexAndInnerException()
    {
        // Invalid element (-99) at index 2
        var collection = new List<int> { 10, 20, -99, 40 };

        Action act = () => collection.ToDomainPrimitiveArray<TestPrimitive, int>();

        var exception = act.Should().Throw<ArgumentException>()
           .WithMessage("Element at index 2 failed validation: [Invalid] Value cannot be negative.*")
           .WithParameterName("values")
           .Which;

        exception.InnerException.Should().NotBeNull();
        exception.InnerException.Should().BeOfType<DomainPrimitiveValidationException>();
        var domainEx = (DomainPrimitiveValidationException)exception.InnerException!;
        domainEx.Error.Code.Should().Be("Invalid");
        domainEx.Error.Message.Should().Be("Value cannot be negative.");
    }

    [Fact]
    public void ToDomainPrimitiveArray_NonICollection_InvalidInMiddle_ShouldThrowWithExactIndexAndInnerException()
    {
        static IEnumerable<int> GenerateLazy()
        {
            yield return 100;
            yield return 200;
            yield return -300; // index 2
            yield return 400;
        }

        Action act = () => GenerateLazy().ToDomainPrimitiveArray<TestPrimitive, int>();

        var exception = act.Should().Throw<ArgumentException>()
           .WithMessage("Element at index 2 failed validation: [Invalid] Value cannot be negative.*")
           .WithParameterName("values")
           .Which;

        exception.InnerException.Should().NotBeNull();
        exception.InnerException.Should().BeOfType<DomainPrimitiveValidationException>();
    }

    [Fact]
    public void ToDomainPrimitiveArray_NullSource_ShouldThrowArgumentNullException()
    {
        IEnumerable<int> nullCollection = null!;

        Action act = () => nullCollection.ToDomainPrimitiveArray<TestPrimitive, int>();

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("values");
    }

    [Fact]
    public void ToDomainPrimitiveList_NullSource_ShouldThrowArgumentNullException()
    {
        IEnumerable<int> nullCollection = null!;

        Action act = () => nullCollection.ToDomainPrimitiveList<TestPrimitive, int>();

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("values");
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveList_NullSource_ShouldThrowArgumentNullException()
    {
        IEnumerable<int> nullValues = null!;

        Action act = () => nullValues.ToDomainPrimitiveList(TestPrimitive.Create);

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("values");
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveList_NullFactory_ShouldThrowArgumentNullException()
    {
        var values = new[] { 1, 2, 3 };

        Action act = () => values.ToDomainPrimitiveList<TestPrimitive, int>(null!);

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("factory");
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveArray_NullSource_ShouldThrowArgumentNullException()
    {
        IEnumerable<int> nullValues = null!;

        Action act = () => nullValues.ToDomainPrimitiveArray(TestPrimitive.Create);

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("values");
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveArray_NullFactory_ShouldThrowArgumentNullException()
    {
        var values = new[] { 1, 2, 3 };

        Action act = () => values.ToDomainPrimitiveArray<TestPrimitive, int>(null!);

        act.Should().Throw<ArgumentNullException>()
           .WithParameterName("factory");
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveList_ValidItems_ICollection_ShouldConvertSuccessfully()
    {
        var collection = new List<int> { 5, 10, 15 };

        var result = collection.ToDomainPrimitiveList(x => TestPrimitive.Create(x));

        result.Should().HaveCount(3);
        result[0].Value.Should().Be(5);
        result[1].Value.Should().Be(10);
        result[2].Value.Should().Be(15);
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveList_ValidItems_NonICollection_ShouldConvertSuccessfully()
    {
        static IEnumerable<int> GenerateLazy()
        {
            yield return 7;
            yield return 14;
        }

        var result = GenerateLazy().ToDomainPrimitiveList(x => TestPrimitive.Create(x));

        result.Should().HaveCount(2);
        result[0].Value.Should().Be(7);
        result[1].Value.Should().Be(14);
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveList_InvalidItem_ShouldThrowArgumentExceptionWithIndex()
    {
        var collection = new List<int> { 1, 2, -3, 4 };

        Action act = () => collection.ToDomainPrimitiveList(x => TestPrimitive.Create(x));

        var exception = act.Should().Throw<ArgumentException>()
           .WithMessage("Element at index 2 failed validation: [Invalid] Value cannot be negative.*")
           .WithParameterName("values")
           .Which;

        exception.InnerException.Should().BeOfType<DomainPrimitiveValidationException>();
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveList_InvalidItem_NonICollection_ShouldThrowArgumentExceptionWithIndex()
    {
        static IEnumerable<int> GenerateLazy()
        {
            yield return 1;
            yield return -2; // index 1
            yield return 3;
        }

        Action act = () => GenerateLazy().ToDomainPrimitiveList(x => TestPrimitive.Create(x));

        var exception = act.Should().Throw<ArgumentException>()
           .WithMessage("Element at index 1 failed validation: [Invalid] Value cannot be negative.*")
           .WithParameterName("values")
           .Which;

        exception.InnerException.Should().BeOfType<DomainPrimitiveValidationException>();
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveArray_ValidItems_ICollection_ShouldConvertSuccessfully()
    {
        var collection = new List<int> { 5, 10, 15 };

        var result = collection.ToDomainPrimitiveArray(x => TestPrimitive.Create(x));

        result.Should().HaveCount(3);
        result[0].Value.Should().Be(5);
        result[1].Value.Should().Be(10);
        result[2].Value.Should().Be(15);
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveArray_ValidItems_NonICollection_ShouldConvertSuccessfully()
    {
        static IEnumerable<int> GenerateLazy()
        {
            yield return 8;
            yield return 16;
        }

        var result = GenerateLazy().ToDomainPrimitiveArray(x => TestPrimitive.Create(x));

        result.Should().HaveCount(2);
        result[0].Value.Should().Be(8);
        result[1].Value.Should().Be(16);
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveArray_InvalidItem_ICollection_ShouldThrowArgumentExceptionWithIndex()
    {
        var collection = new List<int> { 10, -20, 30 };

        Action act = () => collection.ToDomainPrimitiveArray(x => TestPrimitive.Create(x));

        var exception = act.Should().Throw<ArgumentException>()
           .WithMessage("Element at index 1 failed validation: [Invalid] Value cannot be negative.*")
           .WithParameterName("values")
           .Which;

        exception.InnerException.Should().BeOfType<DomainPrimitiveValidationException>();
    }

    [Fact]
    public void Delegate_ToDomainPrimitiveArray_InvalidItem_NonICollection_ShouldThrowArgumentExceptionWithIndex()
    {
        static IEnumerable<int> GenerateLazy()
        {
            yield return 10;
            yield return 20;
            yield return -30; // index 2
        }

        Action act = () => GenerateLazy().ToDomainPrimitiveArray(x => TestPrimitive.Create(x));

        var exception = act.Should().Throw<ArgumentException>()
           .WithMessage("Element at index 2 failed validation: [Invalid] Value cannot be negative.*")
           .WithParameterName("values")
           .Which;

        exception.InnerException.Should().BeOfType<DomainPrimitiveValidationException>();
    }

    // 3. IGuidStrongId Contract Conformance Tests

    private readonly struct MockGuidId : IGuidStrongId<MockGuidId>
    {
        private readonly Guid _value;
        private readonly bool _initialized;

        public MockGuidId(Guid value)
        {
            _value = value;
            _initialized = true;
        }

        public Guid Value => _value;
        public bool IsDefault => !_initialized;
        public static string PrimitiveName => "MockGuidId";
        public static MockGuidId Empty => default;

        public static MockGuidId Create() => new(Guid.NewGuid());
        public static MockGuidId Create(Guid value) => new(value);
        public static bool TryCreate(Guid value, out MockGuidId result, out PrimitiveError validationError)
        {
            result = new MockGuidId(value);
            validationError = PrimitiveError.None;
            return true;
        }
    }

    [Fact]
    public void IGuidStrongId_Create_GeneratesNonEmptyUniqueGuids()
    {
        var id1 = MockGuidId.Create();
        var id2 = MockGuidId.Create();

        id1.Value.Should().NotBe(Guid.Empty);
        id2.Value.Should().NotBe(Guid.Empty);
        id1.Value.Should().NotBe(id2.Value);
    }

    [Fact]
    public void IGuidStrongId_Empty_ReturnsDefaultSentinel()
    {
        var empty = MockGuidId.Empty;

        empty.Value.Should().Be(Guid.Empty);
        empty.IsDefault.Should().BeTrue();
    }

    [Fact]
    public void IGuidStrongId_GenericConstraint_SupportsFactoryCall()
    {
        static T CreateViaInterface<T>() where T : struct, IGuidStrongId<T>
        {
            return T.Create();
        }

        var id = CreateViaInterface<MockGuidId>();
        id.Value.Should().NotBe(Guid.Empty);
    }
}
