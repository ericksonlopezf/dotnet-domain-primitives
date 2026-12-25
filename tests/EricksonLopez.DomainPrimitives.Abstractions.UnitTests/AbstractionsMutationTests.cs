// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Abstractions.UnitTests;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201:Do not raise reserved exception types", Justification = "Testing OutOfMemoryException pass-through filter in PrimitiveCollectionExtensions.")]
public sealed class AbstractionsMutationTests
{
    private readonly struct ThrowOtherWithErrorPrimitive : IDomainPrimitive<ThrowOtherWithErrorPrimitive, string>
    {
        public string Value { get; }
        public bool IsDefault => Value is null;
        public static string PrimitiveName => "ThrowOtherWithError";
        private ThrowOtherWithErrorPrimitive(string v) => Value = v;

        public static ThrowOtherWithErrorPrimitive Create(string value)
        {
            if (value == "boom_err" || value == "boom_none")
                throw new InvalidOperationException("raw_boom");
            if (value == "oom")
                throw new OutOfMemoryException("oom_simulated");
            return new ThrowOtherWithErrorPrimitive(value);
        }

        public static bool TryCreate(string value, out ThrowOtherWithErrorPrimitive result, out PrimitiveError validationError)
        {
            if (value == "boom_err")
            {
                result = default;
                validationError = PrimitiveError.Create("CUSTOM_ERR", "Custom failure.");
                return false;
            }
            if (value == "boom_none")
            {
                result = default;
                validationError = PrimitiveError.None;
                return false;
            }
            result = new ThrowOtherWithErrorPrimitive(value);
            validationError = PrimitiveError.None;
            return true;
        }
    }

    private sealed record SequenceTestVo(IReadOnlyList<string?>? Items) : ValueObject
    {
        public static bool AreEqual(IEnumerable<string?>? left, IEnumerable<string?>? right) => SequenceEqual(left, right);
        public static int ComputeHash(IEnumerable<string?>? items) => SequenceHashCode(items);
    }

    [Fact]
    public void PrimitiveCollectionExtensions_CreateElementNonValidationExceptionWithError_ThrowsArgumentExceptionWithDetail()
    {
        Action act = () => new[] { "boom_err" }.ToDomainPrimitiveList<ThrowOtherWithErrorPrimitive, string>();
        act.Should().Throw<ArgumentException>()
            .WithMessage("*[CUSTOM_ERR] Custom failure.*");
    }

    [Fact]
    public void PrimitiveCollectionExtensions_CreateElementNonValidationExceptionWithoutError_ThrowsArgumentExceptionWithExMessage()
    {
        Action act = () => new[] { "boom_none" }.ToDomainPrimitiveList<ThrowOtherWithErrorPrimitive, string>();
        act.Should().Throw<ArgumentException>()
            .WithMessage("*raw_boom*");
    }

    [Fact]
    public void PrimitiveCollectionExtensions_CreateElementOutOfMemory_PropagatesWithoutWrapping()
    {
        Action act = () => new[] { "oom" }.ToDomainPrimitiveList<ThrowOtherWithErrorPrimitive, string>();
        act.Should().Throw<OutOfMemoryException>();
    }

    [Fact]
    public void PrimitiveCollectionExtensions_FactoryThrowsNonValidationException_ThrowsArgumentExceptionWithExMessage()
    {
        Action act = () => new[] { "x" }.ToDomainPrimitiveList<ThrowOtherWithErrorPrimitive, string>(
            _ => throw new InvalidOperationException("factory_failed"));
        act.Should().Throw<ArgumentException>()
            .WithMessage("*factory_failed*");
    }

    [Fact]
    public void PrimitiveCollectionExtensions_FactoryThrowsOutOfMemory_PropagatesWithoutWrapping()
    {
        Action act = () => new[] { "x" }.ToDomainPrimitiveList<ThrowOtherWithErrorPrimitive, string>(
            _ => throw new OutOfMemoryException("factory_oom"));
        act.Should().Throw<OutOfMemoryException>();
    }

    [Fact]
    public void PrimitiveError_InitSettersAndCtorVariants_PreserveInvariants()
    {
        var codeOnly = new PrimitiveError { Code = "ONLY_CODE" };
        codeOnly.Code.Should().Be("ONLY_CODE");
        codeOnly.Message.Should().Be(string.Empty);
        codeOnly.IsError.Should().BeTrue();

        var whitespaceCode = new PrimitiveError { Code = "   " };
        whitespaceCode.Code.Should().Be("   ");
        whitespaceCode.Message.Should().BeNull();
        whitespaceCode.IsError.Should().BeFalse();

        var msgBeforeCode = new PrimitiveError { Message = "Msg first" };
        msgBeforeCode.Code.Should().Be("VALIDATION_ERROR");
        msgBeforeCode.Message.Should().Be("Msg first");
        msgBeforeCode.IsError.Should().BeTrue();

        var whitespaceMsg = new PrimitiveError { Message = "   " };
        whitespaceMsg.Code.Should().BeNull();
        whitespaceMsg.Message.Should().Be("   ");
        whitespaceMsg.IsError.Should().BeFalse();

        var explicitCodeThenMsg = new PrimitiveError { Code = "EXPLICIT", Message = "Msg" };
        explicitCodeThenMsg.Code.Should().Be("EXPLICIT");

        var codeWithNullMessage = new PrimitiveError { Message = "M", Code = "C" };
        codeWithNullMessage.Code.Should().Be("C");

        var nullBoth = new PrimitiveError(null, null);
        nullBoth.Code.Should().BeNull();
        nullBoth.Message.Should().BeNull();
        nullBoth.IsError.Should().BeFalse();
    }

    [Fact]
    public void PrimitiveError_EqualsAndGetHashCode_BehavesConsistently()
    {
        var e1 = PrimitiveError.Create("C1", "M1");
        var e1Copy = PrimitiveError.Create("C1", "M1");
        var eDiffCode = PrimitiveError.Create("C2", "M1");
        var eDiffMsg = PrimitiveError.Create("C1", "M2");
        var emptyWhitespace = new PrimitiveError("  ", "  ");

        PrimitiveError.None.Equals(emptyWhitespace).Should().BeTrue();
        PrimitiveError.None.GetHashCode().Should().Be(0);
        emptyWhitespace.GetHashCode().Should().Be(0);

        e1.Equals(PrimitiveError.None).Should().BeFalse();
        PrimitiveError.None.Equals(e1).Should().BeFalse();
        e1.Equals(e1Copy).Should().BeTrue();
        e1.Equals(eDiffCode).Should().BeFalse();
        e1.Equals(eDiffMsg).Should().BeFalse();

        e1.GetHashCode().Should().Be(e1Copy.GetHashCode());
        e1.GetHashCode().Should().Be(("C1".GetHashCode() * 397) ^ "M1".GetHashCode());
        e1.GetHashCode().Should().NotBe(0);
        e1.GetHashCode().Should().NotBe(eDiffCode.GetHashCode());
        e1.GetHashCode().Should().NotBe(eDiffMsg.GetHashCode());

        var whitespaceWithEmpty = new PrimitiveError { Code = "  ", Message = "" };
        whitespaceWithEmpty.IsError.Should().BeFalse();
    }

    [Fact]
    public void ValueObject_SequenceEqualAndHashCode_HandleAllEdgeCases()
    {
        var listA = new[] { "x", null, "y" };
        var listB = new[] { "x", null, "y" };
        var listC = new[] { "x", "z", "y" };

        SequenceTestVo.AreEqual(listA, listA).Should().BeTrue();
        SequenceTestVo.AreEqual(null, null).Should().BeTrue();
        SequenceTestVo.AreEqual(null, listA).Should().BeFalse();
        SequenceTestVo.AreEqual(listA, null).Should().BeFalse();
        SequenceTestVo.AreEqual(listA, listB).Should().BeTrue();
        SequenceTestVo.AreEqual(listA, listC).Should().BeFalse();

        SequenceTestVo.ComputeHash(null).Should().Be(0);
        SequenceTestVo.ComputeHash(listA).Should().Be(SequenceTestVo.ComputeHash(listB));
        SequenceTestVo.ComputeHash(listA).Should().NotBe(SequenceTestVo.ComputeHash(listC));

        var eq = EqualityComparer<string?>.Default;
        int expectedHash = unchecked((((17 * 31) + eq.GetHashCode("a")) * 31) + eq.GetHashCode("b"));
        SequenceTestVo.ComputeHash(new string?[] { "a", "b" }).Should().Be(expectedHash);
    }
}
