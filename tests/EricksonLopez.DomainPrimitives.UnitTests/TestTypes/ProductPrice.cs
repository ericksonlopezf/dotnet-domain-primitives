// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[Price(Min = 0, Max = 1_000_000)]
public readonly partial record struct ProductPrice;
