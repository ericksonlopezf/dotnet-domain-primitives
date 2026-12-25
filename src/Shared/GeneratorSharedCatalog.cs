// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

namespace EricksonLopez.DomainPrimitives.Internal;

internal static class GeneratorSharedCatalog
{
    private static readonly Dictionary<string, ShortcutMetadata> ByAttributeOrName = BuildCatalog();

    private static Dictionary<string, ShortcutMetadata> BuildCatalog()
    {
        var list = new[]
        {
            // 15 String shortcuts
            new ShortcutMetadata("Email", "EmailAttribute", "String", "string", minLength: 3, maxLength: 254, forcesLowerCase: true,
                pattern: @"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$"),
            new ShortcutMetadata("Phone", "PhoneAttribute", "String", "string", minLength: 3, maxLength: 16,
                pattern: @"^\+[1-9][0-9]{1,14}$"),
            new ShortcutMetadata("Url", "UrlAttribute", "String", "string", minLength: 1, maxLength: 2048),
            new ShortcutMetadata("Slug", "SlugAttribute", "String", "string", minLength: 1, maxLength: 200, forcesLowerCase: true,
                pattern: @"^[a-z0-9]+(?:-[a-z0-9]+)*$"),
            new ShortcutMetadata("CountryCode", "CountryCodeAttribute", "String", "string", minLength: 2, maxLength: 2, exactLength: 2, forcesUpperCase: true,
                pattern: @"^[A-Z]{2}$"),
            new ShortcutMetadata("LanguageCode", "LanguageCodeAttribute", "String", "string", minLength: 2, maxLength: 35, forcesLowerCase: true,
                pattern: @"^[a-z]{2,3}(?:-[a-zA-Z0-9]{2,8})*$"),
            new ShortcutMetadata("CurrencyCode", "CurrencyCodeAttribute", "String", "string", minLength: 3, maxLength: 3, exactLength: 3, forcesUpperCase: true,
                pattern: @"^[A-Z]{3}$"),
            new ShortcutMetadata("Username", "UsernameAttribute", "String", "string", minLength: 3, maxLength: 50,
                pattern: @"^[a-zA-Z0-9_.-]+$"),
            new ShortcutMetadata("PasswordHash", "PasswordHashAttribute", "String", "string", minLength: 20, maxLength: 512),
            new ShortcutMetadata("HexColor", "HexColorAttribute", "String", "string", minLength: 4, maxLength: 9,
                pattern: @"^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$"),
            new ShortcutMetadata("IPAddress", "IPAddressAttribute", "String", "string", minLength: 2, maxLength: 45),
            new ShortcutMetadata("MacAddress", "MacAddressAttribute", "String", "string", minLength: 17, maxLength: 17, exactLength: 17, forcesUpperCase: true,
                pattern: @"^(?:[0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$|^(?:[0-9A-Fa-f]{2}-){5}[0-9A-Fa-f]{2}$"),
            new ShortcutMetadata("IBAN", "IBANAttribute", "String", "string", minLength: 15, maxLength: 34, forcesUpperCase: true,
                pattern: @"^[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}$"),
            new ShortcutMetadata("ISBN", "ISBNAttribute", "String", "string", minLength: 10, maxLength: 17, forcesUpperCase: true),
            new ShortcutMetadata("VIN", "VINAttribute", "String", "string", minLength: 17, maxLength: 17, exactLength: 17, forcesUpperCase: true,
                pattern: @"^[A-HJ-NPR-Z0-9]{17}$"),

            // 15 Numeric shortcuts
            new ShortcutMetadata("Money", "MoneyAttribute", "Numeric", "decimal", rangeMin: 0, precision: 18, scale: 4),
            new ShortcutMetadata("Percentage", "PercentageAttribute", "Numeric", "decimal", rangeMin: 0, rangeMax: 100, precision: 7, scale: 4),
            new ShortcutMetadata("Latitude", "LatitudeAttribute", "Numeric", "double", rangeMin: -90, rangeMax: 90),
            new ShortcutMetadata("Longitude", "LongitudeAttribute", "Numeric", "double", rangeMin: -180, rangeMax: 180),
            new ShortcutMetadata("Age", "AgeAttribute", "Numeric", "int", rangeMin: 0, rangeMax: 150),
            new ShortcutMetadata("Weight", "WeightAttribute", "Numeric", "decimal", rangeMin: 0, precision: 12, scale: 4),
            new ShortcutMetadata("Height", "HeightAttribute", "Numeric", "decimal", rangeMin: 0, precision: 10, scale: 4),
            new ShortcutMetadata("Distance", "DistanceAttribute", "Numeric", "decimal", rangeMin: 0, precision: 14, scale: 4),
            new ShortcutMetadata("Temperature", "TemperatureAttribute", "Numeric", "decimal", rangeMin: -273.15, precision: 10, scale: 4),
            new ShortcutMetadata("Score", "ScoreAttribute", "Numeric", "int", rangeMin: 0, rangeMax: 100),
            new ShortcutMetadata("Quantity", "QuantityAttribute", "Numeric", "int", rangeMin: 0),
            new ShortcutMetadata("Price", "PriceAttribute", "Numeric", "decimal", rangeMin: 0, precision: 18, scale: 4),
            new ShortcutMetadata("TaxRate", "TaxRateAttribute", "Numeric", "decimal", rangeMin: 0, rangeMax: 100, precision: 7, scale: 4),
            new ShortcutMetadata("Discount", "DiscountAttribute", "Numeric", "decimal", rangeMin: 0, rangeMax: 100, precision: 7, scale: 4),
            new ShortcutMetadata("Rating", "RatingAttribute", "Numeric", "decimal", rangeMin: 0, rangeMax: 5, precision: 4, scale: 2),

            // 9 Date shortcuts
            new ShortcutMetadata("BirthDate", "BirthDateAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("ExpirationDate", "ExpirationDateAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("BusinessDate", "BusinessDateAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("FiscalYear", "FiscalYearAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("Month", "MonthAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("Quarter", "QuarterAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("Week", "WeekAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("DateRange", "DateRangeAttribute", "Date", "global::System.DateOnly"),
            new ShortcutMetadata("TimeRange", "TimeRangeAttribute", "Date", "global::System.TimeOnly"),
        };

        var dict = new Dictionary<string, ShortcutMetadata>(StringComparer.Ordinal);
        foreach (var item in list)
        {
            dict[item.ShortcutName] = item;
            dict[item.AttributeName] = item;
        }
        return dict;
    }

    public static bool TryGetShortcutMetadata(string? nameOrAttributeName, out ShortcutMetadata metadata)
    {
        if (!string.IsNullOrEmpty(nameOrAttributeName) && ByAttributeOrName.TryGetValue(nameOrAttributeName!, out metadata))
            return true;

        metadata = default;
        return false;
    }

    public static string ResolveDatePrimitiveKindBackingType(int kindOrdinal) => kindOrdinal switch
    {
        1 => "global::System.DateTime",
        2 => "global::System.DateTimeOffset",
        3 => "global::System.TimeOnly",
        _ => "global::System.DateOnly"
    };

    public static bool IsEricksonLopezDomainPrimitiveNamespace(INamespaceSymbol? ns)
    {
        if (ns is null || ns.IsGlobalNamespace) return false;
        var display = ns.ToDisplayString();
        return display == "EricksonLopez.DomainPrimitives" ||
               display.StartsWith("EricksonLopez.DomainPrimitives.", StringComparison.Ordinal);
    }

    public static ImmutableArray<string> ExtractContainingTypeDeclarations(INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.ContainingType is null)
            return ImmutableArray<string>.Empty;

        var list = new List<string>();
        var current = typeSymbol.ContainingType;
        while (current is not null)
        {
            string keyword = current.TypeKind == TypeKind.Struct
                ? (current.IsRecord ? "record struct" : "struct")
                : current.TypeKind == TypeKind.Interface
                    ? "interface"
                    : (current.IsRecord ? "record class" : "class");

            string nameAndTypeParams = current.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            list.Insert(0, $"{keyword} {nameAndTypeParams}");
            current = current.ContainingType;
        }

        return list.ToImmutableArray();
    }

    public static string FormatContainingDeclarationLine(string containingEntry)
    {
        if (containingEntry.StartsWith("partial ", StringComparison.Ordinal))
            return containingEntry;
        if (containingEntry.StartsWith("record struct ", StringComparison.Ordinal) ||
            containingEntry.StartsWith("record class ", StringComparison.Ordinal) ||
            containingEntry.StartsWith("record ", StringComparison.Ordinal) ||
            containingEntry.StartsWith("struct ", StringComparison.Ordinal) ||
            containingEntry.StartsWith("class ", StringComparison.Ordinal) ||
            containingEntry.StartsWith("interface ", StringComparison.Ordinal))
        {
            return $"partial {containingEntry}";
        }
        return $"partial class {containingEntry}";
    }

    public static string BuildHintName(string? @namespace, IReadOnlyList<string>? containingDecls, string typeName, string suffix = ".g.cs")
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(@namespace) && @namespace != "<global namespace>")
        {
            SanitizeIdentifierInto(sb, @namespace!);
            sb.Append('_');
        }

        if (containingDecls is not null && containingDecls.Count > 0)
        {
            for (int i = 0; i < containingDecls.Count; i++)
            {
                var entry = StripDeclarationKeyword(containingDecls[i]);
                SanitizeIdentifierInto(sb, entry);
                sb.Append('_');
            }
        }

        SanitizeIdentifierInto(sb, typeName);
        sb.Append(suffix);
        return sb.ToString();
    }

    private static string StripDeclarationKeyword(string entry)
    {
        string[] prefixes = ["partial record struct ", "partial record class ", "partial record ", "partial struct ", "partial class ", "partial interface ", "record struct ", "record class ", "record ", "struct ", "class ", "interface "];
        foreach (var p in prefixes)
        {
            if (entry.StartsWith(p, StringComparison.Ordinal))
                return entry.Substring(p.Length);
        }
        return entry;
    }

    private static void SanitizeIdentifierInto(StringBuilder sb, string text)
    {
        foreach (char c in text)
        {
            if (char.IsLetterOrDigit(c) || c == '_')
                sb.Append(c);
            else if (c is '.' or '<' or '>' or ',' or '+')
                sb.Append('_');
        }
    }
}
