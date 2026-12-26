// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[TaxRate(Min = 0, Max = 100)]
public readonly partial record struct SalesTaxRate;
