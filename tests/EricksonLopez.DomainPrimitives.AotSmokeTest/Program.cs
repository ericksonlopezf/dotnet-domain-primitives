// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.AotSmokeTest;
using EricksonLopez.DomainPrimitives.Diagnostics;
using EricksonLopez.DomainPrimitives.Validation;

Console.WriteLine("NativeAOT zero-descriptor probe started.");

// Note: When primitives and JsonSerializerContext reside in the same compilation,
// Roslyn executes both incremental source generators in parallel over the initial syntax trees,
// so generated converters are attached via JsonSerializerOptions passed to JsonSerializerContext.
// (When primitives reside in a referenced Domain assembly, [JsonConverter] is discovered automatically.)
var jsonContext = new AotSmokeJsonContext(new JsonSerializerOptions
{
    Converters =
    {
        new AotOrderId.AotOrderIdJsonConverter(),
        new AotCustomerName.AotCustomerNameJsonConverter(),
        new AotPrice.AotPriceJsonConverter(),
        new AotLatitude.AotLatitudeJsonConverter(),
        new AotOrderDate.AotOrderDateJsonConverter(),
        new AotPriority.AotPriorityJsonConverter(),
        new AotAddress.AotAddressJsonConverter()
    }
});

var error = new PrimitiveError("TEST", "Test message");
if (!error.IsError || PrimitiveError.None.IsError)
    throw new InvalidOperationException("PrimitiveError invariant failure.");

// 1. StrongId + Dictionary<AotOrderId, string> STJ source-gen roundtrip
var sampleId = AotOrderId.Create();
var idDict = new Dictionary<AotOrderId, string> { [sampleId] = "order-payload" };
var idDictJson = JsonSerializer.Serialize(idDict, jsonContext.DictionaryAotOrderIdString);
var idDictRestored = JsonSerializer.Deserialize(idDictJson, jsonContext.DictionaryAotOrderIdString)!;
if (idDictRestored[sampleId] != "order-payload")
    throw new InvalidOperationException("Dictionary<AotOrderId, string> AOT roundtrip failed.");

// 2. StringPrimitive + UTF-8 Span parsing/formatting + STJ roundtrip
var utf8Name = Encoding.UTF8.GetBytes("Alice Cooper");
if (!AotCustomerName.TryParse(utf8Name, null, out var customer))
    throw new InvalidOperationException("UTF-8 TryParse failed on AotCustomerName.");
Span<byte> utf8Out = stackalloc byte[64];
if (!customer.TryFormat(utf8Out, out int written) || written != 12)
    throw new InvalidOperationException("UTF-8 TryFormat failed on AotCustomerName.");
var nameJson = JsonSerializer.Serialize(customer, jsonContext.AotCustomerName);
if (JsonSerializer.Deserialize(nameJson, jsonContext.AotCustomerName) != customer)
    throw new InvalidOperationException("AotCustomerName STJ AOT roundtrip failed.");

// 3. NumericPrimitive<decimal> & [Latitude] (double) STJ roundtrip without reflection
var price = AotPrice.Create(99.99m);
var priceJson = JsonSerializer.Serialize(price, jsonContext.AotPrice);
if (JsonSerializer.Deserialize(priceJson, jsonContext.AotPrice) != price)
    throw new InvalidOperationException("AotPrice STJ AOT roundtrip failed.");

var lat = AotLatitude.Create(37.7749);
var latJson = JsonSerializer.Serialize(lat, jsonContext.AotLatitude);
if (JsonSerializer.Deserialize(latJson, jsonContext.AotLatitude) != lat)
    throw new InvalidOperationException("AotLatitude (double) STJ AOT roundtrip failed.");

// 4. DatePrimitive STJ roundtrip
var today = DateOnly.FromDateTime(DateTime.UtcNow);
var orderDate = AotOrderDate.Create(today);
var dateJson = JsonSerializer.Serialize(orderDate, jsonContext.AotOrderDate);
if (JsonSerializer.Deserialize(dateJson, jsonContext.AotOrderDate) != orderDate)
    throw new InvalidOperationException("AotOrderDate STJ AOT roundtrip failed.");

// 5. SmartEnum + Dictionary<AotPriority, int> STJ roundtrip
var priorityDict = new Dictionary<AotPriority, int> { [AotPriority.High] = 3 };
var prioJson = JsonSerializer.Serialize(priorityDict, jsonContext.DictionaryAotPriorityInt32);
var prioRestored = JsonSerializer.Deserialize(prioJson, jsonContext.DictionaryAotPriorityInt32)!;
if (prioRestored[AotPriority.High] != 3)
    throw new InvalidOperationException("Dictionary<AotPriority, int> STJ AOT roundtrip failed.");

// 6. ValueObject STJ roundtrip
var address = AotAddress.Create("123 Main St", "Seattle");
var addrJson = JsonSerializer.Serialize(address, jsonContext.AotAddress);
if (JsonSerializer.Deserialize(addrJson, jsonContext.AotAddress) != address)
    throw new InvalidOperationException("AotAddress ValueObject STJ AOT roundtrip failed.");

// 7. Diagnostics trim-safe emission
DomainPrimitivesMetrics.RecordCreation(AotCustomerName.PrimitiveName);
DomainPrimitivesDiagnostics.WriteValidationSuccess(AotCustomerName.PrimitiveName);
DomainPrimitivesDiagnostics.WriteValidationFailure(AotCustomerName.PrimitiveName, "TEST", "Trim-safe failure check");

Console.WriteLine("NativeAOT probe completed successfully.");
