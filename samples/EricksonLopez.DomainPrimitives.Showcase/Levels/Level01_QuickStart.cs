// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Showcase.Domain;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 01 - Quick Start: Minimal declaration and safe instantiation.
/// </summary>
public sealed class Level01_QuickStart : ILevel
{
    public int LevelNumber => 1;
    public string Title => "Quick Start (Create & TryCreate)";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 01: QUICK START (SAFE CREATION & TRYCREATE)");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. Safe boundary ingestion via TryCreate:");
        if (CustomerEmail.TryCreate("  Engineering@Example.COM  ", out var validEmail, out var error))
        {
            Console.WriteLine($"   [OK] Normalized CustomerEmail: {validEmail.Value} (PrimitiveName={CustomerEmail.PrimitiveName})");
        }
        else
        {
            Console.WriteLine($"   [FAIL] {error.Code}: {error.Message}");
        }

        Console.WriteLine("\n2. Zero-exception failure handling:");
        if (!CustomerEmail.TryCreate("invalid-email-address", out _, out var invalidError))
        {
            Console.WriteLine($"   [OK] Rejected invalid email: Code='{invalidError.Code}', Message='{invalidError.Message}'");
        }

        Console.WriteLine("\n3. Direct Create for trusted domain boundaries:");
        var slug = ProductSlug.Create("edge-industrial-sensor-v2");
        var codeId = ProductCodeId.Create(42);
        Console.WriteLine($"   [OK] Direct Create ProductSlug={slug}, ProductCodeId={codeId}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 01 Quick Start completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
