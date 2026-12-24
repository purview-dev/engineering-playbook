# Agent Instructions

## Purpose and authority

This repository contains the **Engineering Playbook** — the documentation of the reusable engineering
conventions the Purview projects are built on. It is documentation-first: it ships no library and no NuGet
package. It holds the conventions themselves, ready-to-copy templates, and a small in-repo reference
implementation whose only job is to prove the conventions compile, run, and fail when they should.

- This file is the repository-wide source of truth for AI agents. A more-specific `AGENTS.md` in a subtree,
  if one is ever added, takes precedence for that subtree.
- `.github/copilot-instructions.md` defers to this file.
- Follow explicit user instructions first, then the nearest applicable repository instructions, then
  established code patterns.
- Operate only in this repository unless the user explicitly expands the scope.
- Never read, copy, log, or commit secrets from excluded files, environment variables, user profiles, local
  configuration, test output, or registry credentials.

## Source of truth and layout

| Path | Purpose |
| -- | -- |
| `docs/wiki` | The playbook itself, as plain Markdown. `Home.md` is the hub and `_Sidebar.md` is the navigation. |
| `src/EngineeringPlaybook.slnx` | Canonical solution for restore, build, lint and test |
| `src/src/Domain` | The reference implementation's value objects and aggregate |
| `src/src/Application` | The port (`IConventionRepository`) and the service that owns the rules |
| `src/src/Infrastructure` | The in-memory adapter that implements the port |
| `src/tests/Domain.UnitTests` | Value-object behaviour; the value-object exception to `TestBuilder` |
| `src/tests/Application.UnitTests` | The service, against a TUnit.Mocks substitute |
| `src/tests/Architecture.UnitTests` | Assembly dependency-direction rules and the architecture policy; a wrong `ProjectReference` fails the build |
| `src/tests/Repository.UnitTests` | The repository itself: skill conformance, documentation checks, the organisation snapshot, the package-version rules, and the skill scripts run as subprocesses |
| `src/tests/SharedTestingInfra` | `TestBuilder`; referenced automatically by every test project |
| `skills/` | Authored agent skills, installable with `npx skills add purview-dev/engineering-playbook` |
| `templates/` | Ready-to-copy starter files for a repository adopting the playbook |
| `samples/Acme.Persistence` | Standalone, runnable EF Core sample for the identifier conventions; run with `just samples` |
| `samples/Acme.Shop` | The solution blueprint, built: seven projects and four test projects on the SDK, closed sets, results and a `[GenerateUnion]` hot path; run with `just samples-shop` |
| `src/Directory.Build.props` | `NamespacePrefix`, the SDK import, and `NamespaceRemoveSuffix` |
| `.config/purview-build.json` | Pipeline configuration: solution, test discovery, filter |
| `.config/architecture-policy.json` | The dependency and naming policy the architecture tests read |
| `.config/org-inventory.json` | Generated snapshot of every public repository at `main`; `just org-inventory` reports the drift |
| `.github/workflows/org-harvest.yml` | Nightly: regenerates the snapshot, builds and tests, opens a pull request when it changed, and enables auto-merge on it |
| `Justfile` | Supported local commands |
| `package.json` | Authoritative version; the release reads it and nothing else |

## The two jobs, and why they conflict

This repository has two obligations that pull in opposite directions, and every change has to satisfy both:

1. **The documentation is the product.** A rule must be stated once, with the failure it prevents, the
   mechanism that makes it true, and what a smaller repository does instead. A rule that claims to be
   enforced when it is not is worse than no rule.
2. **`src/` must follow the rules it documents.** A change to `src/` that breaks a documented convention is a
   bug even when the build passes, because the reference implementation is the evidence.

So: when a rule changes, the page and `src/` change together, or the page says plainly why `src/` does not
demonstrate it.

## Documentation conventions

- **One page per concern**, in `docs/wiki/<Section>/<Page-Name>.md`. The section is the topic folder,
  the file name is title case with hyphens between words, and the folder name is lower-case.
- **Four sections, in order:** the rule, why, how it is enforced, at your scale. A rule a build cannot check
  is labelled a review obligation — never described as enforced. `Home.md` is navigation rather than a
  rule, and `Engineering-Principles.md` is an index that links to the page stating each rule in full.
- **A new page goes in `_Sidebar.md` and in the table in `Home.md`.** A page in neither does not exist.
- **Link to the authority rather than paraphrasing it.** The SDK's own wiki is authoritative on the SDK's
  behaviour; a paraphrase here is a second source of truth that will drift.
- **Name the public repository a rule came from.** Every rule came from a real repository and a real failure.
- **No reference to a private repository or product, ever.** This playbook is public, and it is aggregated by
  a public site. A rule that can only be justified by something private cannot be reviewed by the people it
  is published to.
- **Fences always declare a language.** A wiki is plain Markdown and no diagram extension is configured, so
  raw Mermaid source goes in a ` ```text ` block.

## Skills

Authored skills live in `skills/<name>/SKILL.md` at the repository root. `.agents/skills/` is the skills
CLI's install location for skills from **other** repositories and is gitignored; this repository's own
skills are never installed into it, because two copies drift apart. A skill states when it applies in its
`description`, keeps the workflow in `SKILL.md`, and pushes detail into `references/`. See
[Agent Skills Distribution](docs/wiki/agents/Agent-Skills-Distribution.md).

Nothing packs a skill into a NuGet package - `Purview.BuildSdk` 1.0.6 removed skill packaging and the
build-time `.agents/` mirror outright. The skills CLI clones the git repository, and that is the only route.

| Skill | Answers |
| -- | -- |
| `skills/purview-engineering-principles/` | the universal conventions, the conditional persistence rules, and whether a build or a reviewer enforces each |
| `skills/purview-architecture/` | how many projects, which layers, where validation lives |
| `skills/purview-architecture-testing/` | turning a boundary into a failing build |
| `skills/purview-testing-conventions/` | TUnit, AAA, `TestBuilder`, substitutes, tiers |
| `skills/purview-persistence/` | storage approach, EF Core integration, well-known identifiers, GUID key strategy |
| `skills/purview-telemetry/` | logging, tracing, metrics, and when a project is "too small" for them |
| `skills/purview-org-harvest/` | which repository owns which convention, and how it is read at `main` before anything is adopted |
| `skills/purview-component-compatibility/` | the lowest compatible dependency version for a published component, per target framework |
| `skills/purview-central-package-management/` | how `Directory.Packages.props` is sorted, grouped and rationalised, and whether two packages may share a version property |
| `skills/purview-closed-sets/` | enum, `closed` hierarchy, union or `[GenerateUnion]`; expected failures as returned cases; no discard arms; no preview switches |
| `skills/purview-solution-blueprint/` | what a new solution looks like: projects, assembly names, namespaces after stripping, feature folders and type names |
| `skills/purview-estate-catalogue/` | every skill and package the estate publishes — read from purview.dev's inventory — and installing the skills of the projects a user selects, per project, never per skill |

Every skill carries the `purview-` prefix: skills install into one flat directory per agent, shared with
every skill a developer has installed from anywhere, so an unprefixed name collides and the loser is
whichever installed second.

`src/tests/Repository.UnitTests/SkillTests.cs` validates them on every test run through
`Purview.Skills.Testing`. The `[InheritsTests]` attribute there is load-bearing - TUnit does not walk base
types during discovery, so without it the run is green and nothing is checked.

A relative link from one `SKILL.md` into another skill's folder is a rule violation: only a skill's own
folder is installed with it. Name the other skill in prose instead.

## Code conventions

`src/` follows the same conventions every Purview repository follows. The ones that bite here specifically:

- **`var` for every initialisation except a direct `new()`.** The SDK's `.editorconfig` sets
  `csharp_style_var_elsewhere = true:warning`, so an explicit type on a declaration initialised from a method
  call is a warning. The carve-out is object creation, where `PDS0003` prefers an explicit type with
  target-typed `new()`.
- **A private field has no access modifier** (`omit_if_default`), but **an interface implementation keeps
  `public`**, because `public` is not the default there.
- **`Infrastructure` keeps its own namespace** only because `src/Directory.Build.props` removes that suffix
  from the SDK's `NamespaceRemoveSuffix` list. Without that line the SDK folds the types into
  `Purview.EngineeringPlaybook`.
- **Factories on `TestBuilder` are flat, not nested.** `CA1034` is an `error` in the SDK's style policy and
  `PRSGD0008` rejects adding it to `NoWarn`.
- **A test class lives in the namespace of the class under test**, and is named `{Class}Tests`.
- **A dependency version is a lookup, not a claim.** An application takes the latest version its runtime
  supports; a published component declares the **lowest** version that compiles and passes, per target
  framework. Never write a release number into a page or a skill — use a registry badge. See
  [Dependency Versions](docs/wiki/foundations/Dependency-Versions.md).
- **A family's package version is a property.** In `Directory.Packages.props`, a version shared by a family
  of packages — `TUnit`/`TUnit.Core`/`TUnit.Mocks` here — is declared once in a labelled `PropertyGroup` and
  referenced as `Version="$(TUnitVersion)"`, so a bump cannot be applied to half the family. A package with
  no family, like `Bogus`, keeps its literal version inline. Four rules hold the file: every group names
  itself, the packages in a group are sorted, a product shares one property, and a property never spans
  two products — the product being the longest prefix the ids share, so `Npgsql.EntityFrameworkCore.PostgreSQL`
  is Npgsql's whatever its name says, and `Purview.ZodSharp` is not `Purview.ValueObjects` whatever its
  number says. `just versions-check` verifies them, and `just versions-write` sorts; the rules are on
  [Dependency Versions](docs/wiki/foundations/Dependency-Versions.md).
- **A clean build has no warnings.**

## Persistence conventions

These apply only when the repository persists data; a stateless CLI or a pure library takes none of them.

- **A value known before storage is derived, not generated.** Use UUIDv5 over an installation-scoped
  namespace and key it `ValueGeneratedNever()`, so a sequential convention never overwrites it. See
  [Well-Known Identifiers](docs/wiki/data/Well-Known-Identifiers.md).
- **Every other GUID key uses one strategy per store.** SQL Server and PostgreSQL order GUIDs
  differently, so the strategy is carried as context-options data and applied by a model-finalising
  convention. See [GUID Key Strategy](docs/wiki/data/Guid-Key-Strategy.md).
- **EF Core is the boundary.** Use `DbContext` directly rather than a repository added for testability;
  map value objects once; keep design-time and runtime options in step; apply migrations deliberately.
  See [EF Core Integration](docs/wiki/data/EF-Core-Integration.md).
- **The runnable evidence is the sample.** `samples/Acme.Persistence` is outside `src/` and outside the
  canonical solution; `just samples` builds, runs and self-checks it. Run it when you change the sample
  or an identifier convention.

## Local commands

```text
just build              # dotnet build (Debug)
just test               # dotnet test
just lint-check         # CSharpier check
just lint-fix           # CSharpier format
just versions-check     # Directory.Packages.props against the four layout rules
just versions-write     # sort every group, then report what still needs a decision
just org-inventory      # drift between the organisation and .config/org-inventory.json
just org-inventory-write # regenerate the snapshot; commit the diff with the harvest
just estate             # list every project's skills and packages; --select <project> prints the install
just samples            # build and run the standalone persistence sample
just samples-shop       # build, test and run the solution-blueprint sample
just pipeline-pr        # restore, build, lint, test through the shared Purview.Build tool
just scrub              # reset bin/obj, forced restore, build-server shutdown
```

Commit messages follow Conventional Commits, enforced by the `commit-msg` hook. Allowed types are in
`commitlint.config.mts`. A documentation-only change is `docs:`; a change to the reference implementation is
`feat:` or `fix:`.

## Completion checklist

Before handing work back:

- **Never bypass a gate.** No `--no-verify` on a commit or a push, no `LEFTHOOK_EXCLUDE`/`SKIP`, no
  `continue-on-error` or `|| true` on a check, no force-push over a protected ref. If a hook is wrong or
  too slow, change the hook in its own reviewed change. "CI will run the same thing anyway" is a claim
  about a different run, made by the party being checked — and a bypass leaves no trace, which is why it
  is never a judgement call. See [Verification Model](docs/wiki/foundations/Verification-Model.md).
- Confirm the requested behaviour and scope are satisfied, and that only intended files changed.
- If a rule was added or changed: the page states the failure it prevents, says whether it is enforced or a
  review obligation, has an "at your scale" section, is in `_Sidebar.md` and the `Home.md` table, and is
  demonstrated in `src/` — or the page says why it is not.
- If a page names a public repository: confirm the claim is true at that repository's `main` now, not at a
  local clone, and that the name is still the current one. `just org-inventory` reports the drift; a renamed
  repository keeps resolving through a redirect, so a stale citation looks healthy until it is compared.
- If `src/` changed: the build is still warning-free, the architecture rules still pass, and the pages that
  describe the changed code are still accurate.
- Run the checks in proportion to the risk, and state exactly what ran. If a check was skipped or blocked,
  give the concrete reason and the remaining risk.
