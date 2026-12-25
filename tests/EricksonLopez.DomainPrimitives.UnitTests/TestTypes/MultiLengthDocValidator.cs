// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class MultiLengthDocValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value) =>
        value != null && value.Length != 8
            ? new PrimitiveError("DOC_LENGTH_REQUIRED", "Document ID length must be exactly 8 characters.")
            : PrimitiveError.None;
}
