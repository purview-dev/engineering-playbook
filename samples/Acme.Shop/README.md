# Acme.Shop — the solution blueprint, built

This is what a new Purview application solution looks like, with the SDK imported exactly as a new
repository would import it. [Solution Blueprint](../../docs/wiki/foundations/Solution-Blueprint.md) is the
rule; this is the evidence, and the playbook's `SolutionBlueprintTests` holds that page's identity table to
what this sample builds.

| Project | Shows |
| -- | -- |
| `src/src/Domain` | `Order`, a `closed` `OrderStatus` hierarchy, and an `OrderError` keyword union returned in a `Result` |
| `src/src/Application` | the `IOrderRepository` port, `OrderService`, an included union (`CancelOrderError`), and `LineParse` — a `[GenerateUnion]` value created for every imported line |
| `src/src/Contracts` | wire DTOs; the SDK strips `Contracts`, so they live in `Acme.Shop.Orders` |
| `src/src/Persistence` | the in-memory adapter for the port; `Persistence` is not stripped |
| `src/src/Composition` | one registration for both hosts |
| `src/src/API` | a minimal API that maps each result case to a response, with no discard arm |
| `src/src/Worker` | an import that reports through a source-generated `[Logger]` interface |
| `src/tests/*` | unit and integration tiers by name, `TestBuilder`, and an allocation test proving `LineParse` does not box |

## Run it

```text
just samples-shop
```

Without `just`:

```text
dotnet test --solution samples/Acme.Shop/src/Acme.Shop.slnx
dotnet run --project samples/Acme.Shop/src/src/Worker/Worker.csproj
```

The Worker imports `orders.csv`, rejects the two malformed lines with a reason each, and places one order
from the rest.

## Not built here

An `AppHost`, `ServiceDefaults`, a `Migrator` and a front end are part of the full application shape, and
the blueprint page gives their identities. A sample that carried them would be a second product; the two
hosts here are what an AppHost would orchestrate. EF Core and the identifier conventions are in
`samples/Acme.Persistence`.
