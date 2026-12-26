// Copyright © Erickson Lopez. MIT License.
using EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.AotSmokeTest;

[ValueObject]
public readonly partial record struct AotAddress
{
    public required string Street { get; init; }
    public required string City { get; init; }
}
