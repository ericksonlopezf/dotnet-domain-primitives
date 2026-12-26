// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using Dapper;
using EricksonLopez.DomainPrimitives.Dapper;
using EricksonLopez.DomainPrimitives.Dapper.Generated;
using EricksonLopez.DomainPrimitives.Diagnostics;
using EricksonLopez.DomainPrimitives.EFCore.Generated;
using EricksonLopez.DomainPrimitives.OpenApi.Generated;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 09 - Official Satellite Packages &amp; Ecosystem Adapters (Observability, EF Core, Dapper, OpenAPI, Testing SDK).
/// </summary>
public sealed class Level09_Extensions : ILevel
{
    public int LevelNumber => 9;
    public string Title => "Official Satellite Packages & Ecosystem Adapters";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 09: OFFICIAL SATELLITE PACKAGES & ECOSYSTEM ADAPTERS");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        // 1. Diagnostics & OpenTelemetry Metrics
        Console.WriteLine("1. Observability (DomainPrimitivesDiagnostics, DomainPrimitivesMetrics, DomainPrimitiveEventSource):");
        int eventNotifications = 0;
        EventHandler<ValidationFailureEventArgs> failureHandler = (_, args) =>
        {
            eventNotifications++;
            Console.WriteLine($"   [EventSource] {args.PrimitiveName} -> [{args.ErrorType}] {args.ErrorMessage}");
        };
        DomainPrimitiveEventSource.OnValidationFailed += failureHandler;

        DomainPrimitivesMetrics.IsEnabled = true;
        DomainPrimitivesMetrics.RecordCreation(CustomerEmail.PrimitiveName);
        DomainPrimitivesMetrics.RecordValidationSuccess(CustomerEmail.PrimitiveName);
        DomainPrimitivesMetrics.RecordValidationFailure(CustomerEmail.PrimitiveName, "FORMAT", "Invalid syntax.");
        DomainPrimitivesDiagnostics.WriteValidationSuccess(CustomerId.PrimitiveName);
        DomainPrimitivesDiagnostics.WriteValidationFailure(CustomerId.PrimitiveName, "EMPTY", "Empty GUID.");

        var telemetryEmail = DomainPrimitivesMetrics.CreateWithTelemetry<CustomerEmail, string>("telemetry@example.com");
        bool telemetryFail = DomainPrimitivesMetrics.TryCreateWithTelemetry<CustomerEmail, string>("bad", out _, out _);
        Console.WriteLine($"   Metrics Meter='{DomainPrimitivesMetrics.MeterName}', Listener='{DomainPrimitivesDiagnostics.ListenerName}', CreateWithTelemetry={telemetryEmail}, TryCreateFail={!telemetryFail}, Events={eventNotifications}");
        DomainPrimitiveEventSource.ClearSubscribers();

        // 2. EF Core InMemory with Source-Generated ConfigureDomainPrimitives()
        Console.WriteLine("\n2. EF Core In-Memory Persistence (DomainPrimitivesEFCoreExtensions.ConfigureDomainPrimitives):");
        var efOptions = new DbContextOptionsBuilder<ShowcaseDbContext>()
            .UseInMemoryDatabase($"ShowcaseDb_{Guid.NewGuid():N}")
            .Options;
        await using (var db = new ShowcaseDbContext(efOptions))
        {
            var customer = new ShowcaseCustomerEntity
            {
                Id = CustomerId.Create(),
                Email = CustomerEmail.Create("efcore@example.com"),
                Amount = OrderAmount.Create(199.95m)
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            var loaded = await db.Customers.FirstAsync();
            Console.WriteLine($"   EF Core persisted & loaded: Id={loaded.Id}, Email={loaded.Email}, Amount={loaded.Amount}");
        }

        // 3. Dapper SQLite In-Memory with Source-Generated RegisterAll() & DapperValueObjectGenerator
        Console.WriteLine("\n3. Dapper SQLite In-Memory (RegisterAll, DomainPrimitiveTypeHandler, DapperValueObjectGenerator):");
        DapperDomainPrimitivesRegistration.RegisterAll();
        SqlMapper.AddTypeHandler(new DomainPrimitiveTypeHandler<ProductCodeId, int>());
        await using (var sqlite = new SqliteConnection("Data Source=:memory:"))
        {
            await sqlite.OpenAsync();
            await sqlite.ExecuteAsync("CREATE TABLE Orders (Id TEXT NOT NULL, Code INTEGER NOT NULL, Label TEXT NOT NULL, Currency TEXT NOT NULL);");

            var orderId = OrderId.Create();
            var productCode = ProductCodeId.Create(777);
            var moneyLine = MoneyLine.Create("Invoice Line 1", "USD");
            var dynParams = new DynamicParameters();
            dynParams.Add("Id", orderId.Value.ToString());
            dynParams.Add("Code", productCode.Value);
            dynParams.AddParameters(moneyLine);

            await sqlite.ExecuteAsync("INSERT INTO Orders (Id, Code, Label, Currency) VALUES (@Id, @Code, @Label, @Currency);", dynParams);

            using IDataReader reader = await sqlite.ExecuteReaderAsync("SELECT Id, Code, Label, Currency FROM Orders;");
            if (reader.Read())
            {
                var parsedLine = reader.ParseMoneyLine();
                var parsedAlias = reader.ParseValueObject();
                Console.WriteLine($"   Dapper ParseMoneyLine={parsedLine}, ParseValueObject={parsedAlias}");
            }
        }

        // 4. OpenAPI / Swashbuckle Source-Generated Schema Filter
        Console.WriteLine("\n4. OpenAPI Schema Filter (DomainPrimitivesSchemaFilter.Apply):");
        var schemaFilter = new DomainPrimitivesSchemaFilter();
        var emailSchema = new OpenApiSchema();
        var filterCtx = new SchemaFilterContext(typeof(CustomerEmail), new SchemaGenerator(new SchemaGeneratorOptions(), new JsonSerializerDataContractResolver(new System.Text.Json.JsonSerializerOptions())), new SchemaRepository());
        schemaFilter.Apply(emailSchema, filterCtx);
        Console.WriteLine($"   OpenAPI schema for CustomerEmail: Type='{emailSchema.Type}', Format='{emailSchema.Format}'");

        // 5. Testing SDK (EricksonLopez.DomainPrimitives.Testing)
        Console.WriteLine("\n5. Testing SDK (FakeFactory, Scenarios, TestBuilder, AssertionsExtensions, VerifyExtensions):");
        DomainPrimitiveVerifyExtensions.Initialize();
        var builtEmail = DomainPrimitiveTestBuilder.For<CustomerEmail, string>()
            .WithValue(DomainPrimitiveFakeFactory.Strings.ValidEmail)
            .Must(static e => e.Contains('@', StringComparison.Ordinal), "FORMAT", "Must contain @.")
            .BuildOrThrow();
        bool builtOk = DomainPrimitiveTestBuilder.For<CustomerEmail, string>()
            .WithValue("ops@example.com")
            .Build(out var outEmail);
        bool builtErrOk = DomainPrimitiveTestBuilder.For<CustomerEmail, string>()
            .WithValue("invalid")
            .Build(out _, out var outErr);
        var createdViaHelper = DomainPrimitiveTestBuilder.Create<CustomerEmail, string>("helper@example.com");
        var failedEx = DomainPrimitiveTestBuilder.AssertCreationFails<CustomerEmail, string>("bad-email");
        var unvalidated = DomainPrimitiveTestBuilder.CreateUnvalidated<CustomerEmail, string>("dirty-legacy-email");

        ((object)builtEmail).Should().HavePrimitiveValue<CustomerEmail, string>(DomainPrimitiveFakeFactory.Strings.ValidEmail);
        ((object)"good@example.com").Should().ShouldBeValidPrimitive<CustomerEmail, string>();
        ((object)"bad-email").Should().ShouldHaveValidationPrimitiveError<CustomerEmail, string>("FORMAT");
        Action badAct = static () => CustomerEmail.Create("bad");
        badAct.Should().ThrowDomainPrimitiveException();
        badAct.Should().ThrowDomainPrimitiveExceptionWithPrimitiveErrorCode("FORMAT");
        DomainPrimitiveAssertionsExtensions.ShouldSucceedCreation<CustomerEmail, string>("sdk@example.com");
        DomainPrimitiveAssertionsExtensions.ShouldFailCreationWith<CustomerEmail, string>("bad", "FORMAT");
        Console.WriteLine($"   Testing SDK verified: Built={builtOk}/{outEmail}, BuiltFail={!builtErrOk} ({outErr.Code}), Helper={createdViaHelper}, AssertFails={failedEx.Error.Code}, Unvalidated={unvalidated.Value}, Scenarios={System.Linq.Enumerable.Count(DomainPrimitiveScenarios.ValidEmailInputs)}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 09 Extensions completed successfully.");
        Console.ResetColor();
    }

    private sealed class ShowcaseCustomerEntity
    {
        public CustomerId Id { get; set; }
        public CustomerEmail Email { get; set; }
        public OrderAmount Amount { get; set; }
    }

    private sealed class ShowcaseDbContext : DbContext
    {
        public ShowcaseDbContext(DbContextOptions<ShowcaseDbContext> options) : base(options) { }
        public DbSet<ShowcaseCustomerEntity> Customers => Set<ShowcaseCustomerEntity>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.ConfigureDomainPrimitives();
        }
    }
}
