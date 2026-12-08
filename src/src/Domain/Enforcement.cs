namespace Purview.EngineeringPlaybook.Domain;

/// <summary>
/// How a convention is kept true: by a mechanism the build runs, or by a reviewer.
/// </summary>
/// <remarks>
/// <para>
/// This is the playbook's central distinction, and it is a closed set: a rule is either enforced or a
/// review obligation, and nothing outside this assembly may add a third answer. That is exactly what
/// the C# 15 <see langword="closed"/> modifier states — the type is implicitly abstract, its direct
/// descendants must be declared in this assembly, and a <see langword="switch"/> that handles both is
/// exhaustive with no discard arm. See <c>docs/wiki/foundations/Modelling-Closed-Sets.md</c>.
/// </para>
/// <para>
/// It is a hierarchy rather than a union because the cases are this domain's own types, written for
/// this purpose; a union combines types that already exist. It is not an <see langword="enum"/>
/// because one case carries data — the mechanism that does the enforcing.
/// </para>
/// <para>
/// The cases are top-level types in this file rather than nested ones: the SDK makes an externally
/// visible nested type a build error (<c>CA1034</c>), and one file per closed set keeps the whole set
/// readable at once.
/// </para>
/// </remarks>
public closed record Enforcement
{
	/// <summary>Describes the enforcement in one line, for a page or a report.</summary>
	/// <returns>The description.</returns>
	/// <remarks>
	/// The switch has no discard arm on purpose. Adding a third case to <see cref="Enforcement"/> makes
	/// this method fail to compile until it handles it, which is the guarantee a discard would throw away.
	/// </remarks>
	public string Describe() =>
		this switch
		{
			EnforcedBy enforced => $"enforced by {enforced.Mechanism}",
			ReviewObligation => "a review obligation",
		};
}

/// <summary>A mechanism the build runs refuses a change that breaks the convention.</summary>
/// <param name="Mechanism">The test, analyzer or build check that does it, by name.</param>
public sealed record EnforcedBy(string Mechanism) : Enforcement;

/// <summary>No build refuses the change; a reviewer has to notice it.</summary>
public sealed record ReviewObligation : Enforcement;
