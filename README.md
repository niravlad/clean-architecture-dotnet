# Clean Architecture in .NET 10: Order Management API

[![CI](https://github.com/niravlad/clean-architecture-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/niravlad/clean-architecture-dotnet/actions/workflows/ci.yml)

A small but complete reference for how a production .NET service is usually structured: strict layer boundaries, business rules in the domain, an API that only translates HTTP, and tests at every level. Domain: products, stock and orders.

## Architecture

![Architecture diagram](docs/architecture.svg)

<details><summary>Diagram source (Mermaid)</summary>

```mermaid
flowchart LR
  Api["Api: controllers, ProblemDetails, health, rate limiting"] --> App["Application: use-case handlers, ports, Result"]
  Infra["Infrastructure: EF Core, SQL Server"] --> App
  App --> Dom["Domain: entities, business rules"]
  Api -.->|composition root| Infra
```

</details>

| Layer | Depends on | Responsibility |
|-------|-----------|----------------|
| `OrderManagement.Domain` | nothing | Entities and invariants (`Product.Reserve`, `Order.AddItem`, `Order.Cancel`). Throws `DomainException`. |
| `OrderManagement.Application` | Domain | One handler class per use case, repository/unit-of-work **ports**, `Result<T>` for expected failures. No EF, no HTTP. |
| `OrderManagement.Infrastructure` | Application | EF Core `DbContext`, repository adapters, SQL Server setup. |
| `OrderManagement.Api` | Application, Infrastructure | Thin controllers, one place mapping errors to HTTP status codes, Swagger, health check, rate limiter. |

## Decisions worth noting
- **Rules live in the domain.** Adding an order line and reserving stock is one method, so they cannot drift apart. Cancelling restores stock exactly once.
- **Expected failures are values, not exceptions.** Handlers return `Result<T>`; the API maps `Validation / NotFound / Conflict` to 400 / 404 / 409 in `ApiControllerBase`.
- **Atomic writes.** Order and stock changes are saved in one `SaveChanges` transaction; `Product.RowVersion` (SQL Server `rowversion`) gives optimistic concurrency so two buyers cannot both take the last unit.
- **No mediator library.** Handlers are plain classes registered by convention; fewer moving parts and no licensing questions.
- **Price snapshot.** Order lines store the unit price at purchase time.
- **RFC 7807 everywhere.** Validation, business and unexpected errors all return `application/problem+json`; unexpected errors never leak internals.
- **Operational basics.** `/health` (with a database check), a per-IP rate limiter, `TimeProvider` for testable clocks, warnings treated as errors.

## Run it
Requires the .NET 10 SDK and SQL Server (LocalDB is fine on Windows).
```bash
dotnet run --project src/OrderManagement.Api     # creates + seeds OrderManagementDemo on LocalDB
# open http://localhost:5000/swagger  (check the console for the exact port)
```
With Docker:
```bash
export SA_PASSWORD='choose-a-strong-Passw0rd!'
docker compose up --build        # API on http://localhost:8080/swagger
```

## Tests
```bash
dotnet test
```
| Project | What it covers |
|---------|----------------|
| `Domain.Tests` (12) | Invariants: validation, stock reservation, totals, double cancel |
| `Application.Tests` (7) | Use cases against hand-written fakes: stock reservation, rollback on failure, cancel restores stock once |
| `Api.Tests` (6) | The real ASP.NET pipeline via `WebApplicationFactory`, SQL Server swapped for in-memory SQLite: full order lifecycle, 400/404/409 problem details, health |

CI (`.github/workflows/ci.yml`) restores, builds in Release and runs all tests on every push and pull request. The API was also run by hand against SQL Server 2019.

## Deliberately out of scope
Authentication (see my [business-management-api](https://github.com/niravlad/business-management-api) for JWT and roles), EF migrations (the demo uses `EnsureCreated`), and an outbox/messaging layer.

## License
MIT
