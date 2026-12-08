namespace Purview.EngineeringPlaybook.Domain;

/// <summary>
/// Tests for <see cref="Enforcement"/>.
/// </summary>
/// <remarks>
/// The closed set itself is proved by the compiler, not by a test: <see cref="Enforcement.Describe"/> has
/// no discard arm, so a third case fails the build (CS8509, an error under the SDK's warnings-as-errors).
/// These tests prove what each existing case says.
/// </remarks>
public sealed class EnforcementTests
{
	[Test]
	public async Task Describe_GivenAMechanism_NamesIt()
	{
		// Arrange
		Enforcement enforcement = new EnforcedBy("DependencyDirectionTests");

		// Act
		var description = enforcement.Describe();

		// Assert
		await Assert.That(description).IsEqualTo("enforced by DependencyDirectionTests");
	}

	[Test]
	public async Task Describe_GivenAReviewObligation_SaysSo()
	{
		// Arrange
		Enforcement enforcement = new ReviewObligation();

		// Act
		var description = enforcement.Describe();

		// Assert
		await Assert.That(description).IsEqualTo("a review obligation");
	}

	[Test]
	public async Task Equality_GivenTwoEnforcementsByTheSameMechanism_AreEqual()
	{
		// Arrange
		EnforcedBy first = new("DocumentationTests");
		EnforcedBy second = new("DocumentationTests");

		// Act
		// Assert
		await Assert.That(first).IsEqualTo(second);
	}
}
