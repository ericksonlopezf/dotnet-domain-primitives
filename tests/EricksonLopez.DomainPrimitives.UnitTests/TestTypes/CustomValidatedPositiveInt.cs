// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;
using global::EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[NumericPrimitive<int>]
[CustomValidator<StrictPositiveIntValidator>]
public readonly partial record struct CustomValidatedPositiveInt;
