// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;
using global::EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[StringPrimitive]
[CustomValidator<RejectBannedWordsValidator>]
public readonly partial record struct CustomValidatedString;
