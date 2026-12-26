// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.AotSmokeTest;

[NumericPrimitive<decimal>]
[PrimitiveRange(0, 100000)]
public readonly partial record struct AotPrice;
