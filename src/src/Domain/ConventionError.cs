using Purview.Results;

namespace Purview.EngineeringPlaybook.Domain;

/// <summary>
/// Why a convention could not be created from the values given.
/// </summary>
/// <remarks>
/// <para>
/// A rejected title is an expected outcome — a caller passed something a person typed — so it is a
/// value the caller must handle, not an exception. One union per operation family; one small record
/// per case, named as the fact it reports.
/// </para>
/// <para>
/// The <see langword="union"/> keyword boxes its value-type cases. That is the right trade here: an
/// error is created rarely, on a path that is about to stop. A value created per item on a hot path
/// would be a <c>[GenerateUnion]</c> type instead; <c>docs/wiki/foundations/Modelling-Closed-Sets.md</c>
/// states the rule.
/// </para>
/// </remarks>
[GenerateResult]
public readonly union ConventionError(ConventionTitleMissing, ConventionTitleTooLong);

/// <summary>The title is empty or whitespace.</summary>
public readonly record struct ConventionTitleMissing;

/// <summary>The title is longer than <see cref="Convention.MaxTitleLength"/>.</summary>
/// <param name="Length">The trimmed title's length.</param>
public readonly record struct ConventionTitleTooLong(int Length);
