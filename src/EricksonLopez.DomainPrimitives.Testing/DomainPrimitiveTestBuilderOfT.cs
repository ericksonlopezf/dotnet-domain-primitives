// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.DomainPrimitives.Validation;

namespace EricksonLopez.DomainPrimitives.Testing;

/// <summary>
/// Provides a fluent builder for constructing and validating domain primitive test fixtures
/// with additional scenario-specific validation predicates.
/// Instantiate via <see cref="DomainPrimitiveTestBuilder.For{TPrimitive, TValue}"/>.
/// </summary>
/// <remarks>
/// Consolidates fluent builder construction inside <c>EricksonLopez.DomainPrimitives.Testing</c>,
/// keeping <c>EricksonLopez.DomainPrimitives.Abstractions</c> a pure zero-allocation L0 contract assembly.
/// </remarks>
/// <typeparam name="TPrimitive">The domain primitive struct type to build.</typeparam>
/// <typeparam name="TValue">The underlying backing value type.</typeparam>
public sealed class DomainPrimitiveTestBuilder<TPrimitive, TValue>
    where TPrimitive : struct, IDomainPrimitive<TPrimitive, TValue>
    where TValue : notnull
{
    private TValue? _value;
    private bool _hasValue;
    private readonly List<Func<TValue, PrimitiveError>> _customRules = [];

    internal DomainPrimitiveTestBuilder() { }

    /// <summary>
    /// Configures the candidate backing value for the domain primitive under test.
    /// </summary>
    /// <param name="value">The raw value to validate and wrap.</param>
    /// <returns>The current builder instance for fluent chaining.</returns>
    public DomainPrimitiveTestBuilder<TPrimitive, TValue> WithValue(TValue value)
    {
        if (value is null)
        {
            _value = default;
            _hasValue = false;
            return this;
        }

        _value = value;
        _hasValue = true;
        return this;
    }

    /// <summary>
    /// Appends an additional scenario-specific validation predicate evaluated prior to <c>TPrimitive.Create</c>.
    /// </summary>
    /// <param name="predicate">A predicate returning <see langword="true"/> when the value satisfies the rule.</param>
    /// <param name="errorCode">The canonical error code emitted when <paramref name="predicate"/> returns <see langword="false"/>.</param>
    /// <param name="errorMessage">The human-readable error message emitted when <paramref name="predicate"/> returns <see langword="false"/>.</param>
    /// <returns>The current builder instance for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="predicate"/> is <see langword="null"/>.</exception>
    public DomainPrimitiveTestBuilder<TPrimitive, TValue> Must(Func<TValue, bool> predicate, string errorCode, string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        _customRules.Add(val => predicate(val) ? PrimitiveError.None : new PrimitiveError(errorCode, errorMessage));
        return this;
    }

    /// <summary>
    /// Evaluates configured rules and constructs the domain primitive instance, throwing on failure.
    /// </summary>
    /// <returns>The validated domain primitive instance.</returns>
    /// <exception cref="DomainPrimitiveValidationException">
    /// Thrown when no value was provided via <see cref="WithValue"/>, a custom rule fails, or the primitive invariant rejects the value.
    /// </exception>
    public TPrimitive BuildOrThrow()
    {
        if (!_hasValue || _value is null)
        {
            throw new DomainPrimitiveValidationException(
                new PrimitiveError("NULL_INPUT", "Value was not provided to DomainPrimitiveTestBuilder."),
                "value");
        }

        foreach (var rule in _customRules)
        {
            var err = rule(_value);
            if (err.IsError)
            {
                throw new DomainPrimitiveValidationException(err, "value");
            }
        }

        return TPrimitive.Create(_value);
    }

    /// <summary>
    /// Attempts to evaluate configured rules and construct the domain primitive instance without throwing exceptions.
    /// </summary>
    /// <param name="result">When this method returns <see langword="true"/>, contains the constructed primitive; otherwise, <see langword="default"/>.</param>
    /// <returns><see langword="true"/> if validation and construction succeeded; otherwise, <see langword="false"/>.</returns>
    public bool Build(out TPrimitive result) => Build(out result, out _);

    /// <summary>
    /// Attempts to evaluate configured rules and construct the domain primitive instance without throwing exceptions,
    /// returning the structured <see cref="PrimitiveError"/> on failure.
    /// </summary>
    /// <param name="result">When this method returns <see langword="true"/>, contains the constructed primitive; otherwise, <see langword="default"/>.</param>
    /// <param name="validationError">When this method returns <see langword="false"/>, contains the failure <see cref="PrimitiveError"/>; otherwise, <see cref="PrimitiveError.None"/>.</param>
    /// <returns><see langword="true"/> if validation and construction succeeded; otherwise, <see langword="false"/>.</returns>
    public bool Build(out TPrimitive result, out PrimitiveError validationError)
    {
        if (!_hasValue || _value is null)
        {
            result = default;
            validationError = new PrimitiveError("NULL_INPUT", "Value was not provided to DomainPrimitiveTestBuilder.");
            return false;
        }

        foreach (var rule in _customRules)
        {
            var err = rule(_value);
            if (err.IsError)
            {
                result = default;
                validationError = err;
                return false;
            }
        }

        return TPrimitive.TryCreate(_value, out result, out validationError);
    }
}
