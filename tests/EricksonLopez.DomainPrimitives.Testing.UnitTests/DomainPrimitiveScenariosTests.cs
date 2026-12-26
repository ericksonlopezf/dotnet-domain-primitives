// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Testing;
using Xunit;

namespace EricksonLopez.DomainPrimitives.Testing.UnitTests;

public class DomainPrimitiveScenariosTests
{
    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.ValidEmailInputs), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_ValidEmailInputs_ShouldSuccessfullyCreateEmail(string email)
    {
        var created = ScenarioEmail.Create(email);
        created.Value.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.InvalidEmailInputs), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_InvalidEmailInputs_ShouldFailValidation(string email)
    {
        Action act = () => ScenarioEmail.Create(email);
        act.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.ValidPhoneInputs), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_ValidPhoneInputs_ShouldSuccessfullyCreatePhone(string phone)
    {
        var created = ScenarioPhone.Create(phone);
        created.Value.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.InvalidPhoneInputs), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_InvalidPhoneInputs_ShouldFailValidation(string phone)
    {
        Action act = () => ScenarioPhone.Create(phone);
        act.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.ValidSlugInputs), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_ValidSlugInputs_ShouldSuccessfullyCreateSlug(string slug)
    {
        var created = ScenarioSlug.Create(slug);
        created.Value.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.InvalidSlugInputs), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_InvalidSlugInputs_ShouldFailValidation(string slug)
    {
        Action act = () => ScenarioStrictSlug.Create(slug);
        act.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.ValidGuidStrings), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_ValidGuidStrings_ShouldSuccessfullyParseGuidId(string guidStr)
    {
        var created = ScenarioGuidId.Parse(guidStr);
        created.Value.Should().NotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.InvalidGuidStrings), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_InvalidGuidStrings_ShouldFailValidation(string guidStr)
    {
        Action act = () => ScenarioGuidId.Parse(guidStr);
        act.Should().Throw<FormatException>();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.ValidAgeValues), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_ValidAgeValues_ShouldSuccessfullyCreateAge(int age)
    {
        var created = ScenarioAge.Create(age);
        created.Value.Should().Be(age);
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.InvalidAgeValues), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_InvalidAgeValues_ShouldFailValidation(int age)
    {
        Action act = () => ScenarioAge.Create(age);
        act.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.ValidPercentageValues), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_ValidPercentageValues_ShouldSuccessfullyCreatePercentage(decimal percentage)
    {
        var created = ScenarioPercentage.Create(percentage);
        created.Value.Should().Be(percentage);
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.InvalidPercentageValues), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_InvalidPercentageValues_ShouldFailValidation(decimal percentage)
    {
        Action act = () => ScenarioPercentage.Create(percentage);
        act.Should().Throw<DomainPrimitiveValidationException>();
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.EmailNormalizationScenarios), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_EmailNormalizationScenarios_ShouldNormalizeEmailAsExpected(string rawInput, string expectedNormalized)
    {
        var created = ScenarioEmail.Create(rawInput);
        created.Value.Should().Be(expectedNormalized);
    }

    [Theory]
    [MemberData(nameof(DomainPrimitiveScenarios.CountryCodeNormalizationScenarios), MemberType = typeof(DomainPrimitiveScenarios))]
    public void DomainPrimitiveScenarios_CountryCodeNormalizationScenarios_ShouldNormalizeCountryCodeAsExpected(string rawInput, string expectedNormalized)
    {
        var created = ScenarioCountryCode.Create(rawInput);
        created.Value.Should().Be(expectedNormalized);
    }

    [Fact]
    public void DomainPrimitiveScenarios_InvalidStringDatasets_ShouldIncludeEmptyString()
    {
        DomainPrimitiveScenarios.InvalidEmailInputs.Should().Contain(row => (string)row[0] == string.Empty);
        DomainPrimitiveScenarios.InvalidPhoneInputs.Should().Contain(row => (string)row[0] == string.Empty);
        DomainPrimitiveScenarios.InvalidSlugInputs.Should().Contain(row => (string)row[0] == string.Empty);
        DomainPrimitiveScenarios.InvalidGuidStrings.Should().Contain(row => (string)row[0] == string.Empty);
    }
}


