// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 06 - Fault Models, Error Handling &amp; Validation Contracts.
/// </summary>
public sealed class Level06_ErrorHandling : ILevel
{
    public int LevelNumber => 6;
    public string Title => "Fault Models & Error Handling";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 06: FAULT MODELS & ERROR HANDLING");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. Non-Throwing Perimeter Validation (PrimitiveError Value Semantics):");
        if (!CustomerEmail.TryCreate("not-a-valid-email", out _, out var error))
        {
            var (code, message) = error;
            var createdErr = PrimitiveError.Create("CUSTOM_CODE", "Custom validation error.");
            bool same = error.Equals(PrimitiveError.None);
            Console.WriteLine($"   Captured error: Code='{code}', Message='{message}', IsError={error.IsError}");
            Console.WriteLine($"   Equals(None)={same}, Hash={createdErr.GetHashCode()}, None.IsError={PrimitiveError.None.IsError}");
        }

        Console.WriteLine("\n2. Fail-Fast Domain Boundary (All 4 DomainPrimitiveValidationException Constructors):");
        var sampleErr = PrimitiveError.Create("INVALID_STATE", "Invariant violated.");
        var inner = new InvalidOperationException("Underlying invariant failure.");
        var ex1 = new DomainPrimitiveValidationException(sampleErr);
        var ex2 = new DomainPrimitiveValidationException(sampleErr, "email");
        var ex3 = new DomainPrimitiveValidationException(sampleErr, inner);
        var ex4 = new DomainPrimitiveValidationException(sampleErr, inner, "amount");
        Console.WriteLine($"   Constructed 4 exception variants: {ex1.Error.Code}, {ex2.ParamName}, {ex3.InnerException?.GetType().Name}, {ex4.ParamName}");

        try
        {
            CustomerEmail.Create("invalid.domain.syntax");
        }
        catch (DomainPrimitiveValidationException ex)
        {
            Console.WriteLine($"   Caught Create() failure: [{ex.Error.Code}] {ex.Message}");
        }

        Console.WriteLine("\n3. IParsable FormatException Contract vs TryParse:");
        try
        {
            _ = CustomerEmail.Parse("invalid-parse-input", null);
        }
        catch (FormatException fex)
        {
            Console.WriteLine($"   Caught IParsable FormatException: {fex.Message}");
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 06 Error Handling completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }
}
