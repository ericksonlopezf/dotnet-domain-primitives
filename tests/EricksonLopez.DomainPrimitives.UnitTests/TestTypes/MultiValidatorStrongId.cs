// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[StrongId<string>]
[CustomValidator<MultiPrefixDocValidator>]
[CustomValidator<MultiLengthDocValidator>]
public readonly partial record struct MultiValidatorStrongId;
