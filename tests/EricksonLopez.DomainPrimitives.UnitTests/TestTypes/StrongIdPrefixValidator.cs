// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class StrongIdPrefixValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value) =>
        value != null && !value.StartsWith("ID-", StringComparison.Ordinal)
            ? new PrimitiveError("INVALID_PREFIX", "ID must begin with 'ID-'.")
            : PrimitiveError.None;
}
