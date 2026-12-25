// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[Quantity(Min = 0, Max = 10_000)]
public readonly partial record struct InventoryQuantity;
