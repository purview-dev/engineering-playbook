using Purview.EngineeringPlaybook.Builders;

namespace Purview.EngineeringPlaybook.Domain;

/// <summary>
/// Tests for <see cref="Convention"/>.
/// </summary>
public sealed class ConventionTests
{
	[Test]
	public async Task Create_GivenValidArguments_ReturnsTheConvention()
	{
		// Arrange
		var id = TestBuilder.ConventionId("build-enforced");
		EnforcedBy enforcement = new("ArchitectureTests");

		// Act
		var result = Convention.Create(id, "Architecture is a test", VerificationTier.Unit, enforcement);

		// Assert
		await Assert.That(result.IsSuccess).IsTrue();
		var convention = result.Value;
		await Assert.That(convention.Id).IsEqualTo(id);
		await Assert.That(convention.Title).IsEqualTo("Architecture is a test");
		await Assert.That(convention.Tier).IsEqualTo(VerificationTier.Unit);
		await Assert.That(convention.Enforcement).IsEqualTo(enforcement);
		await Assert.That(convention.EnforcedByBuild).IsTrue();
	}

	[Test]
	public async Task Create_GivenAPaddedTitle_TrimsIt()
	{
		// Arrange
		var id = TestBuilder.ConventionId();

		// Act
		var result = Convention.Create(
			id,
			"   Architecture is a test   ",
			VerificationTier.Unit,
			TestBuilder.Enforcement(byBuild: true)
		);

		// Assert
		await Assert.That(result.Value.Title).IsEqualTo("Architecture is a test");
	}

	[Test]
	[Arguments("")]
	[Arguments("   ")]
	[Arguments(null)]
	public async Task Create_GivenNoTitle_ReturnsTitleMissing(string? title)
	{
		// Arrange
		var id = TestBuilder.ConventionId();

		// Act
		var result = Convention.Create(id, title, VerificationTier.Unit, TestBuilder.Enforcement(byBuild: true));

		// Assert
		await Assert.That(result.IsFailure).IsTrue();
		await Assert.That(result.Error is ConventionTitleMissing).IsTrue();
	}

	[Test]
	public async Task Create_GivenATitleLongerThanTheMaximum_ReturnsTitleTooLong()
	{
		// Arrange
		var id = TestBuilder.ConventionId();
		string title = new('a', Convention.MaxTitleLength + 1);

		// Act
		var result = Convention.Create(id, title, VerificationTier.Unit, TestBuilder.Enforcement(byBuild: true));

		// Assert
		await Assert.That(result.Error is ConventionTitleTooLong { Length: Convention.MaxTitleLength + 1 }).IsTrue();
	}

	[Test]
	public async Task Create_GivenNoId_Throws()
	{
		// Arrange
		// Act
		// A null argument is a programming error, not an expected outcome, so it is still thrown.
		static void Act() =>
			Convention.Create(null!, "Architecture is a test", VerificationTier.Unit, new ReviewObligation());

		// Assert
		await Assert.That(Act).Throws<ArgumentNullException>();
	}

	[Test]
	public async Task Hydrate_GivenValuesCreateWouldReject_ReturnsThemUnvalidated()
	{
		// Arrange
		var id = ConventionId.Hydrate("Not-A-Slug");

		// Act
		var convention = Convention.Hydrate(id, "  untrimmed  ", VerificationTier.Integration, new ReviewObligation());

		// Assert
		await Assert.That(convention.Title).IsEqualTo("  untrimmed  ");
		await Assert.That(convention.Tier).IsEqualTo(VerificationTier.Integration);
		await Assert.That(convention.EnforcedByBuild).IsFalse();
	}
}
