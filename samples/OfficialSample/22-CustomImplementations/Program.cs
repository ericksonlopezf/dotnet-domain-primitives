// Copyright © Erickson Lopez. MIT License.
// CHAPTER 22: CUSTOM IMPLEMENTATIONS
// In this chapter you will learn to extend the library with your own
// custom validators, normalizers, and advanced builder patterns.
//
// COVERED APIS:
// 1. ICustomValidator<T>          — Reusable validation logic as a class.
// 2. [CustomValidator<TValidator>]— Applies a custom validator to a primitive.
// 3. INormalizer<T>               — Custom normalization strategy.
// 4. [Normalize<TNormalizer>]     — Applies a custom normalizer.
// 5. Chained [CustomValidator<T>] — Composing multiple zero-allocation custom validators.
// 6. [assembly: DomainPrimitivesDefaults] — Assembly-level global defaults.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chapter22;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

// Assembly-level global defaults (Section 4 demo).
// This attribute configures defaults for all string primitives in this assembly.
// Individual per-type attributes override these values.
// NOTE: Must appear after 'using' directives but before any code or type declarations.
[assembly: DomainPrimitivesDefaults(Trim = true, NotEmpty = false, MaxLength = 4096)]

Console.WriteLine("=========================================================");
Console.WriteLine(" 📘 CHAPTER 22: CUSTOM IMPLEMENTATIONS (VALIDATORS & NORMALIZERS)");
Console.WriteLine("=========================================================\n");

// SECTION 1: ICustomValidator<T> + [CustomValidator<TValidator>]
Console.WriteLine("--- 🔍 SECTION 1: CUSTOM VALIDATORS ---");

// LuhnCreditCardNumber uses [CustomValidator<LuhnCardValidator>].
// The validator is called after the built-in [StringPrimitive] + [MinLength]/[MaxLength] rules.

Console.WriteLine("\n[LuhnCreditCardNumber] — Custom Luhn Algorithm Validator");

// Valid Luhn number (4532015112830366 passes the Luhn check)
bool isValid = LuhnCreditCardNumber.TryCreate("4532015112830366", out var card, out var cardError);
Console.WriteLine($"  Create('4532015112830366'): {(isValid ? "✅ Valid — " + card.Value : "❌ " + cardError.Message)}");

// Invalid Luhn number (digit changed to fail the checksum)
bool isInvalid = LuhnCreditCardNumber.TryCreate("4532015112830367", out var badCard, out var badError);
Console.WriteLine($"  Create('4532015112830367'): {(isInvalid ? "✅ Valid" : "❌ " + badError.Message)}");

// Empty string fails the built-in MinLength rule before reaching the custom validator
bool isEmpty = LuhnCreditCardNumber.TryCreate("", out _, out var emptyError);
Console.WriteLine($"  Create(''): {(isEmpty ? "✅" : "❌ " + emptyError.Message)}");

// Direct invocation of ICustomValidator<T>.Validate
var directLuhnError = LuhnCardValidator.Validate("4532015112830366");
Console.WriteLine($"[CustomValidator] Direct LuhnCardValidator.Validate: IsNone={directLuhnError == PrimitiveError.None}");

Console.WriteLine();

// SECTION 2: INormalizer<T> + [Normalize<TNormalizer>]
Console.WriteLine("--- 🔄 SECTION 2: CUSTOM NORMALIZERS ---");

// ProductCode uses [Normalize<RemoveHyphensNormalizer>] which strips hyphens
// before the built-in validation runs. After normalization, [NotEmpty] and
// [MaxLength(20)] are verified against the normalized value.
Console.WriteLine("\n[ProductCode] — Custom RemoveHyphensNormalizer");

bool isCode = ProductCode.TryCreate("PROD-2026-XYZ", out var code, out var codeError);
Console.WriteLine($"  Create('PROD-2026-XYZ') (hyphens stripped by normalizer):");
Console.WriteLine($"    Success: {isCode} | Stored Value: '{(isCode ? code.Value : codeError.Message)}'");
// Expected: stored value is "PROD2026XYZ" (hyphens removed)

bool isLongCode = ProductCode.TryCreate("AAAAABBBBBCCCCCDDDDDEEEE", out _, out var longCodeError);
Console.WriteLine($"  Create('AAAAABBBBBCCCCCDDDDDEEEE') (>20 after normalization): {(!isLongCode ? "❌ " + longCodeError.Message : "✅ Unexpected success")}");

Console.WriteLine();

// SECTION 3: Zero-Allocation Contextual & Chained Custom Validators
Console.WriteLine("--- 🏗️ SECTION 3: CHAINED CUSTOM VALIDATORS (ZERO-ALLOCATION) ---");
Console.WriteLine();
Console.WriteLine("Multiple invariants can be composed cleanly on value-type primitives using");
Console.WriteLine("[CustomValidator<T>] without heap-allocated builder objects.");
Console.WriteLine();

Console.WriteLine("[3a] Create() — throws DomainPrimitiveValidationException on failure");

try
{
    var validScore = CustomerScore.Create(85);
    Console.WriteLine($"  CustomerScore.Create(85, must be multiple of 5): ✅ Value = {validScore.Value}");
}
catch (DomainPrimitiveValidationException ex)
{
    Console.WriteLine($"  Create failed: [{ex.Error.Code}] {ex.Error.Message}");
}

try
{
    var invalidScore = CustomerScore.Create(83);
    Console.WriteLine($"  CustomerScore.Create(83, must be multiple of 5): unexpected success ({invalidScore.Value})");
}
catch (DomainPrimitiveValidationException ex)
{
    Console.WriteLine($"  CustomerScore.Create(83, must be multiple of 5): ❌ [{ex.Error.Code}] {ex.Error.Message}");
}

Console.WriteLine();

Console.WriteLine("[3b] TryCreate(value, out result, out error) — non-throwing zero-allocation validation");

bool built = CustomerScore.TryCreate(90, out var builtScore, out _);
Console.WriteLine($"  TryCreate(90): {(built ? "✅ Value = " + builtScore.Value : "❌ Failed")}");

bool notBuilt = CustomerScore.TryCreate(77, out _, out var notBuiltErr);
Console.WriteLine($"  TryCreate(77): {(notBuilt ? "✅ Unexpected" : "❌ Correctly rejected (" + notBuiltErr.Code + ")")}");

bool boundaryZero = CustomerScore.TryCreate(0, out var zeroScore, out _);
Console.WriteLine($"  TryCreate(0, >=0, <=100, %5==0): {(boundaryZero ? "✅ Value = " + zeroScore.Value : "❌ Unexpected failure")}");

Console.WriteLine();

// SECTION 4: [assembly: DomainPrimitivesDefaults(...)]
Console.WriteLine("--- ⚙️  SECTION 4: [assembly: DomainPrimitivesDefaults] ---");
Console.WriteLine();
Console.WriteLine("DomainPrimitivesDefaultsAttribute is declared at assembly level and");
Console.WriteLine("configures global defaults for all string primitives in the assembly.");
Console.WriteLine();
Console.WriteLine("Example declaration (top of your AssemblyInfo.cs or any .cs file):");
Console.WriteLine("  [assembly: DomainPrimitivesDefaults(Trim = true, NotEmpty = true, MaxLength = 1024)]");
Console.WriteLine();
Console.WriteLine("Available properties:");
Console.WriteLine("  • Trim      (bool)  — auto-trim all string primitives");
Console.WriteLine("  • NotEmpty  (bool)  — auto-reject empty/whitespace-only strings");
Console.WriteLine("  • MaxLength (int)   — default max length (security limit). Default: 4096");
Console.WriteLine("  • ExceptionType (Type?) — custom exception type for Create() failures");
Console.WriteLine();
Console.WriteLine("Per-type attributes always take precedence over assembly defaults.");
Console.WriteLine();

// Demonstrate that a primitive decorated with assembly defaults (set in this file)
// automatically picks up the Trim = true default.
// The [assembly: DomainPrimitivesDefaults] attribute is declared below.
bool trimmedDefault = TrimmedByDefault.TryCreate("  hello  ", out var trimmed, out _);
Console.WriteLine($"  TrimmedByDefault.Create('  hello  ') with Trim=true default:");
Console.WriteLine($"    Stored value: '{(trimmedDefault ? trimmed.Value : "(failed)")}' (leading/trailing whitespace removed ✅)");

Console.WriteLine("\nCHAPTER 22 COMPLETED SUCCESSFULLY.\n");


// DOMAIN TYPE DEFINITIONS

namespace Chapter22
{

    /// <summary>
    /// Validates a credit card number using the Luhn algorithm.
    /// Applied via [CustomValidator&lt;LuhnCardValidator&gt;] on <see cref="LuhnCreditCardNumber"/>.
    /// </summary>
    public sealed class LuhnCardValidator : ICustomValidator<string>
    {
        /// <summary>
        /// Runs the Luhn checksum algorithm and returns an error if the value fails.
        /// </summary>
        public static PrimitiveError Validate(string value)
        {
            // Strip any spaces or dashes that may appear in formatted card numbers
            var digits = value.Replace(" ", "").Replace("-", "");

            if (!digits.All(char.IsDigit) || digits.Length < 12 || digits.Length > 19)
                return new PrimitiveError("CARD.LUHN_FORMAT", "Value is not a valid credit card number format.");

            // Luhn algorithm
            int sum = 0;
            bool doubleIt = false;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int digit = digits[i] - '0';
                if (doubleIt)
                {
                    digit *= 2;
                    if (digit > 9) digit -= 9;
                }
                sum += digit;
                doubleIt = !doubleIt;
            }

            return sum % 10 == 0
                ? PrimitiveError.None
                : new PrimitiveError("CARD.LUHN_INVALID", "Value has an invalid Luhn checksum.");
        }
    }

    /// <summary>
    /// A credit card number validated using the Luhn algorithm.
    /// Combines built-in string constraints with a custom Luhn validator.
    /// </summary>
    [StringPrimitive]
    [MinLength(12)]
    [MaxLength(19)]
    [CustomValidator<LuhnCardValidator>]
    public readonly partial record struct LuhnCreditCardNumber;



    /// <summary>
    /// Removes all hyphen characters from a string before validation.
    /// Applied via [Normalize&lt;RemoveHyphensNormalizer&gt;] on <see cref="ProductCode"/>.
    /// </summary>
    public sealed class RemoveHyphensNormalizer : INormalizer<string>
    {
        /// <summary>
        /// Returns the value with all hyphen ('-') characters removed.
        /// </summary>
        public static string Normalize(string value) => value.Replace("-", string.Empty);
    }

    /// <summary>
    /// A product code where hyphens are stripped before built-in validation.
    /// e.g., "PROD-2026-XYZ" is normalized to "PROD2026XYZ".
    /// </summary>
    [StringPrimitive]
    [Trim]
    [NotEmpty]
    [MaxLength(20)]
    [Normalize<RemoveHyphensNormalizer>]
    public readonly partial record struct ProductCode;



    /// <summary>
    /// Enforces that a score is divisible by 5.
    /// </summary>
    public sealed class MultipleOfFiveScoreValidator : ICustomValidator<int>
    {
        /// <summary>
        /// Validates that <paramref name="value"/> is a multiple of 5.
        /// </summary>
        public static PrimitiveError Validate(int value)
            => value % 5 == 0
                ? PrimitiveError.None
                : new PrimitiveError("SCORE.NOT_MULTIPLE", "Score must be a multiple of 5.");
    }

    /// <summary>
    /// A customer satisfaction score in the 0–100 range divisible by 5.
    /// </summary>
    [NumericPrimitive<int>]
    [PrimitiveRange(0, 100)]
    [CustomValidator<MultipleOfFiveScoreValidator>]
    public readonly partial record struct CustomerScore;


    // ─── Section 4: TrimmedByDefault — demonstrates DomainPrimitivesDefaults ─

    /// <summary>
    /// A simple string primitive that relies on the assembly-level
    /// <see cref="DomainPrimitivesDefaultsAttribute"/> for automatic trimming.
    /// </summary>
    [StringPrimitive]
    [Trim]
    public readonly partial record struct TrimmedByDefault;
}
