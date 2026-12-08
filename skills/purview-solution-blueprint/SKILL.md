---
name: purview-solution-blueprint
description: >-
  Use when creating a new .NET solution or project in a Purview repository, or asking where a type goes,
  what a project or namespace should be called, or what a project's assembly and namespace resolve to -
  choosing the application or library shape, setting NamespacePrefix, naming projects, test projects and
  feature folders, predicting the SDK's suffix stripping, and naming errors, ports, adapters, telemetry
  and endpoints.
license: MIT
metadata:
  author: Purview-Dev
  version: "1.0"
  repository: purview-dev/engineering-playbook
---

# The solution blueprint

A new solution is laid out, named and namespaced the same way every time, so where a type lives and what
it is called can be said from its name alone. The rule, its evidence and its enforcement are stated once
on the playbook's
[Solution Blueprint](https://github.com/purview-dev/engineering-playbook/blob/main/docs/wiki/foundations/Solution-Blueprint.md)
page, and `samples/Acme.Shop` in that repository builds it. This skill is the workflow.

## 1. Read before you create

Establish from the repository, not by asking: whether `src/Directory.Build.props` exists and its
`NamespacePrefix`; which projects exist under `src/src` and `src/tests`; whether the repository is an
application (it has hosts — `API`, `Worker`, `AppHost`) or a library (it packs). Extend what is there; do
not re-shape an established repository to match the blueprint.

## 2. Pick the shape

| The repository… | Shape |
| -- | -- |
| runs as one or more hosts | application: `Domain`, `Application`, then each optional project only when it earns its place |
| ships a package | library: `<Product>`, plus `SourceGenerator`, `SourceGenerator.CodeFixes`, `Examples`, `Benchmarks` as needed |

`references/shapes.md` has both trees and the rule for each optional project. The `purview-architecture`
skill decides whether a project should exist at all; this skill decides what it is called and where it goes.

## 3. Name it

- `NamespacePrefix` is `<Organisation>.<Product>`, set once in `src/Directory.Build.props`, with no layer
  word. No `LangVersion`.
- A project is its **short** responsibility name — `Domain.csproj`, never `Acme.Shop.Domain.csproj` — in a
  folder of the same name. Qualify (`Providers.GitHub`) only when there are two.
- A test project is `<Target>.<Tier>Tests`; its namespace is its target's.
- Acronyms as the SDK's `PDS0004` spells them: `API`, never `Api`.

## 4. Predict what it resolves to

`AssemblyName` is the prefix plus the project name. The namespace root is the same, **except** where the
SDK strips the suffix: `Contracts`, `ServiceDefaults`, `Shared`, `Core`, `Abstractions` and others declare
their types under the prefix itself. `Persistence`, `AppHost` and `Data` are not stripped.
`references/identity.md` has the table; the build-sdk wiki's "Namespace stripping" section is the
authority for the list. When unsure, ask the build rather than guessing:

```bash
dotnet msbuild src/src/Contracts/Contracts.csproj -getProperty:AssemblyName -getProperty:RootNamespace
```

The evaluated `RootNamespace` keeps a stripped suffix; the namespace the code must declare does not. The
build's `IDE0130` error says which namespace it expected.

## 5. Place the files

- A folder is a **feature**, and it is the namespace: `Domain/Orders/Order.cs` is
  `<Prefix>.Domain.Orders`. Never `Models/`, `Interfaces/`, `Services/`, `Helpers/`, `Enums/`, `Dtos/`.
- A folder name is never a C# or Visual Basic keyword (`CA1716`): `Importing/`, not `Imports/`.
- One top-level type per file, named for it — except a closed set or a union, which shares its file with
  its cases.
- A port lives in the layer that needs it; its implementation in the layer that provides it.

## 6. Name the types

`references/type-names.md` has the table. The short form: `{Area}Error` unions with cases named as facts;
`I{Capability}` ports and `{Technology}{Capability}` adapters; `I{Area}Telemetry` `[Logger]` interfaces;
`{Area}Endpoints`; `{Product}ServiceCollectionExtensions`; `{Class}Tests` in the class's namespace.

## Checks before you answer

- Is the project name short, and does its folder match it?
- Did you predict the namespace root with stripping in mind — and confirm it with MSBuild if unsure?
- Is every new folder a feature, and none a keyword?
- Did you add an optional project only because the responsibility catalogue says it earns its place?

## See also

- `purview-architecture` — whether a project should exist, and its dependency direction
- `purview-architecture-testing` — making that direction a failing build
- `purview-closed-sets` — the types inside the projects
- `purview-testing-conventions` — the test projects and `TestBuilder`
