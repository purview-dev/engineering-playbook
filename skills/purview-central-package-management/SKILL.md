---
name: purview-central-package-management
description: >-
  Use when a .NET repository's Directory.Packages.props has become a long alphabetical dump, when two
  packages from one product declare the same version twice, when a version property covers packages
  from more than one product, or when deciding whether a package belongs on a family property at all -
  sorting, grouping, commenting and rationalising a Central Package Management file. Ships a checker
  that names each broken rule and a --write that sorts a group, and states the ownership rule that
  decides whether Aspire.Npgsql.EntityFrameworkCore.PostgreSQL may share Aspire's property when
  Npgsql.EntityFrameworkCore.PostgreSQL may not.
license: MIT
metadata:
  author: Purview-Dev
  version: "1.0"
  repository: purview-dev/engineering-playbook
---

# Purview central package management

`Directory.Packages.props` is the one file in a repository that everybody edits and nobody reads in
order. It starts as a short list of decisions and becomes a hundred lines of `PackageVersion` sorted by
when each package was added, with one family's four packages spread across three groups and the same
number typed out six times.

**The file is a decision log, not a package list.** Every line in it answers "which version, and who
decides when it moves?" A line that does not answer that is a line somebody will bump alone.

Four rules keep it answering that question. They are stated in full, with the failure each prevents, in
`references/file-layout.md`; the ownership rule underneath them is `references/version-families.md`.

| # | Rule | Finding |
| -- | -- | -- |
| 1 | Every group says what it is for — a `Label`, or a comment above it. | `PVL0001` |
| 2 | The packages in a group are in alphabetical order, and a group with two purposes is two groups. | `PVL0002` |
| 3 | One property per product: two packages of one product never declare the same number twice, and the product is the longest prefix they share. | `PVL0010` |
| 4 | A property covers one product — never a publisher, never a technology recognised in a name — and a deliberate exception carries a comment. | `PVL0007`, `PVL0008`, `PVL0009` |

The remaining findings are the same rule set applied to leftovers: a duplicate declaration (`PVL0003`), a
missing version (`PVL0004`), a `$(Property)` the file does not define (`PVL0005`), a property no package
uses (`PVL0006`).

## The workflow

### 1. Read the file before you change it

Answer three questions from the file itself, not from memory:

| Question | Why it decides the rest |
| -- | -- |
| Which groups exist, and what is each one for? | A group's purpose is its sort boundary. Two purposes in one group can only be sorted if you accept a wrong order. |
| Which properties exist, and which packages use each? | A property with one user is either a family's first package or indirection for its own sake. |
| Which versions are literals? | Every literal is a decision somebody made once and nobody wrote down. |

### 2. Run the checker

```bash
node scripts/versions.mjs --check Directory.Packages.props
node scripts/versions.mjs --check Directory.Packages.props src/Directory.Packages.props
```

It prints one line per finding — `file`, `line`, code, and the edit it would make — and exits 1 if
anything is left. Nothing in it is specific to this repository: point it at any Central Package
Management file. Run it before and after your edit, so the diff you review is the one you caused.

### 3. Let it sort, then fix what only a person can fix

```bash
node scripts/versions.mjs --write Directory.Packages.props
```

`--write` does one thing: it puts each group's items in alphabetical order, keeping the file's own
formatting and moving a comment with the item it explains. It deliberately does not hoist a version
into a property, name that property, or explain an exception, because each of those is a judgement
about ownership — and a normaliser that guessed ownership is how `Npgsql.EntityFrameworkCore.PostgreSQL`
ends up on a Microsoft property.

A group with a comment in the middle of its items is left alone and reported. That is not a limitation
to work around: the fix is to split the group by purpose, which is rule 2 anyway.

### 4. Categorise: split, do not interleave

When a group holds two kinds of package, split it. `TUnit`, `TUnit.Core` and `TUnit.Mocks` are the test
stack; `Purview.Architecture.Testing` and `Purview.Skills.Testing` are the build SDK's conformance rule
sets. They move for different reasons, so they are different groups with different comments.

```xml
<ItemGroup Label="Testing">
	<!-- The test packages the SDK wires into test and shared-testing projects. -->
	<PackageVersion Include="Bogus" Version="35.6.5" />
	<PackageVersion Include="TUnit" Version="$(TUnitVersion)" />
	<PackageVersion Include="TUnit.Core" Version="$(TUnitVersion)" />
	<PackageVersion Include="TUnit.Mocks" Version="$(TUnitVersion)" />
</ItemGroup>
<ItemGroup Label="Build SDK conformance">
	<!-- The SDK's rule sets, which move with the SDK rather than with the test stack. -->
	<PackageVersion Include="Purview.Architecture.Testing" Version="$(PurviewBuildSdkTestingVersion)" />
	<PackageVersion Include="Purview.Skills.Testing" Version="$(PurviewBuildSdkTestingVersion)" />
</ItemGroup>
```


### 5. Rationalise: literals become properties, by product

The test for "may these two share a property?" is **the longest prefix they share — the product, not the
publisher, and not the technology in the name**:

| Package | Product | May share |
| -- | -- | -- |
| `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` | `Aspire` | `$(AspireVersion)` — Aspire ships it, on Aspire's cadence |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | itself | nothing of Aspire's and nothing of EF Core's; its number only *looks* related |
| `Microsoft.EntityFrameworkCore.Sqlite` | `Microsoft.EntityFrameworkCore` | `$(EntityFrameworkCoreVersion)` |
| `OpenTelemetry.Instrumentation.EntityFrameworkCore` | `OpenTelemetry` | `$(OpenTelemetryVersion)` — "EntityFrameworkCore" is a technology, not an owner |
| `Purview.ZodSharp.AspNetCore` | `Purview.ZodSharp` | `$(PurviewZodSharpVersion)` |
| `Purview.ValueObjects.EFCore` | `Purview.ValueObjects` | `$(PurviewValueObjectsVersion)` — a different product, so not ZodSharp's property |
| `Bogus` | itself | nothing; it has no family, so it keeps its literal |

**A publisher is not a product.** `Purview` publishes ZodSharp, ValueObjects, Results, Unions and more,
each on its own schedule: one `$(PurviewVersion)` over all of them would make every release wait for the
slowest, which is the coupling rule 4 exists to prevent. Four packages at 1.0.0 are two properties, not
one, and the checker reports exactly that.

Two packages of one product that carry the same literal are one property waiting to be declared: that is
`PVL0010`, and it is the finding that prevents a partial bump — one of the two edited, the other left
behind, restoring cleanly and failing at run time. `references/version-families.md` has the full
decision, including the three cases where a literal is the right answer.

Name the property for the family it covers, in PascalCase, ending in `Version`:
`$(EntityFrameworkCoreVersion)`, `$(TUnitVersion)`, `$(PurviewContainersVersion)`. One name style
throughout the file; a property renamed on one line and not the other is a restore failure.

### 6. Explain the exceptions in the file

A package deliberately not on its family's property — a prerelease, a provider a major ahead, a package
pinned for a security fix — keeps its literal **and a comment saying why**. An unexplained literal is
indistinguishable from an oversight, so the next person "fixes" it. `PVL0009` is the finding that asks;
it cannot judge whether your reason is a good one, which is why the rule is a comment rather than a
waiver list.

### 7. Verify

```bash
node scripts/versions.mjs --check Directory.Packages.props   # no findings
dotnet restore                                               # the file still resolves
dotnet build                                                 # zero warnings
```

A file that sorts cleanly and does not restore is not a fix. `dotnet restore` is the only proof that a
`$(Property)` you renamed is still referenced where the package is declared.

## What the checker will not do

| It will not | Because |
| -- | -- |
| hoist a literal into a property | the property's name and scope are the decision the rule is about |
| rename a property to match a house style | an existing name is a contract with every file that references it |
| delete a property it thinks is unused | "unused" often means the `PackageVersion` is the half that is missing, and an MSBuild property can be referenced from a file this script never reads |
| sort a group with a comment inside it | the comment belongs to one item, and guessing which is how a comment is lost |
| decide that a version is wrong | this skill owns the file's shape; `purview-component-compatibility` owns which number a published component declares |

## Checks before you answer

- Does every group say what it is for, in a `Label` or one comment — and does the comment say *why* the
  group exists rather than restating the package names?
- Is every group sorted, and does any group hold two purposes that should be two groups?
- Does every property cover one product, and does every package of that product use it?
- Is every literal explained, either by having no family or by a comment that gives the reason?
- Does `dotnet restore` still pass, and does `dotnet build` still report zero warnings?

## When not to bother

A repository with one project and six packages has nothing to rationalise: sorting it is still free, but
splitting it into six groups is ceremony. Add a group when a group would answer a question somebody
actually asks — "what does the test stack cost us?", "which of these moves with the SDK?" — and leave the
rest in one labelled group.

## See also

- `references/file-layout.md` — the four rules, each with the failure it prevents and its finding code
- `references/version-families.md` — ownership, naming a property, and when a literal is the right answer
- `purview-component-compatibility` — which *number* a published component declares, per target framework
- `purview-engineering-principles` — the version policy this file implements

