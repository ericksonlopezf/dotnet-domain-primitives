// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics.Metrics;

namespace EricksonLopez.DomainPrimitives.Diagnostics;

/// <summary>
/// Provides OpenTelemetry metrics for Domain Primitives, specifically tracking
/// validation success and failure rates.
/// </summary>
/// <remarks>
/// These metrics are provided by <c>EricksonLopez.DomainPrimitives</c> (Core package).
/// Abstractions contains only: attributes, marker interfaces, and <c>PrimitiveError</c>.
/// This separation has been in place since v1.0.0.
/// </remarks>
public static class DomainPrimitivesMetrics
{
    /// <summary>Gets the name of the <see cref="System.Diagnostics.Metrics.Meter"/> for domain primitive metrics.</summary>
    public static readonly string MeterName = DomainPrimitivesDiagnostics.Meter.Name;
    private static readonly Meter Meter = DomainPrimitivesDiagnostics.Meter;

    private static readonly Counter<long> ValidationSuccessCounter = Meter.CreateCounter<long>(
        "domain_primitive.validation.success",
        description: "Number of successfully validated domain primitives.");

    private static readonly Counter<long> ValidationFailureCounter = Meter.CreateCounter<long>(
        "domain_primitive.validation.failure",
        description: "Number of domain primitives that failed validation.");

    private static readonly Counter<long> CreationCounter = Meter.CreateCounter<long>(
        "domain_primitive.creation",
        description: "Number of domain primitives successfully created by type.");

    private static volatile bool _isEnabled = true;

    /// <summary>Gets or sets a value indicating whether metrics collection is globally active.</summary>
    /// <value><see langword="true"/> if metrics collection is enabled; otherwise, <see langword="false"/>. The default value is <see langword="true"/>.</value>
    public static bool IsEnabled
    {
        get => _isEnabled;
        set => _isEnabled = value;
    }

    /// <summary>
    /// Records the successful creation of a domain primitive instance.
    /// </summary>
    /// <param name="primitiveName">The name of the primitive type.</param>
    public static void RecordCreation(string primitiveName)
    {
        if (!IsEnabled) return;
        var tags = new System.Diagnostics.TagList { { "primitive_type", primitiveName } };
        CreationCounter.Add(1, tags);
    }

    /// <summary>
    /// Records a successful validation of a domain primitive.
    /// </summary>
    /// <param name="primitiveName">The name of the primitive type (e.g. 'EmailAddress').</param>
    public static void RecordValidationSuccess(string primitiveName)
    {
        if (!IsEnabled) return;
        var tags = new System.Diagnostics.TagList { { "primitive_type", primitiveName } };
        ValidationSuccessCounter.Add(1, tags);
        DomainPrimitivesDiagnostics.WriteValidationSuccess(primitiveName);
    }

    /// <summary>
    /// Records a validation failure for a domain primitive.
    /// </summary>
    /// <param name="primitiveName">The name of the primitive type.</param>
    /// <param name="errorType">The type of error (e.g. 'Format', 'Length').</param>
    /// <param name="errorMessage">The detailed error message.</param>
    public static void RecordValidationFailure(string primitiveName, string errorType, string errorMessage)
    {
        if (!IsEnabled) return;
        var tags = new System.Diagnostics.TagList
        {
            { "primitive_type", primitiveName },
            { "error_type", errorType }
        };
        ValidationFailureCounter.Add(1, tags);
        DomainPrimitivesDiagnostics.WriteValidationFailure(primitiveName, errorType, errorMessage);
    }

    /// <summary>
    /// Attempts to create a domain primitive while automatically emitting OpenTelemetry counters and <see cref="System.Diagnostics.DiagnosticListener"/> events.
    /// </summary>
    /// <typeparam name="TPrimitive">The domain primitive struct type to create.</typeparam>
    /// <typeparam name="TValue">The underlying backing value type of <typeparamref name="TPrimitive"/>.</typeparam>
    /// <param name="value">The raw value to normalize and validate.</param>
    /// <param name="result">
    /// When this method returns <see langword="true"/>, contains the created <typeparamref name="TPrimitive"/>;
    /// otherwise, <see langword="default"/>.
    /// </param>
    /// <param name="validationError">
    /// When this method returns <see langword="false"/>, contains the structured <see cref="Validation.PrimitiveError"/>
    /// describing the validation failure; otherwise, <see cref="Validation.PrimitiveError.None"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if <typeparamref name="TPrimitive"/> was created successfully; otherwise, <see langword="false"/>.
    /// </returns>
    public static bool TryCreateWithTelemetry<TPrimitive, TValue>(
        TValue value,
        out TPrimitive result,
        out Validation.PrimitiveError validationError)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        if (TPrimitive.TryCreate(value, out result, out validationError))
        {
            RecordCreation(TPrimitive.PrimitiveName);
            RecordValidationSuccess(TPrimitive.PrimitiveName);
            return true;
        }

        RecordValidationFailure(
            TPrimitive.PrimitiveName,
            validationError.Code ?? "VALIDATION_FAILED",
            validationError.Message ?? "Validation failed.");
        return false;
    }

    /// <summary>
    /// Creates a domain primitive while automatically emitting OpenTelemetry counters and <see cref="System.Diagnostics.DiagnosticListener"/> events.
    /// </summary>
    /// <typeparam name="TPrimitive">The domain primitive struct type to create.</typeparam>
    /// <typeparam name="TValue">The underlying backing value type of <typeparamref name="TPrimitive"/>.</typeparam>
    /// <param name="value">The raw value to normalize and validate.</param>
    /// <returns>A validated <typeparamref name="TPrimitive"/> instance wrapping <paramref name="value"/>.</returns>
    /// <exception cref="DomainPrimitiveValidationException">
    /// <paramref name="value"/> fails the domain primitive's validation rules.
    /// </exception>
    public static TPrimitive CreateWithTelemetry<TPrimitive, TValue>(TValue value)
        where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull
    {
        if (TryCreateWithTelemetry<TPrimitive, TValue>(value, out var result, out var error))
        {
            return result;
        }

        throw new DomainPrimitiveValidationException(error);
    }
}

