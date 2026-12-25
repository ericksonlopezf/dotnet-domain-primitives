// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Xunit;

namespace EricksonLopez.DomainPrimitives.EFCore.UnitTests;

public class EFCoreValueConverterUnitTests
{
    [Fact]
    public void EFCoreValueConverter_EmailValueConverter_ConvertsToAndFromProvider()
    {
        var converter = new EFCoreTestEmailValueConverter();
        var email = EFCoreTestEmail.Create("test@example.com");

        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();

        var stringVal = (string)toProvider(email)!;
        stringVal.Should().Be("test@example.com");

        var restored = (EFCoreTestEmail)fromProvider("test@example.com")!;
        restored.Value.Should().Be("test@example.com");
    }

    [Fact]
    public void EmailValueConverter_FromProviderWithNull_ThrowsException()
    {
        var converter = new EFCoreTestEmailValueConverter();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();

        var act = () => fromProvider(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void EFCoreValueConverter_CustomerIdValueConverter_ConvertsToAndFromProvider()
    {
        var converter = new EFCoreTestCustomerIdValueConverter();
        var guid = Guid.NewGuid();
        var customerId = EFCoreTestCustomerId.Create(guid);

        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();

        var guidVal = (Guid)toProvider(customerId)!;
        guidVal.Should().Be(guid);

        var restored = (EFCoreTestCustomerId)fromProvider(guid)!;
        restored.Value.Should().Be(guid);
    }

    [Fact]
    public void EFCoreValueConverter_ScoreValueConverter_ConvertsToAndFromProvider()
    {
        var converter = new EFCoreTestScoreValueConverter();
        var score = EFCoreTestScore.Create(95);

        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();

        var intVal = (int)toProvider(score)!;
        intVal.Should().Be(95);

        var restored = (EFCoreTestScore)fromProvider(95)!;
        restored.Value.Should().Be(95);
    }

    [Fact]
    public void EFCoreValueConverter_MoneyValueConverter_ConvertsToAndFromProvider()
    {
        var converter = new EFCoreTestMoneyValueConverter();
        var money = EFCoreTestMoney.Create(149.99m);

        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();

        var decVal = (decimal)toProvider(money)!;
        decVal.Should().Be(149.99m);

        var restored = (EFCoreTestMoney)fromProvider(149.99m)!;
        restored.Value.Should().Be(149.99m);
    }

    [Fact]
    public void EFCoreValueConverter_SmartEnumValueConverter_ConvertsToAndFromProvider()
    {
        var converter = new EFCoreTestStatusValueConverter();
        var status = EFCoreTestStatus.Completed;

        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();

        var intVal = (int)toProvider(status)!;
        intVal.Should().Be(2);

        var restored = (EFCoreTestStatus)fromProvider(2)!;
        restored.Should().Be(EFCoreTestStatus.Completed);
    }

    [Fact]
    public void ConfigureDomainPrimitives_CanBeInvokedOnModelConfigurationBuilder_BehavesAsExpected()
    {
        // ModelConfigurationBuilder is an EF Core builder class
        // We verify that the extension method is generated, callable and builds the model correctly
        using var conventions = new ConventionsTestDbContext();
        _ = conventions.Model;
        conventions.Model.Should().NotBeNull();
    }

    private sealed class ConventionsTestDbContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseInMemoryDatabase(Guid.NewGuid().ToString());
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            base.ConfigureConventions(configurationBuilder);
            configurationBuilder.ConfigureDomainPrimitives();
        }
    }
}


