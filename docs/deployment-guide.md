# SpringCo Banking — Deployment Guide

This guide covers building, configuring, and running the SpringCo Banking API in
local, Docker, and production environments.

---

## 1. Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| .NET SDK | 8.0.x | `dotnet --version` |
| MySQL | 8.0+ | InnoDB; `utf8mb4` |
| Docker / Docker Compose | latest | for containers + integration tests |
| dotnet-ef | 8.0.x | `dotnet tool install --global dotnet-ef` |

---

## 2. Configuration

Configuration is layered: `appsettings.json` → `appsettings.{Environment}.json` →
**environment variables** (highest priority). **Never commit real secrets** — supply
them via environment variables or a secret manager.

### Required settings

| Key | Env var | Example |
|-----|---------|---------|
| `ConnectionStrings:Default` | `ConnectionStrings__Default` | `Server=mysql;Port=3306;Database=springco_banking;User=springco;Password=...;` |
| `Jwt:Issuer` | `Jwt__Issuer` | `springco-banking` |
| `Jwt:Audience` | `Jwt__Audience` | `springco-clients` |
| `Jwt:SigningKey` | `Jwt__SigningKey` | 32+ char random secret |
| `Jwt:AccessTokenMinutes` | `Jwt__AccessTokenMinutes` | `15` |
| `Jwt:RefreshTokenDays` | `Jwt__RefreshTokenDays` | `7` |
| `ASPNETCORE_ENVIRONMENT` | — | `Production` |

> The JWT signing key must be **≥ 32 bytes** and stored as a secret. Rotate periodically.

---

## 3. Database migrations

EF Core migrations are the source of truth (see also `docs/schema.sql` for a manual DDL reference).

```bash
# create the initial migration (once)
dotnet ef migrations add InitialCreate \
    --project src/SpringCo.Infrastructure \
    --startup-project src/SpringCo.Api

# apply to the target database
dotnet ef database update \
    --project src/SpringCo.Infrastructure \
    --startup-project src/SpringCo.Api
```

- In **Development** the API auto-applies migrations on startup.
- In **Production**, run `database update` (or generate an idempotent SQL script with
  `dotnet ef migrations script --idempotent`) as a controlled release step — do **not**
  auto-migrate production.

---

## 4. Local run

```bash
dotnet restore
dotnet build
dotnet run --project src/SpringCo.Api
```

- HTTP/HTTPS endpoints per `launchSettings`/Kestrel config.
- Swagger UI at `/swagger` (Development only).

---

## 5. Docker

### Compose (API + MySQL)

```bash
docker compose up --build
```

`docker-compose.yml` provisions:
- `mysql:8.0` with a healthcheck, database `springco_banking`, user `springco`.
- `api` built from `src/SpringCo.Api/Dockerfile`, `depends_on` MySQL **healthy**,
  configured via `ConnectionStrings__Default` and `Jwt__SigningKey` env vars,
  exposed on **8080**.

### Image only

```bash
docker build -t springco-banking:latest -f src/SpringCo.Api/Dockerfile .
docker run -p 8080:8080 \
  -e ConnectionStrings__Default="Server=...;Database=springco_banking;User=...;Password=...;" \
  -e Jwt__SigningKey="<32+char-secret>" \
  -e ASPNETCORE_ENVIRONMENT=Production \
  springco-banking:latest
```

The image runs as a **non-root** user and exposes port **8080** with a container
`HEALTHCHECK` hitting `/health/live`.

---

## 6. Health & observability

| Endpoint | Purpose | Use |
|----------|---------|-----|
| `/health` | aggregate | dashboards |
| `/health/live` | process is up | liveness probe |
| `/health/ready` | dependencies (MySQL) reachable | readiness probe |

Kubernetes example:

```yaml
livenessProbe:
  httpGet: { path: /health/live, port: 8080 }
  initialDelaySeconds: 10
  periodSeconds: 10
readinessProbe:
  httpGet: { path: /health/ready, port: 8080 }
  initialDelaySeconds: 15
  periodSeconds: 10
```

- **Logging:** Serilog writes structured logs to console (and file). Ship console logs
  to your aggregator (ELK / Loki / CloudWatch). Every request carries an
  `X-Correlation-Id` echoed in responses and logs.
- **Rate limiting:** fixed-window limiter returns **429** when exceeded; tune the
  window/permit in `Program.cs`.

---

## 7. Production checklist

- [ ] `ASPNETCORE_ENVIRONMENT=Production`; auto-migrate disabled; migrations applied as a release step.
- [ ] `Jwt__SigningKey` and DB credentials sourced from a secret manager, not files.
- [ ] TLS terminated at ingress/load balancer; HTTPS enforced.
- [ ] MySQL: automated backups + point-in-time recovery; least-privilege app user.
- [ ] Connection string uses a non-root DB user scoped to `springco_banking`.
- [ ] Liveness/readiness probes wired; autoscaling on CPU/latency.
- [ ] Log shipping + alerting on 5xx rate and error-log volume.
- [ ] Resource limits/requests set on the container.
- [ ] Run `dotnet test` (unit + integration) green in CI before deploy.

---

## 8. Rollback

- Application: redeploy the previous image tag.
- Database: apply the prior migration (`dotnet ef database update <PreviousMigration>`)
  or a pre-generated down-script. Always back up before forward migration.
