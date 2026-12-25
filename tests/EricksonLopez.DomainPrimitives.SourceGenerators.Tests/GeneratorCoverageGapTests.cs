// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives.Generators;
using EricksonLopez.DomainPrimitives.Internal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.DomainPrimitives.SourceGenerators.Tests;

public sealed class GeneratorCoverageGapTests
{
    private static readonly ImmutableArray<MetadataReference> CachedReferences = BuildReferences();

    private static ImmutableArray<MetadataReference> BuildReferences()
    {
        var tpa = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList() ?? new List<MetadataReference>();

        var abstractionsPath = typeof(StringPrimitiveAttribute).Assembly.Location;
        if (!tpa.Any(r => string.Equals((r as PortableExecutableReference)?.FilePath, abstractionsPath, StringComparison.OrdinalIgnoreCase)))
        {
            tpa.Add(MetadataReference.CreateFromFile(abstractionsPath));
        }

        return tpa.ToImmutableArray();
    }

    private static readonly CSharpParseOptions CachedParseOptions = new(
        LanguageVersion.CSharp13,
        preprocessorSymbols: new[] { "NET5_0_OR_GREATER", "NET7_0_OR_GREATER", "NET8_0_OR_GREATER", "NET9_0_OR_GREATER", "NET10_0_OR_GREATER" });

    private static CSharpCompilation CreateCompilation(string source, string path = "TestInput.cs")
    {
        var tree = CSharpSyntaxTree.ParseText(source, CachedParseOptions, path: path);
        return CSharpCompilation.Create(
            "GeneratorGapTests_" + Guid.NewGuid().ToString("N"),
            new[] { tree },
            CachedReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static (Assembly Assembly, string GeneratedCode) CompileAndLoad(string source, params IIncrementalGenerator[] generators)
    {
        var compilation = CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(
            generators: generators.Select(g => g.AsSourceGenerator()).ToArray(),
            parseOptions: CachedParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var generatorDiagnostics);
        generatorDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        var generatedCode = string.Join("\n", updatedCompilation.SyntaxTrees.Skip(1).Select(t => t.ToString()));

        using var ms = new MemoryStream();
        var emitResult = updatedCompilation.Emit(ms);
        var errors = emitResult.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
        errors.Should().BeEmpty("generated code must compile cleanly");
        emitResult.Success.Should().BeTrue();

        return (Assembly.Load(ms.ToArray()), generatedCode);
    }

    [Fact]
    public void GeneratorSharedCatalog_AllShortcutsAndDateKindsAndHelpers_ReturnsExpectedMetadata()
    {
        var expectedShortcuts = new[]
        {
            "Email", "Phone", "Url", "Slug", "CountryCode", "LanguageCode", "CurrencyCode",
            "Username", "PasswordHash", "HexColor", "IPAddress", "MacAddress", "IBAN", "ISBN", "VIN",
            "Money", "Percentage", "Latitude", "Longitude", "Age", "Weight", "Height",
            "Distance", "Temperature", "Score", "Quantity", "Price", "TaxRate", "Discount", "Rating",
            "BirthDate", "ExpirationDate", "BusinessDate", "FiscalYear", "Month", "Quarter", "Week",
            "DateRange", "TimeRange"
        };

        foreach (var name in expectedShortcuts)
        {
            GeneratorSharedCatalog.TryGetShortcutMetadata(name, out var byName).Should().BeTrue($"shortcut {name} must exist");
            GeneratorSharedCatalog.TryGetShortcutMetadata(name + "Attribute", out var byAttr).Should().BeTrue($"attr {name}Attribute must exist");

            byName.ShortcutName.Should().Be(name);
            byName.AttributeName.Should().Be(name + "Attribute");
            byName.Category.Should().BeOneOf("String", "Numeric", "Date");
            byName.BackingType.Should().NotBeNullOrEmpty();
            byName.Equals(byAttr).Should().BeTrue();
            byName.Equals((object)byAttr).Should().BeTrue();
            byName.Equals("not-a-metadata").Should().BeFalse();
            byName.Equals((object?)null).Should().BeFalse();
            byName.GetHashCode().Should().Be(byAttr.GetHashCode());
        }

        GeneratorSharedCatalog.TryGetShortcutMetadata("Email", out var emailMeta).Should().BeTrue();
        emailMeta.MinLength.Should().Be(3);
        emailMeta.MaxLength.Should().Be(254);
        emailMeta.ExactLength.Should().BeNull();
        emailMeta.ForcesLowerCase.Should().BeTrue();
        emailMeta.ForcesUpperCase.Should().BeFalse();
        emailMeta.Pattern.Should().NotBeNullOrEmpty();

        GeneratorSharedCatalog.TryGetShortcutMetadata("CountryCode", out var countryMeta).Should().BeTrue();
        countryMeta.ExactLength.Should().Be(2);
        countryMeta.ForcesUpperCase.Should().BeTrue();

        GeneratorSharedCatalog.TryGetShortcutMetadata("Latitude", out var latMeta).Should().BeTrue();
        latMeta.RangeMin.Should().Be(-90);
        latMeta.RangeMax.Should().Be(90);

        GeneratorSharedCatalog.TryGetShortcutMetadata("Rating", out var ratingMeta).Should().BeTrue();
        ratingMeta.RangeMin.Should().Be(0);
        ratingMeta.RangeMax.Should().Be(5);
        ratingMeta.Precision.Should().Be(4);
        ratingMeta.Scale.Should().Be(2);

        GeneratorSharedCatalog.TryGetShortcutMetadata("Slug", out var slugMeta).Should().BeTrue();
        slugMeta.ForcesLowerCase.Should().BeTrue();
        slugMeta.Pattern.Should().NotBeNullOrEmpty();

        GeneratorSharedCatalog.TryGetShortcutMetadata("LanguageCode", out var langMeta).Should().BeTrue();
        langMeta.ForcesLowerCase.Should().BeTrue();
        langMeta.Pattern.Should().NotBeNullOrEmpty();

        GeneratorSharedCatalog.TryGetShortcutMetadata("CurrencyCode", out var currMeta).Should().BeTrue();
        currMeta.ForcesUpperCase.Should().BeTrue();
        currMeta.Pattern.Should().Be(@"^[A-Z]{3}$");

        GeneratorSharedCatalog.TryGetShortcutMetadata("MacAddress", out var macMeta).Should().BeTrue();
        macMeta.ForcesUpperCase.Should().BeTrue();
        macMeta.Pattern.Should().NotBeNullOrEmpty();

        GeneratorSharedCatalog.TryGetShortcutMetadata("IBAN", out var ibanMeta).Should().BeTrue();
        ibanMeta.ForcesUpperCase.Should().BeTrue();
        ibanMeta.Pattern.Should().NotBeNullOrEmpty();

        GeneratorSharedCatalog.TryGetShortcutMetadata("ISBN", out var isbnMeta).Should().BeTrue();
        isbnMeta.ForcesUpperCase.Should().BeTrue();

        GeneratorSharedCatalog.TryGetShortcutMetadata("VIN", out var vinMeta).Should().BeTrue();
        vinMeta.ForcesUpperCase.Should().BeTrue();
        vinMeta.Pattern.Should().NotBeNullOrEmpty();

        GeneratorSharedCatalog.TryGetShortcutMetadata("Phone", out var phoneMeta).Should().BeTrue();
        phoneMeta.Pattern.Should().NotBeNullOrEmpty();
        GeneratorSharedCatalog.TryGetShortcutMetadata("CountryCode", out var ccMeta).Should().BeTrue();
        ccMeta.Pattern.Should().Be(@"^[A-Z]{2}$");
        GeneratorSharedCatalog.TryGetShortcutMetadata("Username", out var userMeta).Should().BeTrue();
        userMeta.Pattern.Should().NotBeNullOrEmpty();
        GeneratorSharedCatalog.TryGetShortcutMetadata("HexColor", out var hexMeta).Should().BeTrue();
        hexMeta.Pattern.Should().NotBeNullOrEmpty();

        GeneratorSharedCatalog.TryGetShortcutMetadata("Longitude", out var lonMeta).Should().BeTrue();
        lonMeta.RangeMin.Should().Be(-180);
        lonMeta.RangeMax.Should().Be(180);

        GeneratorSharedCatalog.TryGetShortcutMetadata("Temperature", out var tempMeta).Should().BeTrue();
        tempMeta.RangeMin.Should().Be(-273.15);

        GeneratorSharedCatalog.TryGetShortcutMetadata(null, out _).Should().BeFalse();
        GeneratorSharedCatalog.TryGetShortcutMetadata(string.Empty, out _).Should().BeFalse();
        GeneratorSharedCatalog.TryGetShortcutMetadata("NonExistent", out var emptyMeta).Should().BeFalse();
        emptyMeta.Equals(emailMeta).Should().BeFalse();
        default(ShortcutMetadata).GetHashCode().Should().Be(0);

        GeneratorSharedCatalog.ResolveDatePrimitiveKindBackingType(1).Should().Be("global::System.DateTime");
        GeneratorSharedCatalog.ResolveDatePrimitiveKindBackingType(2).Should().Be("global::System.DateTimeOffset");
        GeneratorSharedCatalog.ResolveDatePrimitiveKindBackingType(3).Should().Be("global::System.TimeOnly");
        GeneratorSharedCatalog.ResolveDatePrimitiveKindBackingType(0).Should().Be("global::System.DateOnly");
        GeneratorSharedCatalog.ResolveDatePrimitiveKindBackingType(99).Should().Be("global::System.DateOnly");

        GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(null).Should().BeFalse();

        var comp = CreateCompilation(@"
namespace EricksonLopez.DomainPrimitives { public class C1 {} }
namespace EricksonLopez.DomainPrimitives.Validation { public class C2 {} }
namespace OtherNs { public class C3 {} }
public partial class OuterClass<T>
{
    public partial record class InnerRecordClass
    {
        public partial interface IInnerInterface
        {
            public partial struct InnerStruct
            {
                public partial record struct InnerRecordStruct
                {
                    public partial record struct TargetPrimitive;
                }
            }
        }
    }
}
");
        GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(comp.GlobalNamespace).Should().BeFalse();
        GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(comp.GetTypeByMetadataName("EricksonLopez.DomainPrimitives.C1")!.ContainingNamespace).Should().BeTrue();
        GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(comp.GetTypeByMetadataName("EricksonLopez.DomainPrimitives.Validation.C2")!.ContainingNamespace).Should().BeTrue();
        GeneratorSharedCatalog.IsEricksonLopezDomainPrimitiveNamespace(comp.GetTypeByMetadataName("OtherNs.C3")!.ContainingNamespace).Should().BeFalse();

        var c1 = comp.GetTypeByMetadataName("EricksonLopez.DomainPrimitives.C1")!;
        GeneratorSharedCatalog.ExtractContainingTypeDeclarations(c1).IsEmpty.Should().BeTrue();

        var nested = comp.GetTypeByMetadataName("OuterClass`1+InnerRecordClass+IInnerInterface+InnerStruct+InnerRecordStruct+TargetPrimitive")!;
        var decls = GeneratorSharedCatalog.ExtractContainingTypeDeclarations(nested);
        decls.Should().HaveCount(5);
        decls[0].Should().StartWith("class OuterClass");
        decls[1].Should().Be("record class InnerRecordClass");
        decls[2].Should().Be("interface IInnerInterface");
        decls[3].Should().Be("struct InnerStruct");
        decls[4].Should().Be("record struct InnerRecordStruct");

        GeneratorSharedCatalog.FormatContainingDeclarationLine("partial class AlreadyPartial").Should().Be("partial class AlreadyPartial");
        GeneratorSharedCatalog.FormatContainingDeclarationLine("record struct RS").Should().Be("partial record struct RS");
        GeneratorSharedCatalog.FormatContainingDeclarationLine("record class RC").Should().Be("partial record class RC");
        GeneratorSharedCatalog.FormatContainingDeclarationLine("record R").Should().Be("partial record R");
        GeneratorSharedCatalog.FormatContainingDeclarationLine("struct S").Should().Be("partial struct S");
        GeneratorSharedCatalog.FormatContainingDeclarationLine("class C").Should().Be("partial class C");
        GeneratorSharedCatalog.FormatContainingDeclarationLine("interface I").Should().Be("partial interface I");
        GeneratorSharedCatalog.FormatContainingDeclarationLine("BareName").Should().Be("partial class BareName");

        GeneratorSharedCatalog.BuildHintName("<global namespace>", null, "GlobalType").Should().Be("GlobalType.g.cs");
        var hint = GeneratorSharedCatalog.BuildHintName("My.Ns", decls, "Target<int>");
        hint.Should().Contain("My_Ns_").And.Contain("Target_int_.g.cs");
    }

    [Fact]
    public void GeneratorValidationDiagnosticsGenerator_AllRuleViolationsAndValidTypes_ReportsExpectedDiagnostics()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;

namespace TestDiagnostics
{
    public class PlainAttrAttribute : Attribute {}

    [PlainAttr]
    public class UnrelatedType {}

    [StringPrimitive]
    public readonly record struct NonPartialPrimitive;

    [StringPrimitive]
    public partial struct NonReadonlyStructPrimitive {}

    [StringPrimitive]
    public partial class ClassPrimitive {}

    [StrongId<double>]
    public readonly partial record struct DoubleStrongId;

    [NumericPrimitive<string>]
    public readonly partial record struct StringNumericPrimitive;

    [Email]
    [Money]
    public readonly partial record struct ConflictingKindPrimitive;

    [StrongId<Guid>(UuidVersion = (UuidVersion)99)]
    public readonly partial record struct InvalidUuidVersionId;

    [StrongId<int>(UuidVersion = UuidVersion.V7)]
    public readonly partial record struct UuidVersionOnIntId;

    [NumericPrimitive<byte>] public readonly partial record struct ValidByte;
    [NumericPrimitive<sbyte>] public readonly partial record struct ValidSbyte;
    [NumericPrimitive<short>] public readonly partial record struct ValidShort;
    [NumericPrimitive<ushort>] public readonly partial record struct ValidUshort;
    [NumericPrimitive<int>] public readonly partial record struct ValidInt;
    [NumericPrimitive<uint>] public readonly partial record struct ValidUint;
    [NumericPrimitive<long>] public readonly partial record struct ValidLong;
    [NumericPrimitive<ulong>] public readonly partial record struct ValidUlong;
    [NumericPrimitive<float>] public readonly partial record struct ValidFloat;
    [NumericPrimitive<double>] public readonly partial record struct ValidDouble;
    [NumericPrimitive<decimal>] public readonly partial record struct ValidDecimal;
    [NumericPrimitive<Half>] public readonly partial record struct ValidHalf;
    [NumericPrimitive<nint>] public readonly partial record struct ValidNint;
    [NumericPrimitive<nuint>] public readonly partial record struct ValidNuint;
    [NumericPrimitive<IntPtr>] public readonly partial record struct ValidIntPtr;
    [NumericPrimitive<UIntPtr>] public readonly partial record struct ValidUIntPtr;

    [StrongId<Guid>(UuidVersion = UuidVersion.V7)]
    public readonly partial record struct ValidUuidV7Id;

    [DatePrimitive]
    public readonly partial record struct ValidDate;

    [ValueObject]
    public readonly partial record struct ValidVo { public int X { get; init; } }

    [SmartEnum<int>]
    public readonly partial record struct ValidEnum { public static readonly ValidEnum One = default; }
}
";
        var compilation = CreateCompilation(source, path: "DiagSource.cs");
        var generator = new GeneratorValidationDiagnosticsGenerator();
        var driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        diagnostics.Should().Contain(d => d.Id == "DP1001" && d.GetMessage(null).Contains("NonPartialPrimitive") && d.Location.GetLineSpan().Path == "DiagSource.cs" && d.Location.GetLineSpan().StartLinePosition.Line > 0);
        diagnostics.Should().Contain(d => d.Id == "DP1002" && d.GetMessage().Contains("NonReadonlyStructPrimitive"));
        diagnostics.Should().Contain(d => d.Id == "DP1002" && d.GetMessage().Contains("ClassPrimitive"));
        diagnostics.Should().Contain(d => d.Id == "DP1003" && d.GetMessage().Contains("DoubleStrongId") && d.GetMessage().Contains("double"));
        diagnostics.Should().Contain(d => d.Id == "DP1003" && d.GetMessage().Contains("StringNumericPrimitive") && d.GetMessage().Contains("string"));
        diagnostics.Count(d => d.Id == "DP1003").Should().Be(2);
        diagnostics.Should().Contain(d => d.Id == "DP1004" && d.GetMessage().Contains("ConflictingKindPrimitive") && d.GetMessage().Contains("String") && d.GetMessage().Contains("Numeric"));
        diagnostics.Should().Contain(d => d.Id == "DP1005" && d.GetMessage().Contains("InvalidUuidVersionId"));
        diagnostics.Should().Contain(d => d.Id == "DP1005" && d.GetMessage().Contains("UuidVersionOnIntId"));

        // Also test empty tree path -> Location.None branch
        var noPathComp = CreateCompilation("using EricksonLopez.DomainPrimitives; [StringPrimitive] public readonly record struct NoPathType;", path: string.Empty);
        CSharpGeneratorDriver.Create(new GeneratorValidationDiagnosticsGenerator())
            .RunGeneratorsAndUpdateCompilation(noPathComp, out _, out var noPathDiags);
        noPathDiags.Should().Contain(d => d.Id == "DP1001" && d.Location == Location.None);
    }

    [Fact]
    public void ValueObjectGenerator_AllPropertyTypesSequencesAndCustomException_GeneratesAndExecutesCompleteCoverage()
    {
        var source = @"
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using EricksonLopez.DomainPrimitives;

[assembly: DomainPrimitivesDefaults(ExceptionType = typeof(TestNs.CustomVoException))]

[ValueObject]
public readonly partial record struct GlobalValueObject
{
    public int Code { get; init; }

    static partial void Validate(ref GlobalValueObject value, ref global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError error)
    {
        if (value.Code == -999)
            error = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(""INVARIANT"", ""Forbidden code"");
    }
}

namespace TestNs
{
    public sealed class CustomVoException : Exception
    {
        public CustomVoException(string message) : base(message) {}
    }

    public readonly struct NonParsablePayload
    {
        public int Raw { get; init; }
    }

    [StringPrimitive]
    public readonly partial record struct EmailItem;

    [ValueObject]
    public readonly partial record struct OrderTags
    {
        public required ImmutableArray<string> Tags { get; init; }
        public required IEnumerable<string> Labels { get; init; }
        public string? OptionalNote { get; init; }

        static partial void Validate(ref OrderTags value, ref global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError error)
        {
            if (value.OptionalNote == ""FORBIDDEN"")
                error = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(""INVARIANT"", ""Forbidden note"");
        }
    }

    public readonly struct PlainParsable : IParsable<PlainParsable>
    {
        public string Raw { get; init; }
        public static PlainParsable Parse(string s, IFormatProvider? provider) => new() { Raw = s };
        public static bool TryParse(string? s, IFormatProvider? provider, out PlainParsable result)
        {
            if (s is null) { result = default; return false; }
            result = new PlainParsable { Raw = s };
            return true;
        }
    }

    [ValueObject]
    public readonly partial record struct ComprehensiveTypesVo
    {
        public string Text { get; init; }
        public int I32 { get; init; }
        public int? NI32 { get; init; }
        public long I64 { get; init; }
        public long? NI64 { get; init; }
        public short I16 { get; init; }
        public short? NI16 { get; init; }
        public byte U8 { get; init; }
        public byte? NU8 { get; init; }
        public uint U32 { get; init; }
        public uint? NU32 { get; init; }
        public ulong U64 { get; init; }
        public ulong? NU64 { get; init; }
        public ushort U16 { get; init; }
        public ushort? NU16 { get; init; }
        public sbyte I8 { get; init; }
        public sbyte? NI8 { get; init; }
        public float F32 { get; init; }
        public float? NF32 { get; init; }
        public double F64 { get; init; }
        public double? NF64 { get; init; }
        public decimal Dec { get; init; }
        public decimal? NDec { get; init; }
        public bool Flag { get; init; }
        public bool? NFlag { get; init; }
        public Guid Id { get; init; }
        public Guid? NId { get; init; }
        public DateTime Dt { get; init; }
        public DateTime? NDt { get; init; }
        public DateTimeOffset Dto { get; init; }
        public DateTimeOffset? NDto { get; init; }
        public DateOnly DOnly { get; init; }
        public DateOnly? NDOnly { get; init; }
        public TimeOnly TOnly { get; init; }
        public TimeOnly? NTOnly { get; init; }
        public EmailItem? OptionalEmail { get; init; }
        public EmailItem RequiredEmail { get; init; }
        public PlainParsable Plain { get; init; }
        public NonParsablePayload Payload { get; init; }
    }

    public static class VoHarness
    {
        public static void Run()
        {
            var g = GlobalValueObject.Create(42);
            if (g.Code != 42 || !g.Equals(GlobalValueObject.Create(42)) || g.Equals(default(GlobalValueObject)))
                throw new InvalidOperationException(""GlobalValueObject check failed"");

            var ot1 = OrderTags.Create(ImmutableArray.Create(""a"", ""b""), new[] { ""x"", ""y"" }, ""note"");
            var ot2 = OrderTags.Create(ImmutableArray.Create(""a"", ""b""), new[] { ""x"", ""y"" }, ""note"");
            var otNoteDiff = OrderTags.Create(ImmutableArray.Create(""a"", ""b""), new[] { ""x"", ""y"" }, ""other"");
            var otSeqDiff = OrderTags.Create(ImmutableArray.Create(""a"", ""b""), new[] { ""x"", ""z"" }, ""note"");
            var otDiff = OrderTags.Create(ImmutableArray.Create(""a"", ""c""), new[] { ""x"", ""z"" }, null);
            if (!ot1.Equals(ot2) || ot1.GetHashCode() != ot2.GetHashCode() || ot1.Equals(otDiff) || ot1.Equals(otNoteDiff) || ot1.Equals(otSeqDiff) || ot1.Equals(default(OrderTags)))
                throw new InvalidOperationException(""OrderTags equality check failed"");
            if (ot1.GetHashCode() == default(OrderTags).GetHashCode() || ot1.GetHashCode() == otNoteDiff.GetHashCode())
                throw new InvalidOperationException(""OrderTags hashCode differentiation failed"");

            if (!OrderTags.TryCreate(ImmutableArray.Create(""a""), new[] { ""x"" }, null, out _, out _))
                throw new InvalidOperationException(""OrderTags TryCreate valid failed"");

            var badG = g with { Code = -999 };
            if (!badG.IsDefault) throw new InvalidOperationException(""Expected badG.IsDefault == true"");
            bool threwWithCopy = false;
            try { _ = new GlobalValueObject(badG); }
            catch (CustomVoException) { threwWithCopy = true; }
            if (!threwWithCopy) throw new InvalidOperationException(""Expected CustomVoException on copy constructor"");

            bool threwCustom = false;
            try { OrderTags.Create(default, new[] { ""x"" }, null); }
            catch (CustomVoException) { threwCustom = true; }
            if (!threwCustom) throw new InvalidOperationException(""Expected CustomVoException for default ImmutableArray"");

            if (OrderTags.TryCreate(default, new[] { ""x"" }, null, out _, out var arrErr) || arrErr.Code != ""NULL_INPUT"")
                throw new InvalidOperationException(""Expected NULL_INPUT for default ImmutableArray"");

            if (OrderTags.TryCreate(ImmutableArray.Create(""a""), null!, null, out _, out var seqErr) || seqErr.Code != ""NULL_INPUT"")
                throw new InvalidOperationException(""Expected NULL_INPUT for null IEnumerable"");

            var guid = Guid.Parse(""11111111-2222-3333-4444-555555555555"");
            var dt = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            var dto = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
            var dOnly = new DateOnly(2026, 6, 1);
            var tOnly = new TimeOnly(12, 30, 0);
            var vo = ComprehensiveTypesVo.Create(
                ""hello"", 1, 2, 3L, 4L, (short)5, (short)6, (byte)7, (byte)8,
                9u, 10u, 11ul, 12ul, (ushort)13, (ushort)14, (sbyte)15, (sbyte)16,
                1.5f, 2.5f, 3.5, 4.5, 5.5m, 6.5m, true, false,
                guid, guid, dt, dt, dto, dto, dOnly, dOnly, tOnly, tOnly,
                EmailItem.Create(""a@b.com""), EmailItem.Create(""req@b.com""), new PlainParsable { Raw = ""pp"" }, new NonParsablePayload { Raw = 99 });

            var json = JsonSerializer.Serialize(vo);
            var rt = JsonSerializer.Deserialize<ComprehensiveTypesVo>(json);
            if (!vo.Equals(rt) || vo.GetHashCode() != rt.GetHashCode())
                throw new InvalidOperationException(""ComprehensiveTypesVo JSON roundtrip failed"");

            var voNulls = ComprehensiveTypesVo.Create(
                ""hello"", 1, null, 3L, null, (short)5, null, (byte)7, null,
                9u, null, 11ul, null, (ushort)13, null, (sbyte)15, null,
                1.5f, null, 3.5, null, 5.5m, null, false, null,
                guid, null, dt, null, dto, null, dOnly, null, tOnly, null,
                null, EmailItem.Create(""req@b.com""), new PlainParsable { Raw = ""pp"" }, new NonParsablePayload { Raw = 1 });
            var jsonNulls = JsonSerializer.Serialize(voNulls);
            var rtNulls = JsonSerializer.Deserialize<ComprehensiveTypesVo>(jsonNulls);
            if (!voNulls.Equals(rtNulls) || voNulls.Equals(vo))
                throw new InvalidOperationException(""ComprehensiveTypesVo nullable JSON roundtrip failed"");

            foreach (var badJson in new[] { ""{\""Text\"":null}"", ""{\""Text\"":\""a\"",\""I32\"":null}"" })
            {
                bool threwNullJson = false;
                try { JsonSerializer.Deserialize<ComprehensiveTypesVo>(badJson); }
                catch (JsonException) { threwNullJson = true; }
                if (!threwNullJson) throw new InvalidOperationException($""Expected JsonException for {badJson}"");
            }
        }
    }
}
";
        var (asm, generated) = CompileAndLoad(source, new ValueObjectGenerator(), new StringPrimitiveGenerator());
        generated.Should().Contain("throw new global::TestNs.CustomVoException");
        generated.Should().Contain("Tags.IsDefault");
        generated.Should().Contain("Enumerable.SequenceEqual");
        generated.Should().Contain("ReadBoundedString(ref reader)");
        generated.Should().Contain("reader.GetInt32()");
        generated.Should().Contain("reader.GetInt64()");
        generated.Should().Contain("reader.GetInt16()");
        generated.Should().Contain("reader.GetByte()");
        generated.Should().Contain("reader.GetUInt32()");
        generated.Should().Contain("reader.GetUInt64()");
        generated.Should().Contain("reader.GetUInt16()");
        generated.Should().Contain("reader.GetSByte()");
        generated.Should().Contain("reader.GetSingle()");
        generated.Should().Contain("reader.GetDouble()");
        generated.Should().Contain("reader.GetDecimal()");
        generated.Should().Contain("reader.GetBoolean()");
        generated.Should().Contain("reader.GetGuid()");
        generated.Should().Contain("reader.GetDateTime()");
        generated.Should().Contain("reader.GetDateTimeOffset()");
        generated.Should().Contain("global::System.DateOnly.Parse(reader.GetString()!");
        generated.Should().Contain("global::System.TimeOnly.Parse(reader.GetString()!");
        generated.Should().Contain("writer.WriteStringValue(value.Text);");
        generated.Should().Contain("writer.WriteNumberValue(value.I32);");
        generated.Should().Contain("writer.WriteNumberValue(value.I64);");
        generated.Should().Contain("writer.WriteNumberValue(value.F32);");
        generated.Should().Contain("writer.WriteNumberValue(value.Dec);");
        generated.Should().Contain("writer.WriteBooleanValue(value.Flag);");
        generated.Should().Contain("writer.WriteStringValue(value.Id);");
        generated.Should().Contain("writer.WriteStringValue(value.Dt);");
        generated.Should().Contain("writer.WriteStringValue(value.Dto);");
        generated.Should().Contain("value.DOnly.ToString(\"O\"");
        generated.Should().Contain("value.TOnly.ToString(\"O\"");
        generated.Should().Contain("Property 'RequiredEmail' cannot be null.");
        generated.Should().Contain("if (_isInitialized != other._isInitialized) return false;");
        generated.Should().Contain("if (Tags.IsDefault != other.Tags.IsDefault) return false;");
        generated.Should().Contain("global::System.MemoryExtensions.SequenceEqual(Tags.AsSpan(), other.Tags.AsSpan())");
        generated.Should().Contain(".Default.Equals(OptionalNote, other.OptionalNote)");
        generated.Should().Contain("hc.Add(_isInitialized);");
        generated.Should().Contain("hc.Add(OptionalNote);");

        asm.GetType("TestNs.VoHarness")!.GetMethod("Run")!.Invoke(null, null);

        // Also verify default ValueObject (no CustomExceptionType) throws DomainPrimitiveValidationException
        var defaultExSource = @"
using System.Collections.Immutable;
using EricksonLopez.DomainPrimitives;

namespace DefaultVoNs
{
    [ValueObject]
    public readonly partial record struct PlainTags
    {
        public required ImmutableArray<string> Tags { get; init; }
    }

    public static class Harness
    {
        public static void Run()
        {
            bool threw = false;
            try { PlainTags.Create(default); }
            catch (DomainPrimitiveValidationException) { threw = true; }
            if (!threw) throw new System.InvalidOperationException(""Expected DomainPrimitiveValidationException"");
        }
    }
}
";
        var (defAsm, _) = CompileAndLoad(defaultExSource, new ValueObjectGenerator());
        defAsm.GetType("DefaultVoNs.Harness")!.GetMethod("Run")!.Invoke(null, null);
    }

    [Fact]
    public void NumericPrimitiveGenerator_AllBackingTypesIncludingHalfNintNuint_GeneratesAndRoundTripsAllConverters()
    {
        var source = @"
using System;
using System.Text.Json;
using EricksonLopez.DomainPrimitives;

[NumericPrimitive<int>]
public readonly partial record struct GlobalNumPrim;

namespace TestNums
{
    [NumericPrimitive<Half>] public readonly partial record struct HalfPrim;
    [NumericPrimitive<nint>] public readonly partial record struct NintPrim;
    [NumericPrimitive<nuint>] public readonly partial record struct NuintPrim;
    [NumericPrimitive<sbyte>] public readonly partial record struct SbytePrim;
    [NumericPrimitive<byte>] public readonly partial record struct BytePrim;
    [NumericPrimitive<short>] public readonly partial record struct ShortPrim;
    [NumericPrimitive<ushort>] public readonly partial record struct UshortPrim;
    [NumericPrimitive<uint>] public readonly partial record struct UintPrim;
    [NumericPrimitive<long>] public readonly partial record struct LongPrim;
    [NumericPrimitive<ulong>] public readonly partial record struct UlongPrim;
    [NumericPrimitive<float>] public readonly partial record struct FloatPrim;
    [NumericPrimitive<double>] public readonly partial record struct DoublePrim;
    [NumericPrimitive<decimal>] public readonly partial record struct DecimalPrim;

    public static class NumHarness
    {
        private static void RoundTrip<T>(T value)
        {
            var json = JsonSerializer.Serialize(value);
            var back = JsonSerializer.Deserialize<T>(json);
            if (!Equals(value, back))
                throw new InvalidOperationException($""Roundtrip mismatch for {typeof(T).Name}"");
        }

        private static void ExpectBadJson<T>()
        {
            bool threw = false;
            try { JsonSerializer.Deserialize<T>(""\""bad\""""); }
            catch (JsonException) { threw = true; }
            if (!threw) throw new InvalidOperationException($""Expected JsonException for {typeof(T).Name}"");
        }

        public static void Run()
        {
            RoundTrip(GlobalNumPrim.Create(7));
            RoundTrip(HalfPrim.Create((Half)1.5f));
            RoundTrip(NintPrim.Create((nint)42));
            RoundTrip(NuintPrim.Create((nuint)43));
            RoundTrip(SbytePrim.Create((sbyte)-12));
            RoundTrip(BytePrim.Create((byte)200));
            RoundTrip(ShortPrim.Create((short)-300));
            RoundTrip(UshortPrim.Create((ushort)60000));
            RoundTrip(UintPrim.Create(123456u));
            RoundTrip(LongPrim.Create(-9999999999L));
            RoundTrip(UlongPrim.Create(9999999999UL));
            RoundTrip(FloatPrim.Create(12.25f));
            RoundTrip(DoublePrim.Create(99.125));
            RoundTrip(DecimalPrim.Create(123.45m));

            ExpectBadJson<HalfPrim>();
            ExpectBadJson<NintPrim>();
            ExpectBadJson<NuintPrim>();
            ExpectBadJson<SbytePrim>();
            ExpectBadJson<BytePrim>();
            ExpectBadJson<ShortPrim>();
            ExpectBadJson<UshortPrim>();
            ExpectBadJson<UintPrim>();
            ExpectBadJson<LongPrim>();
            ExpectBadJson<UlongPrim>();
            ExpectBadJson<FloatPrim>();
            ExpectBadJson<DoublePrim>();

            if (HalfPrim.TryCreate((Half)float.NaN, out _, out _))
                throw new InvalidOperationException(""Half NaN must fail"");
        }
    }
}
";
        var (asm, generated) = CompileAndLoad(source, new NumericPrimitiveGenerator());
        generated.Should().Contain("HalfPrimJsonConverter");
        generated.Should().Contain("NintPrimJsonConverter");
        generated.Should().Contain("NuintPrimJsonConverter");
        generated.Should().Contain("checked((nint)rawLong)");
        generated.Should().Contain("checked((nuint)rawULong)");

        asm.GetType("TestNums.NumHarness")!.GetMethod("Run")!.Invoke(null, null);
    }

    [Fact]
    public void NumericPrimitiveGenerator_ShortcutBoundsStringBoundsAndCustomErrors_CompilesAndEnforcesAllRules()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;

[assembly: DomainPrimitivesDefaults(ExceptionType = typeof(TestNumBounds.CustomNumException))]

namespace TestNumBounds
{
    public sealed class CustomNumException : Exception
    {
        public CustomNumException(string message) : base(message) {}
    }

    [Price(Min = 1, Max = 500)] public readonly partial record struct BoundedPrice;
    [TaxRate(Min = 0.01, Max = 0.5)] public readonly partial record struct BoundedTax;
    [Discount(Min = 1, Max = 90)] public readonly partial record struct BoundedDiscount;
    [Score(Min = 1, Max = 100)] public readonly partial record struct BoundedScore;
    [Height(Min = 0.5, Max = 2.5)] public readonly partial record struct BoundedHeight;
    [Distance(Min = 1, Max = 1000)] public readonly partial record struct BoundedDistance;
    [Temperature(Min = -50, Max = 100)] public readonly partial record struct BoundedTemp;
    [Quantity(Min = 1, Max = 100)] public readonly partial record struct BoundedQuantity;
    [Weight(Min = 1, Max = 500)] public readonly partial record struct BoundedWeight;

    [NumericPrimitive<int>(Operations = NumericOperations.All)] public readonly partial record struct SignedAllOpsInt;
    [NumericPrimitive<long>(Operations = NumericOperations.All)] public readonly partial record struct SignedAllOpsLong;
    [NumericPrimitive<short>(Operations = NumericOperations.All)] public readonly partial record struct SignedAllOpsShort;
    [NumericPrimitive<sbyte>(Operations = NumericOperations.All)] public readonly partial record struct SignedAllOpsSbyte;
    [NumericPrimitive<nint>(Operations = NumericOperations.All)] public readonly partial record struct SignedAllOpsNint;
    [NumericPrimitive<byte>(Operations = NumericOperations.ScalarDivision)] public readonly partial record struct UnsignedDivByte;
    [NumericPrimitive<ushort>(Operations = NumericOperations.ScalarDivision)] public readonly partial record struct UnsignedDivUshort;
    [NumericPrimitive<uint>(Operations = NumericOperations.ScalarDivision)] public readonly partial record struct UnsignedDivUint;
    [NumericPrimitive<ulong>(Operations = NumericOperations.ScalarDivision)] public readonly partial record struct UnsignedDivUlong;
    [NumericPrimitive<nuint>(Operations = NumericOperations.ScalarDivision)] public readonly partial record struct UnsignedDivNuint;

    [NumericPrimitive<long>, PrimitiveRange(""-9223372036854775808"", ""9223372036854775807"")]
    public readonly partial record struct LongExtremeRange;

    [NumericPrimitive<long>, PrimitiveRange(""-9007199254740993"", ""9007199254740993"")]
    public readonly partial record struct Long64Range;

    [NumericPrimitive<ulong>, PrimitiveRange(""9007199254740993"", ""9007199254740999"")]
    public readonly partial record struct Ulong64Range;

    [NumericPrimitive<float>, PrimitiveRange(1.5f, 9.5f, ErrorCode = ""FLT_RNG"", ErrorMessage = ""Float out of range"")]
    public readonly partial record struct FloatCustomRange;

    [NumericPrimitive<float>, PrimitiveRange(""1.5"", ""9.5"")]
    public readonly partial record struct FloatStringRange;

    [NumericPrimitive<uint>, PrimitiveRange(""1"", ""10"")]
    public readonly partial record struct UintStringRange;

    [NumericPrimitive<decimal>, PrimitiveRange(1.0, double.MaxValue)]
    public readonly partial record struct DecimalMaxRange;

    [NumericPrimitive<double>, PrimitiveRange(double.NegativeInfinity, double.PositiveInfinity)]
    public readonly partial record struct DoubleInfRange;

    [NumericPrimitive<double>, PrimitiveRange(double.MaxValue, double.MaxValue)]
    public readonly partial record struct DoubleMaxMinRange;

    [NumericPrimitive<double>, PrimitiveRange(""1e5"", ""2e5"")]
    public readonly partial record struct DoubleSciRange;

    public static class BoundsHarness
    {
        public static void Run()
        {
            if (!BoundedPrice.TryCreate(10m, out _, out _) || BoundedPrice.TryCreate(0m, out _, out _) || BoundedPrice.TryCreate(501m, out _, out _))
                throw new InvalidOperationException(""BoundedPrice check failed"");
            if (!BoundedTax.TryCreate(0.1m, out _, out _) || BoundedTax.TryCreate(0m, out _, out _) || BoundedTax.TryCreate(0.9m, out _, out _))
                throw new InvalidOperationException(""BoundedTax check failed"");
            if (!BoundedDiscount.TryCreate(50, out _, out _) || BoundedDiscount.TryCreate(0, out _, out _) || BoundedDiscount.TryCreate(95, out _, out _))
                throw new InvalidOperationException(""BoundedDiscount check failed"");
            if (!BoundedScore.TryCreate(50, out _, out _) || BoundedScore.TryCreate(0, out _, out _) || BoundedScore.TryCreate(101, out _, out _))
                throw new InvalidOperationException(""BoundedScore check failed"");
            if (!BoundedHeight.TryCreate(1.5, out _, out _) || BoundedHeight.TryCreate(0.1, out _, out _) || BoundedHeight.TryCreate(3.0, out _, out _))
                throw new InvalidOperationException(""BoundedHeight check failed"");
            if (!BoundedDistance.TryCreate(50, out _, out _) || BoundedDistance.TryCreate(0, out _, out _) || BoundedDistance.TryCreate(2000, out _, out _))
                throw new InvalidOperationException(""BoundedDistance check failed"");
            if (!BoundedTemp.TryCreate(20.0, out _, out _) || BoundedTemp.TryCreate(-60.0, out _, out _) || BoundedTemp.TryCreate(150.0, out _, out _))
                throw new InvalidOperationException(""BoundedTemp check failed"");
            if (!BoundedQuantity.TryCreate(5, out _, out _) || BoundedQuantity.TryCreate(0, out _, out _) || BoundedQuantity.TryCreate(101, out _, out _))
                throw new InvalidOperationException(""BoundedQuantity check failed"");
            if (!BoundedWeight.TryCreate(50, out _, out _) || BoundedWeight.TryCreate(0, out _, out _) || BoundedWeight.TryCreate(501, out _, out _))
                throw new InvalidOperationException(""BoundedWeight check failed"");

            if ((-SignedAllOpsInt.Create(5)).Value != -5)
                throw new InvalidOperationException(""SignedAllOpsInt negation failed"");

            if (!LongExtremeRange.TryCreate(long.MinValue, out _, out _))
                throw new InvalidOperationException(""LongExtremeRange min failed"");
            if (Long64Range.TryCreate(-9007199254740994L, out _, out _))
                throw new InvalidOperationException(""Long64Range min check failed"");
            if (Ulong64Range.TryCreate(9007199254740992UL, out _, out _) || Ulong64Range.TryCreate(9007199254741000UL, out _, out _))
                throw new InvalidOperationException(""Ulong64Range check failed"");

            if (FloatCustomRange.TryCreate(0.5f, out _, out var fErr) || fErr.Code != ""FLT_RNG"" || fErr.Message != ""Float out of range"")
                throw new InvalidOperationException(""FloatCustomRange error check failed"");
            if (!FloatStringRange.TryCreate(5f, out _, out _) || FloatStringRange.TryCreate(0.5f, out _, out _))
                throw new InvalidOperationException(""FloatStringRange check failed"");
            if (!DoubleSciRange.TryCreate(150000.0, out _, out _) || DoubleSciRange.TryCreate(10.0, out _, out _))
                throw new InvalidOperationException(""DoubleSciRange check failed"");

            if (UintStringRange.TryCreate(0u, out _, out _) || UintStringRange.TryCreate(11u, out _, out _))
                throw new InvalidOperationException(""UintStringRange check failed"");

            if (!DecimalMaxRange.TryCreate(decimal.MaxValue, out _, out _))
                throw new InvalidOperationException(""DecimalMaxRange failed"");

            bool threwCustom = false;
            try { FloatCustomRange.Create(0.5f); }
            catch (CustomNumException) { threwCustom = true; }
            if (!threwCustom) throw new InvalidOperationException(""Expected CustomNumException"");
        }
    }
}
";
        var (asm, generated) = CompileAndLoad(source, new NumericPrimitiveGenerator());
        generated.Should().Contain("long.MinValue");
        generated.Should().Contain("double.NegativeInfinity");
        generated.Should().Contain("double.PositiveInfinity");
        generated.Should().Contain("double.MaxValue");
        generated.Should().Contain("1.5f");
        generated.Should().Contain("operator -(SignedAllOpsInt");
        generated.Should().Contain("operator -(SignedAllOpsLong");
        generated.Should().Contain("operator -(SignedAllOpsShort");
        generated.Should().Contain("operator -(SignedAllOpsSbyte");
        generated.Should().Contain("operator -(SignedAllOpsNint");
        asm.GetType("TestNumBounds.BoundsHarness")!.GetMethod("Run")!.Invoke(null, null);

        var unsignedGenSource = @"
using System;
using EricksonLopez.DomainPrimitives;
namespace TestUnsignedNeg
{
    [NumericPrimitive<byte>(Operations = NumericOperations.All)] public readonly partial record struct UnsignedAllOpsByte;
    [NumericPrimitive<ushort>(Operations = NumericOperations.All)] public readonly partial record struct UnsignedAllOpsUshort;
    [NumericPrimitive<uint>(Operations = NumericOperations.All)] public readonly partial record struct UnsignedAllOpsUint;
    [NumericPrimitive<ulong>(Operations = NumericOperations.All)] public readonly partial record struct UnsignedAllOpsUlong;
    [NumericPrimitive<nuint>(Operations = NumericOperations.All)] public readonly partial record struct UnsignedAllOpsNuint;
}";
        var unsignedRes = CSharpGeneratorDriver.Create(new NumericPrimitiveGenerator())
            .RunGenerators(CreateCompilation(unsignedGenSource))
            .GetRunResult();
        var unsignedCode = string.Join("\n", unsignedRes.GeneratedTrees.Select(t => t.ToString()));
        unsignedCode.Should().NotContain("operator -(UnsignedAllOpsByte value)");
        unsignedCode.Should().NotContain("operator -(UnsignedAllOpsUshort value)");
        unsignedCode.Should().NotContain("operator -(UnsignedAllOpsUint value)");
        unsignedCode.Should().NotContain("operator -(UnsignedAllOpsUlong value)");
        unsignedCode.Should().NotContain("operator -(UnsignedAllOpsNuint value)");
    }

    [Fact]
    public void GeneratorHelpers_GenerateJsonConverterAndPropertyName_CharAndAllTemporalTypes_CompilesAndRoundTrips()
    {
        var sb = new SourceBuilder();
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using System.Globalization;");
        sb.AppendLine("using System.Text.Json;");
        sb.AppendLine("using System.Text.Json.Serialization;");
        sb.AppendLine("using EricksonLopez.DomainPrimitives.Validation;");
        sb.AppendLine("namespace HelperJsonTest");
        sb.OpenBrace();

        var specs = new (string Name, string Backing)[]
        {
            ("CharBox", "char"),
            ("BoolBox", "bool"),
            ("GuidBox", "Guid"),
            ("DateOnlyBox", "DateOnly"),
            ("TimeOnlyBox", "TimeOnly"),
            ("DateTimeBox", "DateTime"),
            ("DateTimeOffsetBox", "DateTimeOffset"),
            ("CustomBox", "CustomOpaque")
        };

        sb.AppendLine("public readonly record struct CustomOpaque(string Tag) { public static bool TryParse(string? s, IFormatProvider? p, out CustomOpaque r) { if (s is null) { r = default; return false; } r = new(s); return true; } }");

        foreach (var (name, backing) in specs)
        {
            sb.AppendLine($"[JsonConverter(typeof({name}JsonConverter))]");
            sb.AppendLine($"public readonly record struct {name}({backing} Value)");
            sb.OpenBrace();
            sb.AppendLine("public bool IsDefault => EqualityComparer<" + backing + ">.Default.Equals(Value, default!);");
            sb.AppendLine($"public static bool TryCreate({backing} v, out {name} r, out PrimitiveError err) {{ r = new(v); err = PrimitiveError.None; return true; }}");

            if (backing == "CustomOpaque")
            {
                sb.AppendLine($"public static bool TryParse(string? s, IFormatProvider? p, out {name} r) {{ if (CustomOpaque.TryParse(s, p, out var v)) {{ r = new(v); return true; }} r = default; return false; }}");
                sb.AppendLine("public string ToString(string? format, IFormatProvider? provider) => Value.Tag;");
            }
            else if (backing is "DateTime" or "DateTimeOffset")
            {
                sb.AppendLine($"public static bool TryParse(string? s, IFormatProvider? p, out {name} r) {{ if ({backing}.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var v)) {{ r = new(v); return true; }} r = default; return false; }}");
                sb.AppendLine("public string ToString(string? format, IFormatProvider? provider) => Value.ToString(format, provider);");
            }
            else if (backing is "DateOnly" or "TimeOnly")
            {
                sb.AppendLine($"public static bool TryParse(string? s, IFormatProvider? p, out {name} r) {{ if ({backing}.TryParse(s, CultureInfo.InvariantCulture, out var v)) {{ r = new(v); return true; }} r = default; return false; }}");
                sb.AppendLine("public string ToString(string? format, IFormatProvider? provider) => Value.ToString(format, provider);");
            }
            else if (backing == "Guid")
                sb.AppendLine($"public static bool TryParse(string? s, IFormatProvider? p, out {name} r) {{ if (Guid.TryParse(s, out var v)) {{ r = new(v); return true; }} r = default; return false; }}");
            else if (backing == "bool")
                sb.AppendLine($"public static bool TryParse(string? s, IFormatProvider? p, out {name} r) {{ if (bool.TryParse(s, out var v)) {{ r = new(v); return true; }} r = default; return false; }}");
            else if (backing == "char")
                sb.AppendLine($"public static bool TryParse(string? s, IFormatProvider? p, out {name} r) {{ if (s is {{ Length: 1 }}) {{ r = new(s[0]); return true; }} r = default; return false; }}");

            sb.CloseBrace();
            GeneratorHelpers.GenerateJsonConverter(sb, name, backing);
        }

        sb.AppendLine(@"
        public static class HelperHarness
        {
            private static void CheckDict<T>(T key) where T : notnull
            {
                var d = new Dictionary<T, int> { [key] = 7 };
                var json = JsonSerializer.Serialize(d);
                var back = JsonSerializer.Deserialize<Dictionary<T, int>>(json);
                if (back is null || !back.TryGetValue(key, out var v) || v != 7)
                    throw new InvalidOperationException($""Dict roundtrip failed for {typeof(T).Name}"");
            }

            public static void Run()
            {
                CheckDict(new CharBox('Z'));
                CheckDict(new BoolBox(true));
                CheckDict(new GuidBox(Guid.Parse(""aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"")));
                CheckDict(new DateOnlyBox(new DateOnly(2026, 5, 1)));
                CheckDict(new TimeOnlyBox(new TimeOnly(14, 15, 0)));
                CheckDict(new DateTimeBox(new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc)));
                CheckDict(new DateTimeOffsetBox(new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.Zero)));

                var cJson = JsonSerializer.Serialize(new CharBox('A'));
                if (JsonSerializer.Deserialize<CharBox>(cJson).Value != 'A')
                    throw new InvalidOperationException(""Char roundtrip failed"");

                var custom = JsonSerializer.Deserialize<CustomBox>(""\""opaque-1\"""");
                if (custom.Value.Tag != ""opaque-1"")
                    throw new InvalidOperationException(""CustomOpaque fallback failed"");

                foreach (var bad in new[] { ""123"", ""\""\"""" })
                {
                    bool threw = false;
                    try { JsonSerializer.Deserialize<CharBox>(bad); } catch (JsonException) { threw = true; }
                    if (!threw) throw new InvalidOperationException(""Char bad json must throw"");
                }
            }
        }");
        sb.CloseBrace();

        var comp = CreateCompilation(sb.ToString());
        using var ms = new MemoryStream();
        var emit = comp.Emit(ms);
        emit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var asm = Assembly.Load(ms.ToArray());
        asm.GetType("HelperJsonTest.HelperHarness")!.GetMethod("Run")!.Invoke(null, null);
    }

    [Fact]
    public void StrongIdGenerator_V7NonRejectCustomValidatorAndUtf8Formatting_CompilesAndExecutes()
    {
        var source = @"
using System;
using System.Text;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

[assembly: DomainPrimitivesDefaults(ExceptionType = typeof(TestStrongIds.CustomIdEx))]

[StrongId<int>]
public readonly partial record struct GlobalStrongId;

namespace TestStrongIds
{
    public sealed class CustomIdEx : Exception
    {
        public CustomIdEx(string message) : base(message) {}
    }

    public sealed class PrefixValidator : ICustomValidator<string>
    {
        public static PrimitiveError Validate(string value)
            => value.StartsWith(""ID-"", StringComparison.Ordinal)
                ? PrimitiveError.None
                : new PrimitiveError(""PREFIX"", ""Must start with ID-"");
    }

    [StrongId<Guid>(UuidVersion = UuidVersion.V7)]
    public readonly partial record struct V7OrderId;

    [StrongId<int>(RejectEmpty = false)]
    public readonly partial record struct NonRejectIntId;

    [StrongId<string>(RejectEmpty = false)]
    public readonly partial record struct NonRejectStrId;

    [StrongId<string>, CustomValidator<PrefixValidator>]
    public readonly partial record struct ValidatedStrId;

    public static class StrongIdHarness
    {
        public static void Run()
        {
            var g = GlobalStrongId.Create(5);
            if (g.Value != 5) throw new InvalidOperationException(""GlobalStrongId failed"");

            var v7a = V7OrderId.Create();
            var v7b = V7OrderId.Create(DateTimeOffset.UtcNow);
            if (v7a.IsDefault || v7b.IsDefault) throw new InvalidOperationException(""V7 failed"");

            Span<char> cbuf = stackalloc char[64];
            if (!default(V7OrderId).TryFormat(cbuf, out int cw0) || cw0 != 0)
                throw new InvalidOperationException(""Default V7 TryFormat char failed"");
            if (!v7a.TryFormat(cbuf, out int cw1) || cw1 != 36)
                throw new InvalidOperationException(""V7 TryFormat char failed"");

            Span<byte> bbuf = stackalloc byte[64];
            if (!default(V7OrderId).TryFormat(bbuf, out int bw0) || bw0 != 0)
                throw new InvalidOperationException(""Default V7 TryFormat byte failed"");
            if (!v7a.TryFormat(bbuf, out int bw1) || bw1 != 36)
                throw new InvalidOperationException(""V7 TryFormat byte failed"");

            var parens = Encoding.UTF8.GetBytes(""("" + v7a.Value.ToString(""D"") + "")"");
            if (!V7OrderId.TryParse(parens, null, out var parsedV7) || parsedV7 != v7a)
                throw new InvalidOperationException(""V7 TryParse fallback failed"");

            if (!default(NonRejectIntId).IsDefault || NonRejectIntId.Create(0).IsDefault)
                throw new InvalidOperationException(""NonRejectIntId IsDefault failed"");
            if (!default(NonRejectStrId).IsDefault || NonRejectStrId.Create(string.Empty).IsDefault)
                throw new InvalidOperationException(""NonRejectStrId IsDefault failed"");

            var vs = ValidatedStrId.Create(""ID-123"");
            if (vs.Value != ""ID-123"") throw new InvalidOperationException(""ValidatedStrId valid failed"");
            if (ValidatedStrId.TryCreate(""BAD"", out _, out var err) || err.Code != ""PREFIX"")
                throw new InvalidOperationException(""ValidatedStrId invalid failed"");

            bool threwSurrogate = false;
            try { ValidatedStrId.Create(""\uD800""); }
            catch (CustomIdEx) { threwSurrogate = true; }
            if (!threwSurrogate) throw new InvalidOperationException(""Expected CustomIdEx on invalid surrogate"");
        }
    }
}
";
        var (asm, generated) = CompileAndLoad(source, new StrongIdGenerator());
        generated.Should().Contain("#if NET9_0_OR_GREATER");
        generated.Should().Contain("#else");
        generated.Should().Contain("return Create(global::System.DateTimeOffset.UtcNow);");
        generated.Should().Contain("long unixMs = timestamp.ToUnixTimeMilliseconds();");
        generated.Should().Contain("if ((ulong)unixMs > 0x0000_FFFF_FFFF_FFFFUL)");
        generated.Should().Contain("RandomNumberGenerator.Fill");
        generated.Should().Contain("ArgumentOutOfRangeException");
        generated.Should().Contain("global::System.Span<byte> bytes = stackalloc byte[16];");
        generated.Should().Contain("int a = (int)(unixMs >> 16);");
        generated.Should().Contain("short b = (short)unixMs;");
        generated.Should().Contain("short c = (short)(((bytes[6] & 0x0F) | 0x70) << 8 | bytes[7]);");
        generated.Should().Contain("byte d = (byte)((bytes[8] & 0x3F) | 0x80);");
        generated.Should().Contain("return Create(new global::System.Guid(a, b, c, d, bytes[9]");
        generated.Should().Contain("validationError = global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        generated.Should().Contain("if (utf8.Length >= 32 && utf8.Length <= 68)");
        generated.Should().Contain("global::System.MemoryExtensions.AsSpan(str).TryCopyTo(destination)");

        asm.GetType("TestStrongIds.StrongIdHarness")!.GetMethod("Run")!.Invoke(null, null);
    }

    [Theory]
    [InlineData("System.String", "reader.TokenType != global::System.Text.Json.JsonTokenType.String", "writer.WriteStringValue(value.Value);", "writer.WritePropertyName(value.Value);")]
    [InlineData("System.Int32", "reader.TryGetInt32(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Int64", "reader.TryGetInt64(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Int16", "reader.TryGetInt16(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.UInt16", "reader.TryGetUInt16(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Byte", "reader.TryGetByte(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.SByte", "reader.TryGetSByte(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.UInt32", "reader.TryGetUInt32(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.UInt64", "reader.TryGetUInt64(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Single", "reader.TryGetSingle(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Double", "reader.TryGetDouble(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Decimal", "reader.TryGetDecimal(out var value)", "writer.WriteNumberValue(value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Half", "reader.TryGetSingle(out var rawFloat)", "writer.WriteNumberValue((float)value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.IntPtr", "reader.TryGetInt64(out var rawLong)", "writer.WriteNumberValue((long)value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.UIntPtr", "reader.TryGetUInt64(out var rawULong)", "writer.WriteNumberValue((ulong)value.Value);", "writer.WritePropertyName(value.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture));")]
    [InlineData("System.Boolean", "var value = reader.GetBoolean();", "writer.WriteBooleanValue(value.Value);", "writer.WritePropertyName(value.Value ? \"true\" : \"false\");")]
    [InlineData("System.Char", "var charStr = reader.GetString();", "writer.WriteStringValue(value.Value.ToString());", "writer.WritePropertyName(value.Value.ToString());")]
    [InlineData("System.Guid", "reader.TryGetGuid(out var value)", "writer.WriteStringValue(value.Value);", "writer.WritePropertyName(value.Value.ToString(\"D\"));")]
    [InlineData("System.DateOnly", "global::System.DateOnly.TryParse", "value.Value.ToString(\"O\"", "value.ToString(\"O\"")]
    [InlineData("System.TimeOnly", "global::System.TimeOnly.TryParse", "value.Value.ToString(\"O\"", "value.ToString(\"O\"")]
    [InlineData("System.DateTime", "reader.TryGetDateTime(out var value)", "writer.WriteStringValue(value.Value);", "value.ToString(\"O\"")]
    [InlineData("System.DateTimeOffset", "reader.TryGetDateTimeOffset(out var value)", "writer.WriteStringValue(value.Value);", "value.ToString(\"O\"")]
    public void GeneratorHelpers_GenerateJsonConverter_SystemTypeNames_EmitsExpectedBranches(
        string systemTypeName, string expectedRead, string expectedWrite, string expectedPropName)
    {
        var sb = new SourceBuilder();
        GeneratorHelpers.GenerateJsonConverter(sb, "TestPrim", systemTypeName);
        var code = sb.ToString();

        code.Should().Contain(expectedRead);
        code.Should().Contain(expectedWrite);
        code.Should().Contain(expectedPropName);
    }

    [Fact]
    public void StringPrimitiveGenerator_CustomErrorsTrimBoundsAndUnicode_CompilesAndExecutes()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;

[assembly: DomainPrimitivesDefaults(ExceptionType = typeof(TestStrPrim.CustomStrEx))]

namespace TestStrPrim
{
    public sealed class CustomStrEx : Exception
    {
        public CustomStrEx(string message) : base(message) {}
    }

    [StringPrimitive, TrimStart, TrimEnd, NotEmpty(ErrorCode = ""NE1"", ErrorMessage = ""NE msg""), MinLength(2, ErrorCode = ""MIN1"", ErrorMessage = ""MIN msg""), MaxLength(5, ErrorCode = ""MAX1"", ErrorMessage = ""MAX msg"")]
    public readonly partial record struct TrimmedBoundedStr;

    [StringPrimitive, Length(2, 5, ErrorCode = ""LEN1"", ErrorMessage = ""LEN msg"")]
    public readonly partial record struct RangeLenStr;

    [StringPrimitive, ExactLength(3, ErrorCode = ""EX1"", ErrorMessage = ""EX msg""), Regex(""^[A-Z]+$"", ErrorCode = ""RX1"", ErrorMessage = ""RX msg"")]
    public readonly partial record struct ExactRxStr;

    [StringPrimitive, MaxLength(5000)]
    public readonly partial record struct LargeMaxStr;

    [StringPrimitive, ExactLength(5000)]
    public readonly partial record struct LargeExactStr;

    public static class StrHarness
    {
        public static void Run()
        {
            var t = TrimmedBoundedStr.Create(""  ab  "");
            if (t.Value != ""ab"") throw new InvalidOperationException(""TrimStart/TrimEnd failed"");

            if (TrimmedBoundedStr.TryCreate(""   "", out _, out var eNe) || eNe.Code != ""NE1"" || eNe.Message != ""NE msg"")
                throw new InvalidOperationException(""NotEmpty custom error failed"");
            if (TrimmedBoundedStr.TryCreate(""a"", out _, out var eMin) || eMin.Code != ""MIN1"" || eMin.Message != ""MIN msg"")
                throw new InvalidOperationException(""MinLength custom error failed"");
            if (TrimmedBoundedStr.TryCreate(""abcdef"", out _, out var eMax) || eMax.Code != ""MAX1"" || eMax.Message != ""MAX msg"")
                throw new InvalidOperationException(""MaxLength custom error failed"");

            if (RangeLenStr.TryCreate(""a"", out _, out var eL1) || eL1.Code != ""LEN1"" || eL1.Message != ""LEN msg"")
                throw new InvalidOperationException(""Length min custom error failed"");
            if (RangeLenStr.TryCreate(""abcdef"", out _, out var eL2) || eL2.Code != ""LEN1"" || eL2.Message != ""LEN msg"")
                throw new InvalidOperationException(""Length max custom error failed"");

            if (ExactRxStr.TryCreate(""AB"", out _, out var eEx) || eEx.Code != ""EX1"" || eEx.Message != ""EX msg"")
                throw new InvalidOperationException(""ExactLength custom error failed"");
            if (ExactRxStr.TryCreate(""ab1"", out _, out var eRx) || eRx.Code != ""RX1"" || eRx.Message != ""RX msg"")
                throw new InvalidOperationException(""Regex custom error failed"");

            if (LargeMaxStr.TryCreate(new string('a', 5001), out _, out _))
                throw new InvalidOperationException(""LargeMaxStr overflow must fail"");
            if (!LargeExactStr.TryCreate(new string('a', 5000), out _, out _))
                throw new InvalidOperationException(""LargeExactStr exact must pass"");

            if (TrimmedBoundedStr.TryCreate(""\uD800"", out _, out var eUni) || eUni.Code != ""INVALID_UNICODE"")
                throw new InvalidOperationException(""INVALID_UNICODE failed"");

            bool threwCustom = false;
            try { TrimmedBoundedStr.Create(""\uD800""); }
            catch (CustomStrEx) { threwCustom = true; }
            if (!threwCustom) throw new InvalidOperationException(""Expected CustomStrEx on unpaired surrogate"");
        }
    }
}
";
        var (asm, _) = CompileAndLoad(source, new StringPrimitiveGenerator());
        asm.GetType("TestStrPrim.StrHarness")!.GetMethod("Run")!.Invoke(null, null);
    }

    [Fact]
    public void DatePrimitiveGenerator_FiscalWeekBusinessTimeProviderAndCustomException_CompilesAndExecutes()
    {
        var source = @"
using System;
using System.Globalization;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;

[assembly: DomainPrimitivesDefaults(ExceptionType = typeof(TestDates.CustomDateEx))]

[DatePrimitive]
public readonly partial record struct GlobalDatePrim;

namespace TestDates
{
    public sealed class CustomDateEx : Exception
    {
        public CustomDateEx(string message) : base(message) {}
    }

    public sealed class WeekdayOddDayValidator : ICustomValidator<DateOnly>
    {
        public static PrimitiveError Validate(DateOnly value)
            => value.Day % 2 == 1 ? PrimitiveError.None : new PrimitiveError(""EVEN_DAY"", ""Must be odd day"");
    }

    [FiscalYear(MinYear = 2010)] public readonly partial record struct MyFiscalYear;
    [Week(IsoWeekNumbering = true)] public readonly partial record struct MyIsoWeek;
    [BusinessDate(AllowWeekends = false), CustomValidator<WeekdayOddDayValidator>] public readonly partial record struct MyBizDate;
    [DatePrimitive(Kind = DatePrimitiveKind.DateTime, PastOnly = true)] public readonly partial record struct UtcDateTimePrim;
    [DatePrimitive(Kind = DatePrimitiveKind.DateTimeOffset, FutureOnly = true)] public readonly partial record struct UtcOffsetPrim;

    public static class DateHarness
    {
        public static void Run()
        {
            var g = GlobalDatePrim.Create(new DateOnly(2026, 1, 1));
            if (g.Value.Year != 2026) throw new InvalidOperationException(""GlobalDatePrim failed"");

            if (MyFiscalYear.TryCreate(new DateOnly(2005, 1, 1), out _, out _))
                throw new InvalidOperationException(""MinYear must fail"");

            bool threwCustom = false;
            try { MyFiscalYear.Create(new DateOnly(2005, 1, 1)); }
            catch (CustomDateEx) { threwCustom = true; }
            if (!threwCustom) throw new InvalidOperationException(""Expected CustomDateEx"");

            if (MyBizDate.TryCreate(new DateOnly(2026, 6, 6), out _, out var wkErr) || wkErr.Code != ""BUSINESS_DATE"")
                throw new InvalidOperationException(""Saturday must fail"");
            if (MyBizDate.TryCreate(new DateOnly(2026, 6, 2), out _, out var oddErr) || oddErr.Code != ""EVEN_DAY"")
                throw new InvalidOperationException(""CustomValidator must fail"");

            bool threwReconst = false;
            try { MyBizDate.Reconstitute(new DateOnly(2026, 6, 6)); }
            catch (CustomDateEx) { threwReconst = true; }
            if (!threwReconst) throw new InvalidOperationException(""Reconstitute expected CustomDateEx"");

            var unspec = UtcDateTimePrim.Create(new DateTime(2020, 6, 1, 8, 0, 0, DateTimeKind.Unspecified), TimeProvider.System);
            if (unspec.Value.Kind != DateTimeKind.Utc)
                throw new InvalidOperationException(""DateTime normalization to Utc failed"");

            var parsed = UtcDateTimePrim.Parse(""2020-06-01T08:00:00Z"", CultureInfo.InvariantCulture);
            if (parsed.Value.Kind != DateTimeKind.Utc)
                throw new InvalidOperationException(""DateTime TryParse AdjustToUniversal failed"");

            var futureDto = UtcOffsetPrim.Create(DateTimeOffset.UtcNow.AddDays(5), TimeProvider.System);
            var w = MyIsoWeek.Create(new DateOnly(2026, 1, 5));
            if (futureDto.Value == default || w.Value.Year != 2026)
                throw new InvalidOperationException(""TimeProvider/Week failed"");
        }
    }
}
";
        var (asm, _) = CompileAndLoad(source, new DatePrimitiveGenerator());
        asm.GetType("TestDates.DateHarness")!.GetMethod("Run")!.Invoke(null, null);
    }

    [Fact]
    public void SmartEnumGenerator_AccessibilitiesAndComputedStaticProperty_GeneratesExpectedCode()
    {
        var source = @"
using System;
using EricksonLopez.DomainPrimitives;

namespace TestEnums
{
    public sealed class RefKey : IEquatable<RefKey>, IComparable<RefKey>
    {
        public int Code { get; init; }
        public bool Equals(RefKey? other) => other is not null && Code == other.Code;
        public override bool Equals(object? obj) => Equals(obj as RefKey);
        public override int GetHashCode() => Code;
        public int CompareTo(RefKey? other) => other is null ? 1 : Code.CompareTo(other.Code);
    }

    [SmartEnum<int>]
    internal readonly partial record struct InternalEnum
    {
        public static readonly InternalEnum First = new(1);
        public static InternalEnum Computed => First;
    }

    [SmartEnum<string>]
    public readonly partial record struct StrEnum
    {
        public static readonly StrEnum Alpha = new(""a"", ""Alpha"");
    }

    [SmartEnum<RefKey>]
    public readonly partial record struct RefKeyEnum
    {
        public static readonly RefKeyEnum One = new(new RefKey { Code = 1 }, ""One"");
    }

    public partial class Host
    {
        [SmartEnum<int>]
        private readonly partial record struct PrivateEnum { public static readonly PrivateEnum A = new(1); }

        [SmartEnum<int>]
        protected readonly partial record struct ProtectedEnum { public static readonly ProtectedEnum A = new(1); }

        [SmartEnum<int>]
        protected internal readonly partial record struct ProtectedInternalEnum { public static readonly ProtectedInternalEnum A = new(1); }

        [SmartEnum<int>]
        private protected readonly partial record struct PrivateProtectedEnum { public static readonly PrivateProtectedEnum A = new(1); }
    }
}
";
        var compilation = CreateCompilation(source);
        var generator = new SmartEnumGenerator();
        var result = CSharpGeneratorDriver.Create(generator).RunGenerators(compilation).GetRunResult();
        var generated = string.Join("\n", result.GeneratedTrees.Select(t => t.ToString()));

        generated.Should().Contain("internal readonly partial record struct InternalEnum");
        generated.Should().Contain("private readonly partial record struct PrivateEnum");
        generated.Should().Contain("protected readonly partial record struct ProtectedEnum");
        generated.Should().Contain("protected internal readonly partial record struct ProtectedInternalEnum");
        generated.Should().Contain("private protected readonly partial record struct PrivateProtectedEnum");
        generated.Should().Contain("if (value is null || value.Length > 4096)");
        generated.Should().Contain("if (value is null)");
        generated.Should().NotContain("case Computed:");
    }
}
