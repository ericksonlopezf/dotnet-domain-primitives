// Copyright © Erickson Lopez. MIT License.
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using EricksonLopez.DomainPrimitives.Dapper.Generated;
using EricksonLopez.DomainPrimitives.NewtonsoftJson;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Showcase.Support;
using Newtonsoft.Json;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 02 - Complete Configuration, AOT System.Text.Json Serialization &amp; Newtonsoft.Json Interop.
/// </summary>
public sealed class Level02_Configuration : ILevel
{
    public int LevelNumber => 2;
    public string Title => "Configuration, Defaults & AOT Serialization";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 02: CONFIGURATION, ASSEMBLY DEFAULTS & AOT SERIALIZATION");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        var customerId = CustomerId.Create();
        var email = CustomerEmail.Create("dev@example.com");
        var color = BrandColor.Create("#00FF88");
        var amount = OrderAmount.Create(125.50m);
        var status = OrderStatus.Confirmed;
        var line = MoneyLine.Create("Primary Settlement", "USD");

        var payload = new ShowcaseCustomerPayload(customerId, email, color, amount, status, line);

        Console.WriteLine("1. System.Text.Json Source-Generated Serialization (Native AOT JsonSerializerContext):");
        var aotOptions = new JsonSerializerOptions { WriteIndented = true };
        ShowcaseAotConverters.RegisterSameAssemblyConverters(aotOptions);
        var aotContext = new DomainPrimitivesShowcaseJsonContext(aotOptions);
        string json = System.Text.Json.JsonSerializer.Serialize(payload, aotContext.ShowcaseCustomerPayload);
        Console.WriteLine(json);

        var deserialized = System.Text.Json.JsonSerializer.Deserialize(json, aotContext.ShowcaseCustomerPayload);
        Console.WriteLine($"   Deserialized: Id={deserialized?.Id}, Email={deserialized?.Email}, Color={deserialized?.Color}, Amount={deserialized?.Amount}, Status={deserialized?.Status}, Line={deserialized?.Line}");

        Console.WriteLine("\n2. Generated System.Text.Json Registration for Convention-Based External IDs:");
        var stjOptions = new JsonSerializerOptions();
        DomainPrimitivesJsonRegistration.RegisterAll(stjOptions);
        var extId = ExternalAccountId.Create(Guid.NewGuid());
        string extJson = System.Text.Json.JsonSerializer.Serialize(extId, stjOptions);
        var extRoundTrip = System.Text.Json.JsonSerializer.Deserialize<ExternalAccountId>(extJson, stjOptions);
        Console.WriteLine($"   ExternalAccountId round-trip: {extJson} -> {extRoundTrip}");

        Console.WriteLine("\n3. Legacy Newtonsoft.Json Integration (Non-AOT Opt-In):");
        var newtonsoftSettings = new JsonSerializerSettings().AddDomainPrimitives();
        newtonsoftSettings.ContractResolver = new DomainPrimitivesContractResolver();
        string nsJson = JsonConvert.SerializeObject(new LegacyDto(customerId, email), newtonsoftSettings);
        var nsDeserialized = JsonConvert.DeserializeObject<LegacyDto>(nsJson, newtonsoftSettings);
        Console.WriteLine($"   JsonSerializerSettings.AddDomainPrimitives + ContractResolver: {nsDeserialized?.Id} / {nsDeserialized?.Email}");

        var typedConverter = new DomainPrimitiveNewtonsoftJsonConverter<CustomerEmail, string>();
        var newtonsoftSerializer = new Newtonsoft.Json.JsonSerializer().AddDomainPrimitives();
        newtonsoftSerializer.Converters.Add(typedConverter);
        using var sw = new StringWriter();
        using (var writer = new JsonTextWriter(sw))
        {
            newtonsoftSerializer.Serialize(writer, email);
        }
        using var sr = new StringReader(sw.ToString());
        using var reader = new JsonTextReader(sr);
        var roundTripEmail = newtonsoftSerializer.Deserialize<CustomerEmail>(reader);
        Console.WriteLine($"   JsonSerializer.AddDomainPrimitives + Typed Converter: {roundTripEmail}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 02 Configuration completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }

    internal sealed record ShowcaseCustomerPayload(
        CustomerId Id,
        CustomerEmail Email,
        BrandColor Color,
        OrderAmount Amount,
        OrderStatus Status,
        MoneyLine Line);

    private sealed record LegacyDto(CustomerId Id, CustomerEmail Email);
}
