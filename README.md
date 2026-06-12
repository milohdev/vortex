# Vortex — Multi-tenant Banking Platform

A multi-tenant financial API built with ASP.NET Core (.NET 10) for the Riwi Hackathon. The platform implements a **database-per-tenant** isolation strategy, where each client organization operates in a completely isolated PostgreSQL database. Core features include multi-currency transfers with per-tenant exchange rates and commissions, Redis-backed idempotency guaranteeing zero double-debits, and a JWT-based authentication pipeline that resolves tenant context on every request.

## Architecture

vortex uses four data stores, each with a distinct responsibility:

| Store | Role |
|---|---|
| **PostgreSQL — Central** (`bankos_central`) | Tenant registry: slugs, connection strings, commission config, exchange rates |
| **PostgreSQL — Per-tenant** (`bankos_tenant_*`) | Domain data: `users`, `accounts`, `transactions` — fully isolated per client |
| **Redis** | Idempotency keys (24 h TTL, atomic `SET NX`) and rate limiting counters |
| **MongoDB** | Append-only audit log |

Tenant resolution happens at request time: `TenantResolutionMiddleware` extracts the `tenant_id` claim from the JWT, fetches the matching `connection_string` from `bankos_central`, and injects it into a scoped `TenantDbContext`. Domain entities carry no `TenantId` column — isolation is enforced by the connection itself.

**Middleware pipeline order:** ExceptionHandling → CorrelationId → Authentication/Authorization → TenantResolution → Idempotency → RateLimit → Controllers

## Quick Start

```bash
# 1. Configure environment variables
cp .env.example .env
# Edit .env and fill in POSTGRES_PASSWORD, JWT_SECRET, etc.

# 2. Start all services (API + PostgreSQL + Redis + MongoDB)
docker compose up --build
```

The API will be available at `http://localhost:8080`.  
Interactive documentation (Scalar): `http://localhost:8080/scalar/v1`

The database seed runs automatically on startup and creates two tenants with users and accounts.

## Test Credentials

### Platform Admin (`bankos_central`)

| Email | Password | Access |
|---|---|---|
| `superadmin@vortex.com` | `SuperAdmin1234!` | Platform-level admin |

### Cooperativa Alfa — slug: `cooperativa-alfa`

Commission: **Fixed $2.50** per transfer · Max transaction: **$5,000,000 COP** · Main currency: **COP**

| Email | Password | Role | Accounts |
|---|---|---|---|
| `admin@cooperativa-alfa.com` | `Admin1234!` | Administrador | — |
| `cliente1@cooperativa-alfa.com` | `Cliente1234!` | Cliente | `10001` COP $1,000,000 · `10002` USD $500 |
| `cliente2@cooperativa-alfa.com` | `Cliente1234!` | Cliente | `10003` COP $2,500,000 |

Exchange rates: USD→COP `4200` · COP→USD `0.000238` · EUR→COP `4500` · COP→EUR `0.000222`

### FinTech Beta — slug: `fintech-beta`

Commission: **1.5%** of transfer amount · Max transaction: **$10,000 USD** · Main currency: **USD**

| Email | Password | Role | Accounts |
|---|---|---|---|
| `admin@fintech-beta.com` | `Admin1234!` | Administrador | — |
| `cliente1@fintech-beta.com` | `Cliente1234!` | Cliente | `20001` USD $1,000 · `20002` COP $4,200,000 |
| `cliente2@fintech-beta.com` | `Cliente1234!` | Cliente | `20003` USD $250 |

Exchange rates: USD→COP `4200` · COP→USD `0.000238` · EUR→USD `1.08` · USD→EUR `0.925`

## Demo Scenarios

### Scenario 1 — Tenant Isolation

Demonstrates that a JWT from Tenant A can never access data from Tenant B.

```http
# Step 1 — Login as Cooperativa Alfa
POST /api/v1/auth/login
Content-Type: application/json

{ "slug": "cooperativa-alfa", "email": "cliente1@cooperativa-alfa.com", "password": "Cliente1234!" }

# Step 2 — Login as FinTech Beta
POST /api/v1/auth/login
Content-Type: application/json

{ "slug": "fintech-beta", "email": "cliente1@fintech-beta.com", "password": "Cliente1234!" }

# Step 3 — Fetch accounts with each token
GET /api/v1/accounts
Authorization: Bearer <JWT_ALFA>
# Returns only accounts 10001, 10002

GET /api/v1/accounts
Authorization: Bearer <JWT_BETA>
# Returns only accounts 20001, 20002
```

Each JWT carries a `tenant_id` claim. `TenantResolutionMiddleware` uses it to connect to the correct isolated database — there is no shared table, no global query filter.

---

### Scenario 2 — Idempotency (no double debit)

Demonstrates that retrying a transfer with the same `Idempotency-Key` returns the cached response without touching the database a second time.

```http
# Step 1 — Login
POST /api/v1/auth/login
{ "slug": "cooperativa-alfa", "email": "cliente1@cooperativa-alfa.com", "password": "Cliente1234!" }

# Step 2 — First attempt (succeeds)
POST /api/v1/transactions/transfer
Authorization: Bearer <token>
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
Content-Type: application/json

{ "sourceAccountId": "<account-10001-id>", "destinationAccountId": "<account-10003-id>", "amount": 50000 }

# Response: 200 OK — balance debited once

# Step 3 — Retry with the SAME key (simulates a dropped connection)
POST /api/v1/transactions/transfer
Authorization: Bearer <token>
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000

# Response: 200 OK — identical cached response, PostgreSQL not touched
```

The Redis key `idempotency:{tenantId}:{userId}:{key}` transitions from `in-progress` to `completed:{statusCode}:{body}`. The second request replays the stored response without executing any business logic.

---

### Scenario 3 — Multi-currency Transfer with Commission

Demonstrates a transfer between accounts in different currencies. The commission is charged in the source currency; only the net amount is converted to the destination currency.

```http
# Step 1 — Login as FinTech Beta
POST /api/v1/auth/login
{ "slug": "fintech-beta", "email": "cliente1@fintech-beta.com", "password": "Cliente1234!" }

# Step 2 — Transfer 100 USD (account 20001) → COP (account 20002)
POST /api/v1/transactions/transfer
Authorization: Bearer <token>
Idempotency-Key: <new-uuid>
Content-Type: application/json

{ "sourceAccountId": "<account-20001-id>", "destinationAccountId": "<account-20002-id>", "amount": 100 }
```

Expected calculation:

| Field | Value |
|---|---|
| Amount | $100.00 USD |
| Commission (1.5%) | $1.50 USD |
| Total debit | $101.50 USD |
| Source balance after | $898.50 USD |
| Exchange rate (USD→COP) | 4200 |
| Converted amount | $420,000 COP |
| Destination balance after | $4,620,000 COP |

The `Transaction` record stores `original_amount`, `commission`, `exchange_rate`, and `converted_amount` separately for full auditability.

## API Documentation

Interactive documentation is available at `http://localhost:8080/scalar/v1` (Scalar UI).

All mutating endpoints (`POST`, `PUT`, `PATCH`, `DELETE`) require two additional headers:

| Header | Description |
|---|---|
| `Idempotency-Key` | A client-generated UUID. Omitting it returns `400 Bad Request`. |
| `X-Correlation-ID` | Optional. If omitted, the server generates one and returns it in the response header. |

All responses follow the `ApiResponse<T>` envelope:

```json
{ "success": true,  "data": { ... } }
{ "success": false, "error": { "code": "INSUFFICIENT_FUNDS", "message": "..." } }
```

Endpoints under `/api/v1/auth` and `/api/v1/platform` are exempt from the `Idempotency-Key` requirement.

## Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10 / ASP.NET Core |
| ORM | Entity Framework Core 9 (Npgsql provider) |
| Relational DB | PostgreSQL 16 |
| Cache / Idempotency | Redis 7 (StackExchange.Redis) |
| Audit log | MongoDB 7 |
| Authentication | JWT Bearer — HS256 symmetric key |
| Validation | FluentValidation |
| Mapping | AutoMapper |
| Password hashing | BCrypt.Net-Next |
| Logging | Serilog with correlation ID propagation |
| API docs | Scalar (`/scalar/v1`) |
| Containerization | Docker / Docker Compose |