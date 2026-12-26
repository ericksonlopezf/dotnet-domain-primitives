// Copyright © Erickson Lopez. MIT License.
using System;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Dapper;
using EricksonLopez.DomainPrimitives.Dapper;
using EricksonLopez.DomainPrimitives.Showcase.Domain;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Showcase.Levels;

/// <summary>
/// Level 08 - Custom Extensibility &amp; Seam Replacement.
/// </summary>
public sealed class Level08_Customization : ILevel
{
    public int LevelNumber => 8;
    public string Title => "Custom Extensibility & Seam Replacement";

    public Task RunAsync() => RunCoreAsync();

    public static async Task RunCoreAsync()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n================================================================================");
        Console.WriteLine(" LEVEL 08: CUSTOM EXTENSIBILITY (INORMALIZER, ICUSTOMVALIDATOR, TYPEHANDLER)");
        Console.WriteLine("================================================================================");
        Console.ResetColor();

        Console.WriteLine("1. Integrated Custom Normalizer & Validator via SkuCode ([Normalize<T>] + [CustomValidator<T>]):");
        var sku = SkuCode.Create("  prd-99999-a  ");
        Console.WriteLine($"   SkuCode normalized & validated: '{sku.Value}'");
        if (!SkuCode.TryCreate("invalid-sku", out _, out PrimitiveError skuErr))
        {
            Console.WriteLine($"   SkuCode rejected invalid input: [{skuErr.Code}] {skuErr.Message}");
        }

        Console.WriteLine("\n2. Custom DomainPrimitiveTypeHandler<TPrimitive, TValue> Subclass:");
        var customHandler = new AuditableSkuTypeHandler();
        var param = new InMemoryDbParameter();
        customHandler.SetValue(param, sku);
        SkuCode parsedBack = customHandler.Parse(param.Value!);
        Console.WriteLine($"   Custom Dapper TypeHandler round-trip: DbType={param.DbType}, Parsed={parsedBack}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n [OK] Level 08 Customization completed successfully.");
        Console.ResetColor();
        await Task.CompletedTask;
    }

    private sealed class AuditableSkuTypeHandler : DomainPrimitiveTypeHandler<SkuCode, string>
    {
        public override SkuCode Parse(object value)
        {
            return base.Parse(value);
        }
    }

    private sealed class InMemoryDbParameter : IDbDataParameter
    {
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public int Size { get; set; }
        public DbType DbType { get; set; }
        public ParameterDirection Direction { get; set; } = ParameterDirection.Input;
        public bool IsNullable => true;
        [AllowNull]
        public string ParameterName { get; set; } = string.Empty;
        [AllowNull]
        public string SourceColumn { get; set; } = string.Empty;
        public DataRowVersion SourceVersion { get; set; } = DataRowVersion.Current;
        public object? Value { get; set; }
    }
}
