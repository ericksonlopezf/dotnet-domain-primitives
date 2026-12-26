// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.AotSmokeTest;

[StringPrimitive]
[Trim]
[MinLength(2)]
[MaxLength(50)]
public readonly partial record struct AotCustomerName;
