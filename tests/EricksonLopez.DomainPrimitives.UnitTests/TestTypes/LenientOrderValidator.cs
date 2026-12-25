// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class LenientOrderValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (value == string.Empty)
            return PrimitiveError.None;

        return value != null && value.StartsWith("ORD-", StringComparison.Ordinal)
            ? PrimitiveError.None
            : new PrimitiveError("INVALID_ORDER_PATTERN", "Order ID must be empty or start with 'ORD-'.");
    }
}
