// Copyright © Erickson Lopez. MIT License.
using System;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.UnitTests.AppA;
using EricksonLopez.DomainPrimitives.UnitTests.AppB;
using EricksonLopez.DomainPrimitives.UnitTests.TestTypes;
using EricksonLopez.DomainPrimitives.Validation;
using Xunit;

namespace EricksonLopez.DomainPrimitives.UnitTests;

/// <summary>
/// Regression test harness guarding domain primitive validation and serialization invariants (RT-1 through RT-7).
/// </summary>
public class EmergencyRegressionTests
{

    [Fact]
    public void RT1_CustomValidator_NumericAndString_ShouldExecuteAndEnforceInvariants()
    {
        // Act & Assert 1: Valid numeric primitive passes custom validator
        var validInt = CustomValidatedPositiveInt.Create(42);
        validInt.Value.Should().Be(42);
        validInt.IsDefault.Should().BeFalse();

        // Act & Assert 2: Invalid numeric value rejected by custom validator
        bool tryResult = CustomValidatedPositiveInt.TryCreate(-10, out var invalidInt, out var errorInt);
        tryResult.Should().BeFalse();
        invalidInt.IsDefault.Should().BeTrue();
        errorInt.IsError.Should().BeTrue();
        errorInt.Code.Should().Be("RT1_INVALID_POSITIVE");

        Action actInt = () => CustomValidatedPositiveInt.Create(0);
        actInt.Should().Throw<DomainPrimitiveValidationException>()
              .Where(e => e.Error.Code == "RT1_INVALID_POSITIVE");

        // Act & Assert 3: Valid string primitive passes custom validator
        var validStr = CustomValidatedString.Create("Safe compliant message");
        validStr.Value.Should().Be("Safe compliant message");

        // Act & Assert 4: String containing banned word is rejected by custom validator
        Action actStr = () => CustomValidatedString.Create("This payload contains BANNED content");
        actStr.Should().Throw<DomainPrimitiveValidationException>()
              .Where(e => e.Error.Code == "RT1_BANNED_WORD");
    }


    [Fact]
    public void RT2_Normalizer_ShouldExecuteCustomNormalizePipeline()
    {
        // Act: Create with leading/trailing spaces and lowercase text
        var normalized = CustomNormalizedString.Create("  sample data  ");

        // Assert: PrefixNormalizer uppercases, trims, and applies prefix
        normalized.Value.Should().Be("PREFIX_SAMPLE DATA");
    }

    [Fact]
    public void RT2_ChecksumCalculations_IBAN_ShouldValidateMod97()
    {
        // Standard valid UK IBAN
        var validIban = BankAccountIban.Create("GB82WEST12345698765432");
        validIban.Value.Should().Be("GB82WEST12345698765432");

        // Corrupted check digit (GB00 instead of GB82)
        Action actCorrupt = () => BankAccountIban.Create("GB00WEST12345698765432");
        actCorrupt.Should().Throw<DomainPrimitiveValidationException>()
                  .Where(e => e.Error.Code == "CHECKSUM");
    }

    [Fact]
    public void RT2_ChecksumCalculations_ISBN_ShouldValidateMod10And11()
    {
        // Valid ISBN-10
        var isbn10 = BookIsbn.Create("0-306-40615-2");
        isbn10.Value.Should().Be("0-306-40615-2");

        // Valid ISBN-13
        var isbn13 = BookIsbn.Create("978-0-306-40615-7");
        isbn13.Value.Should().Be("978-0-306-40615-7");

        // Corrupted ISBN check digit
        Action actInvalid = () => BookIsbn.Create("978-0-306-40615-9");
        actInvalid.Should().Throw<DomainPrimitiveValidationException>()
                  .Where(e => e.Error.Code == "CHECKSUM");
    }

    [Fact]
    public void RT2_ChecksumCalculations_VIN_ShouldValidateISO3779CheckDigit()
    {
        // Valid VIN according to ISO 3779
        // 1HGCR2F85HA000000: pos 8 check digit is '5'
        var validVin = VehicleVin.Create("1HGCR2F85HA000000");
        validVin.Value.Should().Be("1HGCR2F85HA000000");

        // Corrupted VIN check digit (changed check digit '5' to '9')
        Action actInvalid = () => VehicleVin.Create("1HGCR2F89HA000000");
        actInvalid.Should().Throw<DomainPrimitiveValidationException>()
                  .Where(e => e.Error.Code == "CHECKSUM");

        // Invalid length
        Action actLength = () => VehicleVin.Create("1HGCR2F83HA000");
        actLength.Should().Throw<DomainPrimitiveValidationException>();
    }


    [Fact]
    public void RT3_ShortcutInvariants_PriceAndTaxRate_ShouldEnforceBounds()
    {
        // Price: non-negative and max bounds
        Action actNegativePrice = () => ProductPrice.Create(-10m);
        actNegativePrice.Should().Throw<DomainPrimitiveValidationException>();

        Action actMaxPrice = () => ProductPrice.Create(2_000_000m);
        actMaxPrice.Should().Throw<DomainPrimitiveValidationException>();

        var validPrice = ProductPrice.Create(199.99m);
        validPrice.Value.Should().Be(199.99m);

        // TaxRate: 0 to 100
        Action actNegativeTax = () => SalesTaxRate.Create(-1m);
        actNegativeTax.Should().Throw<DomainPrimitiveValidationException>();

        Action actMaxTax = () => SalesTaxRate.Create(150m);
        actMaxTax.Should().Throw<DomainPrimitiveValidationException>();

        var validTax = SalesTaxRate.Create(21.5m);
        validTax.Value.Should().Be(21.5m);
    }

    [Fact]
    public void RT3_ShortcutInvariants_ScoreAndQuantity_MustBeIntBacked()
    {
        // Assert Score backing type is strictly int
        typeof(StudentScore).GetProperty("Value")!.PropertyType.Should().Be<int>();

        Action actNegativeScore = () => StudentScore.Create(-5);
        actNegativeScore.Should().Throw<DomainPrimitiveValidationException>();

        Action actMaxScore = () => StudentScore.Create(105);
        actMaxScore.Should().Throw<DomainPrimitiveValidationException>();

        var validScore = StudentScore.Create(88);
        validScore.Value.Should().Be(88);

        // Assert Quantity backing type is strictly int
        typeof(InventoryQuantity).GetProperty("Value")!.PropertyType.Should().Be<int>();

        Action actNegativeQty = () => InventoryQuantity.Create(-1);
        actNegativeQty.Should().Throw<DomainPrimitiveValidationException>();

        var validQty = InventoryQuantity.Create(50);
        validQty.Value.Should().Be(50);
    }

    [Fact]
    public void RT3_ShortcutInvariants_BusinessDate_ShouldRejectWeekendsWhenConfigured()
    {
        var saturday = new DateOnly(2026, 10, 31);
        var sunday = new DateOnly(2026, 11, 1);
        var monday = new DateOnly(2026, 11, 2);

        Action actSaturday = () => FinancialBusinessDate.Create(saturday);
        actSaturday.Should().Throw<DomainPrimitiveValidationException>()
                   .WithMessage("*weekend*");

        Action actSunday = () => FinancialBusinessDate.Create(sunday);
        actSunday.Should().Throw<DomainPrimitiveValidationException>()
                  .WithMessage("*weekend*");

        var validMonday = FinancialBusinessDate.Create(monday);
        validMonday.Value.DayOfWeek.Should().Be(DayOfWeek.Monday);
    }

    [Fact]
    public void RT3_ShortcutInvariants_CountryCode_ShouldEnforceAlphaOnly()
    {
        Action actDigits = () => IsoAlpha2Country.Create("99");
        actDigits.Should().Throw<DomainPrimitiveValidationException>();

        Action actSymbols = () => IsoAlpha2Country.Create("$$");
        actSymbols.Should().Throw<DomainPrimitiveValidationException>();

        var validCountry = IsoAlpha2Country.Create("DE");
        validCountry.Value.Should().Be("DE");
    }


    [Fact]
    public void RT4_ValueObject_WithMutation_ShouldRevalidateAndMarkInvalidAsDefault()
    {
        var valid = Address.Create("123 Main St", "Seattle", "WA", "98101");
        valid.IsDefault.Should().BeFalse();

        // Mutating required fields to invalid values via 'with'
        var invalidWith = valid with { Street = "" };
        invalidWith.IsDefault.Should().BeTrue("Post-construction with mutation violating invariants must result in IsDefault == true");

        // Valid mutation preserves initialized state
        var validWith = valid with { Street = "456 Elm St" };
        validWith.IsDefault.Should().BeFalse();
        validWith.Street.Should().Be("456 Elm St");

        // Default instance is default
        Address def = default;
        def.IsDefault.Should().BeTrue();

        // Parsing "null" or empty string returns false
        bool parseNull = Address.TryParse("null", null, out var nullObj);
        parseNull.Should().BeFalse();
        nullObj.IsDefault.Should().BeTrue();

        bool parseEmpty = Address.TryParse("", null, out var emptyObj);
        parseEmpty.Should().BeFalse();
        emptyObj.IsDefault.Should().BeTrue();
    }


    [Fact]
    public void RT5_ValueObject_JsonRoundtrip_ShouldSerializeAndDeserializeCleanly()
    {
        var original = Address.Create("789 Pine St", "Bellevue", "WA", "98004");
        var json = JsonSerializer.Serialize(original);
        json.Should().Contain("789 Pine St");
        json.Should().Contain("Bellevue");

        var restored = JsonSerializer.Deserialize<Address>(json);
        restored.Should().Be(original);
        restored.Street.Should().Be("789 Pine St");
        restored.City.Should().Be("Bellevue");
        restored.IsDefault.Should().BeFalse();
    }


    [Fact]
    public void RT6_GeneratorCollisions_IdenticalNamesInDistinctNamespaces_ShouldNotCollide()
    {
        var idA = AppA.DuplicateEntityId.Create(Guid.NewGuid());
        var idB = AppB.DuplicateEntityId.Create(Guid.NewGuid());

        idA.GetType().FullName.Should().Be("EricksonLopez.DomainPrimitives.UnitTests.AppA.DuplicateEntityId");
        idB.GetType().FullName.Should().Be("EricksonLopez.DomainPrimitives.UnitTests.AppB.DuplicateEntityId");

        idA.Value.Should().NotBe(idB.Value);
    }


    [Fact]
    public void RT7_SmartEnum_NullSafetyAndContractRobustness()
    {
        // Default struct instance Name must never return null or throw NRE
        OrderProcessingStatus def = default;
        def.Name.Should().NotBeNull();
        Action actName = () => _ = def.Name;
        actName.Should().NotThrow<NullReferenceException>();

        // TryCreate(null!) must return false and not throw ArgumentNullException
        bool tryNull = OrderProcessingStatus.TryCreate(null!, out var nullStatus, out var nullError);
        tryNull.Should().BeFalse();
        nullStatus.IsDefault.Should().BeTrue();
        nullError.IsError.Should().BeTrue();

        // FromName case-insensitive lookup
        var completed = OrderProcessingStatus.FromName("completed", ignoreCase: true);
        completed.Should().Be(OrderProcessingStatus.Completed);

        // TryFromName case-insensitive lookup
        bool found = OrderProcessingStatus.TryFromName("completed", out var tryCompleted);
        found.Should().BeTrue();
        tryCompleted.Should().Be(OrderProcessingStatus.Completed);
    }
}
