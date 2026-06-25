# SpringCo Banking — Solution Architecture

## Clean Architecture layering

```mermaid
flowchart TB
    subgraph API["SpringCo.Api  (Presentation)"]
        CTRL["Controllers<br/>Customers · Accounts · Transactions · Interest"]
        MW["Middleware<br/>GlobalException · CorrelationId"]
        FLT["Filters<br/>RequireIdempotencyKey"]
        AUTH["JWT AuthN/AuthZ · RateLimiter · Swagger · HealthChecks"]
    end

    subgraph APP["SpringCo.Application  (Use cases)"]
        SVCS["Services<br/>Customer · Account · Transaction · Interest"]
        DTO["DTOs · Result&lt;T&gt; · PagedResult"]
        VAL["FluentValidation validators"]
        IFACE["Service interfaces · ICurrentUser"]
    end

    subgraph DOM["SpringCo.Domain  (Enterprise core)"]
        ENT["Entities / Aggregates<br/>Customer · Account · Transaction · ..."]
        ENUM["Enums · Domain exceptions"]
        RIFACE["Repository &amp; UoW interfaces"]
    end

    subgraph INFRA["SpringCo.Infrastructure  (Adapters)"]
        EF["EF Core 8 · AppDbContext · Configurations"]
        REPO["Repositories · UnitOfWork (Polly retry)"]
        GEN["AccountNumberGenerator · IdempotencyStore"]
        MYSQL[("MySQL 8")]
    end

    CTRL --> SVCS
    MW -.-> SVCS
    SVCS --> IFACE
    SVCS --> RIFACE
    SVCS --> ENT
    VAL --> DTO
    REPO -.implements.-> RIFACE
    EF --> MYSQL
    REPO --> EF

    classDef db fill:#1f2937,stroke:#0ea5e9,color:#e5e7eb;
    class MYSQL db;
```

**Dependency rule:** arrows point inward. `Domain` depends on nothing.
`Application` depends only on `Domain`. `Infrastructure` and `Api` depend on
`Application`/`Domain`. Concrete persistence is bound at the composition root
(`Program.cs` → `AddApplication()` + `AddInfrastructure(config)`).

## Project map

| Project | Responsibility | Key dependencies |
|---------|----------------|------------------|
| `SpringCo.Domain` | Entities, aggregates, enums, domain exceptions, repository/UoW interfaces | none |
| `SpringCo.Application` | Services (use cases), DTOs, `Result<T>`, validators, mapping | Domain, FluentValidation |
| `SpringCo.Infrastructure` | EF Core context + configs, repositories, UnitOfWork, Polly, generators | Application, EF Core, Pomelo MySQL, Polly |
| `SpringCo.Api` | Controllers, middleware, filters, JWT, Swagger, rate limiting, health | Application, Infrastructure |
| `SpringCo.UnitTests` | Domain + service tests (in-memory) | xUnit, Moq, FluentAssertions |
| `SpringCo.IntegrationTests` | End-to-end with real MySQL (Testcontainers) | Mvc.Testing, Testcontainers.MySql |

## Cross-cutting concerns

| Concern | Implementation |
|---------|----------------|
| Error handling | `GlobalExceptionMiddleware` → standardized `{success,code,message,correlationId,timestamp}` envelope; 400/401/403/404/409/422/429/500 |
| Idempotency | `Idempotency-Key` header (required filter) + `IdempotencyStore` replays cached response |
| Concurrency | Optimistic `RowVersion` on all tables **+** pessimistic `SELECT … FOR UPDATE` for money moves |
| Fault tolerance | EF execution strategy + Polly retry on deadlock (1213) / lock-wait (1205) / concurrency |
| Transaction safety | `UnitOfWork.ExecuteInTransactionAsync` at `Serializable` isolation; all-or-nothing |
| Observability | Serilog structured logs, `X-Correlation-Id` propagation, `/health` · `/health/live` · `/health/ready` |
| Security | JWT bearer, role-based auth (Admin/Customer/Auditor), parameterized queries, secrets never logged |
| API standards | URL versioning `v{n}`, pagination, filtering, sorting |
