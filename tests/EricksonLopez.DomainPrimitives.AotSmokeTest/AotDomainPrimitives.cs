// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.AotSmokeTest;

[StrongId<Guid>]
public readonly partial record struct AotOrderId;
