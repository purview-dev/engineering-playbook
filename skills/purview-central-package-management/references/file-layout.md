# The four rules for `Directory.Packages.props`

Every finding the checker prints is one of these rules, or the mechanical half of one. This file is the
long form: what the rule is, the failure it prevents, and the edit it usually asks for.

The rule is also stated on the Engineering Playbook's Dependency Versions page
(`docs/wiki/foundations/Dependency-Versions.md`); where the two disagree, the page wins, because that is
the statement a reviewer is held to.

## 1. Every group says what it is for — `PVL0001`

A group is an `ItemGroup` holding `PackageVersion` items. It names itself either with a `Label` or with a
comment on the line above it.

```xml
<ItemGroup Label="Testing">
	<!-- ... -->
</ItemGroup>
```

**The failure it prevents:** a group nobody can name is a group nobody can move a package out of. When
the file grows, the question is never "which version?" — it is "why is this package here, and does it
move when the others in this group move?"

**What the comment is for.** It says why the group exists, not what the packages are called:

| Comment | Verdict |
| -- | -- |
| `<!-- Testing packages -->` | restates the label; delete it |
| `<!-- Injected by the SDK and added to every assembly. -->` | explains the reason; keep it |
| `<!-- These three move together with the SDK pinned in global.json. -->` | explains the coupling; keep it |

The checker can see that a comment exists. It cannot see that the comment is worth reading, which is
why this half is a review obligation.

## 2. Alphabetical within a group — `PVL0002`

`PackageVersion` items in a group are sorted by `Include`, ignoring case. Two purposes in one group is
two groups, not one group with a comment between the items.

```xml
<!-- before -->
<ItemGroup Label="Testing">
	<PackageVersion Include="TUnit" Version="$(TUnitVersion)" />
	<PackageVersion Include="TUnit.Core" Version="$(TUnitVersion)" />
	<PackageVersion Include="Bogus" Version="35.6.5" />
	<!-- the conformance rule sets -->
	<PackageVersion Include="Purview.Skills.Testing" Version="$(PurviewBuildSdkTestingVersion)" />
</ItemGroup>

<!-- after: two groups, each sorted, each explained -->
<ItemGroup Label="Testing">
	<!-- The test packages the SDK wires into test and shared-testing projects. -->
	<PackageVersion Include="Bogus" Version="35.6.5" />
	<PackageVersion Include="TUnit" Version="$(TUnitVersion)" />
	<PackageVersion Include="TUnit.Core" Version="$(TUnitVersion)" />
</ItemGroup>
<ItemGroup Label="Build SDK conformance">
	<!-- The SDK's rule sets, which move with the SDK rather than with the test stack. -->
	<PackageVersion Include="Purview.Skills.Testing" Version="$(PurviewBuildSdkTestingVersion)" />
</ItemGroup>
```

**The failure it prevents:** two ways to read the file. Unsorted, the only way to know whether a package
is declared is to read all of it, so the same package gets added twice — `PVL0003` — and the restore
picks one of the two by file order. Sorted, "is it here?" is a scan, and a duplicate is adjacent.

**`--write` does this edit**, including moving a comment with the item it explains. A group with a
comment *inside* it is reported and left alone: the comment belongs to one item, and a tool that guessed
wrong would attach an explanation to a different package. Move the comment above the group, or split the
group, then re-run.

## 3. One product, one property — `PVL0010` (with `PVL0008`)

Two packages of one **product**, declaring the same literal version, declare it once as a property
instead. Where the product already has a property and a package restates its value, that is `PVL0008` —
the package is one bump away from being left behind.

The product is the longest prefix the ids share, not the publisher they share: `Purview.ZodSharp` and
`Purview.ZodSharp.AspNetCore` are one product, `Purview.ValueObjects` and
`Purview.ValueObjects.EFCore` are another, and `Purview` alone is only the publisher.

```xml
<!-- before: the partial bump, waiting -->
<PackageVersion Include="Microsoft.EntityFrameworkCore" Version="10.0.14" />
<PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.14" />

<!-- after -->
<EntityFrameworkCoreVersion>10.0.14</EntityFrameworkCoreVersion>
<PackageVersion Include="Microsoft.EntityFrameworkCore" Version="$(EntityFrameworkCoreVersion)" />
<PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="$(EntityFrameworkCoreVersion)" />
```

**The failure it prevents:** the partial bump. NuGet has no idea these packages are related, so editing
one and not the other restores cleanly, builds, and fails at run time in whichever project uses the pair
that no longer agrees. With one property there is no half-done upgrade to review — the family moves, or
it does not.

**Why the leading segment, and not the name.** Snapping to whichever family has a property would do the
wrong thing every time a package name contains a technology. The ownership decision, and the three cases
where a literal is correct, are in `references/version-families.md`.

## 4. A property covers one product — `PVL0007`

Every package on a property must belong to the product that property is named for, where the product is
the longest prefix the property's packages share. `PVL0007` fires when they share no product at all
(`Aspire` beside `Npgsql`), and for any package that is outside the shared prefix and has no comment
saying why it is there.

**The failure it prevents:** coupling two release cadences. Put `Npgsql.EntityFrameworkCore.PostgreSQL`
on `$(EntityFrameworkCoreVersion)` and Npgsql's next security patch either waits for Microsoft's release
train or forces EF Core to move — and nothing in either project's own tests can see it.

Related findings:

| Finding | What it means |
| -- | -- |
| `PVL0005` | a `Version="$(X)"` names a property the file does not define — the restore failure, caught before restore |
| `PVL0006` | a property no package uses: a leftover, or a package declaration somebody deleted and forgot. Confirm nothing else in the repository uses `$(X)` before you remove it — the property is file-global MSBuild, and the checker reads one file |
| `PVL0004` | a `PackageVersion` with no version, which Central Package Management turns into `NU1010` |
| `PVL0003` | the same id declared twice; restore picks one by file order |

## 5. A deliberate exception carries a comment — `PVL0009`

A package on a literal, in a product that already has a property, is either a mistake or a decision. The
checker requires the file to say which.

```xml
<!--
	This instrumentation's beta line ships on its own cadence, so it is deliberately ahead of
	$(OpenTelemetryVersion) until the exporter it pairs with reaches GA.
-->
<PackageVersion Include="OpenTelemetry.Instrumentation.EntityFrameworkCore" Version="1.21.0-beta.2" />
```

**The failure it prevents:** the well-meaning "fix". Every exception looks identical to a typo, so the
next person aligns it — and a prerelease becomes a stable dependency, or a security pin is removed, in a
commit titled "tidy package versions". The comment cannot prove the reason is good; it can make the
reason visible to the person about to undo it.

## How this is checked

`scripts/versions.mjs --check` implements the mechanical half of all five rules and exits 1 when a
finding remains. The Engineering Playbook runs it over its own `Directory.Packages.props`, its template
and its sample on every test run, so a rule stated here cannot quietly stop being true of the repository
that states it.

What stays a review obligation, because a script cannot read it:

- whether a group's comment says why the group exists;
- whether an exception's comment gives a real reason;
- whether the number in a property is the right one — that is the component-compatibility rule, not this
  one.

