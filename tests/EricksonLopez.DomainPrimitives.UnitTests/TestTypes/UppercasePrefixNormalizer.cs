// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

public sealed class UppercasePrefixNormalizer : INormalizer<string>
{
    public static string Normalize(string value) => "PREFIX_" + (value?.Trim().ToUpperInvariant() ?? string.Empty);
}
