# SpringCo Banking — FinTech Backend

A core-banking backend built for the SpringCo assessment with **ASP.NET Core 8**,
**EF Core**, and **MySQL**, using **Clean Architecture** and **DDD**. It models
customers, the five account products (FLEX, DELUXE, VIVA, PIGGY, SUPA), atomic
money movement (fund / withdraw / transfer), and interest accrual, with production
concerns layered on: API-key auth, request validation, idempotency, concurrency
safety, rate limiting, soft delete, caching, and structured logging.

> **Build note:** restore/build/test with the .NET 8 SDK on your machine (or via the
> provided Docker setup). See [Getting started](#getting-started).

---

## Tech stack

| Area | Choice |
|------|--------|
| Runtime / API | .NET 8, ASP.NET Core 8 Web API |
| Persistence | EF Core 8 + Pomelo MySQL provider, MySQL 8 |
| Architecture | Clean Architecture, DDD, Repository + Unit of Work |
| Auth | Static **API key** via `X-Api-Key` header |
| Validation | FluentValidation (auto-validation, 422 with field errors) |
| Resilience | Polly retry + EF execution strategy (transient deadlock/lock-wait) |
| Concurrency | Optimistic `RowVersion` + pessimistic `SELECT … FOR UPDATE` on money moves |
| Idempotency | `Idempotency-Key` header on fund/withdraw/transfer |
| Rate limiting | Fixed-window limiter -> 429 |
| Soft delete | `IsDeleted` flag + global EF query filter (rows are never physically removed) |
| Caching | In-memory (`IMemoryCache`) on safe reference reads |
| Logging | Serilog (console + file), correlation IDs |
| Docs | Swagger / OpenAPI |
| Tests | xUnit, FluentAssertions, EF InMemory; Testcontainers for integration |
| Container | Docker, docker-compose |

## Solution layout

```
SpringCo.Banking/
├─ SpringCo.Banking.sln
├─ src/
│  ├─ SpringCo.Domain/          # entities, enums, domain exceptions, interfaces
│  ├─ SpringCo.Application/     # services, DTOs, Result<T>, validators, caching
│  ├─ SpringCo.Infrastructure/  # EF Core, repositories, UnitOfWork, Polly
│  └─ SpringCo.Api/             # controllers, middleware, API-key, Swagger, health
├─ tests/
│  ├─ SpringCo.UnitTests/
│  └─ SpringCo.IntegrationTests/
├─ docs/
└─ docker-compose.yml
```

## Business rules

- A **FLEX account is auto-created** when a customer is onboarded (same transaction).
- A customer may hold **1–5 accounts**; a 6th is rejected.
- A customer can **fund / withdraw** from any of their accounts, and **transfer between their own accounts**.
- **No overdrafts / no negative balances** — enforced in the `Account` aggregate and by a DB `CHECK (Balance >= 0)`.
- Interest accrues only on **Active** accounts with balance **≥ NGN 20,000**.

| Account | FLEX | DELUXE | VIVA | PIGGY | SUPA |
|---------|------|--------|------|-------|------|
| Annual rate | 2.5% | 3.5% | 6.0% | 9.2% | 10.0% |

---

## Authentication

All controller endpoints require an API key sent in the **`X-Api-Key`** header.
Health checks are open. Set the key in `appsettings.json` (`"ApiKey"`) or the
`ApiKey` environment variable.

```bash
curl -H "X-Api-Key: YOUR_LOCAL_DEV_KEY" http://localhost:8080/api/v1/customers
```

In Swagger, click **Authorize**, paste the key once, and it's sent on every request.

---

## API surface & payloads

All routes are versioned: `/api/v1/...`. Money-moving endpoints additionally
require an **`Idempotency-Key`** header.

### Customers — CRUD

```
POST   /api/v1/customers
GET    /api/v1/customers/{id}
GET    /api/v1/customers?page=1&pageSize=20
PUT    /api/v1/customers/{id}
DELETE /api/v1/customers/{id}        # soft delete
```

Create payload (a FLEX account is auto-created in the response):

```json
{
  "firstName": "Grace",
  "lastName": "Hopper",
  "email": "grace@example.com",
  "phoneNumber": "08011112222",
  "bvn": "22200000001"
}
```

Update payload:

```json
{ "firstName": "Grace", "lastName": "Hopper", "phoneNumber": "08011112299" }
```

### Accounts — CRUD + create-for-customer

```
POST   /api/v1/accounts
GET    /api/v1/accounts/{id}
GET    /api/v1/accounts?accountType=Flex&customerId={guid}&page=1&pageSize=20
DELETE /api/v1/accounts/{id}         # soft delete; blocked if balance > 0
GET    /api/v1/accounts/types        # account-type catalog (rates, ranking)
```

Create payload (`accountType`: Flex=1, Deluxe=2, Viva=3, Piggy=4, Supa=5 — name or number accepted):

```json
{ "customerId": "11111111-1111-1111-1111-111111111111", "accountType": "Deluxe" }
```

### Transactions — fund / withdraw / transfer

Each requires headers: `X-Api-Key` and `Idempotency-Key: <unique-per-request>`.

```
POST   /api/v1/transactions/fund
POST   /api/v1/transactions/withdraw
POST   /api/v1/transactions/transfer
GET    /api/v1/transactions/history?accountId={guid}&page=1&pageSize=20
```

Fund / Withdraw payload:

```json
{ "accountId": "a111...-...", "amount": 50000.00, "narration": "Initial funding" }
```

Transfer payload (between the customer's own accounts):

```json
{
  "fromAccountId": "a111...-...",
  "toAccountId":   "a222...-...",
  "amount": 30000.00,
  "narration": "Move to savings"
}
```

### Interest

```
POST   /api/v1/interest/calculate                          # all qualifying accounts
POST   /api/v1/interest/calculate/customer/{customerId}    # one customer's accounts
POST   /api/v1/interest/calculate/account/{accountId}      # single account
```

Returns the principal, annual rate, and computed interest (monthly accrual =
`round(balance × rate / 12, 2)`); accounts below NGN 20,000 return `NOT_ELIGIBLE`.

### Relationships — view customers, accounts & balances (+ required filters)

```
GET /api/v1/relationships                                       # all customers + account counts + total balances
GET /api/v1/relationships/customers/by-account-type?accountType=Supa   # filter: customers holding a given type
GET /api/v1/relationships/customers/{customerId}/accounts       # filter: accounts for a specific customer
GET /api/v1/relationships/accounts/without-customer             # filter: ownerless accounts (owner soft-deleted)
GET /api/v1/relationships/customers/zero-balance                # filter: customers with zero total balance
```

Example response (`GET /api/v1/relationships`):

```json
{
  "success": true,
  "data": [
    {
      "customerId": "11111111-1111-1111-1111-111111111111",
      "customerName": "Ada Obi",
      "accountCount": 2,
      "totalBalance": 300000.00,
      "totalInterestEarned": 0
    }
  ]
}
```

> Note on *accounts without any customer*: the domain requires every account to be
> created under a customer (non-nullable owner), so "ownerless" is interpreted as an
> account whose customer has been **soft-deleted** — the account remains but its owner
> is no longer active. The query bypasses the soft-delete filter to surface these.

### Operational

```
GET    /health        # aggregate
GET    /health/live   # liveness
GET    /health/ready  # readiness (MySQL reachable)
```

### Standard error envelope

```json
{
  "success": false,
  "code": "INSUFFICIENT_FUNDS",
  "message": "Insufficient balance.",
  "correlationId": "a1b2c3d4-...",
  "timestamp": "2026-06-25T00:00:00Z"
}
```

| HTTP | When |
|------|------|
| 400 | malformed request / missing `Idempotency-Key` |
| 401 | missing or invalid `X-Api-Key` |
| 404 | entity not found |
| 409 | business conflict (insufficient funds, duplicate email, concurrency) |
| 422 | validation failure (field errors) |
| 429 | rate limit exceeded |
| 500 | unhandled error (correlation id logged) |

---

## Getting started

### Prerequisites
- .NET 8 SDK
- MySQL 8 (or use docker-compose, which provisions one)
- `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`

### Run locally

```bash
# 1. restore & build
dotnet restore
dotnet build

# 2. configure
#    edit src/SpringCo.Api/appsettings.Development.json:
#      ConnectionStrings:Default  -> your MySQL
#      ApiKey                     -> any local dev key

# 3. apply migrations (Development also auto-migrates on startup)
dotnet ef migrations add InitialCreate \
    --project src/SpringCo.Infrastructure --startup-project src/SpringCo.Api
dotnet ef database update \
    --project src/SpringCo.Infrastructure --startup-project src/SpringCo.Api

# 4. run
dotnet run --project src/SpringCo.Api
# Swagger UI: https://localhost:5001/swagger
```

### Run with Docker

```bash
docker compose up --build
# API on http://localhost:8080  (Swagger at /swagger)
```

### Connection string format

```
Server=localhost;Port=3306;Database=springco_banking;User=root;Password=<pwd>;AllowPublicKeyRetrieval=true;SslMode=None;
```

### API key

Set a value in `src/SpringCo.Api/appsettings.Development.json` (or the `ApiKey`
environment variable), then send it as the `X-Api-Key` header on every request.

```json
"ApiKey": "YOUR_LOCAL_DEV_KEY"
```

---

## Tests

```bash
# unit tests (fast, in-memory) — run these while developing
dotnet test tests/SpringCo.UnitTests

# integration tests (spins up a real MySQL via Testcontainers — REQUIRES Docker running)
dotnet test tests/SpringCo.IntegrationTests
```

Coverage highlights: account credit/debit and overdraft prevention, the interest-rate
table and the NGN 20,000 qualifying boundary, auto-FLEX onboarding, the 5-account cap,
duplicate `Idempotency-Key` processed once, and a **concurrent-withdrawal race test**
asserting balances never go negative.

> The integration tests go through the real HTTP pipeline, so requests must include
> the `X-Api-Key` header (the test factory supplies a known key). If Docker is not
> running, these tests fail in the fixture with a Docker error — run the unit tests
> alone in that case.

---

## Database schema & seed

`docs/schema.sql` contains the reference MySQL 8 DDL (mirrors the EF model) plus
idempotent **seed data**: three live customers each with an auto-FLEX account,
additional tiers, a completed two-leg transfer, an interest accrual, and one
soft-deleted customer/account so the query filter (and the *accounts without
customer* view) can be verified. Prefer EF migrations for the real schema; the SQL
is a review/bootstrap reference.

---

## Implemented vs. pending (honest status)

**Implemented** — Customer CRUD; Account CRUD + create-for-customer; fund / withdraw /
transfer; interest calculation with the rate table and 20,000 minimum; the full
relationship/filter views (all customers with balances, customers by account type,
accounts for a customer, accounts without a customer, customers with zero balance);
API-key auth; validation; idempotency; rate limiting; soft delete; caching; Polly
retry; Serilog; health checks; unit + integration tests.

**Not built (and why):** a token/login endpoint — not needed, since auth is a static
API key. `AuditLog` / `ErrorLog` write-paths are scaffolded (entities + EF configs
exist) but the persistence wiring is not yet connected. Polly is limited to retry
(circuit-breaker / timeout / fallback not added). EF migrations are generated on your
machine (no migration files are committed).