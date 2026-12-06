# Version families, and the ownership rule

A version property is a promise: *these packages move together*. The whole skill turns on knowing which
packages that promise may cover, so this file is the decision behind the checker rather than a summary
of it.

## A product is the longest prefix its packages share

Every NuGet id starts with the segment that identifies who publishes it — `Microsoft`, `Aspire`,
`Npgsql`, `OpenTelemetry`, `TUnit`, `Purview` — and for some publishers that segment *is* the product,
while for others it is only a name over several of them:

| Id | Publisher | Product | Because |
| -- | -- | -- | -- |
| `Aspire.Hosting.Testing` | Aspire | `Aspire` | Aspire ships one line of packages, and `Aspire` is itself a package id |
| `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` | Aspire | `Aspire` | an Aspire integration, released with Aspire |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | Npgsql | itself | Npgsql ships it; its number tracking EF Core's is a coincidence of cadence |
| `Microsoft.EntityFrameworkCore.Sqlite` | Microsoft | `Microsoft.EntityFrameworkCore` | EF Core's own line |
| `Microsoft.Extensions.Http.Resilience` | Microsoft | `Microsoft.Extensions` | a different Microsoft line from EF Core |
| `Purview.ZodSharp.AspNetCore` | Purview | `Purview.ZodSharp` | released with ZodSharp, on ZodSharp's schedule |
| `Purview.ValueObjects.EFCore` | Purview | `Purview.ValueObjects` | released with ValueObjects, which is a different product |
| `Purview.Containers.PostgreSql` | Purview | `Purview.Containers` | released as a set |
| `OpenTelemetry.Instrumentation.Http` | OpenTelemetry | `OpenTelemetry` | one line, and every id says so |
| `Bogus` | Bogus | itself | one package, no family |

**A property may cover packages from one product only** — not one publisher, not one technology, not one
suffix. Technologies cross product boundaries constantly, and every crossing is a place where a shared
number silently couples two release schedules.

The checker resolves the product the same way, from the ids rather than from a table:

1. the **longest dotted prefix the packages share** is the candidate family;
2. two segments or more is a product line — `Purview.ZodSharp` beside `Purview.ZodSharp.AspNetCore`;
3. a single segment is a product only when the **root package id is itself declared** — `TUnit` beside
   `TUnit.Core` — because otherwise it is a publisher;
4. failing both, the packages are judged one level down, and two ids that only share a publisher are
   never asked to share a version.

So four packages at one number — `Purview.ZodSharp`, `Purview.ZodSharp.AspNetCore`,
`Purview.ValueObjects`, `Purview.ValueObjects.EFCore` — is two properties, not one. `$PurviewVersion`
would say the two products move together, and they do not: the first ZodSharp patch would drag
ValueObjects with it, or wait for it.

**A property with one package names no family yet.** Its own id is all it covers, so the checker takes the
narrowest claim it can defend — one namespace up — and stops there: `$(PurviewTelemetryVersion)` covering
`Purview.Telemetry.SourceGenerator` will pull `Purview.Telemetry.Abstractions` up with it, and will not say
a word about `Purview.ValueObjects`. The second package is what makes a family visible, which is the same
reason the property exists before it is needed.

Consequences worth knowing:

| Situation | What the checker says |
| -- | -- |
| `$(AspireVersion)` covers `Aspire.Hosting.*` and `Aspire.Npgsql.*` | fine: one publisher, one product line, and the prefix is `Aspire` |
| `$(OpenTelemetryVersion)` covers six OpenTelemetry packages and one is a literal | the literal needs a comment: the property's single-segment prefix claims `OpenTelemetry.Instrumentation.*` |
| `$(PurviewValueObjectsVersion)` exists and `Purview.Unions` is a literal on its own number | nothing: `Purview.Unions` is not in `Purview.ValueObjects`, and 1.0.0 twice is a coincidence, not a family |
| `Purview.ZodSharp` and `Purview.ValueObjects` both on 1.0.0, no children | nothing: same publisher, same number, two products |

The Npgsql and Purview rows are the entire point. A checker that matched on `EntityFrameworkCore` anywhere
in the name would put three different products on one property, and the first time one of them shipped a
patch the others would be dragged with it — or, worse, one repository's `Directory.Packages.props` would
declare a version the others never tested. A checker that matched on the first segment alone would do the
same thing to `Purview.ZodSharp` and `Purview.ValueObjects`, which is why the prefix matters.

## Naming the property

| Element | Rule | Example |
| -- | -- | -- |
| Shape | PascalCase, ending in `Version` | `$(EntityFrameworkCoreVersion)` |
| Subject | the family the packages belong to, as narrowly as they share it | `$(PurviewContainersVersion)`, not `$(PurviewVersion)` |
| Prefix | keep the publisher where dropping it would be ambiguous | `$(MicrosoftExtensionsVersion)` when EF Core also has a property |

A property named after a single package (`$(PurviewTelemetryVersion)`) is legitimate when the product
releases several packages and the repository references one today: the property is where the second one
will look.

**One style throughout the file.** `$(TUnitVersion)` and `$(TUnit_Version)` are two names for one thing,
and whichever the next edit misses is a restore failure with a message that names neither.

## When a literal version is the right answer

Three cases, and only three:

| Case | What it looks like | Requirement |
| -- | -- | -- |
| **No family** | `Bogus`, `Microsoft.SourceLink.GitHub` — a product with one package | none; the literal is the whole decision |
| **Deliberately ahead** | a beta of one instrumentation while its family is stable, a provider a major ahead of its ORM | a comment saying why, next to the item |
| **A different product** | `Npgsql.EntityFrameworkCore.PostgreSQL` beside an EF Core property, `Purview.Unions` beside `$(PurviewValueObjectsVersion)` | none; it is not in that family, whatever the number says |

An unexplained literal in a family that has a property is the one thing the file must not contain: it is
indistinguishable from a typo, and the reader who "fixes" it is usually trying to help.

## One segment, two readings

A single-segment property is the one place the tool has to guess, so it guesses in the direction that
costs least:

- `$(OpenTelemetryVersion)` covering the OpenTelemetry exporters and instrumentations is one product line,
  and a literal in `OpenTelemetry.Instrumentation.*` is asked to explain itself;
- `$(MicrosoftVersion)` covering EF Core *and* Extensions would pass the same test, so the checker cannot
  tell those apart, and it does not pretend to.

What that means in practice:

- **The checker's rule** catches the crossings that break a build: a package on a property of a product it
  does not belong to, two products merged into one number, an exception with no reason.
- **Review** decides how narrow a property should be: EF Core, Extensions and SourceLink stay separate
  even though all three are Microsoft's, because they ship on separate trains.

Prefer the narrower property whenever you can name the narrower family. The property is documentation: its
name is the only place the grouping is written down, and `$(PurviewValueObjectsVersion)` says far more
than `$(PurviewVersion)` ever could.
name is the only place the grouping is written down.

## Checking ownership rather than remembering it

| Question | Where the answer is |
| -- | -- |
| Who publishes this package? | its nuget.org page, which lists owners and links the repository |
| Which framework versions does it target? | the `.nuspec`, or `dotnet list package --include-transitive` on a real consumer |
| Why did it get pulled in? | `dotnet nuget why <project> <package>` |
| What version does its family currently publish? | the registry badges, never a number copied into a document |

When two candidates disagree, the registry wins. A family's shape changes with a release — a package that
was standalone becomes part of a meta-package — and a table in a document does not.

## How this meets the floor rule

Ownership decides *grouping*; it says nothing about *which number*. A published component declares the
lowest compatible version per target framework, which is the `purview-component-compatibility` rule. The
two combine cleanly: one property per family, so a family cannot be bumped halfway, and a CI leg that
restores the whole file at the floor so the property's value is proved rather than assumed.
