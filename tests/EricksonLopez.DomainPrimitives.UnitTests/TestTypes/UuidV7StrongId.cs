// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

/// <summary>
/// RFC 9562 Version 7 time-ordered Guid StrongId test primitive.
/// </summary>
[StrongId<Guid>(UuidVersion = UuidVersion.V7)]
public readonly partial record struct UuidV7StrongId;
