---
name: purview-closed-sets
description: >-
  Use when a C# value is exactly one of a fixed set of cases - choosing between an enum, a C# 15
  closed record hierarchy, the union keyword and a Purview.Unions [GenerateUnion] type; modelling
  expected failures as error unions returned in Purview.Results; removing discard arms and faked
  closure; or deciding LangVersion and target framework for C# 15 features. Also use when migrating
  an abstract base record, a marker interface or a hot-path keyword union.
license: MIT
metadata:
  author: Purview-Dev
  version: "1.0"
  repository: purview-dev/engineering-playbook
---

# Modelling closed sets

A value that is exactly one of a fixed set of cases is modelled so the compiler knows the set. Then a new
case is a build error at every switch that has not handled it, instead of a fall-through at runtime.

The rule, its evidence and its enforcement are stated once, on the playbook's
[Modelling Closed Sets](https://github.com/purview-dev/engineering-playbook/blob/main/docs/wiki/foundations/Modelling-Closed-Sets.md)
page. This skill is the workflow for applying it.

## 1. Read the context first

Before recommending a shape, establish from the repository — not by asking:

| Question | Where to read it |
| -- | -- |
| Target framework | `src/Directory.Build.props` (`PurviewTargetFrameworkSet`) or the `.csproj` |
| Is `Purview.Results` referenced? | `Directory.Packages.props` |
| Is `Purview.Unions` referenced? | `Directory.Packages.props` |
| Is this code on a hot path? | Who calls it, and how often: per request, per row, per file is hot; once per operation is not |

A project that **declares** a union or a `closed` type must target `net11.0` or later: both compile
against .NET 11 runtime types. A project that only **consumes** one needs nothing special.

## 2. Choose the shape

Work down the table and stop at the first row that fits. `references/decision-table.md` has the detail
and an example for each row.

| The cases are… | Shape |
| -- | -- |
| Names with no data | `enum` |
| This assembly's own types, sharing data or behaviour | `closed` record hierarchy |
| Existing types combined, created rarely (errors, operation outcomes) | `union` keyword |
| Created per item on a hot path, or value types matched in a loop | `[GenerateUnion] readonly partial struct` |

Expected failures are always the third or fourth row: an error union returned in a `Result<TValue,
TError>` or `Result<TError>`, with `[GenerateResult]` on the union. A `null` argument or a broken
invariant still throws.

## 3. Write it

- **One union per operation family; one small `readonly record struct` per case**, named as the fact it
  reports: `TenantNotFound`, not `TenantNotFoundError`.
- **The cases of a public `closed` set are top-level types in the set's file.** A public nested type is
  `CA1034`, an error under the SDK. Only an `internal` hierarchy may nest them.
- **Return a failure through the generated helper**: `new TenantNotFound(id).AsFailure<Tenant>()`, or
  `TenantError.Failure<Tenant>(...)` when a case type is shared with another union.
- **`Throw()`, `Match` and the other combinators are extensions in the `Purview.Results` namespace.** If
  the compiler reports CS1061 "no accessible extension method", the `using Purview.Results;` is missing —
  not the member. Reserve `Throw()` for a test builder or a boundary that cannot handle the error.

## 4. Switch over it

- **No discard arm** — no `_`, no `default` — over a `closed` type or a union. A struct union gets a
  `null` arm instead, because its default value holds nothing.
- An `enum` switch is the one exception: closed enums are not in C# 15, so it keeps a default arm that
  throws `UnreachableException`.

## 5. Configure the build

- **No `LangVersion`** on a `net11.0` project; C# 15 is the default. Never `preview` without an ADR naming
  the preview feature, and never `EnablePreviewFeatures`.
- The keyword union and `closed` compile against .NET 11 runtime types, so declare them in a project that
  targets `net11.0`. A project that must also target `net10.0` and needs a union uses `[GenerateUnion]`:
  `Purview.Unions` emits the attribute types itself there, and the project sets `LangVersion` to `latest`.

## 6. Migrate an existing codebase

`references/migrations.md` has the three migrations, in the order to do them. In brief: an abstract base
with a private constructor becomes `closed`; a discard arm becomes explicit arms; a hot-path keyword
union over value types becomes `[GenerateUnion]`, with an allocation test proving it.

## Checks before you answer

- Did you read the target framework and package references from the repository?
- Is the shape the first row of the table that fits, and can you say why the rows above it do not?
- Does any switch over the set have a discard arm?
- Is every expected failure a returned case, and every programming error still thrown?
- Is there a `LangVersion`, a `preview` or an `EnablePreviewFeatures` that should not be there?

## See also

- `purview-unions-modelling` and `purview-unions-quickstart`, published by purview-dev/unions —
  `[GenerateUnion]` surfaces and diagnostics
- `purview-results-core` and `purview-results-union-errors`, published by purview-dev/results — results
  and `[GenerateResult]`
- `purview-solution-blueprint` — where a set and its cases live in a project
- `purview-estate-catalogue` — installing the unions and results skills, by project
