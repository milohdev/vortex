Lee este archivo antes de empezar:
- init.sql

Crea el archivo docs/modelo-datos.md con un diagrama ERD
en Mermaid que muestre el modelo de datos completo.

El diagrama debe incluir:

Base de datos bankos_central:
- Tabla tenants con todos sus campos

Base de datos por tenant (bankos_tenant_*):
- Tabla users con todos sus campos
- Tabla accounts con todos sus campos
- Tabla transactions con todos sus campos
- Relaciones FK entre ellas

Además agrega:
- Una nota visual que indique que bankos_central es la BD central
- Una nota que indique que las otras dos son BDs por tenant
- Los tipos de datos de cada campo

Usa: erDiagram

Agrega antes del diagrama una explicación de 2-3 líneas
sobre por qué hay múltiples bases de datos (database-per-tenant).# Diagramas de Secuencia — Escenarios de Demo BankOS

---

## Diagrama 1 — Login y emisión del JWT

El flujo de autenticación es el único que requiere **dos bases de datos en secuencia**: primero `bankos_central` para resolver el tenant a partir del `slug` incluido en el body, y luego la BD aislada del tenant para verificar credenciales con BCrypt. El endpoint vive bajo `/api/v1/auth`, que está en `SkippedPrefixes` del `IdempotencyMiddleware`, por lo que nunca exige el header `Idempotency-Key`. Es el flujo base que emite el JWT con los cinco claims que alimentan `TenantResolutionMiddleware` y `IdempotencyMiddleware` en todas las requests posteriores.

```mermaid
sequenceDiagram
    participant F  as Flutter App
    participant EH as ExceptionHandlingMW
    participant CID as CorrelationIdMW
    participant AC as AuthController
    participant AS as AuthService
    participant PGC as PG Central (bankos_central)
    participant PGT as PG Tenant (bankos_tenant_*)

    F->>EH: POST /api/v1/auth/login<br/>{ slug, email, password }
    EH->>CID: pasa la request

    CID->>CID: lee X-Correlation-ID del header<br/>o genera Guid.NewGuid()
    Note over CID: IdempotencyMW → OMITIDO<br/>"/api/v1/auth" está en SkippedPrefixes

    CID->>AC: request con CorrelationId en context.Items
    AC->>AS: LoginAsync(request)

    AS->>PGC: SELECT * FROM tenants<br/>WHERE LOWER(slug) = 'cooperativa-alfa'<br/>AND is_active = true
    PGC-->>AS: Tenant { id, name, connection_string, ... }

    AS->>AS: TenantDataSourceCache.GetOrCreate(connection_string)

    AS->>PGT: SELECT * FROM users<br/>WHERE LOWER(email) = 'user@example.com'<br/>AND is_active = true
    PGT-->>AS: User { id, password_hash, role }

    AS->>AS: BCrypt.Verify(password, password_hash) ✓

    AS->>AS: GenerateToken()<br/>claims: tenant_id · user_id · email<br/>tenant_slug · role<br/>exp: +24h | alg: HS256

    AS-->>AC: LoginResponse { token, expires_at, user, tenant }
    AC-->>EH: 200 OK
    EH-->>F: { token: "eyJ...", expires_at, user, tenant }

    Note over F,PGT: Flutter adjunta Bearer token en todas las<br/>requests siguientes. TenantResolutionMW extrae<br/>tenant_id del JWT para conectarse a la BD correcta.
```

---

## Diagrama 2 — Escenario 1: Aislamiento de Tenants

Demuestra que dos tokens de distintos tenants **nunca comparten datos**. El `TenantResolutionMiddleware` extrae el claim `tenant_id` de cada JWT, consulta `bankos_central` para obtener la connection string y construye un `TenantDbContext` apuntando a la BD exclusiva de ese tenant. Las entidades del dominio (`User`, `Account`, `Transaction`) **no tienen columna `TenantId`**: el aislamiento lo garantiza la conexión a nivel de base de datos, no filtros de query.

Este escenario es el más crítico del reto: demuestra que el modelo database-per-tenant elimina de raíz las filtraciones de datos entre clientes, incluso ante bugs en el código de aplicación.

```mermaid
sequenceDiagram
    participant FA  as Flutter (Tenant Alfa)
    participant FB  as Flutter (Tenant Beta)
    participant API as API (ASP.NET Core)
    participant TRM as TenantResolutionMW
    participant PGC as PG Central (bankos_central)
    participant PGA as PG Alfa (bankos_tenant_cooperativa_alfa)
    participant PGB as PG Beta (bankos_tenant_fintech_beta)

    par Cooperativa Alfa — tenant_id: uuid-alfa
        FA->>API: GET /api/v1/accounts<br/>Authorization: Bearer JWT_A
        API->>TRM: pasa la request
        TRM->>TRM: extrae tenant_id = "uuid-alfa"<br/>del claim del JWT
        TRM->>PGC: SELECT * FROM tenants<br/>WHERE id = 'uuid-alfa' AND is_active = true
        PGC-->>TRM: { connection_string: "...Database=bankos_tenant_cooperativa_alfa" }
        TRM->>TRM: ITenantContext.SetTenant(id, slug, connection_string)
        TRM->>PGA: TenantDbContext → bankos_tenant_cooperativa_alfa<br/>SELECT * FROM accounts
        PGA-->>FA: 200 OK [ cuentas de Cooperativa Alfa ]

    and FinTech Beta — tenant_id: uuid-beta
        FB->>API: GET /api/v1/accounts<br/>Authorization: Bearer JWT_B
        API->>TRM: pasa la request
        TRM->>TRM: extrae tenant_id = "uuid-beta"<br/>del claim del JWT
        TRM->>PGC: SELECT * FROM tenants<br/>WHERE id = 'uuid-beta' AND is_active = true
        PGC-->>TRM: { connection_string: "...Database=bankos_tenant_fintech_beta" }
        TRM->>TRM: ITenantContext.SetTenant(id, slug, connection_string)
        TRM->>PGB: TenantDbContext → bankos_tenant_fintech_beta<br/>SELECT * FROM accounts
        PGB-->>FB: 200 OK [ cuentas de FinTech Beta ]
    end

    Note over PGA,PGB: Aislamiento por conexión, no por filtros.<br/>JWT_A nunca puede ver datos de bankos_tenant_fintech_beta<br/>aunque el código de aplicación tuviese un bug.
```

---

## Diagrama 3 — Escenario 2: Idempotencia (sin doble débito)

Demuestra que ante un reintento con la **misma `Idempotency-Key`**, la API devuelve la respuesta cacheada en Redis sin consultar PostgreSQL ni reejecutar la lógica de negocio. El `IdempotencyMiddleware` usa `SET NX` (atómico en Redis) para que solo un procesamiento gane el lock. La clave Redis incluye `tenantId`, `userId` e `idempotencyKey` para evitar colisiones entre usuarios o tenants. Tras un resultado 2xx, almacena `completed:{statusCode}:{responseBody}` con TTL de 24 horas.

Este escenario es vital en el reto financiero: garantiza que una pérdida de conexión del cliente no provoque un doble débito.

```mermaid
sequenceDiagram
    participant F   as Flutter App
    participant CID as CorrelationIdMW
    participant TRM as TenantResolutionMW
    participant IMW as IdempotencyMW
    participant TC  as TransfersController
    participant TS  as TransactionService
    participant PGT as PG Tenant
    participant R   as Redis

    rect rgb(220, 245, 220)
        Note over F,R: INTENTO 1 — request original (conexión exitosa)

        F->>CID: POST /api/v1/transactions/transfer<br/>Idempotency-Key: "550e8400-e29b"<br/>{ sourceAccountId, destAccountId, amount: 50000 }
        CID->>TRM: propaga con X-Correlation-ID
        TRM->>TRM: resuelve tenant e inyecta en ITenantContext
        TRM->>IMW: continúa pipeline

        IMW->>R: SET NX "idempotency:uuid-tenant:uuid-user:550e8400-e29b"<br/>value="in-progress" | TTL=24h
        R-->>IMW: OK (lock adquirido ✓)

        IMW->>TC: continúa hacia el controller
        TC->>TS: TransferAsync(userId, request, idempotencyKey, correlationId)

        TS->>PGT: SELECT source_account WHERE id = sourceAccountId
        PGT-->>TS: { balance: 1000000.00, currency: COP }
        TS->>PGT: SELECT dest_account WHERE id = destAccountId
        PGT-->>TS: { balance: 0.00, currency: COP }

        TS->>TS: commission (Fixed) = 2.50<br/>totalDebit = 50000 + 2.50 = 50002.50<br/>Validar: 1000000.00 >= 50002.50 ✓

        TS->>PGT: BEGIN TRANSACTION<br/>UPDATE source SET balance = 949997.50<br/>UPDATE dest   SET balance = 50000.00<br/>INSERT INTO transactions (..., idempotency_key='550e8400-e29b')<br/>COMMIT
        PGT-->>TS: OK

        TS-->>TC: TransactionResponse { transactionId, amount, commission, ... }
        TC-->>IMW: 200 OK { response body }

        IMW->>R: SET "idempotency:uuid-tenant:uuid-user:550e8400-e29b"<br/>= "completed:200:{response body}" | TTL=24h
        IMW-->>F: 200 OK { transactionId, amount: 50000, commission: 2.50 }
    end

    rect rgb(255, 235, 210)
        Note over F,R: INTENTO 2 — reintento con la MISMA key (simula pérdida de conexión)

        F->>TRM: POST /api/v1/transactions/transfer<br/>Idempotency-Key: "550e8400-e29b" ← MISMA KEY
        TRM->>IMW: continúa pipeline

        IMW->>R: SET NX "idempotency:uuid-tenant:uuid-user:550e8400-e29b"<br/>value="in-progress"
        R-->>IMW: nil (la clave YA existe ✗)

        IMW->>R: GET "idempotency:uuid-tenant:uuid-user:550e8400-e29b"
        R-->>IMW: "completed:200:{response body}"

        Note over IMW: Inicia con "completed:" → ReplayCachedResponseAsync()
        IMW-->>F: 200 OK { misma respuesta cacheada }
    end

    Note over PGT: PostgreSQL NO fue tocado en el intento 2.<br/>Saldo origen: 949997.50 COP (debitado UNA sola vez).<br/>Saldo destino: 50000.00 COP (acreditado UNA sola vez).
```

---

## Diagrama 4 — Escenario 3: Transferencia multimoneda con comisión

Demuestra la lógica financiera de una transferencia entre cuentas de **monedas distintas**. `TransactionService` consulta `bankos_central` para obtener la configuración del tenant (tipo de comisión, valor y tasas de cambio almacenadas como JSONB en `Tenant.ExchangeRates`), aplica la comisión en moneda origen y convierte **solo el monto neto** —sin la comisión— a la moneda destino. Todo ocurre dentro de una transacción de base de datos (`BeginTransactionAsync` / `CommitAsync`) que garantiza atomicidad.

Valida el escenario más complejo del reto: desglose transparente de comisión + conversión, con todos los campos del registro `Transaction` correctamente llenados.

```mermaid
sequenceDiagram
    participant F   as Flutter App
    participant IMW as IdempotencyMW
    participant TC  as TransfersController
    participant TS  as TransactionService
    participant PGC as PG Central (bankos_central)
    participant PGT as PG Tenant

    F->>IMW: POST /api/v1/transactions/transfer<br/>Idempotency-Key: "nuevo-uuid"<br/>{ sourceAccountId: 20001, destAccountId: 20002, amount: 100 }

    IMW->>IMW: SET NX → lock adquirido ✓ → continúa
    IMW->>TC: request
    TC->>TS: TransferAsync(userId, request, idempotencyKey, correlationId)

    TS->>PGT: SELECT * FROM accounts WHERE id = 20001
    PGT-->>TS: { currency: USD, balance: 1000.00, status: Active }
    TS->>PGT: SELECT * FROM accounts WHERE id = 20002
    PGT-->>TS: { currency: COP, balance: 4200000.00, status: Active }

    TS->>TS: Validaciones:<br/>• accounts distintas ✓<br/>• source.Status = Active ✓<br/>• source.UserId == userId ✓

    TS->>PGC: SELECT * FROM tenants WHERE id = tenant_id
    Note over PGC: GetTenantConfigAsync() — config<br/>del tenant activo en bankos_central
    PGC-->>TS: { commission_type: PERCENTAGE, commission_value: 1.5,<br/>exchange_rates: [{ from: "USD", to: "COP", rate: 4200 }],<br/>max_transaction_limit: 999999 }

    TS->>TS: Cálculo de comisión:<br/>commission   = 100 × (1.5 / 100) = 1.50 USD<br/>totalDebit   = 100 + 1.50        = 101.50 USD<br/>Validar saldo: 1000.00 >= 101.50 ✓

    TS->>TS: Conversión (USD ≠ COP):<br/>rate = 4200 (de ExchangeRates del tenant)<br/>convertedAmount = 100 × 4200 = 420000 COP<br/>(solo el monto neto, la comisión no se convierte)

    TS->>PGT: BEGIN TRANSACTION<br/>UPDATE account 20001 SET balance = 1000.00 - 101.50 = 898.50 USD<br/>UPDATE account 20002 SET balance = 4200000.00 + 420000 = 4620000.00 COP<br/>INSERT INTO transactions {<br/>  original_amount: 100,    original_currency: USD,<br/>  commission: 1.50,        exchange_rate: 4200,<br/>  converted_amount: 420000, dest_currency: COP,<br/>  source_account_id: 20001, dest_account_id: 20002<br/>}<br/>COMMIT
    PGT-->>TS: OK

    TS-->>TC: TransactionResponse
    TC-->>IMW: 200 OK
    IMW->>IMW: SET Redis "completed:200:{...}" | TTL=24h
    IMW-->>F: 200 OK {<br/>  originalAmount: 100,     originalCurrency: "USD",<br/>  commission: 1.50,        exchangeRate: 4200,<br/>  convertedAmount: 420000, destCurrency: "COP",<br/>  sourceBalance: 898.50,  destBalance: 4620000.00<br/>}

    Note over TS: Comisión cobrada en moneda origen (USD).<br/>Destino recibe el monto convertido sin comisión (COP).<br/>COMMIT atómico: ambos saldos cambian o ninguno.
```

---

## Resumen de los 3 escenarios

| # | Escenario | ¿Qué valida? | Componente clave | Resultado esperado |
|---|---|---|---|---|
| 1 | **Aislamiento de tenants** | Un JWT de Tenant A no puede ver ni modificar datos de Tenant B | `TenantResolutionMiddleware` + database-per-tenant | Cada request accede **solo** a la BD de su tenant; sin `TenantId` en entidades ni global query filters |
| 2 | **Idempotencia** | Reintento con la misma `Idempotency-Key` no genera segundo débito | `IdempotencyMiddleware` + Redis `SET NX` | El saldo se modifica **una sola vez**; el reintento recibe la respuesta cacheada en Redis sin tocar PostgreSQL |
| 3 | **Multimoneda + comisión** | Transferencia entre monedas distintas aplica tasa de cambio y comisión del tenant | `TransactionService.TransferAsync()` + config del tenant en `bankos_central` | `commission` cobrada en moneda origen, `convertedAmount` acreditado en moneda destino, operación atómica |