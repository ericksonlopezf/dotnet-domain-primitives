// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[SmartEnum<string>]
public readonly partial record struct OrderProcessingStatus
{
    public static readonly OrderProcessingStatus Pending = new("PENDING", nameof(Pending));
    public static readonly OrderProcessingStatus Completed = new("COMPLETED", nameof(Completed));
    public static readonly OrderProcessingStatus Cancelled = new("CANCELLED", nameof(Cancelled));
}
