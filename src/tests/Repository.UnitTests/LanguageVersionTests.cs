using System.Xml.Linq;

namespace Purview.EngineeringPlaybook.Repository;

/// <summary>
/// Asserts that no build file this repository ships opts into preview language features: no
/// <c>LangVersion</c> of <c>preview</c>, and no <c>EnablePreviewFeatures</c>.
/// </summary>
/// <remarks>
/// <para>
/// C# 15 is the default for <c>net11.0</c>, and union declarations and <c>closed</c> hierarchies are
/// released features of it. <c>preview</c> only enables whatever the next SDK previews, and
/// <c>EnablePreviewFeatures</c> marks every assembly as requiring preview features, so <c>CA2252</c> fires
/// on every member a consumer touches. Both are easy to leave behind from the months when unions were in
/// preview, and nothing else notices. See <c>docs/wiki/foundations/Modelling-Closed-Sets.md</c>.
/// </para>
/// <para>
/// The files are read as XML and only elements are checked, so a comment that explains why the setting
/// is absent does not count as the setting. <c>templates/</c> and <c>samples/</c> are included because
/// they are what another repository copies.
/// </para>
/// </remarks>
public sealed class LanguageVersionTests
{
	/// <summary>The folders whose build files are published for others to build or copy.</summary>
	static readonly string[] PublishedFolders = ["src", "templates", "samples"];

	/// <summary>The build-file extensions MSBuild reads.</summary>
	static readonly string[] BuildFileExtensions = [".props", ".targets", ".csproj"];

	[Test]
	public async Task BuildFiles_GivenEveryPublishedFolder_OptIntoNoPreviewFeatures(CancellationToken cancellationToken)
	{
		// Arrange
		List<string> offenders = [];
		var files = BuildFiles().ToArray();

		// Act
		foreach (var path in files)
		{
			await using var stream = File.OpenRead(path);
			var document = await XDocument.LoadAsync(stream, LoadOptions.SetLineInfo, cancellationToken);
			var relative = Path.GetRelativePath(RepositoryLayout.Root, path);

			foreach (var element in document.Descendants())
			{
				var name = element.Name.LocalName;
				var value = element.Value.Trim();
				var line = ((System.Xml.IXmlLineInfo)element).LineNumber;

				if (name == "LangVersion" && value.Contains("preview", StringComparison.OrdinalIgnoreCase))
				{
					offenders.Add($"{relative}:{line}: LangVersion is '{value}'");
				}

				if (
					name == "EnablePreviewFeatures"
					&& !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
				)
				{
					offenders.Add($"{relative}:{line}: EnablePreviewFeatures is '{value}'");
				}
			}
		}

		// Assert
		// The walk found something, or every assertion below would pass vacuously.
		await Assert.That(files).IsNotEmpty();
		await Assert
			.That(offenders)
			.IsEmpty()
			.Because(
				"C# 15 is the default for net11.0; a preview opt-in needs an ADR naming the feature: "
					+ string.Join("; ", offenders)
			);
	}

	/// <summary>Every MSBuild file under the published folders, skipping build output.</summary>
	/// <returns>The full paths.</returns>
	static IEnumerable<string> BuildFiles() =>
		PublishedFolders
			.Select(folder => Path.Combine(RepositoryLayout.Root, folder))
			.Where(Directory.Exists)
			.SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
			.Where(path => BuildFileExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
			.Where(path =>
			{
				var segments = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
				return !segments.Contains("bin", StringComparer.OrdinalIgnoreCase)
					&& !segments.Contains("obj", StringComparer.OrdinalIgnoreCase);
			});
}
