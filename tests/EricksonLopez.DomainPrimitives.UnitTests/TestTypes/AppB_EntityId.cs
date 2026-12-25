// Copyright © Erickson Lopez. MIT License.
using System;
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.AppB;

[StrongId<Guid>]
public readonly partial record struct DuplicateEntityId;
