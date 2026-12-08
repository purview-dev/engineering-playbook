using Purview.EngineeringPlaybook.Domain;
using Purview.Results;

namespace Purview.EngineeringPlaybook.Application;

/// <summary>
/// Why the catalogue refused an operation.
/// </summary>
/// <remarks>
/// A union with one case is still the right shape: the operation's failures are named as a set, so the
/// next one — a convention that may not be retired while a page cites it, say — is a new case that every
/// caller's exhaustive <see langword="switch"/> is told about, rather than a new exception nobody catches.
/// </remarks>
[GenerateResult]
public readonly union CatalogueError(ConventionAlreadyRegistered);

/// <summary>A convention with this identifier is already in the catalogue.</summary>
/// <param name="Id">The identifier that is already in use.</param>
public readonly record struct ConventionAlreadyRegistered(ConventionId Id);
