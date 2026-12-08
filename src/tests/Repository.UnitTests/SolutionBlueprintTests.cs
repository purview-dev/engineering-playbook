using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Purview.EngineeringPlaybook.Repository;

/// <summary>
/// Holds <c>docs/wiki/foundations/Solution-Blueprint.md</c> to what <c>samples/Acme.Shop</c> builds: every
/// identity-table row marked <c>yes</c> is evaluated with MSBuild, and the namespaces its sources declare
/// are read and compared with the row's namespace root.
/// </summary>
/// <remarks>
/// <para>
/// The table is the part of the page most likely to go stale, because it records what the SDK derives,
/// and the SDK changes on its own schedule. A stale row is not a broken link or a missing page; it reads
/// perfectly well and is simply wrong. So the row is checked against the build that produced it.
/// </para>
/// <para>
/// The two checks cover the two halves of a row. <c>AssemblyName</c> comes from MSBuild evaluation.
/// The namespace root is read from the sources, because the SDK strips some suffixes only at build time;
/// <c>IDE0130</c>, an error under the SDK, is what holds the sources to the build-time root, so a source
/// that agrees with the page and builds proves the page agrees with the SDK.
/// </para>
/// </remarks>
public sealed partial class SolutionBlueprintTests
{
	/// <summary>An identity-table row: path, assembly, namespace root, responsibility, in-the-sample.</summary>
	[GeneratedRegex(
		@"^\|\s*`(?<path>src/[^`]+)`\s*\|\s*`(?<assembly>[^`]+)`\s*\|\s*`(?<root>[^`]+)`\s*\|[^|]*\|\s*(?<sample>yes|no)\s*\|\s*$"
	)]
	private static partial Regex RowPattern();

	/// <summary>A file-scoped namespace declaration.</summary>
	[GeneratedRegex(@"^namespace\s+(?<namespace>[A-Za-z0-9_.]+)\s*;", RegexOptions.Multiline)]
	private static partial Regex NamespacePattern();

	/// <summary>The sample's root folder.</summary>
	static string SampleRoot => Path.Combine(RepositoryLayout.Root, "samples", "Acme.Shop");

	/// <summary>The page under test.</summary>
	static string PagePath => Path.Combine(RepositoryLayout.WikiDirectory, "foundations", "Solution-Blueprint.md");

	[Test]
	public async Task IdentityTable_GivenTheSample_ListsEveryProjectItBuilds(CancellationToken cancellationToken)
	{
		// Arrange
		var rows = await ReadRowsAsync(cancellationToken);
		var listed = rows.Where(row => row.InSample).Select(row => row.Path).ToHashSet(StringComparer.Ordinal);

		// Act
		var built = Directory
			.EnumerateFiles(Path.Combine(SampleRoot, "src"), "*.csproj", SearchOption.AllDirectories)
			.Select(path => Path.GetRelativePath(SampleRoot, Path.GetDirectoryName(path)!).Replace('\\', '/'))
			.ToArray();
		var unlisted = built.Where(path => !listed.Contains(path)).ToArray();
		var missing = listed.Where(path => !built.Contains(path, StringComparer.Ordinal)).ToArray();

		// Assert
		await Assert.That(built).IsNotEmpty();
		await Assert
			.That(unlisted)
			.IsEmpty()
			.Because("these sample projects have no 'yes' row: " + string.Join(", ", unlisted));
		await Assert
			.That(missing)
			.IsEmpty()
			.Because("these 'yes' rows name no sample project: " + string.Join(", ", missing));
	}

	[Test]
	public async Task IdentityTable_GivenEverySampleRow_MatchesWhatMSBuildEvaluates(CancellationToken cancellationToken)
	{
		// Arrange
		var rows = (await ReadRowsAsync(cancellationToken)).Where(row => row.InSample).ToArray();

		// Act
		// One evaluation per project, in parallel: each is a separate `dotnet msbuild` process, and the
		// evaluation needs no restore, so this costs seconds rather than a build.
		var evaluated = await Task.WhenAll(rows.Select(row => EvaluateAssemblyNameAsync(row, cancellationToken)));
		var offenders = rows.Zip(evaluated)
			.Where(pair => !string.Equals(pair.First.AssemblyName, pair.Second, StringComparison.Ordinal))
			.Select(pair =>
				$"{pair.First.Path}: the page says '{pair.First.AssemblyName}', MSBuild says '{pair.Second}'"
			)
			.ToArray();

		// Assert
		await Assert.That(offenders).IsEmpty().Because(string.Join("; ", offenders));
	}

	[Test]
	public async Task IdentityTable_GivenEverySampleRow_MatchesTheNamespacesTheSourcesDeclare(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var rows = (await ReadRowsAsync(cancellationToken)).Where(row => row.InSample).ToArray();
		List<string> offenders = [];
		var checkedFiles = 0;

		// Act
		foreach (var row in rows)
		{
			var projectFolder = Path.Combine(SampleRoot, row.Path);
			foreach (var file in SourceFiles(projectFolder))
			{
				var declared = NamespacePattern().Match(await File.ReadAllTextAsync(file, cancellationToken));
				if (!declared.Success)
				{
					// A top-level-statements Program.cs declares no namespace.
					continue;
				}

				checkedFiles++;
				var folder = Path.GetRelativePath(projectFolder, Path.GetDirectoryName(file)!);
				var expected =
					folder == "."
						? row.NamespaceRoot
						: $"{row.NamespaceRoot}.{folder.Replace('\\', '.').Replace('/', '.')}";
				var actual = declared.Groups["namespace"].Value;
				if (!string.Equals(actual, expected, StringComparison.Ordinal))
				{
					offenders.Add(
						$"{Path.GetRelativePath(SampleRoot, file)}: declares '{actual}', the page implies '{expected}'"
					);
				}
			}
		}

		// Assert
		await Assert.That(checkedFiles).IsGreaterThan(0);
		await Assert.That(offenders).IsEmpty().Because(string.Join("; ", offenders));
	}

	/// <summary>Reads the page's identity-table rows.</summary>
	/// <param name="cancellationToken">Cancels the read.</param>
	/// <returns>The rows, in page order.</returns>
	static async Task<IReadOnlyList<Row>> ReadRowsAsync(CancellationToken cancellationToken)
	{
		var lines = await File.ReadAllLinesAsync(PagePath, cancellationToken);
		Row[] rows =
		[
			.. lines
				.Select(line => RowPattern().Match(line))
				.Where(match => match.Success)
				.Select(match => new Row(
					match.Groups["path"].Value,
					match.Groups["assembly"].Value,
					match.Groups["root"].Value,
					match.Groups["sample"].Value == "yes"
				)),
		];

		if (rows.Length == 0)
		{
			throw new InvalidOperationException(
				$"'{PagePath}' has no identity-table rows, so nothing would be checked."
			);
		}

		return rows;
	}

	/// <summary>Evaluates one project's <c>AssemblyName</c> with MSBuild.</summary>
	/// <param name="row">The row naming the project.</param>
	/// <param name="cancellationToken">Cancels the evaluation.</param>
	/// <returns>The evaluated name.</returns>
	static async Task<string> EvaluateAssemblyNameAsync(Row row, CancellationToken cancellationToken)
	{
		var folder = Path.Combine(SampleRoot, row.Path);
		var project = Path.Combine(folder, $"{Path.GetFileName(folder)}.csproj");
		ProcessStartInfo start = new("dotnet")
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			WorkingDirectory = SampleRoot,
		};
		foreach (var argument in new[] { "msbuild", project, "-getProperty:AssemblyName", "-nologo" })
		{
			start.ArgumentList.Add(argument);
		}

		using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet could not be started.");
		var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
		var error = process.StandardError.ReadToEndAsync(cancellationToken);
		await process.WaitForExitAsync(cancellationToken);

		var text = (await output).Trim();
		if (process.ExitCode != 0)
		{
			throw new InvalidOperationException(
				$"dotnet msbuild {project} exited {process.ExitCode}: {text}{await error}"
			);
		}

		// With a single -getProperty, MSBuild prints the bare value rather than JSON.
		return text;
	}

	/// <summary>The C# sources of a project, skipping build output.</summary>
	/// <param name="projectFolder">The project's folder.</param>
	/// <returns>The source paths.</returns>
	static IEnumerable<string> SourceFiles(string projectFolder) =>
		Directory
			.EnumerateFiles(projectFolder, "*.cs", SearchOption.AllDirectories)
			.Where(path =>
			{
				var segments = Path.GetRelativePath(projectFolder, path).Split('/', '\\');
				return !segments.Contains("bin", StringComparer.OrdinalIgnoreCase)
					&& !segments.Contains("obj", StringComparer.OrdinalIgnoreCase);
			});

	/// <summary>One identity-table row.</summary>
	/// <param name="Path">The project folder, relative to the sample root.</param>
	/// <param name="AssemblyName">The assembly the page says it builds.</param>
	/// <param name="NamespaceRoot">The namespace the page says its root folder declares.</param>
	/// <param name="InSample">Whether the sample builds it.</param>
	sealed record Row(string Path, string AssemblyName, string NamespaceRoot, bool InSample);
}
