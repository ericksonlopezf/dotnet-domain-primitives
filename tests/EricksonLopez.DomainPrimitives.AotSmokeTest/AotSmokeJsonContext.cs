// Copyright © Erickson Lopez. MIT License.
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace EricksonLopez.DomainPrimitives.AotSmokeTest;

[JsonSerializable(typeof(AotOrderId))]
[JsonSerializable(typeof(Dictionary<AotOrderId, string>))]
[JsonSerializable(typeof(AotCustomerName))]
[JsonSerializable(typeof(AotPrice))]
[JsonSerializable(typeof(AotLatitude))]
[JsonSerializable(typeof(AotOrderDate))]
[JsonSerializable(typeof(AotPriority))]
[JsonSerializable(typeof(Dictionary<AotPriority, int>))]
[JsonSerializable(typeof(AotAddress))]
internal sealed partial class AotSmokeJsonContext : JsonSerializerContext;
