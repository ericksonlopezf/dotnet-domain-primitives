// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[StringPrimitive]
[Length(1, 100)]
[Normalize<UppercasePrefixNormalizer>]
public readonly partial record struct CustomNormalizedString;
