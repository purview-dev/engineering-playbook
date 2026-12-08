# Engineering Principles

These are the universal rules the Purview repositories are held to, plus the conditional persistence
rules below them. This page is an index: each rule is stated once, in full, on the page named beside it.
That page carries the failure the rule prevents, the mechanism that makes it true, and what a smaller
repository does instead — so a rule is never written twice and the two copies cannot disagree. Where a
rule has no dedicated page, the line here is its full statement.

The distinction that runs through every rule here: **a convention a build can check is checked by the
build; a convention only a reviewer can check is labelled a review obligation and never described as
enforced.**
A rule that claims enforcement it does not have is worse than no rule, because people stop looking.

| # | Principle | In one line | Detail |
| -- | -- | -- | -- |
| 1 | Convention over configuration | A repository declares as little as possible; one MSBuild SDK supplies the defaults, so a project file is short. | [Repository Shape](foundations/Repository-Shape.md) |
| 2 | Identity is derived, never repeated | A name appears once, in the folder and file name; `RootNamespace` and `AssemblyName` are computed from it. | [Repository Shape](foundations/Repository-Shape.md) |
| 3 | Architecture is a test, not a diagram | The dependencies a layer may have are asserted by tests, so a wrong `ProjectReference` fails the build. | [Architecture as Tests](foundations/Architecture-As-Tests.md), [Project Responsibilities](foundations/Project-Responsibilities.md) |
| 4 | The build is the only authority | A convention a build can check is checked by the build; the rest is labelled a review obligation, never described as enforced. | [Documentation Convention](foundations/Documentation-Convention.md) |
| 5 | Warnings are not acceptable output | A clean build has no warnings: fix one, suppress it where it occurs with a justification, or turn the rule off deliberately. | [Testing and Test Data](testing/Testing-And-Test-Data.md) |
| 6 | Every claim about a consumer is proved by a consumer | A package that documents how it must be used ships something that builds that documented consumer and asserts the documented outcome. | [Contracts and Data Exchange](data/Contracts-And-Data-Exchange.md) |
| 7 | Documentation is a build artefact of the repository | The wiki is plain Markdown in the repository it describes, with its navigation in `_Sidebar.md` and no site configuration beside it. | [Documentation Convention](foundations/Documentation-Convention.md) |
| 8 | Everything a test needs is built by one builder | Domain content in a test comes from `TestBuilder`; a test overrides only the value it is proving. | [Testing and Test Data](testing/Testing-And-Test-Data.md) |
| 9 | An agent is a reader with no memory | A repository states its purpose, layout and conventions in `AGENTS.md`; nothing important is discoverable only from the code. | [Agent Enablement](agents/Agent-Enablement.md) |
| 10 | A change is verified in proportion to its risk | Checks are tiered; a pull request runs the fast tier, and the slow tier is run deliberately. | [Verification Model](foundations/Verification-Model.md) |
| 11 | A version is a range, not a number | An application takes the latest compatible release; a published component declares the lowest compatible version per target framework, and a page shows a badge rather than a number. | [Dependency Versions](foundations/Dependency-Versions.md) |
| 12 | A closed set is one the compiler knows | A value that is one of a fixed set of cases is an `enum`, a `closed` hierarchy, a union or a `[GenerateUnion]` type, switched over with no discard; an expected failure is a returned case, never an exception. | [Modelling Closed Sets](foundations/Modelling-Closed-Sets.md) |
| 13 | A new solution has one shape | The prefix names the product, a project its responsibility, a folder its feature; the assembly and namespace are derived, and the identity table says what each resolves to. | [Solution Blueprint](foundations/Solution-Blueprint.md) |

### Conditional persistence rules

Three further rules apply only when a repository actually stores data. They are not part of the ten
because a stateless CLI or a pure library must not inherit them, and the persistence guidance should stay
silent there. Each is stated in full on its own page.

| Rule | In one line | Detail | Page |
| -- | -- | -- | -- |
| P1 | A value known before storage is derived, not generated | UUIDv5 over an installation-scoped namespace, keyed `ValueGeneratedNever()` so no generator overwrites it. | [Well-Known Identifiers](data/Well-Known-Identifiers.md) |
| P2 | A GUID key strategy is chosen once per store | One provider-specific strategy, carried as context-options data and applied to every key by convention. | [GUID Key Strategy](data/Guid-Key-Strategy.md) |
| P3 | EF Core is the persistence boundary | `DbContext` used directly, value objects mapped once, design-time and runtime options in step, migrations applied deliberately. | [EF Core Integration](data/EF-Core-Integration.md) |

Enforcement is stated per rule on the linked page. Five of them are enforced by the build in a way
worth knowing at a glance: identity (rule 2) by `PurviewProjectFileNameMismatch` and the SDK's
derivation, architecture (rule 3) by the architecture tests, the verification tiers (rule 10) by the
pipeline's `TestFilter`, and the shape of `Directory.Packages.props` (part of rule 11) by `just
versions-check` over the files this repository ships, and the completeness of a switch over a closed set
(rule 12) by the compiler. The rest are enforced partly by the build and
partly by review, and each page says which.

## At your scale

Every rule has a smaller version, and taking one before the problem it prevents exists is pure cost.
[Adopting This at Your Scale](governance/Adopting-This-At-Your-Scale.md) decides which rules apply to a small,
medium or large repository, and in what order to adopt them.

The conditional persistence rules are the clearest example: a repository that stores nothing takes none
of them, and a repository with low write volume takes only P3. The smaller version of P1 and P2 is
`Guid.NewGuid()`, not an abstraction.

## See also

- [Repository Shape](foundations/Repository-Shape.md)
- [Architecture as Tests](foundations/Architecture-As-Tests.md)
- [Verification Model](foundations/Verification-Model.md)
- [Testing and Test Data](testing/Testing-And-Test-Data.md)
- [Well-Known Identifiers](data/Well-Known-Identifiers.md)
- [GUID Key Strategy](data/Guid-Key-Strategy.md)
- [EF Core Integration](data/EF-Core-Integration.md)
- [Adopting This at Your Scale](governance/Adopting-This-At-Your-Scale.md)
