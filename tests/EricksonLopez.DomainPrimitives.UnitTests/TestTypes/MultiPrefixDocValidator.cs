// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class MultiPrefixDocValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value) =>
        value != null && !value.StartsWith("DOC-", StringComparison.Ordinal)
            ? new PrimitiveError("DOC_PREFIX_REQUIRED", "Document ID must start with 'DOC-'.")
            : PrimitiveError.None;
}
