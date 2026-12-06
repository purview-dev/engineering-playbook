# Dependency Versions

## The rule

Two audiences, and the two rules point in opposite directions.

| You are publishing | Declare | Because |
| -- | -- | -- |
| an application, a test suite or a tool — something that runs, and nobody installs | the **latest** version compatible with your runtime | you own the runtime, and a version you do not take is a fix you did not get |
| a component — a NuGet or npm package that somebody else installs | the **lowest** version that compiles, passes its tests and satisfies the contract you document, per target framework | a consumer's resolution is a set of lower bounds, so your floor becomes their floor |

The second row is the golden rule of package development, and it is the one that is broken by accident
rather than by decision: the version you happened to have installed is never the one you should declare.

**A page never states a release number.** A version in prose is wrong within one release, and the cost is
a reader pinning something three releases old because a page they trusted said so. Where a current
version is genuinely useful, show a badge: it is generated from the registry, so it cannot drift.

| Component | Registry | Current |
| -- | -- | -- |
| `Purview.BuildSdk` | NuGet | ![Purview.BuildSdk](https://img.shields.io/nuget/v/Purview.BuildSdk) |
| `Purview.Build` (tool) | NuGet | ![Purview.Build](https://img.shields.io/nuget/v/Purview.Build) |
| `Purview.Skills.Testing` | NuGet | ![Purview.Skills.Testing](https://img.shields.io/nuget/v/Purview.Skills.Testing) |
| `Purview.Architecture.Testing` | NuGet | ![Purview.Architecture.Testing](https://img.shields.io/nuget/v/Purview.Architecture.Testing) |
| `Purview.Telemetry.SourceGenerator` | NuGet | ![Purview.Telemetry.SourceGenerator](https://img.shields.io/nuget/v/Purview.Telemetry.SourceGenerator) |
| `Purview.Containers` | NuGet | ![Purview.Containers](https://img.shields.io/nuget/vpre/Purview.Containers) |
| `TUnit` | NuGet | ![TUnit](https://img.shields.io/nuget/v/TUnit) |
| `Bogus` | NuGet | ![Bogus](https://img.shields.io/nuget/v/Bogus) |
| `Microsoft.SourceLink.GitHub` | NuGet | ![Microsoft.SourceLink.GitHub](https://img.shields.io/nuget/v/Microsoft.SourceLink.GitHub) |
| `Microsoft.Extensions.Telemetry.Abstractions` | NuGet | ![Microsoft.Extensions.Telemetry.Abstractions](https://img.shields.io/nuget/v/Microsoft.Extensions.Telemetry.Abstractions) |
| `@purview-dev/astroc4` | npm | ![astroc4](https://img.shields.io/npm/v/@purview-dev/astroc4) |

A badge is not a recommendation to move. It answers "what is current?"; which version *you* declare is
the decision the two rules above make.

## Why

**A documented version rots at the speed of the release.** This playbook told a reader to pin
`Purview.BuildSdk` 1.0.6 in `global.json` while the repository the page documents had already moved to
1.2.0 — accurate when it was written, wrong within a release, and nothing in the build could tell. The
badge replaces the claim with a lookup, so the failure cannot recur.

**A floor is a floor you cannot take back.** NuGet and npm resolve a graph to the **highest** minimum
among all constraints. A library that declares `Testcontainers` 4.16 because 4.16 is what its author had
installed forces every consumer onto 4.16 — including the consumer whose own constraint is 4.0 and whose
runtime is pinned to it. The consumer cannot refuse an upgrade the library never needed to ask for. The
declared floor is a promise about how little you require, and raising it is a breaking change wearing a
minor version number.

**The floor is per target framework.** `Purview.ValueObjects` targets `net8.0` through `net11.0`;
`Purview.Skills.Testing` is `net10.0` only. A multi-targeting component has a different floor on each
framework, and the one that matters is the oldest framework it still claims to support — not the newest
one it builds against.

**The floor is not what you test with.** A repository's own build should resolve the latest, because that
is what will be installed alongside it. The floor needs its own leg, or the first person to discover it
is a consumer.

## How it is enforced

| Rule | Enforced by |
| -- | -- |
| An application takes the latest compatible version | Review, with `dotnet list package --outdated` as the evidence |
| A component declares the lowest compatible version, per target framework | A lowest-compatible CI leg that restores against the floor and runs the suite |
| The floor still satisfies every declared target framework | `dotnet build` on each framework, and an API-compatibility check against the previous release |
| No release number is stated in the documentation | A badge, or a link to the registry — never a number in prose |
| A pin that must exist lives where a tool can check it | `global.json`, `Directory.Packages.props`, `.config/dotnet-tools.json` — the only place a number belongs |
| `Directory.Packages.props` names, sorts and rationalises every group | `just versions-check`, run by `PackageVersionFileTests` over the files this repository ships |

`global.json` and a tool manifest **must** name a version; that is a pin rather than a claim, and it is
the one place a number is correct. Everything a reader copies from it is a starting point, not a target.

Deciding and checking a floor is a workflow rather than a paragraph, because it means walking a component
hierarchy: which package depends on which, at what minimum, on which framework. That workflow is the
`purview-component-compatibility` skill, and it ships a script that reads the dependency graph out of the
registry instead of trusting a table.

## One file, four rules

`Directory.Packages.props` is where every one of these decisions is written down, so it is the file that
rots fastest: it starts as a short list and becomes a hundred lines sorted by when each package was
added. Four rules keep it readable, and they apply at every size:

| # | Rule | The failure it prevents |
| -- | -- | -- |
| 1 | Every group says what it is for — a `Label`, or one comment above it. | A group nobody can name is a group nobody can move a package out of. |
| 2 | The packages in a group are in alphabetical order, and a group with two purposes is two groups. | Unsorted, "is this declared?" means reading the whole file, and the same package gets added twice. |
| 3 | Two packages of one product never declare the same number twice; they share a property. | A partial bump: one of the pair edited, the other left behind, restoring cleanly and failing at run time. |
| 4 | A property covers one product, never a technology recognised in a name. | Two release cadences coupled by a property, so neither can ship without the other. |

**Ownership decides what may share a property, and it is the longest prefix the package ids share — the
product, not the publisher.** `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` belongs to Aspire, so it moves
with `$(AspireVersion)`. `Npgsql.EntityFrameworkCore.PostgreSQL` belongs to Npgsql, so it does not — even
though both carry "EntityFrameworkCore" in the name and both are published for the same EF Core. The same
rule separates one publisher's products from each other: `Purview.ZodSharp` and `Purview.ValueObjects` are
two products on two schedules, so they are two properties, and a `$(PurviewVersion)` over both would make
every release wait for the slower one. A package that is deliberately not on its family's property — a
prerelease, a provider a major ahead, a security pin — keeps its literal **and a comment saying why**,
because an unexplained literal is indistinguishable from a typo and the next person will "fix" it.

```xml
<ItemGroup Label="Entity Framework Core">
	<PackageVersion Include="Microsoft.EntityFrameworkCore" Version="$(EntityFrameworkCoreVersion)" />
	<PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="$(EntityFrameworkCoreVersion)" />
	<!--
		Not a Microsoft package, so not on the property: its number tracking EF Core's is a coincidence
		of release cadence, not an ownership.
	-->
	<PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="LATEST" />
</ItemGroup>
```

Sorting, grouping and rationalising a version file is a workflow rather than a paragraph — which literal
becomes a property, what to call it, and when a literal stays — so it is the
`purview-central-package-management` skill, with a checker that reports each broken rule by line and a
`--write` that sorts a group without touching the decisions.

**Two halves of that enforcement, stated honestly.** The mechanical half — a group names itself, the
items are sorted, a property is used and covers one product, a duplicate is gone — is `just
versions-check`, and `PackageVersionFileTests` runs it over the root file, the template and the sample on
every test run. The judgement half — whether a group's comment says *why*, and whether an exception's
reason is real — is review, and this page does not pretend otherwise.

**A finding is never fixed behind your back.** The check changes nothing and exits 1; the only edit
`versions.mjs --write` makes is the order of a group's items. In particular, a property it reports as
unused stays in the file until a person removes it: a version property is file-global MSBuild, so it can
be referenced from a project file or a `Directory.Build.props` that no version file can see, and
"unused here" is not the same claim as "unused". Deleting it would also erase the likelier explanation —
that the `PackageVersion` which should reference it is the half that went missing.

## At your scale

- **One application.** Take the latest compatible version and let `--outdated` tell you what you missed.
  Badges are enough for the documentation.
- **One library.** The golden rule applies from the first release. One floor, one CI leg, and the floor
  written down in the README as a badge beside the package badge.
- **A family of packages.** Keep the family on one version property so a bump cannot be applied to half of
  it, and give the floor its own job rather than a checkbox on the ordinary one.
- **A platform.** The floor is a matrix: every supported target framework, and every component that
  declares a dependency on another. `purview-component-compatibility` exists for this row.
- **Any of them, on the file itself.** Sorting a group and naming it costs nothing and is worth doing from
  the first file. Splitting into many groups is worth doing when a group answers a question somebody
  asks — "what does the test stack cost us?", "which of these moves with the SDK?" — and not before.

## See also

- [Testing and Test Data](../testing/Testing-And-Test-Data.md) — the tiers a floor check belongs to
- [Verification Model](Verification-Model.md) — which check runs in which tier
- [Cross-Repository Harvest](../governance/Cross-Repository-Harvest.md) — how a component's real floor is
  read from the organisation rather than remembered

