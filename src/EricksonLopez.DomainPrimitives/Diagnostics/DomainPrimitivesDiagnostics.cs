// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Metrics;

namespace EricksonLopez.DomainPrimitives.Diagnostics;

/// <summary>
/// Provides <see cref="DiagnosticListener"/> integration and OpenTelemetry metrics for domain primitives.
/// </summary>
/// <remarks>
/// Provides <see cref="DiagnosticListener"/> and <see cref="Meter"/> integration
/// as part of <c>EricksonLopez.DomainPrimitives</c> (Core package).
/// Abstractions contains only: attributes, marker interfaces, and <c>PrimitiveError</c>.
/// This separation has been in place since v1.0.0.
/// </remarks>
public static class DomainPrimitivesDiagnostics
{
    /// <summary>Gets the name of the <see cref="DiagnosticListener"/> for events.</summary>
    public static readonly string ListenerName = "EricksonLopez.DomainPrimitives";

    /// <summary>Gets the <see cref="DiagnosticListener"/> instance that emits events.</summary>
    public static readonly DiagnosticListener Source = new(ListenerName);

    /// <summary>Gets the <see cref="Meter"/> for domain primitive metrics.</summary>
    public static readonly Meter Meter = new(
        "EricksonLopez.DomainPrimitives",
        typeof(DomainPrimitivesDiagnostics).Assembly.GetName().Version?.ToString(3) ?? "4.0.0");

    /// <summary>Represents payload carried by a validation failure diagnostic event.</summary>
    /// <param name="PrimitiveName">The name of the domain primitive type that failed validation (e.g., <c>"EmailAddress"</c>).</param>
    /// <param name="ErrorType">The error code identifying the failure category (e.g., <c>"FORMAT"</c>, <c>"LENGTH"</c>).</param>
    /// <param name="ErrorMessage">The human-readable description of the validation failure.</param>
    public readonly record struct ValidationFailurePayload(string PrimitiveName, string ErrorType, string ErrorMessage);

    /// <summary>Represents payload carried by a validation success diagnostic event.</summary>
    /// <param name="PrimitiveName">The name of the domain primitive type that was successfully validated (e.g., <c>"EmailAddress"</c>).</param>
    public readonly record struct ValidationSuccessPayload(string PrimitiveName);

    /// <summary>
    /// Writes a validation success event to the <see cref="DiagnosticListener"/> if any listener is subscribed.
    /// </summary>
    /// <param name="primitiveName">The name of the domain primitive type that was successfully validated.</param>
    public static void WriteValidationSuccess(string primitiveName)
    {
        if (Source.IsEnabled("ValidationSuccess"))
        {
            WritePayload("ValidationSuccess", new ValidationSuccessPayload(primitiveName));
        }
    }

    /// <summary>
    /// Writes a validation failure event to the <see cref="DiagnosticListener"/> and notifies
    /// <see cref="DomainPrimitiveEventSource.OnValidationFailed"/> subscribers.
    /// </summary>
    /// <param name="primitiveName">The name of the domain primitive type that failed validation.</param>
    /// <param name="errorType">The error code identifying the failure category (e.g., <c>"FORMAT"</c>).</param>
    /// <param name="errorMessage">The human-readable description of the validation failure.</param>
    public static void WriteValidationFailure(string primitiveName, string errorType, string errorMessage)
    {
        if (Source.IsEnabled("ValidationFailure"))
        {
            WritePayload("ValidationFailure", new ValidationFailurePayload(primitiveName, errorType, errorMessage));
        }

        DomainPrimitiveEventSource.NotifyValidationFailed(primitiveName, errorType, errorMessage);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026",
        Justification = "Calls generic DiagnosticSource.Write<TPayload> where TPayload is a concrete readonly record struct whose properties are exclusively System.String (no derived types or nested object graphs), and PublicProperties of TPayload are statically preserved by [DynamicallyAccessedMembers].")]
    private static void WritePayload<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TPayload>(
        string eventName,
        TPayload payload)
    {
        Source.Write(eventName, payload);
    }
}


