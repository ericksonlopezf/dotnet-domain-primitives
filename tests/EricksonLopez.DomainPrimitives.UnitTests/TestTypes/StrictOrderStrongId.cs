// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[StrongId<string>]
[CustomValidator<StrictOrderPrefixValidator>]
public readonly partial record struct StrictOrderStrongId;
