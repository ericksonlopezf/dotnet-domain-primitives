// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class StrictPositiveIntValidator : ICustomValidator<int>
{
    public static PrimitiveError Validate(int value)
    {
        return value <= 0
            ? new PrimitiveError("RT1_INVALID_POSITIVE", "Value must be strictly greater than 0.")
            : PrimitiveError.None;
    }
}
