# Arquitectura del Sistema vortex

vortex implementa una estrategia **database-per-tenant**: una base de datos central (`bankos_central`) almacena el registro de tenants y la cadena de conexión de cada uno. Cuando llega una petición autenticada, el `TenantResolutionMiddleware` lee el claim `tenant_id` del JWT, consulta la base central para obtener la connection string del tenant activo y la inyecta en `ITenantContext`. El `TenantDbContext` se construye en tiempo de request a partir de esa connection string, garantizando aislamiento total entre tenants sin filtros de consulta globales.

```mermaid
graph TB
    Client["Flutter App"]

    subgraph Docker["Docker Network — vortex-net"]
        subgraph API["API — vortex-api (ASP.NET Core .NET 10, :8080)"]
            MW["Middleware Pipeline\n───────────────────\n1. ExceptionHandling\n2. CorrelationId\n3. Authentication / Authorization\n4. TenantResolution\n5. Idempotency\n6. RateLimiting"]
            SVC["Services\n───────────────────\nAuthService · AccountService\nTransactionService · TenantService\nAuditService · WebhookService"]
        end

        subgraph PG["PostgreSQL — vortex-postgres (postgres:16)"]
            Central[("bankos_central\n─────────────\nTenant registry\nconnection strings\nexchange rates\ncommission config")]
            TenantA[("bankos_tenant\n_cooperativa_alfa\n─────────────\nUser · Account\nTransaction")]
            TenantB[("bankos_tenant\n_fintech_beta\n─────────────\nUser · Account\nTransaction")]
        end

        Redis[("Redis — vortex-redis\n(redis:7)\n─────────────\nIdempotency keys\nRate limit counters")]

        Mongo[("MongoDB — vortex-mongo\n(mongo:7)\n─────────────\nAuditLog\n(append-only)")]
    end

    Client -- "HTTP REST\nJWT Bearer" --> API
    API -- "VortexDbContext\ntenant registry +\nconnection strings" --> Central
    API -- "TenantDbContext\ntenant activo\n(resuelto en runtime)" --> TenantA
    API -- "TenantDbContext\ntenant activo\n(resuelto en runtime)" --> TenantB
    API -- "StackExchange.Redis\nidempotencia +\nrate limiting" --> Redis
    API -- "IMongoDatabase\naudit logs" --> Mongo
```

## Flujo de resolución de tenant

```mermaid
sequenceDiagram
    participant C as Flutter App
    participant API as ASP.NET Core API
    participant PGC as PostgreSQL Central
    participant PGT as PostgreSQL Tenant
    participant R as Redis

    C->>API: POST /api/v1/transactions/transfer<br/>Authorization: Bearer <JWT><br/>Idempotency-Key: <uuid>

    API->>API: TenantResolutionMiddleware<br/>lee claim tenant_id del JWT
    API->>PGC: SELECT * FROM tenants WHERE id = tenant_id
    PGC-->>API: { connection_string, config... }

    API->>R: GET idempotency:<uuid>
    alt clave existe
        R-->>API: respuesta cacheada
        API-->>C: 200 OK (sin re-procesar)
    else clave nueva
        R-->>API: nil
        API->>R: SET idempotency:<uuid> IN_PROGRESS
        API->>PGT: BEGIN / operaciones financieras / COMMIT
        PGT-->>API: resultado
        API->>R: SET idempotency:<uuid> <respuesta final>
        API-->>C: 200 OK
    end
```