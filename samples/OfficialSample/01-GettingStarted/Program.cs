// Copyright © Erickson Lopez. MIT License.
// CHAPTER 01: GETTING STARTED - INTRODUCTION TO DOMAIN PRIMITIVES
// Progressive Showcase Curriculum Mapping (Level 0 through Level 10):
// - Level 0 (Conceptual): Primitive Obsession vs Strongly-Typed Domain Primitives
// - Level 1 (Quick Start): 01-GettingStarted ([Email], [StrongId<Guid>], TryCreate, Create)
// - Level 2 (Full Configuration): 08-SerializationAndMapping, 09-SourceGenerators, 11-SmartEnums
// - Level 3 (Real Use Cases): 04-ValueObjects, 05-StronglyTypedIds, 13-DomainCollections
// - Level 4 (Advanced Integration): 15-AspNetCoreIntegration, 16-EFCoreIntegration, 17-MediatRIntegration
// - Level 5 (Processing): 21-BackgroundProcessing
// - Level 6 (Error Handling): 02-FirstResult, 03-Errors, 19-UnitTesting
// - Level 7 (Scalability): 14-Performance
// - Level 8 (Customization): 22-CustomImplementations
// - Level 9 (Extensions): 18-Observability, 23-DapperIntegration, 24-OpenApiIntegration
// - Level 10 (Enterprise Architecture): 06-EntitiesAndAggregates, 07-DomainEvents, 12-Specifications, 20-EndToEndApplication
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Chapter01;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.Result;

Console.WriteLine("=========================================================");
Console.WriteLine(" 📘 CHAPTER 01: INTRODUCTION TO DOMAIN PRIMITIVES (.NET 10)");
Console.WriteLine("=========================================================\n");

// 1. TRADITIONAL CODE (BEFORE) - PRIMITIVE OBSESSION (Level 0)
Console.WriteLine("--- ❌ BEFORE (TRADITIONAL CODE WITH PRIMITIVE OBSESSION) ---");

string userEmail = "user@company.com";
string userAddress = "Main Street 123";
Guid userId = Guid.NewGuid();
Guid orderId = Guid.NewGuid();

ProcessTraditionalOrder(userId, orderId, userEmail, userAddress);

Console.WriteLine();

// 2. CODE WITH DOMAIN PRIMITIVES (AFTER) - TYPE SAFE (Level 1)
Console.WriteLine("--- ✅ AFTER (STRONGLY TYPED DOMAIN WITH ZERO OVERHEAD) ---");

// Direct creation of strongly typed IDs
var customerId = CustomerId.Create();
var domainOrderId = OrderId.Create();

// Method 1: TryCreate (Safe, returns Result<EmailAddress> without throwing exceptions)
Result<EmailAddress> emailResult = EmailAddress.TryCreate("user@company.com", out var emailOut, out var error)
    ? emailOut
    : Error.Validation(error.Code ?? "VALIDATION", error.Message ?? "Invalid email address");

if (emailResult.IsSuccess)
{
    EmailAddress email = emailResult.Value;
    Console.WriteLine($"[Validated Domain] Customer ID: {customerId}");
    Console.WriteLine($"[Validated Domain] Order ID:  {domainOrderId}");
    Console.WriteLine($"[Validated Domain] Email:      {email}");

    ProcessDomainOrder(customerId, domainOrderId, email);
}

// Method 2: Create (Throws DomainPrimitiveValidationException if invalid)
EmailAddress directEmail = EmailAddress.Create("admin@company.com");
Console.WriteLine($"[Direct Domain] Email: {directEmail}");

// 3. COMPILE TIME SECURITY DEMONSTRATION
Console.WriteLine("\n--- 🛡️ COMPILE TIME PROTECTION ---");
Console.WriteLine("The C# compiler blocks assignment of incompatible types.");

// ❌ INCORRECT CODE (Uncomment to see the compilation error):
// CustomerId customer = OrderId.Create(); // CS0029: Cannot implicitly convert type 'OrderId' to 'CustomerId'

Console.WriteLine("✅ The compiler prevented swapping CustomerId with OrderId.");
Console.WriteLine("✅ Invalid emails cannot be instantiated without going through domain rules.");
Console.WriteLine("\nCHAPTER 01 COMPLETED SUCCESSFULLY.\n");

static void ProcessTraditionalOrder(Guid customerId, Guid orderId, string email, string address)
{
    Console.WriteLine($"[Traditional] Processing order {orderId} for customer {customerId}");
}

static void ProcessDomainOrder(CustomerId customerId, OrderId orderId, EmailAddress email)
{
    Console.WriteLine($"[Domain Primitives] Processing order {orderId} for customer {customerId} ({email})");
}

// DOMAIN TYPES DEFINITION IN A DEDICATED NAMESPACE
namespace Chapter01
{
    [StrongId<Guid>]
    public readonly partial record struct CustomerId;

    [StrongId<Guid>]
    public readonly partial record struct OrderId;

    [Email]
    public readonly partial record struct EmailAddress;
}
