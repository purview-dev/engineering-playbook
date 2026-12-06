namespace Purview.EngineeringPlaybook.Repository;

/// <summary>
/// Holds this repository to the four rules it states for <c>Directory.Packages.props</c>, by running the
/// skill's checker over the files it ships.
/// </summary>
/// <remarks>
/// <para>
/// The rules are stated on <c>docs/wiki/foundations/Dependency-Versions.md</c> and worked through in
/// <c>skills/purview-central-package-management</c>. This class is what makes the statement true of
/// this repository rather than aspirational: the root file, the template a repository copies, and the
/// sample that demonstrates the ownership rule are all checked on every test run.
/// </para>
/// <para>
/// The checker is one Node script rather than a second implementation here, so what a consumer runs
/// and what the build runs are the same code. Where Node is absent these tests skip with a reason,
/// exactly as the harvest script tests do.
/// </para>
/// </remarks>
public sealed class PackageVersionFileTests
{
	/// <summary>The file a repository keeps its versions in.</summary>
	const string PropsFile = "Directory.Packages.props";

	/// <summary>The checker under test.</summary>
	static string ScriptPath => NodeScript.Path("purview-central-package-management", "scripts", "versions.mjs");

	[Test]
	public async Task FilesThePlaybookShips_GivenTheFourRules_ReportNoFindings(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		// The three files a reader copies from: this repository's own, the template, and the sample
		// that keeps Npgsql off the EF Core property because it is not Microsoft's to move.
		string[] files = [PropsFile, Path.Combine("templates", PropsFile), Path.Combine("samples", PropsFile)];

		// Act
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", .. files],
			RepositoryLayout.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because($"{result.StandardOutput}\n{result.StandardError}");
		await Assert.That(result.StandardOutput).Contains("no findings");
	}

	[Test]
	public async Task Write_GivenAnUnsortedGroup_SortsItAndTakesTheCommentWithTheItem(
		CancellationToken cancellationToken
	)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<ItemGroup Label="Testing">
					<PackageVersion Include="TUnit" Version="1.0.0" />
					<!-- Bogus has no family, so it keeps its literal version. -->
					<PackageVersion Include="Bogus" Version="35.6.5" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--write", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		// The comment explains Bogus, so it moves with Bogus. Sorting the items without it would
		// leave the explanation attached to whichever package happened to land underneath it.
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardOutput);
		var written = await File.ReadAllLinesAsync(workspace.FilePath, cancellationToken);
		await Assert.That(written[2]).Contains("Bogus has no family");
		await Assert.That(written[3]).Contains("\"Bogus\"");
		await Assert.That(written[4]).Contains("\"TUnit\"");
	}

	[Test]
	public async Task Write_GivenAFileItAlreadySorted_ChangesNothing(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<ItemGroup Label="Testing">
					<PackageVersion Include="Bogus" Version="35.6.5" />
					<PackageVersion Include="TUnit" Version="1.0.0" />
				</ItemGroup>
			</Project>
			"""
		);
		var before = await File.ReadAllTextAsync(workspace.FilePath, cancellationToken);

		// Act
		// Idempotence is what lets the check run in a pipeline: a second run that reformatted would
		// make the check a source of diffs rather than a gate.
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--write", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardOutput);
		await Assert.That(await File.ReadAllTextAsync(workspace.FilePath, cancellationToken)).IsEqualTo(before);
	}

	[Test]
	public async Task Owner_GivenAPropertyCoveringTwoProducts_IsReported(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<PropertyGroup Label="Aspire Versions">
					<AspireVersion>17.0.0</AspireVersion>
				</PropertyGroup>
				<ItemGroup Label="Aspire">
					<PackageVersion Include="Aspire.Hosting.AppHost" Version="$(AspireVersion)" />
					<PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="$(AspireVersion)" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		// Npgsql owns that package. Putting it on Aspire's property makes an Aspire release a
		// dependency of Npgsql's, so a bump of either silently moves the other.
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardOutput).Contains("PVL0007");
		await Assert.That(result.StandardOutput).Contains("npgsql");
	}

	[Test]
	public async Task Owner_GivenAProviderPublishedForAnotherProduct_IsNotReported(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<PropertyGroup Label="Aspire Versions">
					<AspireVersion>17.0.0</AspireVersion>
				</PropertyGroup>
				<ItemGroup Label="Aspire">
					<PackageVersion Include="Aspire.Hosting.AppHost" Version="$(AspireVersion)" />
					<PackageVersion Include="Aspire.Npgsql.EntityFrameworkCore.PostgreSQL" Version="$(AspireVersion)" />
				</ItemGroup>
				<ItemGroup Label="Entity Framework Core">
					<PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="17.0.0" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		// The two packages name the same technology and, here, carry the same number. Only one of
		// them belongs to Aspire. A checker that matched on the name would demand both move together,
		// which is the failure the ownership rule exists to prevent.
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardOutput);
	}

	[Test]
	public async Task Group_GivenNoLabelAndNoComment_IsReported(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<ItemGroup>
					<PackageVersion Include="Bogus" Version="35.6.5" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardOutput).Contains("PVL0001");
	}

	[Test]
	public async Task Family_GivenTwoPackagesOfOneProductOnOneNumber_ReportsTheHoist(
		CancellationToken cancellationToken
	)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<ItemGroup Label="Entity Framework Core">
					<PackageVersion Include="Microsoft.EntityFrameworkCore" Version="10.0.14" />
					<PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.14" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		// The same number written twice is a partial bump waiting to happen: one of the two is
		// edited, the other is not, and the mismatch restores cleanly.
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardOutput).Contains("PVL0010");
		await Assert.That(result.StandardOutput).Contains("EntityFrameworkCoreVersion");
	}

	[Test]
	public async Task Product_GivenTwoProductsUnderOnePublisher_ReportsOneHoistEach(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		// Four packages, one publisher, two products, one number. `Purview` is the publisher, not the
		// product: `Purview.ZodSharp` and `Purview.ValueObjects` ship on their own schedules, so a
		// `$(PurviewVersion)` covering all four would couple two release trains.
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<ItemGroup Label="Purview">
					<PackageVersion Include="Purview.ZodSharp" Version="1.0.0" />
					<PackageVersion Include="Purview.ZodSharp.AspNetCore" Version="1.0.0" />
					<PackageVersion Include="Purview.ValueObjects" Version="1.0.0" />
					<PackageVersion Include="Purview.ValueObjects.EFCore" Version="1.0.0" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardOutput).Contains("$PurviewZodSharpVersion");
		await Assert.That(result.StandardOutput).Contains("$PurviewValueObjectsVersion");
		await Assert
			.That(result.StandardOutput.Contains("declare $PurviewVersion once", StringComparison.Ordinal))
			.IsFalse()
			.Because(result.StandardOutput);
	}

	[Test]
	public async Task Product_GivenAPropertyPerProduct_LeavesTheOtherProductAlone(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		// `Purview.Unions` happens to sit on 1.0.0 while `$(PurviewValueObjectsVersion)` is 2.0.1. That
		// is a coincidence across products, not a reason to join the property or to explain an exception.
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<PropertyGroup Label="Purview Versions">
					<PurviewValueObjectsVersion>2.0.1</PurviewValueObjectsVersion>
					<PurviewZodSharpVersion>1.0.0</PurviewZodSharpVersion>
				</PropertyGroup>
				<ItemGroup Label="Purview">
					<PackageVersion Include="Purview.Unions" Version="1.0.0" />
					<PackageVersion Include="Purview.ValueObjects" Version="$(PurviewValueObjectsVersion)" />
					<PackageVersion Include="Purview.ValueObjects.EFCore" Version="$(PurviewValueObjectsVersion)" />
					<PackageVersion Include="Purview.ZodSharp" Version="$(PurviewZodSharpVersion)" />
					<PackageVersion Include="Purview.ZodSharp.AspNetCore" Version="$(PurviewZodSharpVersion)" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardOutput);
	}

	[Test]
	public async Task Product_GivenAPropertyWithOnePackage_CatchesItsSiblingAndNotTheNextProduct(
		CancellationToken cancellationToken
	)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		// One package on the property, so the family is the namespace above it. `Purview.Telemetry.Abstractions`
		// is in that namespace and restates the number; `Purview.ValueObjects` is a different product that
		// happens to carry the same number, and must be left alone.
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<PropertyGroup Label="Purview Versions">
					<PurviewTelemetryVersion>6.0.1</PurviewTelemetryVersion>
				</PropertyGroup>
				<ItemGroup Label="Purview">
					<PackageVersion Include="Purview.Telemetry.Abstractions" Version="6.0.1" />
					<PackageVersion Include="Purview.Telemetry.SourceGenerator" Version="$(PurviewTelemetryVersion)" />
					<PackageVersion Include="Purview.ValueObjects" Version="6.0.1" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--check", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardOutput).Contains("Purview.Telemetry.Abstractions");
		await Assert.That(result.StandardOutput).Contains("PVL0008");
		await Assert
			.That(result.StandardOutput.Contains("Purview.ValueObjects", StringComparison.Ordinal))
			.IsFalse()
			.Because(result.StandardOutput);
	}

	[Test]
	public async Task Arguments_GivenAnUnknownOne_FailsRatherThanGuessing(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = PropsWorkspace.Create(
			"""
			<Project>
				<ItemGroup Label="Testing">
					<PackageVersion Include="Bogus" Version="35.6.5" />
				</ItemGroup>
			</Project>
			"""
		);

		// Act
		// A mistyped flag that fell through to "check and say nothing" would be read as a clean file.
		var result = await NodeScript.RunAsync(
			ScriptPath,
			["--chek", workspace.FilePath],
			workspace.Root,
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardError).Contains("Unknown argument");
	}

	/// <summary>A temporary directory holding one props file, so a run touches nothing in the repository.</summary>
	sealed class PropsWorkspace : IDisposable
	{
		PropsWorkspace(string root)
		{
			Root = root;
			FilePath = System.IO.Path.Combine(root, PropsFile);
		}

		/// <summary>The sandbox root, which a run uses as its working directory.</summary>
		internal string Root { get; }

		/// <summary>The file under test.</summary>
		internal string FilePath { get; }

		/// <summary>Creates the sandbox and writes the file, with the line ending a repository would commit.</summary>
		/// <param name="content">The props file, exactly as it should appear on disk.</param>
		/// <returns>The sandbox; dispose it to remove the directory.</returns>
		internal static PropsWorkspace Create(string content)
		{
			var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"purview-versions-{Guid.NewGuid():N}");
			Directory.CreateDirectory(root);

			PropsWorkspace workspace = new(root);
			File.WriteAllText(workspace.FilePath, content.ReplaceLineEndings("\n") + "\n");

			return workspace;
		}

		/// <inheritdoc />
		public void Dispose()
		{
			try
			{
				Directory.Delete(Root, recursive: true);
			}
			catch (IOException)
			{
				// A leaked temp directory is not worth failing a passing test over.
			}
			catch (UnauthorizedAccessException)
			{
				// Same.
			}
		}
	}
}
