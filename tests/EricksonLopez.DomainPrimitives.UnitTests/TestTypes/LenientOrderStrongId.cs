// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[StrongId<string>(RejectEmpty = false)]
[CustomValidator<LenientOrderValidator>]
public readonly partial record struct LenientOrderStrongId;
