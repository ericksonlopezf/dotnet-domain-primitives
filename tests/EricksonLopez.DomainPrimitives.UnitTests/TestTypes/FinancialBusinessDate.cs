// Copyright © Erickson Lopez. MIT License.
using global::EricksonLopez.DomainPrimitives;

namespace EricksonLopez.DomainPrimitives.UnitTests.TestTypes;

[BusinessDate(AllowWeekends = false)]
public readonly partial record struct FinancialBusinessDate;
