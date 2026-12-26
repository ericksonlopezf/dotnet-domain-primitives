// Copyright © Erickson Lopez. MIT License.
using System;
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.AppA;

[StrongId<Guid>]
public readonly partial record struct DuplicateEntityId;
