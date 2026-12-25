// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class StrictOrderPrefixValidator : ICustomValidator<string>
{
    public static PrimitiveError Validate(string value) =>
        value != null && !value.StartsWith("ORD-", StringComparison.Ordinal)
            ? new PrimitiveError("INVALID_ORDER_PREFIX", "Order ID must begin with 'ORD-'.")
            : PrimitiveError.None;
}
