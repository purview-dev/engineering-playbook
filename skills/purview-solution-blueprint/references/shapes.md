# The two shapes

## Application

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
│   ├── Providers.<Platform>/      one named external platform each
│   ├── Adapters/                  application-defined capabilities
│   ├── Composition/               composes implementations for two or more hosts
│   ├── API/                       host: HTTP
│   ├── Worker/                    host: background work
│   ├── Migrator/                  host: applies schema changes deliberately
│   ├── WebApp/                    host: the browser front end
│   ├── ServiceDefaults/           operational defaults shared by the hosts
│   └── AppHost/                   Aspire orchestration of the hosts
└── tests/
    ├── <Project>.UnitTests/
    ├── <Project>.IntegrationTests/
    └── SharedTestingInfra/
```

Start with `Domain`, `Application` and one host. Add the rest when the condition holds:

| Project | Add it when | Until then |
| -- | -- | -- |
| `Contracts` | a client compiles against the API without taking the server | the API owns its request and response types |
| `Persistence` | something is stored | nothing |
| `Providers.<Platform>` | the product integrates a named platform | nothing |
| `Adapters` | a capability has a technology behind it | nothing |
| `Composition` | two hosts compose the same implementations | compose in the host |
| `Migrator` | schema changes are applied by a deployment step | migrate in development only |
| `ServiceDefaults` | two hosts share operational defaults | the host configures itself |
| `AppHost` | the hosts are orchestrated with Aspire | run each host directly |

## Library

```text
src/
├── <Product>.slnx
├── src/
│   ├── <Product>/
│   ├── SourceGenerator/
│   ├── SourceGenerator.CodeFixes/
│   ├── Examples/
│   └── Benchmarks/
└── tests/
    ├── <Product>.UnitTests/
    ├── SourceGenerator.UnitTests/
    └── Repository.UnitTests/
```

purview-dev/unions is this shape. A generator and its code fixes are separate assemblies with separate
namespaces, which is why the SDK does not strip `SourceGenerator` or `CodeFixes`.
