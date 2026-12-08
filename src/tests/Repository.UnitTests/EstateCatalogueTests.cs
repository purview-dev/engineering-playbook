using System.Text.Json.Nodes;

namespace Purview.EngineeringPlaybook.Repository;

/// <summary>
/// Runs the <c>purview-estate-catalogue</c> skill's script as a subprocess against recorded copies of
/// purview.dev's documents, so the discovery path, the fallback and the per-project rule are exercised
/// against the code that ships.
/// </summary>
/// <remarks>
/// <para>
/// The data is purview.dev's: <c>/inventory.json</c>, found through the RFC 9727 API catalog at
/// <c>/.well-known/api-catalog</c>, and failing that <c>/skills.json</c> with <c>/discover.json</c>.
/// This repository keeps no copy of it. Every run here passes <c>--api-catalog</c> and the documents
/// it would read, so nothing reaches the network.
/// </para>
/// <para>
/// Like <see cref="InventoryScriptTests"/>, every test skips with a reason when Node is absent.
/// </para>
/// </remarks>
public sealed class EstateCatalogueTests
{
	/// <summary>The organisation, spelled through a constant; see <see cref="InventoryScriptTests"/>.</summary>
	const string Org = "purview-dev";

	/// <summary>The title purview.dev gives the inventory's <c>service-desc</c> link.</summary>
	const string InventoryTitle = "Purview inventory: every package and skill, per project";

	/// <summary>The script under test.</summary>
	static string ScriptPath => NodeScript.Path("purview-estate-catalogue", "scripts", "catalogue.mjs");

	[Test]
	public async Task Where_GivenAnAPICatalog_FindsTheInventoryByItsTitle(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		// The title is the contract, not the path or the position: the inventory is listed second,
		// at a path that is not /inventory.json, and is still the one chosen.
		using var workspace = await Workspace.CreateAsync(cancellationToken);
		await workspace.WriteAPICatalogAsync("https://purview.dev/estate/v1.json", InventoryTitle, cancellationToken);

		// Act
		var result = await RunAsync(
			workspace,
			["--where", "--api-catalog", workspace.APICatalogPath],
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardError);
		await Assert
			.That(JsonNode.Parse(result.StandardOutput)!["inventory"]!.GetValue<string>())
			.IsEqualTo("https://purview.dev/estate/v1.json");
	}

	[Test]
	public async Task Where_GivenAnAPICatalogWithNoInventory_NamesTheFallback(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = await Workspace.CreateAsync(cancellationToken);
		await workspace.WriteAPICatalogAsync(inventoryHref: null, inventoryTitle: null, cancellationToken);

		// Act
		var result = await RunAsync(
			workspace,
			["--where", "--api-catalog", workspace.APICatalogPath],
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardError);
		var where = JsonNode.Parse(result.StandardOutput)!;
		await Assert.That(where["inventory"]).IsNull();
		await Assert
			.That(where["fallback"]!.AsArray().Select(url => url!.GetValue<string>()).ToArray())
			.IsEquivalentTo(["https://purview.dev/skills.json", "https://purview.dev/discover.json"]);
	}

	[Test]
	public async Task List_GivenTheInventory_ListsEveryPackageAndMarksWhatIsInstalled(
		CancellationToken cancellationToken
	)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = await Workspace.CreateAsync(cancellationToken);
		await workspace.WriteAPICatalogAsync("https://purview.dev/inventory.json", InventoryTitle, cancellationToken);
		await workspace.WriteLockAsync(["alpha"], cancellationToken);

		// Act
		var result = await RunAsync(workspace, ["--json", .. workspace.FromInventory], cancellationToken);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardError);
		var listed = JsonNode.Parse(result.StandardOutput)!;
		await Assert.That(listed["packagesComplete"]!.GetValue<bool>()).IsTrue();

		var projects = listed["projects"]!.AsArray().ToDictionary(project => project!["id"]!.GetValue<string>());
		await Assert.That(projects["alpha"]!["installed"]!.GetValue<bool>()).IsTrue();
		await Assert.That(projects["beta"]!["installed"]!.GetValue<bool>()).IsFalse();
		await Assert.That(projects["alpha"]!["packages"]!.AsArray().Count).IsEqualTo(2);
	}

	[Test]
	public async Task List_GivenNoInventory_FallsBackAndSaysThePackagesArePrimaryOnly(
		CancellationToken cancellationToken
	)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		// A site that predates /inventory.json still has skills.json and discover.json. The fallback
		// works, and says plainly that one package per project is not all of them.
		using var workspace = await Workspace.CreateAsync(cancellationToken);
		await workspace.WriteAPICatalogAsync(inventoryHref: null, inventoryTitle: null, cancellationToken);

		// Act
		var result = await RunAsync(
			workspace,
			[
				"--json",
				"--api-catalog",
				workspace.APICatalogPath,
				"--skills",
				workspace.SkillsPath,
				"--discover",
				workspace.DiscoverPath,
			],
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardError);
		await Assert.That(result.StandardError).Contains("primary package only");
		var listed = JsonNode.Parse(result.StandardOutput)!;
		await Assert.That(listed["packagesComplete"]!.GetValue<bool>()).IsFalse();

		var projects = listed["projects"]!.AsArray().ToDictionary(project => project!["id"]!.GetValue<string>());
		await Assert.That(projects["alpha"]!["skills"]!.AsArray().Count).IsEqualTo(2);
		await Assert.That(projects["alpha"]!["packages"]!.AsArray().Count).IsEqualTo(1);

		// The archived project discover.json still lists is not offered.
		await Assert.That(projects.ContainsKey("retired")).IsFalse();
	}

	[Test]
	public async Task Select_GivenProjects_PrintsOneInstallPerProjectWithTheAgents(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = await Workspace.CreateAsync(cancellationToken);
		await workspace.WriteAPICatalogAsync("https://purview.dev/inventory.json", InventoryTitle, cancellationToken);

		// Act
		var result = await RunAsync(
			workspace,
			["--select", "alpha,beta", "--agent", "claude-code", .. workspace.FromInventory],
			cancellationToken
		);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardError);
		await Assert.That(result.StandardOutput).Contains($"npx skills add {Org}/alpha --skill '*' -y -a claude-code");

		// beta publishes packages only, so there is nothing for the skills CLI to install.
		await Assert.That(result.StandardOutput).Contains("beta: publishes no skills");
	}

	[Test]
	[Arguments("--skill", "alpha-one")]
	[Arguments("-s", "alpha-one")]
	public async Task Select_GivenASkillRatherThanAProject_IsRefused(
		string flag,
		string skill,
		CancellationToken cancellationToken
	)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		// Per project is the rule, so the per-skill flag the skills CLI accepts is refused here rather
		// than passed through - a partial install leaves a project's cross-references dangling.
		using var workspace = await Workspace.CreateAsync(cancellationToken);

		// Act
		var result = await RunAsync(workspace, ["--select", "alpha", flag, skill], cancellationToken);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardError).Contains("per project, not per skill");
	}

	[Test]
	public async Task Select_GivenAnUnknownProject_FailsAndNamesTheKnownOnes(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = await Workspace.CreateAsync(cancellationToken);
		await workspace.WriteAPICatalogAsync("https://purview.dev/inventory.json", InventoryTitle, cancellationToken);

		// Act
		var result = await RunAsync(workspace, ["--select", "gamma", .. workspace.FromInventory], cancellationToken);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardError).Contains("Known projects: alpha, beta");
	}

	[Test]
	public async Task Install_GivenNoSelection_IsRefused(CancellationToken cancellationToken)
	{
		Skip.When(!NodeScript.IsAvailable, NodeScript.Missing);

		// Arrange
		using var workspace = await Workspace.CreateAsync(cancellationToken);

		// Act
		// An install that defaulted to "everything" would be the one command nobody meant to run.
		var result = await RunAsync(workspace, ["--install"], cancellationToken);

		// Assert
		await Assert.That(result.ExitCode).IsEqualTo(1);
		await Assert.That(result.StandardError).Contains("--install needs --select");
	}

	/// <summary>Runs the script from the workspace, reading the workspace's lock file.</summary>
	/// <param name="workspace">The sandbox.</param>
	/// <param name="arguments">The run's own arguments.</param>
	/// <param name="cancellationToken">Cancels the run.</param>
	/// <returns>The exit code and both streams.</returns>
	static Task<NodeScript.Result> RunAsync(
		Workspace workspace,
		IReadOnlyList<string> arguments,
		CancellationToken cancellationToken
	) =>
		NodeScript.RunAsync(
			ScriptPath,
			[.. arguments, "--lock", workspace.LockPath],
			workspace.Root,
			cancellationToken
		);

	/// <summary>A temporary directory holding recorded copies of purview.dev's documents.</summary>
	sealed class Workspace : IDisposable
	{
		Workspace(string root)
		{
			Root = root;
			APICatalogPath = Path.Combine(root, "api-catalog");
			InventoryPath = Path.Combine(root, "inventory.json");
			SkillsPath = Path.Combine(root, "skills.json");
			DiscoverPath = Path.Combine(root, "discover.json");
			LockPath = Path.Combine(root, "skills-lock.json");
		}

		/// <summary>The sandbox root, which is also the working directory of each run.</summary>
		internal string Root { get; }

		/// <summary>The recorded API catalog; absent until written.</summary>
		internal string APICatalogPath { get; }

		/// <summary>The recorded inventory.</summary>
		internal string InventoryPath { get; }

		/// <summary>The recorded <c>skills.json</c>, for the fallback.</summary>
		internal string SkillsPath { get; }

		/// <summary>The recorded <c>discover.json</c>, for the fallback.</summary>
		internal string DiscoverPath { get; }

		/// <summary>The recorded lock file; absent until written.</summary>
		internal string LockPath { get; }

		/// <summary>The arguments that read the recorded catalog and inventory.</summary>
		internal string[] FromInventory => ["--api-catalog", APICatalogPath, "--inventory", InventoryPath];

		/// <summary>Creates a sandbox holding a two-project estate in all three document shapes.</summary>
		/// <param name="cancellationToken">Cancels the writes.</param>
		/// <returns>The sandbox; dispose it to remove the directory.</returns>
		internal static async Task<Workspace> CreateAsync(CancellationToken cancellationToken)
		{
			var root = Path.Combine(Path.GetTempPath(), $"purview-estate-{Guid.NewGuid():N}");
			Directory.CreateDirectory(root);
			Workspace workspace = new(root);

			JsonObject inventory = new()
			{
				["schema"] = 1,
				["projects"] = new JsonArray
				{
					InventoryProject("alpha", ["alpha-one", "alpha-two"], ["Purview.Alpha", "Purview.Alpha.Extras"]),
					InventoryProject("beta", [], ["Purview.Beta"]),
				},
			};

			JsonObject skills = new()
			{
				["schema"] = 2,
				["projects"] = new JsonArray
				{
					new JsonObject
					{
						["id"] = "alpha",
						["name"] = "Alpha",
						["repository"] = $"{Org}/alpha",
						["skills"] = new JsonArray
						{
							new JsonObject { ["name"] = "alpha-one", ["description"] = "Use when alpha-one." },
							new JsonObject { ["name"] = "alpha-two", ["description"] = "Use when alpha-two." },
						},
					},
				},
			};

			JsonObject discover = new()
			{
				["schemaVersion"] = 2,
				["projects"] = new JsonArray
				{
					DiscoverProject("alpha", "stable", "Purview.Alpha"),
					DiscoverProject("beta", "stable", "Purview.Beta"),
					DiscoverProject("retired", "archived", "Purview.Retired"),
				},
			};

			await File.WriteAllTextAsync(workspace.InventoryPath, inventory.ToJsonString(), cancellationToken);
			await File.WriteAllTextAsync(workspace.SkillsPath, skills.ToJsonString(), cancellationToken);
			await File.WriteAllTextAsync(workspace.DiscoverPath, discover.ToJsonString(), cancellationToken);
			return workspace;
		}

		/// <summary>Writes an API catalog whose origin entry lists the inventory, or does not.</summary>
		/// <param name="inventoryHref">The inventory link, or null to list none.</param>
		/// <param name="inventoryTitle">The inventory link's title.</param>
		/// <param name="cancellationToken">Cancels the write.</param>
		/// <returns>A task that completes when the file is written.</returns>
		internal async Task WriteAPICatalogAsync(
			string? inventoryHref,
			string? inventoryTitle,
			CancellationToken cancellationToken
		)
		{
			JsonArray descriptions =
			[
				new JsonObject
				{
					["href"] = "https://purview.dev/discover.json",
					["type"] = "application/json",
					["title"] = "Purview discovery manifest",
				},
			];

			if (inventoryHref is not null)
			{
				descriptions.Add(
					new JsonObject
					{
						["href"] = inventoryHref,
						["type"] = "application/json",
						["title"] = inventoryTitle,
					}
				);
			}

			JsonObject catalog = new()
			{
				["linkset"] = new JsonArray
				{
					new JsonObject { ["anchor"] = "https://purview.dev/", ["service-desc"] = descriptions },
				},
			};

			await File.WriteAllTextAsync(APICatalogPath, catalog.ToJsonString(), cancellationToken);
		}

		/// <summary>Writes a skills-lock.json recording one skill from each named project.</summary>
		/// <param name="projects">The projects to record as installed.</param>
		/// <param name="cancellationToken">Cancels the write.</param>
		/// <returns>A task that completes when the file is written.</returns>
		internal async Task WriteLockAsync(IReadOnlyList<string> projects, CancellationToken cancellationToken)
		{
			JsonObject skills = [];
			foreach (var project in projects)
			{
				skills[$"{project}-one"] = new JsonObject
				{
					["source"] = $"{Org}/{project}",
					["sourceType"] = "github",
					["skillPath"] = $"skills/{project}-one/SKILL.md",
				};
			}

			await File.WriteAllTextAsync(
				LockPath,
				new JsonObject { ["skills"] = skills }.ToJsonString(),
				cancellationToken
			);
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

		/// <summary>Builds one inventory project.</summary>
		/// <param name="id">The project id, which is also its repository name.</param>
		/// <param name="skills">The skills it publishes.</param>
		/// <param name="packages">The NuGet packages it publishes, primary first.</param>
		/// <returns>The project node.</returns>
		static JsonObject InventoryProject(string id, string[] skills, string[] packages) =>
			new()
			{
				["id"] = id,
				["name"] = id,
				["description"] = $"The {id} project.",
				["repository"] = $"{Org}/{id}",
				["status"] = "stable",
				["packages"] = new JsonArray([
					.. packages.Select(
						(package, index) =>
							(JsonNode?)
								new JsonObject
								{
									["id"] = package,
									["registry"] = "nuget",
									["primary"] = index == 0,
									["url"] = $"https://www.nuget.org/packages/{package}",
								}
					),
				]),
				["skills"] = new JsonArray([
					.. skills.Select(skill =>
						(JsonNode?)new JsonObject { ["name"] = skill, ["description"] = $"Use when {skill}." }
					),
				]),
			};

		/// <summary>Builds one <c>discover.json</c> project, which names its primary package only.</summary>
		/// <param name="slug">The project id.</param>
		/// <param name="status">Its catalogue status.</param>
		/// <param name="package">Its primary package.</param>
		/// <returns>The project node.</returns>
		static JsonObject DiscoverProject(string slug, string status, string package) =>
			new()
			{
				["name"] = slug,
				["slug"] = slug,
				["description"] = $"The {slug} project.",
				["repository"] = $"{Org}/{slug}",
				["status"] = status,
				["package"] = new JsonObject
				{
					["id"] = package,
					["url"] = $"https://www.nuget.org/packages/{package}",
				},
			};
	}
}
