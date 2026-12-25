// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 00 - Conceptual &amp; Invariant Foundation: Primitive Obsession vs Strongly-Typed Domain Primitives.
/// </summary>
public sealed class Level00_Conceptual : ILevel
{
    public int LevelNumber => 0;
    public string Title => "Conceptual & Invariant Foundation";

    public Task RunAsync()
    {
        Run();
        return Task.CompletedTask;
    }

    public static void Run()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 00: CONCEPTUAL (PRIMITIVE OBSESSION VS DOMAIN PRIMITIVES)");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. Problem Statement:");
        Console.WriteLine("   Primitive Obsession occurs when domain concepts rely on raw BCL scalars (string, Guid, decimal, int),");
        Console.WriteLine("   enabling parameter transposition bugs, duplicated validation, and heap churn.");

        Console.WriteLine("\n2. Invariant Enforcement & Trade-Offs:");
        Console.WriteLine("   - Compile-time nominal safety: CustomerId and OrderId cannot be transposed.");
        Console.WriteLine("   - Immutability & zero-reflection Native AOT readiness via readonly partial record struct.");
        Console.WriteLine("   - Trade-off: requires partial record struct declarations and C# 14 source generation.");

        Console.WriteLine("\n3. Minimal Contrast Demonstration:");
        var customerId = CustomerId.Create();
        var orderId = OrderId.Create();
        var emptyCustomer = CustomerId.Empty;
        Console.WriteLine($"   Generated CustomerId ({CustomerId.PrimitiveName}): {customerId}, IsDefault={customerId.IsDefault}");
        Console.WriteLine($"   Generated OrderId ({OrderId.PrimitiveName}):       {orderId}, IsDefault={orderId.IsDefault}");
        Console.WriteLine($"   Empty Sentinel IsDefault={emptyCustomer.IsDefault}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 00 Conceptual completed successfully.");
        Console.ResetColor();
    }
}
