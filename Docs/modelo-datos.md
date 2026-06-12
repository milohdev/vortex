# Modelo de Datos — vortex

BankOS adopta una estrategia **database-per-tenant**: en lugar de compartir tablas con un discriminador `TenantId`, cada cliente opera en su propia base de datos PostgreSQL completamente aislada. La base central `bankos_central` actúa como directorio — guarda los metadatos y la `connection_string` de cada tenant, que el `TenantResolutionMiddleware` usa en runtime para construir el `TenantDbContext` correcto. Las entidades del dominio (`users`, `accounts`, `transactions`) no tienen columna `tenant_id`; el aislamiento lo garantiza la conexión, no los filtros de query.

---

## Base de datos central — `bankos_central`

Contiene el registro de todos los tenants activos y los administradores de plataforma. La columna `tenants.connection_string` **no es una FK SQL** — es el puntero de routing que `TenantResolutionMiddleware` resuelve en cada request autenticado para conectarse a la BD aislada del tenant correcto.

```mermaid
erDiagram
    tenants {
        UUID                id                    PK  "DEFAULT gen_random_uuid"
        VARCHAR_100         name                      "NOT NULL"
        VARCHAR_50          slug                  UK  "NOT NULL, UNIQUE"
        VARCHAR_50          main_currency             "NOT NULL, DEFAULT COP"
        DECIMAL_18_2        max_transaction_limit     "NOT NULL, DEFAULT 999999999"
        VARCHAR_50          commission_type           "NOT NULL, DEFAULT fixed"
        DECIMAL_18_4        commission_value          "NOT NULL, DEFAULT 0"
        JSONB               exchange_rates            "NOT NULL, DEFAULT empty array"
        VARCHAR_500         webhook_url               "NULL"
        VARCHAR_500         connection_string         "NOT NULL — routing a BD del tenant"
        BOOLEAN             is_active                 "NOT NULL, DEFAULT true"
        TIMESTAMPTZ         created_at                "NOT NULL, DEFAULT NOW"
        TIMESTAMPTZ         updated_at                "NULL"
    }

    platform_admins {
        UUID                id                    PK  "DEFAULT gen_random_uuid"
        VARCHAR_150         email                 UK  "NOT NULL, UNIQUE"
        VARCHAR_255         password_hash             "NOT NULL"
        VARCHAR_100         first_name                "NOT NULL"
        VARCHAR_100         last_name                 "NOT NULL"
        BOOLEAN             is_active                 "NOT NULL, DEFAULT true"
        TIMESTAMPTZ         created_at                "NOT NULL, DEFAULT NOW"
        TIMESTAMPTZ         updated_at                "NULL"
    }
```

---

## Base de datos por tenant — `bankos_tenant_cooperativa_alfa` / `bankos_tenant_fintech_beta`

Ambas BDs de tenant comparten el **esquema idéntico**. No existen FK SQL entre esta BD y `bankos_central` — son instancias completamente independientes de PostgreSQL dentro del mismo contenedor.

```mermaid
erDiagram
    users {
        UUID                id                    PK  "DEFAULT gen_random_uuid"
        VARCHAR_150         email                 UK  "NOT NULL, UNIQUE"
        VARCHAR_255         password_hash             "NOT NULL — BCrypt hash"
        VARCHAR_100         first_name                "NOT NULL"
        VARCHAR_100         last_name                 "NOT NULL"
        VARCHAR_20          document_number       UK  "NOT NULL, UNIQUE, DEFAULT empty"
        VARCHAR_50          role                      "NOT NULL, DEFAULT client"
        BOOLEAN             is_active                 "NOT NULL, DEFAULT true"
        TIMESTAMPTZ         created_at                "NOT NULL, DEFAULT NOW"
        TIMESTAMPTZ         updated_at                "NULL"
    }

    accounts {
        UUID                id                    PK  "DEFAULT gen_random_uuid"
        UUID                user_id               FK  "NOT NULL -> users.id"
        VARCHAR_20          account_number        UK  "NOT NULL, UNIQUE"
        VARCHAR_50          currency                  "NOT NULL, DEFAULT COP"
        DECIMAL_18_2        balance                   "NOT NULL, DEFAULT 0, CHECK >= 0"
        VARCHAR_50          status                    "NOT NULL, DEFAULT active"
        TIMESTAMPTZ         created_at                "NOT NULL, DEFAULT NOW"
        TIMESTAMPTZ         updated_at                "NULL"
    }

    transactions {
        UUID                id                    PK  "DEFAULT gen_random_uuid"
        VARCHAR_50          type                      "NOT NULL — Deposit/Withdrawal/Transfer"
        UUID                source_account_id     FK  "NULL -> accounts.id — NULL en depositos"
        UUID                dest_account_id       FK  "NULL -> accounts.id — NULL en retiros"
        DECIMAL_18_2        original_amount           "NOT NULL, CHECK > 0"
        VARCHAR_50          original_currency         "NOT NULL"
        DECIMAL_18_6        exchange_rate             "NULL — solo transferencias multimoneda"
        DECIMAL_18_2        converted_amount          "NULL — solo transferencias multimoneda"
        VARCHAR_50          dest_currency             "NULL — solo transferencias multimoneda"
        DECIMAL_18_2        commission                "NOT NULL, DEFAULT 0"
        VARCHAR_50          status                    "NOT NULL, DEFAULT success"
        VARCHAR_256         idempotency_key       UK  "NOT NULL, UNIQUE"
        VARCHAR_256         correlation_id            "NOT NULL"
        VARCHAR_255         description               "NULL"
        TIMESTAMPTZ         created_at                "NOT NULL, DEFAULT NOW"
    }

    users     ||--o{ accounts     : "owns"
    accounts  ||--o{ transactions : "is source of"
    accounts  ||--o{ transactions : "is destination of"
```

---

## Constraints y reglas de negocio

| Tabla | Constraint | Regla |
|---|---|---|
| `tenants` | `uq_tenants_slug` | El slug del tenant es único globalmente en `bankos_central` |
| `accounts` | `chk_accounts_balance` | `balance >= 0` — nunca saldo negativo |
| `transactions` | `chk_transactions_amount` | `original_amount > 0` — monto positivo obligatorio |
| `transactions` | `uq_transactions_idempotency` | `idempotency_key` único — garantía de no doble débito a nivel BD |
| `users` | `uq_users_email` | Email único por tenant (dentro de cada BD aislada) |
| `accounts` | `uq_accounts_number` | Número de cuenta único por tenant |

---

## Índices (tablas de tenant)

| Índice | Tabla | Columna | Propósito |
|---|---|---|---|
| `ix_accounts_user_id` | `accounts` | `user_id` | Carga de cuentas por usuario |
| `ix_accounts_status` | `accounts` | `status` | Filtrado por estado de cuenta |
| `ix_transactions_source` | `transactions` | `source_account_id` | Historial de débitos por cuenta |
| `ix_transactions_dest` | `transactions` | `dest_account_id` | Historial de créditos por cuenta |
| `ix_transactions_created` | `transactions` | `created_at DESC` | Listado cronológico paginado |
| `ix_transactions_type` | `transactions` | `type` | Filtrado por tipo de transacción |
