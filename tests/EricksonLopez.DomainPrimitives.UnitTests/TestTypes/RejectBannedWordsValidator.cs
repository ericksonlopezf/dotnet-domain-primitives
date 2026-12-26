// Copyright © Erickson Lopez. MIT License.
using System;
using global::EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class RejectBannedWordsValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value)
    {
        if (value != null && value.Contains("BANNED", StringComparison.OrdinalIgnoreCase))
        {
            return new PrimitiveError("RT1_BANNED_WORD", "Value contains forbidden keyword.");
        }
        return PrimitiveError.None;
    }
}
