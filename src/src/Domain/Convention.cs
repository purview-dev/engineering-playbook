using Purview.Results;

namespace Purview.EngineeringPlaybook.Domain;

/// <summary>
/// A single engineering convention recorded by the playbook.
/// </summary>
/// <remarks>
/// <see cref="Enforcement"/> is not decoration. A convention the build refuses to let you break and a
/// convention a reviewer has to notice are different promises, and the playbook states which one it is
/// making. See <c>docs/wiki/Home.md</c>.
/// </remarks>
public sealed record Convention
{
	/// <summary>The longest accepted title.</summary>
	public const int MaxTitleLength = 120;

	Convention(ConventionId id, string title, VerificationTier tier, Enforcement enforcement)
	{
		Id = id;
		Title = title;
		Tier = tier;
		Enforcement = enforcement;
	}

	/// <summary>The convention's stable identifier.</summary>
	public ConventionId Id { get; }

	/// <summary>The one-line statement of the convention.</summary>
	public string Title { get; }

	/// <summary>The tier the convention is proved in.</summary>
	public VerificationTier Tier { get; }

	/// <summary>How the convention is kept true.</summary>
	public Enforcement Enforcement { get; }

	/// <summary>Whether the build refuses a change that breaks the convention.</summary>
	public bool EnforcedByBuild => Enforcement is EnforcedBy;

	/// <summary>
	/// Creates a convention, validating its title and normalising its surrounding whitespace.
	/// </summary>
	/// <param name="id">The convention's identifier.</param>
	/// <param name="title">The one-line statement of the convention.</param>
	/// <param name="tier">The tier the convention is proved in.</param>
	/// <param name="enforcement">How the convention is kept true.</param>
	/// <returns>The validated convention, or why the title was rejected.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="id"/> or <paramref name="enforcement"/> is <see langword="null"/>.</exception>
	/// <remarks>
	/// A rejected title is returned, because a person typed it; a <see langword="null"/> argument is
	/// thrown, because only a bug passes one. That line — expected outcome or programming error — is the
	/// one <c>Purview.Results</c> draws.
	/// </remarks>
	public static Result<Convention, ConventionError> Create(
		ConventionId id,
		string? title,
		VerificationTier tier,
		Enforcement enforcement
	)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(enforcement);

		if (string.IsNullOrWhiteSpace(title))
		{
			return new ConventionTitleMissing().AsFailure<Convention>();
		}

		var normalised = title.Trim();
		if (normalised.Length > MaxTitleLength)
		{
			return new ConventionTitleTooLong(normalised.Length).AsFailure<Convention>();
		}

		return new Convention(id, normalised, tier, enforcement);
	}

	/// <summary>
	/// Rebuilds a convention from values that are already known to be valid.
	/// </summary>
	/// <param name="id">The convention's identifier.</param>
	/// <param name="title">The convention's title.</param>
	/// <param name="tier">The tier the convention is proved in.</param>
	/// <param name="enforcement">How the convention is kept true.</param>
	/// <returns>The convention.</returns>
	public static Convention Hydrate(ConventionId id, string title, VerificationTier tier, Enforcement enforcement) =>
		new(id, title, tier, enforcement);
}
