// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[StrongId<Guid>]
[CustomValidator<BlockedGuidValidator>]
public readonly partial record struct StrictGuidCustomStrongId;
