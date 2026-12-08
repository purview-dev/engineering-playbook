# Solution Blueprint

## The rule

A new solution is laid out, named and namespaced the same way every time, so a contributor — or an
agent — can say where a type lives, what its namespace is and which project may reference it without
opening a file. This page is the assembled picture. The rules it assembles are stated on
[Repository Shape](Repository-Shape.md) (layout and name derivation),
[Project Responsibilities](Project-Responsibilities.md) (which projects, and their dependency direction)
and [Modelling Closed Sets](Modelling-Closed-Sets.md) (the types inside them); `samples/Acme.Shop` builds
it, and a test holds this page to what the sample builds.

### The application shape

```text
src/
├── <Product>.slnx
├── Directory.Build.props          NamespacePrefix <Organisation>.<Product>, the SDK import, no LangVersion
├── Directory.Build.targets        the SDK targets import
├── src/
│   ├── Domain/                    Core: entities, value objects, closed sets, domain errors
│   ├── Application/               use cases, and the ports they need
│   ├── Contracts/                 wire DTOs a client compiles against
│   ├── Persistence/               implements Application's storage port
│   ├── Providers.<Platform>/      one named external platform each (only when there is one)
│   ├── Adapters/                  application-defined capabilities (only when there is one)
│   ├── Composition/               only when two or more hosts compose the same implementations
│   ├── API/                       host: HTTP
│   ├── Worker/                    host: background work
│   ├── Migrator/                  host: applies schema changes deliberately
│   ├── WebApp/                    host: the browser front end
│   ├── ServiceDefaults/           operational defaults shared by the hosts
│   └── AppHost/                   Aspire orchestration of the hosts
└── tests/
    ├── <Project>.UnitTests/       one per project with logic
    ├── <Project>.IntegrationTests/
    └── SharedTestingInfra/        TestBuilder, referenced by every test project
```

### The library shape

```text
src/
├── <Product>.slnx
├── src/
│   ├── <Product>/                 the package itself
│   ├── SourceGenerator/           a generator, when the package has one
│   ├── SourceGenerator.CodeFixes/ its code fixes, as a separate assembly
│   ├── Examples/                  consumer-shaped code that must compile
│   └── Benchmarks/                when a performance claim is made
└── tests/
    ├── <Product>.UnitTests/
    ├── SourceGenerator.UnitTests/
    └── Repository.UnitTests/      the repository's own rules: skills, docs, package versions
```

[`unions`](https://github.com/purview-dev/unions) is this shape: `src/src/Unions`, `SourceGenerator`,
`SourceGenerator.CodeFixes`, `Examples` and `Benchmarks`, with `Unions.UnitTests`,
`SourceGenerator.UnitTests` and `Repository.UnitTests` beside them.

### Names

| Thing | Rule | Example |
| -- | -- | -- |
| `NamespacePrefix` | `<Organisation>.<Product>` — no layer word, no abbreviation | `Acme.Shop` |
| Solution file | `<Product>.slnx`, in `src/` | `Acme.Shop.slnx` |
| Project | the **short** responsibility name; the prefix is never repeated | `Domain.csproj`, not `Acme.Shop.Domain.csproj` |
| Qualified project | `<Responsibility>.<Implementation>`, only when there are two | `Providers.GitHub` |
| Test project | `<Target>.<Tier>Tests`; the tier is the category the pipeline filters on | `Application.UnitTests` |
| Acronym | as the SDK's `PDS0004` spells it | `API`, never `Api` |

### The identity table

What each project resolves to. **Namespace root** is the namespace the code declares at the project's
root folder; a type in a subfolder appends the folder path. The SDK strips some suffixes — `Contracts`,
`ServiceDefaults`, `Shared`, `Core`, `Abstractions` among them — so those projects declare their types
under the prefix itself, while the assembly keeps the full name. It deliberately does **not** strip
`Persistence`, `AppHost` or `Data`. The authority for the list is
[build-sdk: Namespace stripping](https://github.com/purview-dev/build-sdk/blob/main/docs/wiki/concepts/Assembly-Name-Generation.md#namespace-stripping);
this table records the result, not the list.

| Project | `AssemblyName` | Namespace root | Responsibility | In the sample |
| -- | -- | -- | -- | -- |
| `src/src/Domain` | `Acme.Shop.Domain` | `Acme.Shop.Domain` | Core | yes |
| `src/src/Application` | `Acme.Shop.Application` | `Acme.Shop.Application` | Application | yes |
| `src/src/Contracts` | `Acme.Shop.Contracts` | `Acme.Shop` | Contracts | yes |
| `src/src/Persistence` | `Acme.Shop.Persistence` | `Acme.Shop.Persistence` | Persistence | yes |
| `src/src/Composition` | `Acme.Shop.Composition` | `Acme.Shop.Composition` | Composition | yes |
| `src/src/API` | `Acme.Shop.API` | `Acme.Shop.API` | host | yes |
| `src/src/Worker` | `Acme.Shop.Worker` | `Acme.Shop.Worker` | host | yes |
| `src/tests/Domain.UnitTests` | `Acme.Shop.Domain.UnitTests` | `Acme.Shop.Domain` | tests, Unit | yes |
| `src/tests/Application.UnitTests` | `Acme.Shop.Application.UnitTests` | `Acme.Shop.Application` | tests, Unit | yes |
| `src/tests/API.IntegrationTests` | `Acme.Shop.API.IntegrationTests` | `Acme.Shop.API` | tests, Integration | yes |
| `src/tests/SharedTestingInfra` | `Acme.Shop.SharedTestingInfra` | `Acme.Shop` | shared testing | yes |
| `src/src/Abstractions` | `Acme.Shop.Abstractions` | `Acme.Shop` | Abstractions | no |
| `src/src/ServiceDefaults` | `Acme.Shop.ServiceDefaults` | `Acme.Shop` | host | no |
| `src/src/Shared` | `Acme.Shop.Shared` | `Acme.Shop` | Shared | no |
| `src/src/AppHost` | `Acme.Shop.AppHost` | `Acme.Shop.AppHost` | host | no |

A test project declares the namespace of the project it tests — `OrderTests` is in
`Acme.Shop.Domain.Orders`, beside `Order` — which is why its namespace root is its target's.

### Inside a project

- **A folder is a feature, and it is the namespace.** `Domain/Orders/Order.cs` declares
  `Acme.Shop.Domain.Orders`. Folders named for a *kind* of type — `Models/`, `Interfaces/`, `Services/`,
  `Helpers/`, `Enums/`, `Dtos/` — are not used: a feature's types live together.
- **A folder name is never a language keyword** of C# or Visual Basic, because it becomes a namespace
  segment: `Imports/` is `CA1716`, so the sample's import feature is `Importing/`.
- **One top-level type per file, named for the type** — except a closed set or a union, which shares
  one file with its cases (`OrderStatus.cs` holds `OrderStatus`, `Placed`, `Paid`, `Shipped`,
  `Cancelled`), so the whole set reads at once.
- **A port lives in the layer that needs it** (`Application/Orders/IOrderRepository.cs`), and its
  implementation in the layer that provides it (`Persistence/Orders/InMemoryOrderRepository.cs`).

### Type names

| Role | Name | Example |
| -- | -- | -- |
| Error union | `{Operation or Area}Error` | `OrderError`, `CancelOrderError` |
| Error case | the fact it reports, never `…Error` | `OrderHasNoLines`, `OrderNotFound` |
| Per-item outcome | what the item became | `LineParse` |
| Port | `I{Capability}` | `IOrderRepository` |
| Adapter | `{Technology}{Capability}` | `InMemoryOrderRepository` |
| Use case service | `{Area}Service` | `OrderService` |
| Telemetry | `I{Area}Telemetry`, a `[Logger]` interface | `IImportTelemetry` |
| Minimal-API endpoints | `{Area}Endpoints` | `OrderEndpoints` |
| Registration | `{Product}ServiceCollectionExtensions` | `ShopServiceCollectionExtensions` |
| Wire DTO | `{Thing}Request`, `{Thing}Response`, `{Thing}Dto` | `PlaceOrderRequest`, `OrderResponse` |
| Test class | `{Class}Tests`, in the class's namespace | `OrderEndpointsTests` |

## Why

**A name derived once cannot disagree with itself.** The prefix is written in one file and the project
name in one folder; everything else is computed. A word that every project in a solution shares belongs
in the prefix, said once, rather than in each project name: the samples in `event-sourcing`
(`Samples.AppHost`, `Samples.Web`) and `telemetry-sourcegenerator` (`SampleApp.AppHost`,
`SampleApp.APIService`) predate this page and carry the word in every name, which is one more thing to
keep consistent per project and nothing the derivation could not have done.

**A layer word in the prefix leaks into every namespace.** `Acme.Shop.Core` as a prefix makes
`Acme.Shop.Core.Domain.Orders`; the prefix names the product, and the layer is the project.

**Stripping surprises people exactly once, and then they guess.** That `Contracts` types live in
`Acme.Shop.Orders` while `Persistence` types live in `Acme.Shop.Persistence.Orders` is the SDK's design,
not an inconsistency; a table that says so up front is cheaper than the `IDE0130` errors that teach it.
This playbook's own template carried a hand-copied strip list that had already drifted — it listed
`Persistence`, `AppHost` and `Data`, which the SDK deliberately does not strip — which is why the table
records results and links the list.

**Kind folders scatter a feature.** `Models/Order.cs`, `Services/OrderService.cs` and
`Interfaces/IOrderRepository.cs` put one feature in three places in one project, and every change to it
touches all three. A feature folder keeps it in one.

**A predictable place is what lets an agent help.** An agent asked to add a cancellation rule to an
order should not have to search for where orders live; the blueprint answers it from the name alone.

## How it is enforced

| Rule | Enforced by |
| -- | -- |
| A `.csproj` name matches its folder | The build: `PurviewProjectFileNameMismatch` |
| `AssemblyName` and namespace root follow the prefix and project name | The build: the SDK's derivation |
| A namespace matches its folder, stripping included | The build: `IDE0130` is an error under the SDK — `samples/Acme.Shop` was checked by giving a `Contracts` type the namespace `Acme.Shop.Contracts.Orders`, which fails |
| A folder name is not a keyword | The build: `CA1716` |
| A public case of a closed set is not nested | The build: `CA1034` |
| Dependency direction between the projects | The architecture policy: [Architecture as Tests](Architecture-As-Tests.md) |
| This page's identity table is what the sample builds | `SolutionBlueprintTests`, in this repository: every `yes` row is evaluated with MSBuild and its declared namespaces are read from source |
| Feature folders rather than kind folders; the type-name table | **Review obligation** |
| Which optional projects a solution has | **Review obligation**, decided by [Project Responsibilities](Project-Responsibilities.md) |

`samples/Acme.Shop` is the runnable evidence. It builds the seven source projects and four test
projects marked `yes`, with the SDK imported exactly as a new solution would import it, and
`just samples-shop` builds it, runs its tests and runs the Worker's import. The rows marked `no` are not
built, because a sample that carried an AppHost, a Migrator and a front end would be a second product:
their identities come from build-sdk's table, and the sample's hosts are what an AppHost would
orchestrate.

## At your scale

- **One project.** `src/src/<Product>` and `src/tests/<Product>.UnitTests`; the namespace root is the
  prefix. Feature folders still apply inside it.
- **A small API.** `Domain`, `Application`, `API`, and a `Persistence` once something is stored. No
  `Composition` — compose in the host — and no `Contracts` until a client compiles against the API
  without taking the server.
- **An application with several hosts.** The full application shape, adding each optional project when
  [Project Responsibilities](Project-Responsibilities.md) says it earns its place, not in advance.
- **A library.** The library shape. A generator and its code fixes are separate projects because the SDK
  does not strip `SourceGenerator` or `CodeFixes`: each is its own assembly with its own namespace.

## See also

- [Repository Shape](Repository-Shape.md) — the layout around `src/`, and the derivation rules in detail
- [Project Responsibilities](Project-Responsibilities.md) — what each project is for, and when it exists
- [Modelling Closed Sets](Modelling-Closed-Sets.md) — the types that live inside the projects
- [Getting Started](../Getting-Started.md) — building the smallest of these, step by step
