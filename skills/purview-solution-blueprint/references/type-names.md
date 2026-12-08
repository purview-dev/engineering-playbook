# Type names

| Role | Name | Example |
| -- | -- | -- |
| Error union | `{Operation or Area}Error` | `OrderError`, `CancelOrderError` |
| Error case | the fact it reports, never `…Error` | `OrderHasNoLines`, `OrderNotFound` |
| Per-item outcome | what the item became | `LineParse` |
| Closed set | the concept | `OrderStatus`, with `Placed`, `Paid`, `Shipped`, `Cancelled` beside it |
| Port | `I{Capability}` | `IOrderRepository` |
| Adapter | `{Technology}{Capability}` | `InMemoryOrderRepository` |
| Use case service | `{Area}Service` | `OrderService` |
| Telemetry | `I{Area}Telemetry`, a `[Logger]` interface | `IImportTelemetry` |
| Minimal-API endpoints | `{Area}Endpoints` | `OrderEndpoints` |
| Registration | `{Product}ServiceCollectionExtensions` | `ShopServiceCollectionExtensions` |
| Wire DTO | `{Thing}Request`, `{Thing}Response`, `{Thing}Dto` | `PlaceOrderRequest`, `OrderResponse`, `OrderLineDto` |
| Test class | `{Class}Tests`, in the class's namespace | `OrderEndpointsTests` in `Acme.Shop.API.Orders` |

A name states a responsibility, not a category: `OrderService`, not `OrderManager` or `OrderHelper`. A
host's types are `internal` — a host is not referenced, and `CA1515` asks for it — while a library's
public surface is what it ships.
