using Purview.Results;

namespace Purview.EngineeringPlaybook.Domain;

/// <summary>
/// The stable, human-readable identifier of a convention.
/// </summary>
/// <remarks>
/// A value object: it is constructed only through <see cref="Create"/> (which validates) or
/// <see cref="Hydrate"/> (which trusts a value that already round-tripped through a boundary), and it
/// compares by value because it is a <see langword="record"/>.
/// </remarks>
public sealed record ConventionId
{
	/// <summary>The longest accepted identifier.</summary>
	public const int MaxLength = 64;

	ConventionId(string value) => Value = value;

	/// <summary>The canonical, URL-safe form of the identifier.</summary>
	public string Value { get; }

	/// <summary>
	/// Creates an identifier, rejecting anything that is not a lowercase, hyphen-separated slug.
	/// </summary>
	/// <param name="value">The candidate identifier.</param>
	/// <returns>The identifier, or the rule the value broke.</returns>
	/// <remarks>
	/// A rejected value is an expected outcome, so it is returned rather than thrown: the caller decides
	/// what a bad identifier means where it came from. See <see cref="ConventionIdError"/>.
	/// </remarks>
	public static Result<ConventionId, ConventionIdError> Create(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return new ConventionIdMissing().AsFailure<ConventionId>();
		}

		if (value.Length > MaxLength)
		{
			return new ConventionIdTooLong(value.Length).AsFailure<ConventionId>();
		}

		if (value[0] == '-' || value[^1] == '-' || !value.All(IsSlugCharacter))
		{
			return new ConventionIdMalformed(value).AsFailure<ConventionId>();
		}

		return new ConventionId(value);
	}

	/// <summary>
	/// Rebuilds an identifier from a value that is already known to be valid.
	/// </summary>
	/// <remarks>
	/// Hydration is deliberately not validation: it exists for values that have already passed
	/// <see cref="Create"/> in this process, or that were produced by a trusted boundary. A
	/// <see langword="null"/> or empty value is still rejected, and thrown rather than returned, because a
	/// hydrated identifier that holds nothing is a bug rather than a data-quality problem.
	/// </remarks>
	/// <param name="value">A value that is already known to be a valid slug.</param>
	/// <returns>The identifier.</returns>
	/// <exception cref="ArgumentException">The value is null, empty or whitespace.</exception>
	public static ConventionId Hydrate(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException("A hydrated convention identifier cannot be empty.", nameof(value));
		}

		// The value is already known to be valid, so we don't need to validate it again.
		return new(value);
	}

	/// <inheritdoc />
	public override string ToString() => Value;

	/// <summary>Whether a character may appear in a slug.</summary>
	/// <param name="character">The character.</param>
	/// <returns>True for a lowercase ASCII letter, a digit or a hyphen.</returns>
	static bool IsSlugCharacter(char character) => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
}
