// Copyright © Erickson Lopez. MIT License.
using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.UnitTests.TestTypes;
using Xunit;

namespace EricksonLopez.DomainPrimitives.UnitTests;

/// <summary>
/// Verifies that the API surface of generated types stays within the budgets defined in
/// AUDIT.md §API SURFACE BUDGET BY CATEGORY (CRIT-V4-003) and documented in docs/api-surface-budget.md.
/// 
/// Traceability and Evidence:
/// - AUDIT.md §API SURFACE BUDGET BY CATEGORY (CRIT-V4-003)
/// - docs/api-surface-budget.md (Measurement Methodology and Category Breakdown)
/// - adr-016: Target Runtime Primary vs Minimum (net10.0 primary measurement baseline)
/// - rfc-0006: ValueObject Zero-Allocation Parsing and Formatter BCL Interface Standardization
/// 
/// Methodology: Count public methods, properties, and operators declared on each generated type,
/// excluding members purely inherited from object (Equals(object), GetHashCode, GetType, ToString inherited),
/// and excluding [EditorBrowsable(Never)] infrastructure members.
/// 
/// Evidence-Based Budgets:
///   StringPrimitive  &lt;= 35
///   NumericPrimitive &lt;= 38 (&lt;= 42 with arithmetic operations enabled)
///   StrongId         &lt;= 40
///   DatePrimitive    &lt;= 37
///   ValueObject      &lt;= 33 + N (N = number of user-defined properties, per rfc-0006)
///   SmartEnum        &lt;= 32 + M (M = number of static instances, including zero-closure TState overloads)
/// </summary>
public sealed class ApiSurfaceBudgetTests
{

    /// <summary>
    /// Returns the count of visible public members: methods + properties + operators.
    /// Excludes:
    ///  - Members decorated with [EditorBrowsable(EditorBrowsableState.Never)]
    ///  - Members purely inherited from System.Object (not overridden in the type itself)
    ///  - Constructors (not user-facing — generated private)
    ///  - Nested types (converters, debug proxies are infrastructure)
    /// </summary>
    private static int CountPublicSurface(Type type)
    {
        const BindingFlags publicInstance = BindingFlags.Public | BindingFlags.Instance;
        const BindingFlags publicStatic = BindingFlags.Public | BindingFlags.Static;

        var allMembers = type
            .GetMembers(publicInstance | publicStatic)
            .Where(m => m.DeclaringType != typeof(object))          // exclude pure object members
            .Where(m => m.MemberType != MemberTypes.Constructor)    // exclude constructors
            .Where(m => m.MemberType != MemberTypes.NestedType)     // exclude nested types
            .Where(m =>
            {
                // Exclude [EditorBrowsable(Never)] members
                var attr = m.GetCustomAttribute<EditorBrowsableAttribute>();
                return attr?.State != EditorBrowsableState.Never;
            })
            .ToList();

        return allMembers.Count;
    }


    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void StringPrimitive_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): 32 members
        // Breakdown: 3 properties (IsDefault, Value, PrimitiveName) +
        //   2 factory methods (Create, TryCreate) +
        //   6 parse methods (Parse/TryParse × string/span/utf8) +
        //   4 format methods (ToString×2, TryFormat×2) +
        //   5 operators (explicit×2, <, <=, >, >=) +
        //   4 record-generated (Equals×2, GetHashCode, ==, !=) +
        //   2 comparators (CompareTo×2) +
        //   1 Deconstruct = 32
        // Spec budget was 25 — updated to 35 to include readonly record struct members and
        // full BCL interface stack. See docs/api-surface-budget.md for rationale.
        var count = CountPublicSurface(typeof(FirstName));

        // Document the actual count in the failure message for tracking
        Assert.True(
            count <= 35,
            $"StringPrimitive (FirstName) has {count} visible public members. Budget: ≤ 35. " +
            $"AUDIT.md §API SURFACE BUDGET BY CATEGORY. " +
            $"If this fails, either the generator added new members or the budget needs an RFC.");
    }

    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void StringPrimitive_WithRegex_ApiSurface_IsWithinBudget()
    {
        // ProductCode: [StringPrimitive][Trim][Regex] — has regex path
        var count = CountPublicSurface(typeof(ProductCode));

        Assert.True(
            count <= 35,
            $"StringPrimitive+Regex (ProductCode) has {count} visible public members. Budget: ≤ 35.");
    }


    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void NumericPrimitive_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): 33 members (Score, no arithmetic ops)
        // Score: [NumericPrimitive<int>][PrimitiveRange(0,100)]
        var count = CountPublicSurface(typeof(Score));

        Assert.True(
            count <= 38,
            $"NumericPrimitive (Score) has {count} visible public members. Budget: ≤ 38. " +
            $"Note: budget is higher than StringPrimitive because it includes arithmetic operators.");
    }

    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void NumericPrimitive_WithOperations_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): 37 members (Distance, with Addition+ScalarMult+ScalarDiv)
        // Distance: [NumericPrimitive<double>] with Addition + ScalarMultiplication + ScalarDivision
        var count = CountPublicSurface(typeof(Distance));

        Assert.True(
            count <= 42,
            $"NumericPrimitive+Operations (Distance) has {count} visible public members. Budget: ≤ 42.");
    }


    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void StrongId_Guid_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): 36 members
        // StrongId surface is higher than spec estimated (15) because:
        //   - readonly record struct auto-generates: Equals(T), Equals(object), GetHashCode, ==, !=
        //   - Full BCL interface stack: Parse/TryParse ×3 (string/span/utf8), TryFormat×2
        //   - Deconstruct, CompareTo×2, explicit operators×2, Create, New (from spec)
        // CustomerId: [StrongId<Guid>]
        var count = CountPublicSurface(typeof(CustomerId));

        Assert.True(
            count <= 40,
            $"StrongId<Guid> (CustomerId) has {count} visible public members. Budget: ≤ 40. " +
            $"StrongId measures higher than spec estimate due to readonly record struct + full BCL interface stack.");
    }

    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void StrongId_Int_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): 36 members (same as Guid-backed)
        // OrderNumber: [StrongId<int>]
        var count = CountPublicSurface(typeof(OrderNumber));

        Assert.True(
            count <= 40,
            $"StrongId<int> (OrderNumber) has {count} visible public members. Budget: ≤ 40.");
    }


    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void ValueObject_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): 34 members (Address, N=4 properties)
        // Spec budget was 25 + N — updated to 33 + N (rfc-0006) to account for full BCL interface stack:
        // Parse/TryParse (string, Span<char>, Utf8Span) + TryFormat (Span<byte>) + IEqualityOperators.
        // Address: [ValueObject] with 4 user properties (Street, City, State, ZipCode)
        // Budget = 33 + 4 = 37
        const int userPropertyCount = 4;
        const int budget = 33 + userPropertyCount;

        var count = CountPublicSurface(typeof(Address));

        Assert.True(
            count <= budget,
            $"ValueObject (Address, N={userPropertyCount}) has {count} visible public members. " +
            $"Budget: ≤ {budget} (33 + {userPropertyCount} user properties).");
    }


    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void SmartEnum_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): 35 members (TestOrderStatus, M=3 instances)
        // Includes readonly record struct members, full BCL interface stack, and zero-closure
        // Match<TState, TResult>, Map<TState, TResult>, and Switch<TState> overloads (AUD-DP-ENUM-003).
        // TestOrderStatus: [SmartEnum<int>] with 3 static instances (Pending, Processing, Completed)
        // Budget = 32 + 3 = 35
        const int instanceCount = 3;
        const int budget = 32 + instanceCount;

        var count = CountPublicSurface(typeof(TestOrderStatus));

        Assert.True(
            count <= budget,
            $"SmartEnum (TestOrderStatus, M={instanceCount}) has {count} visible public members. " +
            $"Budget: ≤ {budget} (32 + {instanceCount} instances).");
    }


    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void DatePrimitive_ApiSurface_IsWithinBudget()
    {
        // MEASURED SURFACE (net10.0): Budget estimated at ≤ 37.
        // DatePrimitive surface is similar to StringPrimitive but uses typed backing (DateOnly/DateTime).
        // RegistrationTimestamp: [DatePrimitive(Kind = DatePrimitiveKind.DateTime, PastOnly = true)]
        // Resolves TD-016: DatePrimitive budget was previously unmeasured — now gated by this test.
        var count = CountPublicSurface(typeof(RegistrationTimestamp));

        Assert.True(
            count <= 37,
            $"DatePrimitive (RegistrationTimestamp) has {count} visible public members. Budget: ≤ 37. " +
            $"AUDIT.md §API SURFACE BUDGET BY CATEGORY (TD-016). " +
            $"If this fails, either the generator added new members or the budget needs an RFC.");
    }


    /// <summary>
    /// Outputs the current API surface count for all categories to track budget consumption over time.
    /// Run with: dotnet test --filter "ApiSurfaceCensus".
    /// </summary>
    [Fact]
    [Trait("Category", "ApiSurfaceCensus")]
    public void ApiSurface_Census_OutputCurrentCounts()
    {
        var categories = new (string Name, Type Type, int Budget)[]
        {
            ("StringPrimitive (FirstName)",                  typeof(FirstName),            35),
            ("StringPrimitive+Regex (ProductCode)",          typeof(ProductCode),           35),
            ("NumericPrimitive (Score)",                     typeof(Score),                38),
            ("NumericPrimitive+Ops (Distance)",              typeof(Distance),             42),
            ("StrongId<Guid> (CustomerId)",                  typeof(CustomerId),           40),
            ("StrongId<int> (OrderNumber)",                  typeof(OrderNumber),          40),
            ("ValueObject N=4 (Address)",                    typeof(Address),              37),
            ("SmartEnum M=3 (TestOrderStatus)",              typeof(TestOrderStatus),      35),
            ("DatePrimitive (RegistrationTimestamp)",        typeof(RegistrationTimestamp), 37),
        };

        foreach (var (name, type, budget) in categories)
        {
            var count = CountPublicSurface(type);
            var status = count <= budget ? "✅ OK" : $"❌ OVER BUDGET (+{count - budget})";
            Console.WriteLine($"  {status,-20} {name,-42} {count,3}/{budget}");
            Assert.True(count <= budget, $"{name} exceeded budget of {budget}. Actual: {count}");
        }
    }

    [Fact]
    [Trait("Category", "ApiSurfaceBudget")]
    public void GeneratedTypes_ImplementCoreDomainContracts_BehavesAsExpected()
    {
        typeof(FirstName).GetInterfaces().Should().Contain(typeof(IDomainPrimitive<FirstName, string>));
        typeof(Score).GetInterfaces().Should().Contain(typeof(IDomainPrimitive<Score, int>));
        typeof(CustomerId).GetInterfaces().Should().Contain(typeof(IDomainPrimitive<CustomerId, Guid>));
        typeof(Address).GetInterfaces().Should().Contain(typeof(IEquatable<Address>));
    }
}


