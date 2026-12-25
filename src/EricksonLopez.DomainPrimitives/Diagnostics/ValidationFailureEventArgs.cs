// Copyright © Erickson Lopez. MIT License.

using System.Diagnostics.CodeAnalysis;

namespace EricksonLopez.DomainPrimitives.Diagnostics;

/// <summary>Represents event arguments describing a domain primitive validation failure.</summary>
/// <param name="PrimitiveName">The name of the domain primitive type that failed validation (e.g., <c>"EmailAddress"</c>).</param>
/// <param name="ErrorType">The error code identifying the failure category (e.g., <c>"FORMAT"</c>, <c>"LENGTH"</c>).</param>
/// <param name="ErrorMessage">The human-readable description of the validation failure.</param>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Intentional public EventHandler<ValidationFailureEventArgs> contract preserved from v3.0.0 without inheriting legacy EventArgs on a readonly record struct.")]
public readonly record struct ValidationFailureEventArgs(string PrimitiveName, string ErrorType, string ErrorMessage);
