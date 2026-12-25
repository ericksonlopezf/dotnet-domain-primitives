// Copyright © Erickson Lopez. MIT License.
#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;

namespace EricksonLopez.DomainPrimitives.Validation;

/// <summary>
/// Represents a single validation error from domain primitive validation.
/// A <see cref="PrimitiveError"/> is a zero-allocation value type — no heap allocation occurs
/// on either the error path or the success path (<see cref="None"/>).
/// </summary>
public readonly record struct PrimitiveError
{
    private readonly string? _code;
    private readonly string? _message;

    /// <summary>Gets the error code identifying the failure category.</summary>
    public string? Code
    {
        get => _code;
        init
        {
            _code = value;
            if (!string.IsNullOrWhiteSpace(value) && _message is null)
            {
                _message = string.Empty;
            }
        }
    }

    /// <summary>Gets the human-readable error message describing the failure.</summary>
    public string? Message
    {
        get => _message;
        init
        {
            _message = value;
            if (!string.IsNullOrWhiteSpace(value) && string.IsNullOrWhiteSpace(_code))
            {
                _code = "VALIDATION_ERROR";
            }
        }
    }

    /// <summary>
    /// Initializes a new instance of <see cref="PrimitiveError"/>.
    /// </summary>
    /// <param name="Code">The error code. If null or whitespace when message is provided, defaults to "VALIDATION_ERROR".</param>
    /// <param name="Message">The error message. If null when code is provided, defaults to empty string.</param>
    public PrimitiveError(string? Code, string? Message)
    {
        if (Code is null && Message is null)
        {
            _code = null;
            _message = null;
        }
        else if (string.IsNullOrWhiteSpace(Code) && string.IsNullOrWhiteSpace(Message))
        {
            _code = string.Empty;
            _message = string.Empty;
        }
        else
        {
            _code = string.IsNullOrWhiteSpace(Code) ? "VALIDATION_ERROR" : Code;
            _message = Message ?? string.Empty;
        }
    }

    /// <summary>
    /// Determines whether two <see cref="PrimitiveError"/> instances are equal.
    /// All non-error states (e.g. <see cref="None"/> and empty/whitespace pairs) compare equal.
    /// </summary>
    /// <param name="other">The <see cref="PrimitiveError"/> instance to compare with this instance.</param>
    /// <returns><see langword="true"/> if both instances represent equivalent error states; otherwise, <see langword="false"/>.</returns>
    public bool Equals(PrimitiveError other)
    {
        bool selfErr = IsError;
        bool otherErr = other.IsError;
        if (!selfErr && !otherErr)
        {
            return true;
        }

        if (selfErr != otherErr)
        {
            return false;
        }

        return string.Equals(_code, other._code, StringComparison.Ordinal)
            && string.Equals(_message, other._message, StringComparison.Ordinal);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        if (!IsError)
        {
            return 0;
        }

        unchecked
        {
            return ((_code?.GetHashCode() ?? 0) * 397) ^ (_message?.GetHashCode() ?? 0);
        }
    }

    /// <summary>
    /// Deconstructs the error into its constituent code and message.
    /// </summary>
    /// <param name="Code">When this method returns, contains the error code.</param>
    /// <param name="Message">When this method returns, contains the error message.</param>
    public void Deconstruct(out string? Code, out string? Message)
    {
        Code = _code;
        Message = _message;
    }

    /// <summary>
    /// Gets the empty <see cref="PrimitiveError"/> representing no validation error (a successful validation result).
    /// </summary>
    public static PrimitiveError None => default;

    /// <summary>
    /// Gets a value indicating whether this instance represents a validation error.
    /// Returns <c>false</c> for <see cref="None"/>.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Code), nameof(Message))]
    public bool IsError => (!string.IsNullOrWhiteSpace(_code) || !string.IsNullOrWhiteSpace(_message)) && _code is not null && _message is not null;

    /// <summary>
    /// Creates a new <see cref="PrimitiveError"/> with the given code and message.
    /// </summary>
    /// <param name="code">The error code (e.g., "LENGTH", "FORMAT"). Must not be null.</param>
    /// <param name="message">The human-readable error message. Must not be null.</param>
    /// <returns>A new error instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="message"/> is <see langword="null"/>.</exception>
    public static PrimitiveError Create(string code, string message)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(message);
        return new PrimitiveError(code, message);
    }
}





