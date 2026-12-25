// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class BlockedGuidValidator : ICustomValidator<Guid>
{
    public static PrimitiveError Validate(Guid value) =>
        value == GuidConstants.BlockedGuid
            ? new PrimitiveError("BLOCKED_GUID", "This specific Guid is blocked by custom validator.")
            : PrimitiveError.None;
}
