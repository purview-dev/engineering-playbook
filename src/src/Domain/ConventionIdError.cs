using Purview.Results;

namespace Purview.EngineeringPlaybook.Domain;

/// <summary>
/// Why a value is not a convention identifier.
/// </summary>
/// <remarks>
/// The cases are separate so a caller can say which rule failed — an empty value, a long one, or one
/// that is not a lowercase, hyphen-separated slug — without parsing a message.
/// </remarks>
[GenerateResult]
public readonly union ConventionIdError(ConventionIdMissing, ConventionIdTooLong, ConventionIdMalformed);

/// <summary>The value is empty or whitespace.</summary>
public readonly record struct ConventionIdMissing;

/// <summary>The value is longer than <see cref="ConventionId.MaxLength"/>.</summary>
/// <param name="Length">The value's length.</param>
public readonly record struct ConventionIdTooLong(int Length);

/// <summary>The value is not a lowercase, hyphen-separated slug.</summary>
/// <param name="Value">The rejected value.</param>
public readonly record struct ConventionIdMalformed(string Value);
