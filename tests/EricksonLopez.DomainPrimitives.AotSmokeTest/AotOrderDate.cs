// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.AotSmokeTest;

[DatePrimitive(Kind = DatePrimitiveKind.DateOnly)]
public readonly partial record struct AotOrderDate;
