# What each project resolves to

For `NamespacePrefix` `Acme.Shop`. **Namespace root** is what the code at the project's root folder
declares; a subfolder appends its path. The rows marked as built are checked against
`samples/Acme.Shop` by the playbook's `SolutionBlueprintTests`; the others follow the SDK's documented
derivation.

| Project | `AssemblyName` | Namespace root | Built by the sample |
| -- | -- | -- | -- |
| `Domain` | `Acme.Shop.Domain` | `Acme.Shop.Domain` | yes |
| `Application` | `Acme.Shop.Application` | `Acme.Shop.Application` | yes |
| `Contracts` | `Acme.Shop.Contracts` | `Acme.Shop` (stripped) | yes |
| `Persistence` | `Acme.Shop.Persistence` | `Acme.Shop.Persistence` (not stripped) | yes |
| `Composition` | `Acme.Shop.Composition` | `Acme.Shop.Composition` | yes |
| `API` | `Acme.Shop.API` | `Acme.Shop.API` | yes |
| `Worker` | `Acme.Shop.Worker` | `Acme.Shop.Worker` | yes |
| `Domain.UnitTests` | `Acme.Shop.Domain.UnitTests` | `Acme.Shop.Domain` (its target's) | yes |
| `API.IntegrationTests` | `Acme.Shop.API.IntegrationTests` | `Acme.Shop.API` (its target's) | yes |
| `SharedTestingInfra` | `Acme.Shop.SharedTestingInfra` | `Acme.Shop` (stripped) | yes |
| `Abstractions` | `Acme.Shop.Abstractions` | `Acme.Shop` (stripped) | no |
| `ServiceDefaults` | `Acme.Shop.ServiceDefaults` | `Acme.Shop` (stripped) | no |
| `Shared` | `Acme.Shop.Shared` | `Acme.Shop` (stripped) | no |
| `AppHost` | `Acme.Shop.AppHost` | `Acme.Shop.AppHost` (not stripped) | no |

Two consequences worth knowing:

- **Two stripped projects share a namespace root.** `Contracts` and `Shared` both declare under
  `Acme.Shop`. Feature folders keep their types apart (`Acme.Shop.Orders` for a contract); a type-name
  collision between them is the signal to keep a suffix with `<NamespaceRemoveSuffix Remove="Contracts" />`
  after the SDK import.
- **The evaluated `RootNamespace` is not always what the code declares.** MSBuild reports
  `Acme.Shop.Contracts` for `Contracts`; the build strips it to `Acme.Shop`, and `IDE0130` holds the code
  to the stripped value.
