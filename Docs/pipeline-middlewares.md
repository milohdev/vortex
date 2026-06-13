# Pipeline de Middlewares — Vortex

El orden de los middlewares en `Program.cs` no es arbitrario. `ExceptionHandlingMiddleware` va **primero** porque funciona como un `try/catch` global: si se registrara después de otro middleware, cualquier excepción lanzada en los pasos previos escaparía sin respuesta estructurada. `CorrelationIdMiddleware` va segundo para que todos los logs del resto del pipeline ya lleven el `X-Correlation-ID`. `TenantResolutionMiddleware` debe ejecutarse después de JWT validation, ya que necesita el claim `tenant_id` del token decodificado; e `IdempotencyMiddleware` debe ir después de `TenantResolution` porque compone la clave Redis con `tenantId:userId:idempotencyKey`.

```mermaid
graph TD
    REQ(["Flutter App\nHTTP Request"])

    subgraph EH["① ExceptionHandlingMiddleware — try/catch que envuelve todo el pipeline"]
        CID["② CorrelationIdMiddleware\n─────────────────────────\nLee X-Correlation-ID del header\no genera Guid.NewGuid()\nPropaga en Serilog + response header"]

        AUTHN["③ UseAuthentication + UseAuthorization\n─────────────────────────\nValida firma JWT HS256 con clave simétrica\nExtrae claims: tenant_id · user_id · role\nRechaza tokens expirados o con firma inválida"]

        TRM["④ TenantResolutionMiddleware\n─────────────────────────\nLee claim tenant_id del JWT\nConsulta tenant activo en bankos_central\nInyecta ConnectionString en ITenantContext"]

        IMW["⑤ IdempotencyMiddleware\n─────────────────────────\nSolo POST / PUT / PATCH / DELETE\nSkip: /api/v1/auth · /api/v1/platform\nRedis SET NX → in-progress\nSi completado → ReplayCachedResponse"]

        RL["⑥ RateLimitingMiddleware\n─────────────────────────\nPer-IP → endpoints de autenticación\nPer-user → endpoints de transacciones\nContadores en Redis con ventana de tiempo"]

        CTR["⑦ Controllers + Services\n─────────────────────────\nFluentValidation · AutoMapper\nTenantDbContext → BD aislada del tenant\nAuditService · WebhookService · EmailService"]

        CID --> AUTHN
        AUTHN --> TRM
        TRM --> IMW
        IMW --> RL
        RL --> CTR
    end

    PGCEN[("PostgreSQL Central\nbankos_central\nregistro de tenants")]
    REDIS[("Redis\nidempotency keys\nrate limit counters")]

    R401J(["401 Unauthorized\nJWT inválido o expirado"])
    R403(["403 Forbidden\nRol insuficiente"])
    R401T(["401 Unauthorized\nTenant no encontrado o inactivo"])
    R400(["400 Bad Request\nHeader Idempotency-Key ausente"])
    R409(["409 Conflict\nTransacción ya en progreso"])
    R200C(["200 OK — cacheado\nRespuesta de Redis sin tocar BD"])
    R429(["429 Too Many Requests\nRate limit excedido"])
    R200(["200 OK\nOperación exitosa"])
    R4XX(["4xx — Error de dominio\ncapturado y mapeado por ①"])
    R500(["500 Internal Server Error\nexcepción inesperada capturada por ①"])

    %% Entry
    REQ --> CID

    %% Store interactions
    TRM <-->|"SELECT * FROM tenants\nWHERE id = tenant_id"| PGCEN
    IMW <-->|"SET NX / GET / SET\nTTL = 24h"| REDIS
    RL  <-->|"INCR / EXPIRE\nventana de tiempo"| REDIS

    %% Auth exits
    AUTHN -->|"token inválido / expirado"| R401J
    AUTHN -->|"rol insuficiente"| R403

    %% Tenant exits
    TRM -->|"TENANT_NOT_FOUND\nApiResponse.Fail"| R401T

    %% Idempotency exits
    IMW -->|"header ausente\nen request mutable"| R400
    IMW -->|"key en estado in-progress"| R409
    IMW -->|"key en estado completed\nReplayCachedResponseAsync"| R200C

    %% Rate limit exit
    RL -->|"contador excede límite\nconfigurado"| R429

    %% Controller exits
    CTR -->|"operación exitosa"| R200
    CTR -.->|"DomainException lanzada\n→ capturada por ①"| R4XX
    CTR -.->|"excepción no controlada\n→ capturada por ①"| R500

    %% Styling
    classDef middleware fill:#0f2744,stroke:#4a90d9,stroke-width:2px,color:#e8f4fd
    classDef store     fill:#0f3320,stroke:#5cb85c,stroke-width:2px,color:#e8f5e9
    classDef ok        fill:#0f3320,stroke:#5cb85c,stroke-width:1px,color:#e8f5e9
    classDef warn      fill:#3d1f00,stroke:#e67e22,stroke-width:1px,color:#fdebd0
    classDef danger    fill:#3d0000,stroke:#c0392b,stroke-width:1px,color:#fde8e8
    classDef entry     fill:#1a1a1a,stroke:#888888,stroke-width:1px,color:#ffffff

    class CID,AUTHN,TRM,IMW,RL,CTR middleware
    class PGCEN,REDIS store
    class REQ entry
    class R200,R200C ok
    class R400,R401J,R401T,R403,R409,R429 warn
    class R4XX,R500 danger

    style EH fill:#0a1628,stroke:#4a90d9,stroke-width:3px,color:#add4f5
```

---

## Responsabilidades por middleware

| # | Middleware | Interactúa con | Salidas tempranas |
|---|---|---|---|
| ① | `ExceptionHandlingMiddleware` | — | Mapea cualquier excepción a `ApiResponse.Fail(...)`. DomainException → 4xx. No controlada → 500 |
| ② | `CorrelationIdMiddleware` | Serilog `LogContext` | Nunca corta la request; siempre propaga |
| ③ | `UseAuthentication + UseAuthorization` | JWT (en memoria) | **401** si token inválido/expirado · **403** si rol insuficiente |
| ④ | `TenantResolutionMiddleware` | PostgreSQL `bankos_central` | **401** `TENANT_NOT_FOUND` si tenant no existe o `is_active = false` |
| ⑤ | `IdempotencyMiddleware` | Redis | **400** si falta header · **409** si `in-progress` · **200** si `completed` (replay) |
| ⑥ | `RateLimitingMiddleware` | Redis | **429** si el contador de la ventana supera el límite configurado |
| ⑦ | Controllers + Services | PostgreSQL Tenant · MongoDB · Webhook | **200** éxito · **4xx/5xx** capturados por ① |

## Clave de Redis para idempotencia

```
idempotency:{tenantId}:{userId}:{Idempotency-Key-header}
```

El scope es por tenant+usuario, lo que evita colisiones entre distintos clientes o tenants que generen el mismo UUID por coincidencia.

## Endpoints que omiten el IdempotencyMiddleware

Los siguientes prefijos están en `SkippedPrefixes` y nunca requieren el header `Idempotency-Key`:

| Prefijo | Razón |
|---|---|
| `/api/v1/auth` | Login/Register no son operaciones financieras idempotentes |
| `/api/v1/platform` | Endpoints de administración de plataforma |
| `/swagger` · `/scalar` · `/openapi` | Documentación |
| `/api/v1/health` | Health checks |
