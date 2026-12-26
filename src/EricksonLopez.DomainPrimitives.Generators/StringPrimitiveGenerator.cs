// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using EricksonLopez.DomainPrimitives.Generators.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EricksonLopez.DomainPrimitives.Generators;

/// <summary>
/// Incremental source generator for [StringPrimitive] and string domain shortcut attributes.
/// Generates a complete readonly partial record struct with composable normalization
/// and validation pipelines.
/// </summary>
[Generator(LanguageNames.CSharp)]
internal sealed class StringPrimitiveGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var provider = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, ct) =>
                    EricksonLopez.DomainPrimitives.Generators.Shared.GeneratorShared.IsReadonlyRecordStruct(node, ct) &&
                    ((RecordDeclarationSyntax)node).AttributeLists.Count > 0,
                transform: static (ctx, ct) =>
                    ExtractTypeInfo(ctx.SemanticModel, (RecordDeclarationSyntax)ctx.Node, ct))
            .Where(static info => info is not null)
            .Select(static (info, _) => info!);

        context.RegisterSourceOutput(provider, static (spc, info) =>
        {
            var source = GenerateStringPrimitive(info);
            var hintName = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.BuildHintName(info.Namespace, info.ContainingTypes.Values, info.TypeName);
            spc.AddSource(hintName, source);
        });
    }




    internal static StringPrimitiveTypeInfo? ExtractTypeInfo(
        SemanticModel semanticModel,
        RecordDeclarationSyntax recordSyntax,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var typeSymbol = (INamedTypeSymbol)semanticModel.GetDeclaredSymbol(recordSyntax, ct)!;
        var attributes = typeSymbol.GetAttributes();

        // Determine if this is a [StringPrimitive] or a domain shortcut
        string? domainShortcut = null;
        bool hasStringPrimitive = false;

        foreach (var attr in attributes)
        {
            var ns = attr.AttributeClass?.ContainingNamespace?.ToDisplayString();
            if (ns is null || !ns.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal))
                continue;

            var attrName = attr.AttributeClass!.Name;
            if (attrName == "StringPrimitiveAttribute") hasStringPrimitive = true;
            else if (attrName == "EmailAttribute") domainShortcut = "Email";
            else if (attrName == "PhoneAttribute") domainShortcut = "Phone";
            else if (attrName == "UrlAttribute") domainShortcut = "Url";
            else if (attrName == "SlugAttribute") domainShortcut = "Slug";
            else if (attrName == "CountryCodeAttribute") domainShortcut = "CountryCode";
            else if (attrName == "LanguageCodeAttribute") domainShortcut = "LanguageCode";
            else if (attrName == "CurrencyCodeAttribute") domainShortcut = "CurrencyCode";
            else if (attrName == "UsernameAttribute") domainShortcut = "Username";
            else if (attrName == "PasswordHashAttribute") domainShortcut = "PasswordHash";
            else if (attrName == "HexColorAttribute") domainShortcut = "HexColor";
            else if (attrName == "IPAddressAttribute") domainShortcut = "IPAddress";
            else if (attrName == "MacAddressAttribute") domainShortcut = "MacAddress";
            else if (attrName == "IBANAttribute") domainShortcut = "IBAN";
            else if (attrName == "ISBNAttribute") domainShortcut = "ISBN";
            else if (attrName == "VINAttribute") domainShortcut = "VIN";
        }

        if (!hasStringPrimitive && domainShortcut is null)
            return null;

        // Read explicit normalization/validation attributes
        bool trim = false, trimStart = false, trimEnd = false;
        bool lowerCase = false, upperCase = false, normalizeWhitespace = false;
        int? minLength = null, maxLength = null, exactLength = null;
        bool notEmpty = false;
        bool hasCustomValidator = false;
        var customValidators = ImmutableArray.CreateBuilder<string>();
        var normalizers = ImmutableArray.CreateBuilder<string>();
        var regexPatterns = ImmutableArray.CreateBuilder<RegexInfo>();

        string? notEmptyErrorCode = null;
        string? notEmptyErrorMessage = null;
        string? minLengthErrorCode = null;
        string? minLengthErrorMessage = null;
        string? maxLengthErrorCode = null;
        string? maxLengthErrorMessage = null;
        string? exactLengthErrorCode = null;
        string? exactLengthErrorMessage = null;

        foreach (var attr in attributes)
        {
            var attrNs = attr.AttributeClass?.ContainingNamespace?.ToDisplayString();
            if (attrNs is null || !attrNs.StartsWith("EricksonLopez.DomainPrimitives", StringComparison.Ordinal))
                continue;

            // Check for CustomValidatorAttribute<T> (in EricksonLopez.DomainPrimitives.Validation)
            if (attr.AttributeClass is { IsGenericType: true } customAc &&
                customAc.OriginalDefinition.Name == "CustomValidatorAttribute")
            {
                hasCustomValidator = true;
                if (customAc.TypeArguments.Length > 0)
                {
                    customValidators.Add(customAc.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                }
            }

            // Check for NormalizeAttribute<T> (in EricksonLopez.DomainPrimitives.Normalization)
            if (attr.AttributeClass is { IsGenericType: true } normAc &&
                normAc.OriginalDefinition.Name == "NormalizeAttribute")
            {
                if (normAc.TypeArguments.Length > 0)
                {
                    normalizers.Add(normAc.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                }
            }

            var attrName = attr.AttributeClass!.Name;
            switch (attrName)
            {
                case "TrimAttribute": trim = true; break;
                case "TrimStartAttribute": trimStart = true; break;
                case "TrimEndAttribute": trimEnd = true; break;
                case "LowerCaseAttribute": lowerCase = true; break;
                case "UpperCaseAttribute": upperCase = true; break;
                case "NormalizeWhitespaceAttribute": normalizeWhitespace = true; break;
                case "NotEmptyAttribute":
                    notEmpty = true;
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "ErrorCode" && named.Value.Value is string neCode) notEmptyErrorCode = neCode;
                        else if (named.Key == "ErrorMessage" && named.Value.Value is string neMsg) notEmptyErrorMessage = neMsg;
                    }
                    break;
                case "MinLengthAttribute":
                    if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int min)
                        minLength = min;
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "ErrorCode" && named.Value.Value is string minCode) minLengthErrorCode = minCode;
                        else if (named.Key == "ErrorMessage" && named.Value.Value is string minMsg) minLengthErrorMessage = minMsg;
                    }
                    break;
                case "MaxLengthAttribute":
                    if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int max)
                        maxLength = max;
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "ErrorCode" && named.Value.Value is string maxCode) maxLengthErrorCode = maxCode;
                        else if (named.Key == "ErrorMessage" && named.Value.Value is string maxMsg) maxLengthErrorMessage = maxMsg;
                    }
                    break;
                case "LengthAttribute":
                    if (attr.ConstructorArguments.Length >= 2)
                    {
                        if (attr.ConstructorArguments[0].Value is int lenMin)
                            minLength = lenMin;
                        if (attr.ConstructorArguments[1].Value is int lenMax)
                            maxLength = lenMax;
                    }
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "ErrorCode" && named.Value.Value is string lenCode)
                        {
                            minLengthErrorCode ??= lenCode;
                            maxLengthErrorCode ??= lenCode;
                        }
                        else if (named.Key == "ErrorMessage" && named.Value.Value is string lenMsg)
                        {
                            minLengthErrorMessage ??= lenMsg;
                            maxLengthErrorMessage ??= lenMsg;
                        }
                    }
                    break;
                case "ExactLengthAttribute":
                    if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is int exact)
                        exactLength = exact;
                    foreach (var named in attr.NamedArguments)
                    {
                        if (named.Key == "ErrorCode" && named.Value.Value is string exCode) exactLengthErrorCode = exCode;
                        else if (named.Key == "ErrorMessage" && named.Value.Value is string exMsg) exactLengthErrorMessage = exMsg;
                    }
                    break;
                case "RegexAttribute":
                    if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is string pattern)
                    {
                        string? errorMessage = null;
                        string? errorCode = null;
                        if (attr.ConstructorArguments.Length > 1 && attr.ConstructorArguments[1].Value is string ctorMsg)
                            errorMessage = ctorMsg;
                        foreach (var named in attr.NamedArguments)
                        {
                            if (named.Key == "ErrorMessage" && named.Value.Value is string msg)
                                errorMessage = msg;
                            else if (named.Key == "ErrorCode" && named.Value.Value is string rxCode)
                                errorCode = rxCode;
                        }
                        regexPatterns.Add(new RegexInfo(pattern, errorMessage, errorCode));
                    }
                    break;
            }
        }

        var allowedSchemes = ImmutableArray.CreateBuilder<string>();

        // Apply domain shortcut defaults (merge with explicit attributes)
        ApplyDomainShortcutDefaults(domainShortcut, attributes,
            ref trim, ref lowerCase, ref upperCase, ref normalizeWhitespace,
            ref notEmpty, ref minLength, ref maxLength, regexPatterns, allowedSchemes);

        // Apply assembly-level defaults if not explicitly configured (adr-033, adr-034)
        var defaults = GeneratorHelpers.ExtractAssemblyDefaults(semanticModel.Compilation);
        if (!trim && defaults.Trim) trim = true;
        if (!notEmpty && defaults.NotEmpty) notEmpty = true;
        if (maxLength is null && exactLength is null && defaults.MaxLength.HasValue) maxLength = defaults.MaxLength.Value;

        // Extract containing types for nested type support
        var containingList = EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.ExtractContainingTypeDeclarations(typeSymbol);

        return new StringPrimitiveTypeInfo(
            Namespace: typeSymbol.ContainingNamespace.IsGlobalNamespace ? string.Empty : typeSymbol.ContainingNamespace.ToDisplayString(),
            TypeName: typeSymbol.Name,
            Accessibility: typeSymbol.DeclaredAccessibility switch
            {
                Accessibility.Internal => "internal",
                Accessibility.Private => "private",
                Accessibility.ProtectedOrInternal => "protected internal",
                _ => "public"
            },
            ContainingTypes: new EquatableArray<string>(containingList),
            Trim: trim,
            TrimStart: trimStart,
            TrimEnd: trimEnd,
            LowerCase: lowerCase,
            UpperCase: upperCase,
            NormalizeWhitespace: normalizeWhitespace,
            MinLength: exactLength.HasValue ? exactLength : minLength,
            MaxLength: exactLength.HasValue ? exactLength : maxLength,
            ExactLength: exactLength,
            NotEmpty: notEmpty,
            RegexPatterns: new EquatableArray<RegexInfo>(regexPatterns.ToImmutableArray()),
            DomainShortcut: domainShortcut,
            HasCustomValidator: hasCustomValidator,
            AllowedSchemes: new EquatableArray<string>(allowedSchemes.ToImmutableArray()),
            CustomExceptionType: defaults.ExceptionTypeFullName,
            CustomValidators: new EquatableArray<string>(customValidators.ToImmutable()),
            Normalizers: new EquatableArray<string>(normalizers.ToImmutable()),
            NotEmptyErrorCode: notEmptyErrorCode,
            NotEmptyErrorMessage: notEmptyErrorMessage,
            MinLengthErrorCode: minLengthErrorCode,
            MinLengthErrorMessage: minLengthErrorMessage,
            MaxLengthErrorCode: maxLengthErrorCode,
            MaxLengthErrorMessage: maxLengthErrorMessage,
            ExactLengthErrorCode: exactLengthErrorCode,
            ExactLengthErrorMessage: exactLengthErrorMessage);
    }

    private static void ApplyDomainShortcutDefaults(
        string? shortcut,
        ImmutableArray<AttributeData> attributes,
        ref bool trim, ref bool lowerCase, ref bool upperCase,
        ref bool normalizeWhitespace, ref bool notEmpty,
        ref int? minLength, ref int? maxLength,
        System.Collections.Immutable.ImmutableArray<RegexInfo>.Builder regexPatterns,
        System.Collections.Immutable.ImmutableArray<string>.Builder allowedSchemes)
    {
        switch (shortcut)
        {
            case "Email":
                trim = true;
                lowerCase = true;
                notEmpty = true;
                // Read MaxLength from EmailAttribute (default 254)
                int emailMax = 254;
                foreach (var attr in attributes)
                {
                    if (attr.AttributeClass?.Name == "EmailAttribute")
                    {
                        foreach (var named in attr.NamedArguments)
                        {
                            if (named.Key == "MaxLength" && named.Value.Value is int m)
                                emailMax = m;
                        }
                    }
                }
                maxLength ??= emailMax;
                // RFC 5322 simplified email regex (always prepended even when custom [Regex] refinements are stacked)
                regexPatterns.Insert(0, new RegexInfo(
                    @"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$",
                    "Invalid email format."));
                break;

            case "Phone":
                trim = true;
                notEmpty = true;
                regexPatterns.Insert(0, new RegexInfo(@"^\+[1-9][0-9]{1,14}$", "Invalid phone number. Must be in E.164 format."));
                break;

            case "Url":
                trim = true;
                notEmpty = true;
                foreach (var attr in attributes)
                {
                    if (attr.AttributeClass?.Name == "UrlAttribute")
                    {
                        foreach (var named in attr.NamedArguments)
                        {
                            if (named.Key == "AllowedSchemes" && named.Value.Kind == TypedConstantKind.Array)
                            {
                                foreach (var item in named.Value.Values)
                                {
                                    if (item.Value is string s && !string.IsNullOrWhiteSpace(s))
                                        allowedSchemes.Add(s.Trim().ToLowerInvariant());
                                }
                            }
                        }
                    }
                }
                if (allowedSchemes.Count == 0)
                {
                    allowedSchemes.Add("https");
                    allowedSchemes.Add("http");
                }
                break;

            case "Slug":
                trim = true;
                lowerCase = true;
                notEmpty = true;
                int slugMax = 200;
                foreach (var attr in attributes)
                {
                    if (attr.AttributeClass?.Name == "SlugAttribute")
                    {
                        foreach (var named in attr.NamedArguments)
                        {
                            if (named.Key == "MaxLength" && named.Value.Value is int m)
                                slugMax = m;
                        }
                    }
                }
                maxLength ??= slugMax;
                regexPatterns.Insert(0, new RegexInfo(@"^[a-z0-9]+(-[a-z0-9]+)*$", "Invalid slug format."));
                break;

            case "CountryCode":
                trim = true;
                upperCase = true;
                notEmpty = true;
                minLength ??= 2;
                maxLength ??= 2;
                regexPatterns.Insert(0, new RegexInfo(@"^[A-Z]{2}$", "Country code must consist of exactly 2 uppercase ASCII letters (ISO 3166-1 alpha-2)."));
                break;

            case "LanguageCode":
                trim = true;
                lowerCase = true;
                notEmpty = true;
                minLength ??= 2;
                maxLength ??= 2;
                regexPatterns.Insert(0, new RegexInfo(@"^[a-z]{2}$", "Language code must consist of exactly 2 lowercase ASCII letters (ISO 639-1)."));
                break;

            case "CurrencyCode":
                trim = true;
                upperCase = true;
                notEmpty = true;
                minLength ??= 3;
                maxLength ??= 3;
                regexPatterns.Insert(0, new RegexInfo(@"^[A-Z]{3}$", "Currency code must consist of exactly 3 uppercase ASCII letters (ISO 4217)."));
                break;

            case "Username":
                trim = true;
                notEmpty = true;
                int usernameMin = 3, usernameMax = 50;
                foreach (var attr in attributes)
                {
                    if (attr.AttributeClass?.Name == "UsernameAttribute")
                    {
                        foreach (var named in attr.NamedArguments)
                        {
                            if (named.Key == "MinLength" && named.Value.Value is int mn)
                                usernameMin = mn;
                            if (named.Key == "MaxLength" && named.Value.Value is int mx)
                                usernameMax = mx;
                        }
                    }
                }
                minLength ??= usernameMin;
                maxLength ??= usernameMax;
                regexPatterns.Insert(0, new RegexInfo(@"^[a-zA-Z0-9._-]+$", "Username can only contain letters, numbers, dots, underscores, and hyphens."));
                break;

            case "PasswordHash":
                notEmpty = true;
                break;

            case "HexColor":
                trim = true;
                upperCase = true;
                notEmpty = true;
                regexPatterns.Insert(0, new RegexInfo(@"^#([0-9A-F]{3}|[0-9A-F]{4}|[0-9A-F]{6}|[0-9A-F]{8})$", "Invalid hex color. Must be in #RGB, #RGBA, #RRGGBB, or #RRGGBBAA format."));
                break;

            case "IPAddress":
                trim = true;
                notEmpty = true;
                regexPatterns.Insert(0, new RegexInfo(
                    @"^(?:(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9][0-9]|[0-9])\.){3}(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9][0-9]|[0-9])$|^(?:[0-9a-fA-F]{1,4}:){7}[0-9a-fA-F]{1,4}$|^(?:[0-9a-fA-F]{1,4}:){1,7}:$|^:(?::[0-9a-fA-F]{1,4}){1,7}$|^(?:[0-9a-fA-F]{1,4}:){1,6}:[0-9a-fA-F]{1,4}$|^(?:[0-9a-fA-F]{1,4}:){1,5}(?::[0-9a-fA-F]{1,4}){1,2}$|^(?:[0-9a-fA-F]{1,4}:){1,4}(?::[0-9a-fA-F]{1,4}){1,3}$|^(?:[0-9a-fA-F]{1,4}:){1,3}(?::[0-9a-fA-F]{1,4}){1,4}$|^(?:[0-9a-fA-F]{1,4}:){1,2}(?::[0-9a-fA-F]{1,4}){1,5}$|^[0-9a-fA-F]{1,4}:(?::[0-9a-fA-F]{1,4}){1,6}$|^::$",
                    "Invalid IP address. Must be a valid IPv4 or IPv6 address."));
                break;

            case "MacAddress":
                trim = true;
                upperCase = true;
                notEmpty = true;
                regexPatterns.Insert(0, new RegexInfo(@"^(?:(?:[0-9A-F]{2}:){5}[0-9A-F]{2}|(?:[0-9A-F]{2}-){5}[0-9A-F]{2})$", "Invalid MAC address."));
                break;

            case "IBAN":
                trim = true;
                upperCase = true;
                notEmpty = true;
                regexPatterns.Insert(0, new RegexInfo(@"^[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}$", "Invalid IBAN format."));
                break;

            case "ISBN":
                trim = true;
                notEmpty = true;
                regexPatterns.Insert(0, new RegexInfo(@"^(?:ISBN(?:-1[03])?:? )?(?:97[89][- ]?(?:[0-9][- ]?){9}[0-9]|(?:[0-9][- ]?){9}[0-9Xx])$", "Invalid ISBN format."));
                break;

            case "VIN":
                trim = true;
                upperCase = true;
                notEmpty = true;
                regexPatterns.Insert(0, new RegexInfo(@"^[A-HJ-NPR-Z0-9]{17}$", "Invalid VIN format."));
                break;
        }
    }


    internal static string GenerateStringPrimitive(StringPrimitiveTypeInfo info)
    {
        var sb = new SourceBuilder();

        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();

        if (!string.IsNullOrEmpty(info.Namespace))
        {
            sb.AppendLine($"namespace {info.Namespace};");
            sb.AppendLine();
        }

        foreach (var containing in info.ContainingTypes.Values)
        {
            sb.AppendLine(EricksonLopez.DomainPrimitives.Internal.GeneratorSharedCatalog.FormatContainingDeclarationLine(containing));
            sb.OpenBrace();
        }



        // Type declaration
        sb.AppendLine("[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.DomainPrimitives.Generators\", \"4.0.0\")]");
        sb.AppendLine($"[global::System.Text.Json.Serialization.JsonConverter(typeof({info.TypeName}JsonConverter))]");
        sb.AppendLine($"[global::System.ComponentModel.TypeConverter(typeof({info.TypeName}TypeConverter))]");
        var dbgExpr = info.DomainShortcut == "PasswordHash" ? "\\\"***REDACTED***\\\"" : "_value";
        sb.AppendLine($"[global::System.Diagnostics.DebuggerDisplay(\"{{{info.TypeName}}}({{IsDefault ? \\\"<default>\\\" : {dbgExpr}}})\")]");
        sb.AppendLine($"[global::System.Diagnostics.DebuggerTypeProxy(typeof({info.TypeName}DebugView))]");
        sb.AppendLine($"[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Auto)]");
        sb.AppendLine("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        sb.AppendLine("[global::System.Diagnostics.DebuggerStepThrough]");
        sb.AppendLine($"{info.Accessibility} readonly partial record struct {info.TypeName} :");
        sb.IncreaseIndent();
        sb.AppendLine($"global::EricksonLopez.DomainPrimitives.IDomainPrimitive<{info.TypeName}, string>,");
        sb.AppendLine($"global::System.IParsable<{info.TypeName}>,");
        sb.AppendLine($"global::System.ISpanParsable<{info.TypeName}>,");
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"global::System.IUtf8SpanParsable<{info.TypeName}>,");
        sb.AppendLine("#endif");
        sb.AppendLine("global::System.IFormattable,");
        sb.AppendLine("global::System.ISpanFormattable,");
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine("global::System.IUtf8SpanFormattable,");
        sb.AppendLine("#endif");
        sb.AppendLine($"global::System.IComparable<{info.TypeName}>,");
        sb.AppendLine("global::System.IComparable,");
        sb.AppendLine($"global::System.Numerics.IEqualityOperators<{info.TypeName}, {info.TypeName}, bool>,");
        sb.AppendLine($"global::System.Numerics.IComparisonOperators<{info.TypeName}, {info.TypeName}, bool>");
        sb.DecreaseIndent();
        sb.OpenBrace();

        // Backing field
        sb.AppendLine("private readonly string _value;");
        sb.AppendLine();

        // IsDefault and Value property
        sb.AppendLine("/// <summary>Gets a value indicating whether this instance was created via <see langword=\"default\"/> rather than a factory method.</summary>");
        sb.AppendLine("public bool IsDefault => _value is null;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>Gets the underlying validated and normalized <see langword=\"string\"/> value.</summary>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("public string Value");
        sb.OpenBrace();
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine("get");
        sb.OpenBrace();
        sb.AppendLine($"if (_value is null) throw new global::System.InvalidOperationException($\"Value accessed on a default instance of {info.TypeName}. Check IsDefault before accessing Value.\");");
        sb.AppendLine("return _value;");
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();

        // PrimitiveName
        sb.AppendLine("/// <inheritdoc/>");
        sb.AppendLine($"public static string PrimitiveName => \"{info.TypeName}\";");
        sb.AppendLine();

        // Error Constants
        sb.AppendLine($"/// <summary>Defines canonical validation error codes for <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("public static class Errors");
        sb.OpenBrace();
        sb.AppendLine("/// <summary>Error code emitted when the input string is <see langword=\"null\"/>.</summary>");
        sb.AppendLine("public const string NullInput = \"NULL_INPUT\";");
        sb.AppendLine("/// <summary>Error code emitted when the input string is empty or whitespace-only.</summary>");
        sb.AppendLine("public const string Empty = \"EMPTY\";");
        sb.AppendLine("/// <summary>Error code emitted when the string length violates configured bounds.</summary>");
        sb.AppendLine("public const string Length = \"LENGTH\";");
        sb.AppendLine("/// <summary>Error code emitted when the string fails regular expression or URI format validation.</summary>");
        sb.AppendLine("public const string Format = \"FORMAT\";");
        sb.AppendLine("/// <summary>Error code emitted when a custom domain invariant fails.</summary>");
        sb.AppendLine("public const string Invariant = \"INVARIANT\";");
        sb.AppendLine("/// <summary>Error code emitted when a domain checksum check digit validation fails.</summary>");
        sb.AppendLine("public const string Checksum = \"CHECKSUM\";");
        sb.CloseBrace();
        sb.AppendLine();

        // Private constructor
        sb.AppendLine($"private {info.TypeName}(string value) => _value = value;");
        sb.AppendLine();

        // Regex fields (GeneratedRegex)
        GenerateRegexFields(sb, info);

        // Normalize method
        GenerateNormalize(sb, info);

        // Validate / TryValidate
        GenerateValidation(sb, info);

        // Factory methods
        GenerateFactoryMethods(sb, info);

        // ValidateSpan
        GenerateSpanValidation(sb, info);

        // Parsing
        GenerateParsing(sb, info);

        // Formatting
        GenerateFormatting(sb, info);

        // Operators
        GenerateOperators(sb, info);

        // Comparison
        EricksonLopez.DomainPrimitives.Generators.Shared.ComparisonTemplate.GenerateComparison(sb, info.TypeName, isStringBacked: true);

        // TypeConverter
        EricksonLopez.DomainPrimitives.Generators.Shared.TypeConverterTemplate.GenerateTypeConverter(sb, info.TypeName, "string");

        sb.AppendLine($"private sealed class {info.TypeName}DebugView");
        sb.OpenBrace();
        sb.AppendLine($"private readonly {info.TypeName} _t;");
        sb.AppendLine($"public {info.TypeName}DebugView({info.TypeName} t) => _t = t;");
        sb.AppendLine(info.DomainShortcut == "PasswordHash"
            ? "public string Value => _t.IsDefault ? \"default\" : \"***REDACTED***\";"
            : "public string Value => _t.IsDefault ? \"default\" : _t.Value;");
        sb.CloseBrace();

        GeneratorHelpers.GenerateJsonConverter(sb, info.TypeName, "string", rejectsNull: info.NotEmpty);
        sb.CloseBrace(); // close type

        foreach (var _ in info.ContainingTypes.Values)
        {
            sb.CloseBrace();
        }

        return sb.ToString();
    }

















    private static string EscapeVerbatimString(string s) => s.Replace("\"", "\"\"");
    private static string EscapeString(string s)
    {
        var quoted = Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(s, quote: true);
        return quoted.Substring(1, quoted.Length - 2);
    }

    private static void GenerateFactoryMethods(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Factory Methods ─────────────────────────────────────────────");
        sb.AppendLine();

        var strCreateExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        // Create(string) — normalize → validate → wrap
        sb.AppendLine($"/// <summary>Creates a validated <see cref=\"{info.TypeName}\"/> instance from <paramref name=\"value\"/>, applying normalization before validation.</summary>");
        sb.AppendLine("/// <param name=\"value\">The raw input string to normalize and validate.</param>");
        sb.AppendLine($"/// <returns>A validated, normalized <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"value\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine($"/// <exception cref=\"{strCreateExType}\"><paramref name=\"value\"/> contains invalid Unicode or fails domain validation rules.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static {info.TypeName} Create(string value)");
        sb.OpenBrace();
        sb.AppendLine("global::System.ArgumentNullException.ThrowIfNull(value);");
        var rawLimit = info.MaxLength.HasValue
            ? Math.Max(info.MaxLength.Value * 2, 4096)
            : (info.ExactLength.HasValue ? Math.Max(info.ExactLength.Value * 2, 4096) : 4096);
        // HIGH-02/DoS guard: Reject inputs that far exceed the configured limit BEFORE running
        // the expensive NFC normalization. This is not a semantic validation — it's a safety ceiling
        // to prevent O(n) normalization on attacker-controlled gigantic strings.
        // rawLimit = max(maxLength * 2, 4096) gives a 2x safety margin above the configured limit.
        // A string > rawLimit chars can NEVER pass maxLength validation after normalization,
        // so we call Validate() here which will throw/return the length error immediately.
        sb.AppendLine($"if (value.Length > {rawLimit})");
        sb.OpenBrace();
        sb.AppendLine("// DoS guard — reject here before expensive NFC normalization.");
        sb.AppendLine("Validate(value);");
        sb.CloseBrace();
        sb.AppendLine("value = Normalize(value);");
        sb.AppendLine("Validate(value);");
        sb.AppendLine($"return new {info.TypeName}(value);");
        sb.CloseBrace();
        sb.AppendLine();


        sb.AppendLine($"/// <summary>Attempts to create a validated <see cref=\"{info.TypeName}\"/> instance without throwing on failure.</summary>");
        sb.AppendLine("/// <param name=\"value\">The raw input string to normalize and validate, or <see langword=\"null\"/>.</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the created <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <param name=\"validationError\">When this method returns <see langword=\"false\"/>, contains the structured validation error; otherwise, <see cref=\"global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"value\"/> normalized and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static bool TryCreate(string? value, out {info.TypeName} result, out global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError validationError)");
        sb.OpenBrace();
        sb.AppendLine("if (value is null)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine($"validationError = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"NULL_INPUT\", \"Value cannot be null.\");");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine($"if (value.Length > {rawLimit})");
        sb.OpenBrace();
        sb.AppendLine("// DoS guard — reject before expensive NFC normalization.");
        sb.AppendLine("result = default;");
        sb.AppendLine("validationError = TryValidate(value);");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("try");
        sb.OpenBrace();
        sb.AppendLine("value = Normalize(value);");
        sb.CloseBrace();
        // MED-04: Narrow the catch to specific exception types rather than using a broad
        // 'catch (Exception) when (...)' filter. Normalize() can only throw ArgumentException
        // (from string.Normalize() on invalid Unicode) or the configured custom/validation exception.
        // Catching the base Exception class — even with a filter — risks silently swallowing
        // unexpected bugs inside Normalize(), violating fail-fast principles.
        var customEx = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : null;
        sb.AppendLine("catch (global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException ex)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("validationError = ex.Error;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        if (customEx != null)
        {
            sb.AppendLine($"catch ({customEx} ex)");
            sb.OpenBrace();
            sb.AppendLine("result = default;");
            sb.AppendLine("validationError = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"INVALID_UNICODE\", ex.Message);");
            sb.AppendLine("return false;");
            sb.CloseBrace();
        }
        sb.AppendLine("catch (global::System.ArgumentException)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("validationError = new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"INVALID_UNICODE\", \"Value contains invalid or unpaired Unicode code points.\");");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine("validationError = TryValidate(value);");
        sb.AppendLine("if (validationError.IsError)");
        sb.OpenBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine($"result = new {info.TypeName}(value);");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine();
    }


    private static void GenerateFormatting(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Formatting (IFormattable, ISpanFormattable, IUtf8SpanFormattable) ───");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Deconstructs this instance into its underlying string value.</summary>");
        sb.AppendLine("/// <param name=\"value\">When this method returns, receives the underlying validated string value.</param>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\">The instance is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("public void Deconstruct(out string value) => value = Value;");
        sb.AppendLine();
        if (info.DomainShortcut == "PasswordHash")
        {
            sb.AppendLine("/// <summary>Returns a redacted placeholder string for initialized instances, or an empty string for <see langword=\"default\"/> instances.</summary>");
            sb.AppendLine("/// <returns><c>\"***REDACTED***\"</c> when initialized; otherwise, <see cref=\"string.Empty\"/>.</returns>");
            sb.AppendLine("public override string ToString() => IsDefault ? string.Empty : \"***REDACTED***\";");
            sb.AppendLine();
            sb.AppendLine("/// <summary>Returns a redacted placeholder string for initialized instances, or an empty string for <see langword=\"default\"/> instances.</summary>");
            sb.AppendLine("/// <param name=\"format\">Ignored format string.</param>");
            sb.AppendLine("/// <param name=\"formatProvider\">Ignored format provider.</param>");
            sb.AppendLine("/// <returns><c>\"***REDACTED***\"</c> when initialized; otherwise, <see cref=\"string.Empty\"/>.</returns>");
            sb.AppendLine("public string ToString(string? format, global::System.IFormatProvider? formatProvider)");
            sb.AppendLine("    => IsDefault ? string.Empty : \"***REDACTED***\";");
            sb.AppendLine();
            sb.AppendLine("/// <summary>Attempts to write the redacted placeholder into <paramref name=\"destination\"/>.</summary>");
            sb.AppendLine("/// <param name=\"destination\">The destination character span.</param>");
            sb.AppendLine("/// <param name=\"charsWritten\">When this method returns, contains the number of characters written.</param>");
            sb.AppendLine("/// <param name=\"format\">Ignored format span.</param>");
            sb.AppendLine("/// <param name=\"provider\">Ignored format provider.</param>");
            sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is <see langword=\"default\"/>); otherwise, <see langword=\"false\"/>.</returns>");
            sb.AppendLine("public bool TryFormat(global::System.Span<char> destination, out int charsWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
            sb.OpenBrace();
            sb.AppendLine("if (_value is null) { charsWritten = 0; return true; }");
            sb.AppendLine("var v = global::System.MemoryExtensions.AsSpan(\"***REDACTED***\");");
            sb.AppendLine("if (v.TryCopyTo(destination)) { charsWritten = v.Length; return true; }");
            sb.AppendLine("charsWritten = 0; return false;");
            sb.CloseBrace();
            sb.AppendLine();
            sb.AppendLine("#if NET8_0_OR_GREATER");
            sb.AppendLine("/// <summary>Attempts to write the UTF-8 encoded redacted placeholder into <paramref name=\"utf8Destination\"/>.</summary>");
            sb.AppendLine("/// <param name=\"utf8Destination\">The destination UTF-8 byte span.</param>");
            sb.AppendLine("/// <param name=\"bytesWritten\">When this method returns, contains the number of bytes written.</param>");
            sb.AppendLine("/// <param name=\"format\">Ignored format span.</param>");
            sb.AppendLine("/// <param name=\"provider\">Ignored format provider.</param>");
            sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is <see langword=\"default\"/>); otherwise, <see langword=\"false\"/>.</returns>");
            sb.AppendLine("public bool TryFormat(global::System.Span<byte> utf8Destination, out int bytesWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
            sb.OpenBrace();
            sb.AppendLine("if (_value is null) { bytesWritten = 0; return true; }");
            sb.AppendLine("return global::System.Text.Encoding.UTF8.TryGetBytes(global::System.MemoryExtensions.AsSpan(\"***REDACTED***\"), utf8Destination, out bytesWritten);");
            sb.CloseBrace();
            sb.AppendLine("#endif");
            sb.AppendLine();
            return;
        }

        sb.AppendLine("/// <summary>Returns the underlying string value, or an empty string when <see cref=\"IsDefault\"/> is <see langword=\"true\"/>.</summary>");
        sb.AppendLine("/// <returns>The underlying string value, or <see cref=\"string.Empty\"/> for <see langword=\"default\"/> instances.</returns>");
        sb.AppendLine("public override string ToString() => IsDefault ? string.Empty : (_value ?? string.Empty);");
        sb.AppendLine();

        sb.AppendLine("/// <summary>Returns the underlying string value, or an empty string when <see cref=\"IsDefault\"/> is <see langword=\"true\"/>.</summary>");
        sb.AppendLine("/// <param name=\"format\">Ignored format string.</param>");
        sb.AppendLine("/// <param name=\"formatProvider\">Ignored format provider.</param>");
        sb.AppendLine("/// <returns>The underlying string value, or <see cref=\"string.Empty\"/> for <see langword=\"default\"/> instances.</returns>");
        sb.AppendLine("public string ToString(string? format, global::System.IFormatProvider? formatProvider)");
        sb.AppendLine("    => IsDefault ? string.Empty : (_value ?? string.Empty);");
        sb.AppendLine();

        // ISpanFormattable
        sb.AppendLine("/// <summary>Attempts to copy the underlying string value into <paramref name=\"destination\"/>.</summary>");
        sb.AppendLine("/// <param name=\"destination\">The destination character span.</param>");
        sb.AppendLine("/// <param name=\"charsWritten\">When this method returns, contains the number of characters written.</param>");
        sb.AppendLine("/// <param name=\"format\">Ignored format span.</param>");
        sb.AppendLine("/// <param name=\"provider\">Ignored format provider.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is <see langword=\"default\"/>); otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("public bool TryFormat(global::System.Span<char> destination, out int charsWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine("if (_value is null) { charsWritten = 0; return true; }");
        sb.AppendLine("var v = global::System.MemoryExtensions.AsSpan(_value);");
        sb.AppendLine("if (v.TryCopyTo(destination))");
        sb.OpenBrace();
        sb.AppendLine("charsWritten = v.Length;");
        sb.AppendLine("return true;");
        sb.CloseBrace();
        sb.AppendLine("charsWritten = 0;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        // IUtf8SpanFormattable
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine("/// <summary>Attempts to encode the underlying string value as UTF-8 bytes into <paramref name=\"utf8Destination\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8Destination\">The destination UTF-8 byte span.</param>");
        sb.AppendLine("/// <param name=\"bytesWritten\">When this method returns, contains the number of bytes written.</param>");
        sb.AppendLine("/// <param name=\"format\">Ignored format span.</param>");
        sb.AppendLine("/// <param name=\"provider\">Ignored format provider.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if formatting succeeded (or the instance is <see langword=\"default\"/>); otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine("public bool TryFormat(global::System.Span<byte> utf8Destination, out int bytesWritten, global::System.ReadOnlySpan<char> format = default, global::System.IFormatProvider? provider = null)");
        sb.OpenBrace();
        sb.AppendLine("if (_value is null) { bytesWritten = 0; return true; }");
        sb.AppendLine("return global::System.Text.Encoding.UTF8.TryGetBytes(global::System.MemoryExtensions.AsSpan(_value), utf8Destination, out bytesWritten);");
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }


    private static void GenerateNormalize(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {

        sb.AppendLine("// ─── Normalization ───────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine("private static string Normalize(string value)");
        sb.OpenBrace();

        foreach (var normalizer in info.Normalizers)
        {
            sb.AppendLine($"value = {normalizer}.Normalize(value);");
        }

        if (info.Trim)
            sb.AppendLine("value = value.Trim();");
        if (info.TrimStart)
            sb.AppendLine("value = value.TrimStart();");
        if (info.TrimEnd)
            sb.AppendLine("value = value.TrimEnd();");
        if (info.NormalizeWhitespace)
        {
            sb.AppendLine("// Collapse consecutive whitespace into single space");
            sb.AppendLine("value = WhitespaceRegex.Replace(value, \" \");");
        }
        if (info.LowerCase)
            sb.AppendLine("value = value.ToLowerInvariant();");
        if (info.UpperCase)
            sb.AppendLine("value = value.ToUpperInvariant();");
        if (info.DomainShortcut == "PasswordHash")
        {
            // Verify well-formed UTF-16 scalar values without altering opaque cryptographic PHC string bytes via FormC.
            sb.AppendLine("for (int i = 0; i < value.Length; i++)");
            sb.OpenBrace();
            sb.AppendLine("if (char.IsHighSurrogate(value[i]))");
            sb.OpenBrace();
            sb.AppendLine("if (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]))");
            if (!string.IsNullOrEmpty(info.CustomExceptionType))
                sb.AppendLine($"    throw new {info.CustomExceptionType}(\"Value contains invalid or unpaired Unicode code points.\");");
            else
                sb.AppendLine("    throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"INVALID_UNICODE\", \"Value contains invalid or unpaired Unicode code points.\"));");
            sb.AppendLine("i++;");
            sb.CloseBrace();
            sb.AppendLine("else if (char.IsLowSurrogate(value[i]))");
            sb.OpenBrace();
            if (!string.IsNullOrEmpty(info.CustomExceptionType))
                sb.AppendLine($"throw new {info.CustomExceptionType}(\"Value contains invalid or unpaired Unicode code points.\");");
            else
                sb.AppendLine("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"INVALID_UNICODE\", \"Value contains invalid or unpaired Unicode code points.\"));");
            sb.CloseBrace();
            sb.CloseBrace();
            sb.AppendLine("return value;");
            sb.CloseBrace();
            sb.AppendLine();
            return;
        }
        sb.AppendLine("try");
        sb.OpenBrace();
        sb.AppendLine("value = value.Normalize(global::System.Text.NormalizationForm.FormC);");
        sb.CloseBrace();
        // HIGH-01: Use named 'ex' only in the branch where it is re-thrown as inner exception.
        // When CustomExceptionType is set, the original ArgumentException is not wrapped, so we
        // use a discard-style catch (without a named variable) to avoid CS0168 in the generated
        // project when TreatWarningsAsErrors=true.
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
        {
            sb.AppendLine("catch (global::System.ArgumentException)");
            sb.OpenBrace();
            sb.AppendLine($"throw new {info.CustomExceptionType}(\"Value contains invalid or unpaired Unicode code points.\");");
            sb.CloseBrace();
        }
        else
        {
            sb.AppendLine("catch (global::System.ArgumentException ex)");
            sb.OpenBrace();
            sb.AppendLine("throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"INVALID_UNICODE\", \"Value contains invalid or unpaired Unicode code points.\"), ex);");
            sb.CloseBrace();
        }
        sb.AppendLine("return value;");

        sb.CloseBrace();
        sb.AppendLine();
    }


    private static void GenerateOperators(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Operators ────────────────────────────────────────────────────");
        sb.AppendLine();

        var opStrCreateExType = !string.IsNullOrEmpty(info.CustomExceptionType)
            ? (info.CustomExceptionType!.StartsWith("global::", StringComparison.Ordinal) ? info.CustomExceptionType : $"global::{info.CustomExceptionType}")
            : "global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException";
        sb.AppendLine($"/// <summary>Explicitly converts a <see cref=\"{info.TypeName}\"/> to its underlying <see langword=\"string\"/> value.</summary>");
        sb.AppendLine($"/// <param name=\"value\">The <see cref=\"{info.TypeName}\"/> instance to convert.</param>");
        sb.AppendLine("/// <returns>The underlying validated string value.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.InvalidOperationException\"><paramref name=\"value\"/> is the uninitialized <see langword=\"default\"/> value.</exception>");
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"public static explicit operator string({info.TypeName} value) =>");
        sb.AppendLine($"    value._value ?? throw new global::System.InvalidOperationException(\"Cannot convert a default {info.TypeName} to string. Check IsDefault before casting.\");");
        sb.AppendLine();

        sb.AppendLine($"/// <summary>Explicitly converts a raw <see langword=\"string\"/> to a <see cref=\"{info.TypeName}\"/>, applying normalization and validation.</summary>");
        sb.AppendLine("/// <param name=\"value\">The raw input string to convert.</param>");
        sb.AppendLine($"/// <returns>A validated, normalized <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.ArgumentNullException\"><paramref name=\"value\"/> is <see langword=\"null\"/>.</exception>");
        sb.AppendLine($"/// <exception cref=\"{opStrCreateExType}\"><paramref name=\"value\"/> fails domain validation rules.</exception>");
        sb.AppendLine($"public static explicit operator {info.TypeName}(string value) => Create(value);");
        sb.AppendLine();
    }


    private static void GenerateParsing(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Parsing (IParsable, ISpanParsable, IUtf8SpanParsable) ───────");
        sb.AppendLine();

        var rawLimit = info.MaxLength.HasValue
            ? Math.Max(info.MaxLength.Value * 2, 4096)
            : (info.ExactLength.HasValue ? Math.Max(info.ExactLength.Value * 2, 4096) : 4096);
        var utf8Limit = rawLimit * 4;

        // Parse(string) — SEC-005 zero PII echo
        sb.AppendLine($"/// <summary>Parses a string representation into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation to parse.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider (unused for string primitives).</param>");
        sb.AppendLine($"/// <returns>A validated, normalized <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> is <see langword=\"null\"/> or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(string s, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The input value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(string)
        sb.AppendLine($"/// <summary>Attempts to parse a string representation into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The string representation to parse, or <see langword=\"null\"/>.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider (unused for string primitives).</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine("if (s is not null)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryCreate(s, out result, out _)) return true;");
        sb.CloseBrace();
        sb.AppendLine("result = default;");
        sb.AppendLine("return false;");
        sb.CloseBrace();
        sb.AppendLine();

        // Parse(ReadOnlySpan<char>)
        sb.AppendLine($"/// <summary>Parses a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span to parse.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider (unused for string primitives).</param>");
        sb.AppendLine($"/// <returns>A validated, normalized <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"s\"/> fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine($"if (TryParse(s, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The span value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(ReadOnlySpan<char>) — unified with TryCreate pipeline after O(1) SEC-001 guard & span trim
        sb.AppendLine($"/// <summary>Attempts to parse a character span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"s\">The character span to parse.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider (unused for string primitives).</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"s\"/> was parsed and validated successfully; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        if (info.Trim) sb.AppendLine("s = global::System.MemoryExtensions.Trim(s);");
        if (info.TrimStart) sb.AppendLine("s = global::System.MemoryExtensions.TrimStart(s);");
        if (info.TrimEnd) sb.AppendLine("s = global::System.MemoryExtensions.TrimEnd(s);");
        sb.AppendLine($"if (s.Length > {rawLimit}) {{ result = default; return false; }}");
        if (info.NotEmpty && info.Normalizers.Length == 0)
        {
            sb.AppendLine("#if NET7_0_OR_GREATER");
            sb.AppendLine("if (global::System.MemoryExtensions.IsWhiteSpace(s)) { result = default; return false; }");
            sb.AppendLine("#else");
            sb.AppendLine("if (global::System.MemoryExtensions.Trim(s).Length == 0) { result = default; return false; }");
            sb.AppendLine("#endif");
        }
        sb.AppendLine("return TryCreate(s.ToString(), out result, out _);");
        sb.CloseBrace();
        sb.AppendLine();

        // Parse(ReadOnlySpan<byte>) — UTF-8
        sb.AppendLine("#if NET8_0_OR_GREATER");
        sb.AppendLine($"/// <summary>Parses a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8\">The UTF-8 encoded byte span to parse.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider (unused for string primitives).</param>");
        sb.AppendLine($"/// <returns>A validated, normalized <see cref=\"{info.TypeName}\"/> instance.</returns>");
        sb.AppendLine("/// <exception cref=\"global::System.FormatException\"><paramref name=\"utf8\"/> contains invalid UTF-8 sequences or fails domain validation.</exception>");
        sb.AppendLine($"public static {info.TypeName} Parse(global::System.ReadOnlySpan<byte> utf8, global::System.IFormatProvider? provider)");
        sb.OpenBrace();
        sb.AppendLine("if (TryParse(utf8, provider, out var result)) return result;");
        sb.AppendLine($"throw new global::System.FormatException(\"The UTF-8 span value is not valid for {info.TypeName}.\");");
        sb.CloseBrace();
        sb.AppendLine();

        // TryParse(ReadOnlySpan<byte>) — strict Utf8.ToUtf16 (SEC-004/006) + SEC-001 pre-allocation cap
        sb.AppendLine($"/// <summary>Attempts to parse a UTF-8 byte span into a validated <see cref=\"{info.TypeName}\"/>.</summary>");
        sb.AppendLine("/// <param name=\"utf8\">The UTF-8 encoded byte span to parse.</param>");
        sb.AppendLine("/// <param name=\"provider\">An optional format provider (unused for string primitives).</param>");
        sb.AppendLine($"/// <param name=\"result\">When this method returns <see langword=\"true\"/>, contains the parsed <see cref=\"{info.TypeName}\"/>; otherwise, <see langword=\"default\"/>.</param>");
        sb.AppendLine("/// <returns><see langword=\"true\"/> if <paramref name=\"utf8\"/> is valid UTF-8 and passed domain validation; otherwise, <see langword=\"false\"/>.</returns>");
        sb.AppendLine($"public static bool TryParse(global::System.ReadOnlySpan<byte> utf8, global::System.IFormatProvider? provider, out {info.TypeName} result)");
        sb.OpenBrace();
        sb.AppendLine($"if (utf8.Length > {utf8Limit}) {{ result = default; return false; }}");
        sb.AppendLine("int maxCount = global::System.Text.Encoding.UTF8.GetMaxCharCount(utf8.Length);");
        sb.AppendLine("if (maxCount <= 256)");
        sb.OpenBrace();
        sb.AppendLine("global::System.Span<char> chars = stackalloc char[maxCount];");
        sb.AppendLine("if (global::System.Text.Unicode.Utf8.ToUtf16(utf8, chars, out _, out int count, replaceInvalidSequences: false) != global::System.Buffers.OperationStatus.Done) { result = default; return false; }");
        sb.AppendLine($"return TryParse(chars.Slice(0, count), provider, out result);");
        sb.CloseBrace();
        sb.AppendLine("else");
        sb.OpenBrace();
        sb.AppendLine("var rented = global::System.Buffers.ArrayPool<char>.Shared.Rent(maxCount);");
        sb.AppendLine("try");
        sb.OpenBrace();
        sb.AppendLine("if (global::System.Text.Unicode.Utf8.ToUtf16(utf8, rented, out _, out int count, replaceInvalidSequences: false) != global::System.Buffers.OperationStatus.Done) { result = default; return false; }");
        sb.AppendLine($"return TryParse(global::System.MemoryExtensions.AsSpan(rented, 0, count), provider, out result);");
        sb.CloseBrace();
        sb.AppendLine("finally");
        sb.OpenBrace();
        sb.AppendLine("global::System.Buffers.ArrayPool<char>.Shared.Return(rented, clearArray: true);");
        sb.CloseBrace();
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine("#endif");
        sb.AppendLine();
    }

    private static void GenerateRegexFields(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        if (info.RegexPatterns.Length == 0 && !info.NormalizeWhitespace) return;

        sb.AppendLine("// ─── Regex Patterns (source-generated, NativeAOT-safe) ────────────");
        sb.AppendLine();

        for (int i = 0; i < info.RegexPatterns.Length; i++)
        {
            var regex = info.RegexPatterns[i];
            var methodName = info.RegexPatterns.Length == 1 ? "ValidationRegex" : $"ValidationRegex{i + 1}";
            // Source generators cannot emit [GeneratedRegex] because the RegexGenerator won't run on generated code.
            // Using a static readonly instance instead with Compiled and timeout for ReDoS mitigation.
            sb.AppendLine("#if NET7_0_OR_GREATER");
            sb.AppendLine($"private static readonly global::System.Text.RegularExpressions.Regex {methodName} = new global::System.Text.RegularExpressions.Regex(@\"{EscapeVerbatimString(regex.Pattern)}\", global::System.Text.RegularExpressions.RegexOptions.CultureInvariant | global::System.Text.RegularExpressions.RegexOptions.Compiled | global::System.Text.RegularExpressions.RegexOptions.NonBacktracking, global::System.TimeSpan.FromMilliseconds(100));");
            sb.AppendLine("#else");
            sb.AppendLine($"private static readonly global::System.Text.RegularExpressions.Regex {methodName} = new global::System.Text.RegularExpressions.Regex(@\"{EscapeVerbatimString(regex.Pattern)}\", global::System.Text.RegularExpressions.RegexOptions.CultureInvariant | global::System.Text.RegularExpressions.RegexOptions.Compiled, global::System.TimeSpan.FromMilliseconds(100));");
            sb.AppendLine("#endif");
        }

        if (info.NormalizeWhitespace)
        {
            sb.AppendLine("#if NET7_0_OR_GREATER");
            sb.AppendLine($"private static readonly global::System.Text.RegularExpressions.Regex WhitespaceRegex = new global::System.Text.RegularExpressions.Regex(@\"\\s+\", global::System.Text.RegularExpressions.RegexOptions.CultureInvariant | global::System.Text.RegularExpressions.RegexOptions.Compiled | global::System.Text.RegularExpressions.RegexOptions.NonBacktracking, global::System.TimeSpan.FromMilliseconds(100));");
            sb.AppendLine("#else");
            sb.AppendLine($"private static readonly global::System.Text.RegularExpressions.Regex WhitespaceRegex = new global::System.Text.RegularExpressions.Regex(@\"\\s+\", global::System.Text.RegularExpressions.RegexOptions.CultureInvariant | global::System.Text.RegularExpressions.RegexOptions.Compiled, global::System.TimeSpan.FromMilliseconds(100));");
            sb.AppendLine("#endif");
        }
        sb.AppendLine();
    }


    private static void GenerateValidation(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        sb.AppendLine("// ─── Validation ─────────────────────────────────────────────────");
        sb.AppendLine();

        // Validate — throws on failure
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine($"private static void Validate(string value)");
        sb.OpenBrace();
        sb.AppendLine($"var error = TryValidate(value);");
        sb.AppendLine($"if (error.IsError)");
        sb.OpenBrace();
        if (!string.IsNullOrEmpty(info.CustomExceptionType))
        {
            sb.AppendLine($"throw new {info.CustomExceptionType}(error.Message);");
        }
        else
        {
            sb.AppendLine($"throw new global::EricksonLopez.DomainPrimitives.DomainPrimitiveValidationException(error);");
        }
        sb.CloseBrace();
        sb.CloseBrace();
        sb.AppendLine();

        // TryValidate — returns global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError (null = valid)
        sb.AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        sb.AppendLine("private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidate(string value)");
        sb.OpenBrace();

        if (info.NotEmpty)
        {
            var neCode = EscapeString(info.NotEmptyErrorCode ?? "EMPTY");
            var neMsg = EscapeString(info.NotEmptyErrorMessage ?? $"{info.TypeName} must not be empty.");
            sb.AppendLine("if (string.IsNullOrWhiteSpace(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{neCode}\", \"{neMsg}\");");
            sb.DecreaseIndent();
        }

        if (info.ExactLength.HasValue)
        {
            var exCode = EscapeString(info.ExactLengthErrorCode ?? "LENGTH");
            var exMsgExpr = info.ExactLengthErrorMessage is not null
                ? $"\"{EscapeString(info.ExactLengthErrorMessage)}\""
                : $"$\"{info.TypeName} must be exactly {info.ExactLength.Value} character(s). Got {{value.Length}}.\"";
            sb.AppendLine($"if (value.Length != {info.ExactLength.Value})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{exCode}\", {exMsgExpr});");
            sb.DecreaseIndent();
        }
        else
        {
            if (info.MinLength.HasValue)
            {
                var minCode = EscapeString(info.MinLengthErrorCode ?? "LENGTH");
                var minMsgExpr = info.MinLengthErrorMessage is not null
                    ? $"\"{EscapeString(info.MinLengthErrorMessage)}\""
                    : $"$\"{info.TypeName} must be at least {info.MinLength.Value} character(s). Got {{value.Length}}.\"";
                sb.AppendLine($"if (value.Length < {info.MinLength.Value})");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{minCode}\", {minMsgExpr});");
                sb.DecreaseIndent();
            }

            if (info.MaxLength.HasValue)
            {
                var maxCode = EscapeString(info.MaxLengthErrorCode ?? "LENGTH");
                var maxMsgExpr = info.MaxLengthErrorMessage is not null
                    ? $"\"{EscapeString(info.MaxLengthErrorMessage)}\""
                    : $"$\"{info.TypeName} must be at most {info.MaxLength.Value} character(s). Got {{value.Length}}.\"";
                sb.AppendLine($"if (value.Length > {info.MaxLength.Value})");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{maxCode}\", {maxMsgExpr});");
                sb.DecreaseIndent();
            }
            else
            {
                sb.AppendLine($"if (value.Length > 4096)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"LENGTH\", $\"{info.TypeName} must be at most 4096 character(s) (security limit). Got {{value.Length}}.\");");
                sb.DecreaseIndent();
            }
        }


        // URL validation via Uri.TryCreate
        if (info.DomainShortcut == "Url")
        {
            var schemes = new string[info.AllowedSchemes.Length];
            for (int i = 0; i < info.AllowedSchemes.Length; i++)
            {
                var schemeLit = Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(info.AllowedSchemes[i].ToLowerInvariant(), quote: true);
                schemes[i] = $"!string.Equals(uri.Scheme, {schemeLit}, global::System.StringComparison.OrdinalIgnoreCase)";
            }

            var condition = string.Join(" && ", schemes);
            var isDefaultHttp = info.AllowedSchemes.Length == 2 && info.AllowedSchemes[0] == "https" && info.AllowedSchemes[1] == "http";
            var schemeNames = isDefaultHttp
                ? "HTTP(S)"
                : EscapeString(string.Join("/", info.AllowedSchemes.Values).ToUpperInvariant());
            sb.AppendLine($"if (!global::System.Uri.TryCreate(value.ToString(), global::System.UriKind.Absolute, out var uri) || ({condition}))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"FORMAT\", \"{info.TypeName} must be a valid absolute {schemeNames} URL.\");");
            sb.DecreaseIndent();
        }

        // Regex validation
        for (int i = 0; i < info.RegexPatterns.Length; i++)
        {
            var regex = info.RegexPatterns[i];
            var fieldName = info.RegexPatterns.Length == 1 ? "ValidationRegex" : $"ValidationRegex{i + 1}";
            var errorCode = EscapeString(regex.ErrorCode ?? "FORMAT");
            var errorMsg = regex.ErrorMessage ?? $"{info.TypeName} has an invalid format.";
            sb.AppendLine("try");
            sb.OpenBrace();
            sb.AppendLine($"if (!{fieldName}.IsMatch(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{errorCode}\", \"{EscapeString(errorMsg)}\");");
            sb.DecreaseIndent();
            sb.CloseBrace();
            sb.AppendLine("catch (global::System.Text.RegularExpressions.RegexMatchTimeoutException)");
            sb.OpenBrace();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"REGEX_TIMEOUT\", \"{info.TypeName} pattern validation timed out.\");");
            sb.CloseBrace();
        }

        if (info.DomainShortcut == "IBAN")
        {
            sb.AppendLine("if (!IsValidIban(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"CHECKSUM\", \"{info.TypeName} check digits are invalid (ISO 13616 mod-97 failure).\");");
            sb.DecreaseIndent();
        }
        else if (info.DomainShortcut == "ISBN")
        {
            sb.AppendLine("if (!IsValidIsbn(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"CHECKSUM\", \"{info.TypeName} check digit is invalid.\");");
            sb.DecreaseIndent();
        }
        else if (info.DomainShortcut == "VIN")
        {
            sb.AppendLine("if (!IsValidVin(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"CHECKSUM\", \"{info.TypeName} position-9 check digit is invalid (ISO 3779 failure).\");");
            sb.DecreaseIndent();
        }

        foreach (var validator in info.CustomValidators)
        {
            sb.OpenBrace();
            sb.AppendLine($"var customError = {validator}.Validate(value);");
            sb.AppendLine("if (customError.IsError)");
            sb.IncreaseIndent();
            sb.AppendLine("return customError;");
            sb.DecreaseIndent();
            sb.CloseBrace();
        }

        sb.AppendLine("return global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        sb.CloseBrace();
        sb.AppendLine();

        GenerateValidationHelpers(sb, info);
    }

    private static void GenerateSpanValidation(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        // SEC-004: TryValidateSpan must only be called on a NFC-normalized span.
        // The calling site (TryParse fast path for types without case normalization)
        // must ensure the span has been normalized to FormC before calling this method.
        // For types WITH case normalization the span path delegates to TryValidate(string)
        // which is called after normalization.
        sb.AppendLine("/// <summary>Validates a pre-NFC-normalized span. Caller must ensure the span is already in NFC form.</summary>");
        sb.AppendLine("private static global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError TryValidateSpan(global::System.ReadOnlySpan<char> value)");
        sb.OpenBrace();

        if (info.NotEmpty)
        {
            var neCode = EscapeString(info.NotEmptyErrorCode ?? "EMPTY");
            var neMsg = EscapeString(info.NotEmptyErrorMessage ?? $"{info.TypeName} must not be empty.");
            sb.AppendLine("#if NET7_0_OR_GREATER");
            sb.AppendLine("if (global::System.MemoryExtensions.IsWhiteSpace(value))");
            sb.AppendLine("#else");
            sb.AppendLine("if (global::System.MemoryExtensions.Trim(value).Length == 0)");
            sb.AppendLine("#endif");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{neCode}\", \"{neMsg}\");");
            sb.DecreaseIndent();
        }

        if (info.ExactLength.HasValue)
        {
            var exCode = EscapeString(info.ExactLengthErrorCode ?? "LENGTH");
            var exMsgExpr = info.ExactLengthErrorMessage is not null
                ? $"\"{EscapeString(info.ExactLengthErrorMessage)}\""
                : $"$\"{info.TypeName} must be exactly {info.ExactLength.Value} character(s). Got {{value.Length}}.\"";
            sb.AppendLine($"if (value.Length != {info.ExactLength.Value})");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{exCode}\", {exMsgExpr});");
            sb.DecreaseIndent();
        }
        else
        {
            if (info.MinLength.HasValue)
            {
                var minCode = EscapeString(info.MinLengthErrorCode ?? "LENGTH");
                var minMsgExpr = info.MinLengthErrorMessage is not null
                    ? $"\"{EscapeString(info.MinLengthErrorMessage)}\""
                    : $"$\"{info.TypeName} must be at least {info.MinLength.Value} character(s). Got {{value.Length}}.\"";
                sb.AppendLine($"if (value.Length < {info.MinLength.Value})");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{minCode}\", {minMsgExpr});");
                sb.DecreaseIndent();
            }

            if (info.MaxLength.HasValue)
            {
                var maxCode = EscapeString(info.MaxLengthErrorCode ?? "LENGTH");
                var maxMsgExpr = info.MaxLengthErrorMessage is not null
                    ? $"\"{EscapeString(info.MaxLengthErrorMessage)}\""
                    : $"$\"{info.TypeName} must be at most {info.MaxLength.Value} character(s). Got {{value.Length}}.\"";
                sb.AppendLine($"if (value.Length > {info.MaxLength.Value})");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{maxCode}\", {maxMsgExpr});");
                sb.DecreaseIndent();
            }
            else
            {
                sb.AppendLine($"if (value.Length > 4096)");
                sb.IncreaseIndent();
                sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"LENGTH\", $\"{info.TypeName} must be at most 4096 character(s) (security limit). Got {{value.Length}}.\");");
                sb.DecreaseIndent();
            }
        }

        // URL validation via Uri.TryCreate (Fallback to string)
        if (info.DomainShortcut == "Url")
        {
            var schemes = new string[info.AllowedSchemes.Length];
            for (int i = 0; i < info.AllowedSchemes.Length; i++)
            {
                var schemeLit = Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(info.AllowedSchemes[i].ToLowerInvariant(), quote: true);
                schemes[i] = $"!string.Equals(uri.Scheme, {schemeLit}, global::System.StringComparison.OrdinalIgnoreCase)";
            }

            var condition = string.Join(" && ", schemes);
            var isDefaultHttp = info.AllowedSchemes.Length == 2 && info.AllowedSchemes[0] == "https" && info.AllowedSchemes[1] == "http";
            var schemeNames = isDefaultHttp
                ? "HTTP(S)"
                : EscapeString(string.Join("/", info.AllowedSchemes.Values).ToUpperInvariant());
            sb.AppendLine($"if (!global::System.Uri.TryCreate(value.ToString(), global::System.UriKind.Absolute, out var uri) || ({condition}))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"FORMAT\", \"{info.TypeName} must be a valid absolute {schemeNames} URL.\");");
            sb.DecreaseIndent();
        }

        // Regex validation
        for (int i = 0; i < info.RegexPatterns.Length; i++)
        {
            var regex = info.RegexPatterns[i];
            var fieldName = info.RegexPatterns.Length == 1 ? "ValidationRegex" : $"ValidationRegex{i + 1}";
            var errorCode = EscapeString(regex.ErrorCode ?? "FORMAT");
            var errorMsg = regex.ErrorMessage ?? $"{info.TypeName} has an invalid format.";
            sb.AppendLine("try");
            sb.OpenBrace();
            sb.AppendLine($"if (!{fieldName}.IsMatch(value))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"{errorCode}\", \"{EscapeString(errorMsg)}\");");
            sb.DecreaseIndent();
            sb.CloseBrace();
            sb.AppendLine("catch (global::System.Text.RegularExpressions.RegexMatchTimeoutException)");
            sb.OpenBrace();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"REGEX_TIMEOUT\", \"{info.TypeName} pattern validation timed out.\");");
            sb.CloseBrace();
        }

        if (info.DomainShortcut == "IBAN")
        {
            sb.AppendLine("if (!IsValidIban(value.ToString()))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"CHECKSUM\", \"{info.TypeName} check digits are invalid (ISO 13616 mod-97 failure).\");");
            sb.DecreaseIndent();
        }
        else if (info.DomainShortcut == "ISBN")
        {
            sb.AppendLine("if (!IsValidIsbn(value.ToString()))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"CHECKSUM\", \"{info.TypeName} check digit is invalid.\");");
            sb.DecreaseIndent();
        }
        else if (info.DomainShortcut == "VIN")
        {
            sb.AppendLine("if (!IsValidVin(value.ToString()))");
            sb.IncreaseIndent();
            sb.AppendLine($"return new global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError(\"CHECKSUM\", \"{info.TypeName} position-9 check digit is invalid (ISO 3779 failure).\");");
            sb.DecreaseIndent();
        }

        foreach (var validator in info.CustomValidators)
        {
            sb.OpenBrace();
            sb.AppendLine($"var customError = {validator}.Validate(value.ToString());");
            sb.AppendLine("if (customError.IsError)");
            sb.IncreaseIndent();
            sb.AppendLine("return customError;");
            sb.DecreaseIndent();
            sb.CloseBrace();
        }

        sb.AppendLine("return global::EricksonLopez.DomainPrimitives.Validation.PrimitiveError.None;");
        sb.CloseBrace();
        sb.AppendLine();
    }

    private static void GenerateValidationHelpers(SourceBuilder sb, StringPrimitiveTypeInfo info)
    {
        if (info.DomainShortcut == "IBAN")
        {
            sb.AppendLine("private static bool IsValidIban(string iban)");
            sb.OpenBrace();
            sb.AppendLine("if (string.IsNullOrWhiteSpace(iban) || iban.Length < 4 || iban.Length > 34) return false;");
            sb.AppendLine("string rearranged = iban.Substring(4) + iban.Substring(0, 4);");
            sb.AppendLine("int remainder = 0;");
            sb.AppendLine("for (int i = 0; i < rearranged.Length; i++)");
            sb.OpenBrace();
            sb.AppendLine("char c = rearranged[i];");
            sb.AppendLine("if (c >= '0' && c <= '9') remainder = (remainder * 10 + (c - '0')) % 97;");
            sb.AppendLine("else if (c >= 'A' && c <= 'Z') remainder = (remainder * 100 + (c - 'A' + 10)) % 97;");
            sb.AppendLine("else if (c >= 'a' && c <= 'z') remainder = (remainder * 100 + (c - 'a' + 10)) % 97;");
            sb.AppendLine("else return false;");
            sb.CloseBrace();
            sb.AppendLine("return remainder == 1;");
            sb.CloseBrace();
            sb.AppendLine();
        }
        else if (info.DomainShortcut == "ISBN")
        {
            sb.AppendLine("private static bool IsValidIsbn(string isbn)");
            sb.OpenBrace();
            sb.AppendLine("if (string.IsNullOrWhiteSpace(isbn) || isbn.Length > 64) return false;");
            sb.AppendLine("if (isbn.StartsWith(\"ISBN\", global::System.StringComparison.OrdinalIgnoreCase))");
            sb.OpenBrace();
            sb.AppendLine("int spaceIdx = isbn.IndexOf(' ');");
            sb.AppendLine("if (spaceIdx >= 0) isbn = isbn.Substring(spaceIdx + 1);");
            sb.CloseBrace();
            sb.AppendLine("global::System.Span<char> cleaned = stackalloc char[isbn.Length];");
            sb.AppendLine("int len = 0;");
            sb.AppendLine("for (int i = 0; i < isbn.Length; i++)");
            sb.OpenBrace();
            sb.AppendLine("char c = isbn[i];");
            sb.AppendLine("if ((c >= '0' && c <= '9') || c == 'X' || c == 'x') cleaned[len++] = c;");
            sb.CloseBrace();
            sb.AppendLine("if (len == 10)");
            sb.OpenBrace();
            sb.AppendLine("int sum = 0;");
            sb.AppendLine("for (int i = 0; i < 9; i++)");
            sb.OpenBrace();
            sb.AppendLine("if (cleaned[i] < '0' || cleaned[i] > '9') return false;");
            sb.AppendLine("sum += (cleaned[i] - '0') * (10 - i);");
            sb.CloseBrace();
            sb.AppendLine("char last = cleaned[9];");
            sb.AppendLine("int lastVal = (last == 'X' || last == 'x') ? 10 : (last >= '0' && last <= '9' ? last - '0' : -1);");
            sb.AppendLine("if (lastVal < 0) return false;");
            sb.AppendLine("sum += lastVal;");
            sb.AppendLine("return sum % 11 == 0;");
            sb.CloseBrace();
            sb.AppendLine("else if (len == 13)");
            sb.OpenBrace();
            sb.AppendLine("int sum = 0;");
            sb.AppendLine("for (int i = 0; i < 13; i++)");
            sb.OpenBrace();
            sb.AppendLine("if (cleaned[i] < '0' || cleaned[i] > '9') return false;");
            sb.AppendLine("int weight = (i % 2 == 0) ? 1 : 3;");
            sb.AppendLine("sum += (cleaned[i] - '0') * weight;");
            sb.CloseBrace();
            sb.AppendLine("return sum % 10 == 0;");
            sb.CloseBrace();
            sb.AppendLine("return false;");
            sb.CloseBrace();
            sb.AppendLine();
        }
        else if (info.DomainShortcut == "VIN")
        {
            sb.AppendLine("private static bool IsValidVin(string vin)");
            sb.OpenBrace();
            sb.AppendLine("if (string.IsNullOrWhiteSpace(vin) || vin.Length != 17) return false;");
            sb.AppendLine("global::System.ReadOnlySpan<int> weights = stackalloc int[17] { 8, 7, 6, 5, 4, 3, 2, 10, 0, 9, 8, 7, 6, 5, 4, 3, 2 };");
            sb.AppendLine("int sum = 0;");
            sb.AppendLine("for (int i = 0; i < 17; i++)");
            sb.OpenBrace();
            sb.AppendLine("char c = char.ToUpperInvariant(vin[i]);");
            sb.AppendLine("int val;");
            sb.AppendLine("if (c >= '0' && c <= '9') val = c - '0';");
            sb.AppendLine("else if (c >= 'A' && c <= 'H') val = c - 'A' + 1;");
            sb.AppendLine("else if (c >= 'J' && c <= 'N') val = c - 'J' + 1;");
            sb.AppendLine("else if (c == 'P') val = 7;");
            sb.AppendLine("else if (c == 'R') val = 9;");
            sb.AppendLine("else if (c >= 'S' && c <= 'Z') val = c - 'S' + 2;");
            sb.AppendLine("else return false;");
            sb.AppendLine("sum += val * weights[i];");
            sb.CloseBrace();
            sb.AppendLine("int remainder = sum % 11;");
            sb.AppendLine("char expectedCheck = remainder == 10 ? 'X' : (char)('0' + remainder);");
            sb.AppendLine("return char.ToUpperInvariant(vin[8]) == expectedCheck;");
            sb.CloseBrace();
            sb.AppendLine();
        }
    }
}
