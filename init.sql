-- =============================================
-- CREAR LAS 3 BASES DE DATOS
-- =============================================
CREATE DATABASE bankos_central;
CREATE DATABASE bankos_tenant_cooperativa_alfa;
CREATE DATABASE bankos_tenant_fintech_beta;

-- =============================================
-- BANKOS_CENTRAL
-- =============================================
\c bankos_central;

CREATE TYPE currency_type AS ENUM ('COP', 'USD', 'EUR');
CREATE TYPE commission_type AS ENUM ('FIXED', 'PERCENTAGE');

CREATE TABLE tenants (
                         id                    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                         name                  VARCHAR(100)    NOT NULL,
                         slug                  VARCHAR(50)     NOT NULL,
                         main_currency         currency_type   NOT NULL DEFAULT 'COP',
                         max_transaction_limit DECIMAL(18,2)   NOT NULL DEFAULT 999999999,
                         commission_type       commission_type NOT NULL DEFAULT 'FIXED',
                         commission_value      DECIMAL(18,4)   NOT NULL DEFAULT 0,
                         exchange_rates        JSONB           NOT NULL DEFAULT '{}',
                         webhook_url           VARCHAR(500)    NULL,
                         connection_string     VARCHAR(500)    NOT NULL,
                         is_active             BOOLEAN         NOT NULL DEFAULT true,
                         created_at            TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
                         updated_at            TIMESTAMPTZ     NOT NULL DEFAULT NOW(),

                         CONSTRAINT uq_tenants_slug UNIQUE (slug)
);

-- =============================================
-- BANKOS_TENANT_COOPERATIVA_ALFA
-- =============================================
\c bankos_tenant_cooperativa_alfa;

CREATE TYPE user_role AS ENUM ('admin', 'client');
CREATE TYPE account_status AS ENUM ('active', 'inactive', 'blocked');
CREATE TYPE currency_type AS ENUM ('COP', 'USD', 'EUR');
CREATE TYPE transaction_type AS ENUM ('deposit', 'withdrawal', 'transfer');
CREATE TYPE transaction_status AS ENUM ('success', 'failed');

CREATE TABLE users (
                       id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                       email          VARCHAR(150)  NOT NULL,
                       password_hash  VARCHAR(255)  NOT NULL,
                       first_name     VARCHAR(100)  NOT NULL,
                       last_name      VARCHAR(100)  NOT NULL,
                       role           user_role     NOT NULL DEFAULT 'client',
                       is_active      BOOLEAN       NOT NULL DEFAULT true,
                       created_at     TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
                       updated_at     TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
                       CONSTRAINT uq_users_email UNIQUE (email)
);

CREATE TABLE accounts (
                          id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                          user_id         UUID             NOT NULL,
                          account_number  VARCHAR(20)      NOT NULL,
                          currency        currency_type    NOT NULL DEFAULT 'COP',
                          balance         DECIMAL(18,2)    NOT NULL DEFAULT 0,
                          status          account_status   NOT NULL DEFAULT 'active',
                          created_at      TIMESTAMPTZ      NOT NULL DEFAULT NOW(),
                          updated_at      TIMESTAMPTZ      NOT NULL DEFAULT NOW(),
                          CONSTRAINT fk_accounts_user FOREIGN KEY (user_id) REFERENCES users (id),
                          CONSTRAINT uq_accounts_number UNIQUE (account_number),
                          CONSTRAINT chk_accounts_balance CHECK (balance >= 0)
);

CREATE TABLE transactions (
                              id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                              type                transaction_type   NOT NULL,
                              source_account_id   UUID               NULL,
                              dest_account_id     UUID               NULL,
                              original_amount     DECIMAL(18,2)      NOT NULL,
                              original_currency   currency_type      NOT NULL,
                              exchange_rate       DECIMAL(18,6)      NULL,
                              converted_amount    DECIMAL(18,2)      NULL,
                              dest_currency       currency_type      NULL,
                              commission          DECIMAL(18,2)      NOT NULL DEFAULT 0,
                              status              transaction_status NOT NULL DEFAULT 'success',
                              idempotency_key     UUID               NOT NULL,
                              correlation_id      UUID               NOT NULL,
                              description         VARCHAR(255)       NULL,
                              created_at          TIMESTAMPTZ        NOT NULL DEFAULT NOW(),
                              CONSTRAINT fk_transactions_source FOREIGN KEY (source_account_id) REFERENCES accounts (id),
                              CONSTRAINT fk_transactions_dest FOREIGN KEY (dest_account_id) REFERENCES accounts (id),
                              CONSTRAINT uq_transactions_idempotency UNIQUE (idempotency_key),
                              CONSTRAINT chk_transactions_amount CHECK (original_amount > 0)
);

CREATE INDEX ix_accounts_user_id ON accounts (user_id);
CREATE INDEX ix_accounts_status ON accounts (status);
CREATE INDEX ix_transactions_source ON transactions (source_account_id);
CREATE INDEX ix_transactions_dest ON transactions (dest_account_id);
CREATE INDEX ix_transactions_created ON transactions (created_at DESC);
CREATE INDEX ix_transactions_type ON transactions (type);

-- =============================================
-- BANKOS_TENANT_FINTECH_BETA
-- (misma estructura exacta)
-- =============================================
\c bankos_tenant_fintech_beta;

CREATE TYPE user_role AS ENUM ('admin', 'client');
CREATE TYPE account_status AS ENUM ('active', 'inactive', 'blocked');
CREATE TYPE currency_type AS ENUM ('COP', 'USD', 'EUR');
CREATE TYPE transaction_type AS ENUM ('deposit', 'withdrawal', 'transfer');
CREATE TYPE transaction_status AS ENUM ('success', 'failed');

CREATE TABLE users (
                       id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                       email          VARCHAR(150)  NOT NULL,
                       password_hash  VARCHAR(255)  NOT NULL,
                       first_name     VARCHAR(100)  NOT NULL,
                       last_name      VARCHAR(100)  NOT NULL,
                       role           user_role     NOT NULL DEFAULT 'client',
                       is_active      BOOLEAN       NOT NULL DEFAULT true,
                       created_at     TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
                       updated_at     TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
                       CONSTRAINT uq_users_email UNIQUE (email)
);

CREATE TABLE accounts (
                          id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                          user_id         UUID             NOT NULL,
                          account_number  VARCHAR(20)      NOT NULL,
                          currency        currency_type    NOT NULL DEFAULT 'COP',
                          balance         DECIMAL(18,2)    NOT NULL DEFAULT 0,
                          status          account_status   NOT NULL DEFAULT 'active',
                          created_at      TIMESTAMPTZ      NOT NULL DEFAULT NOW(),
                          updated_at      TIMESTAMPTZ      NOT NULL DEFAULT NOW(),
                          CONSTRAINT fk_accounts_user FOREIGN KEY (user_id) REFERENCES users (id),
                          CONSTRAINT uq_accounts_number UNIQUE (account_number),
                          CONSTRAINT chk_accounts_balance CHECK (balance >= 0)
);

CREATE TABLE transactions (
                              id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                              type                transaction_type   NOT NULL,
                              source_account_id   UUID               NULL,
                              dest_account_id     UUID               NULL,
                              original_amount     DECIMAL(18,2)      NOT NULL,
                              original_currency   currency_type      NOT NULL,
                              exchange_rate       DECIMAL(18,6)      NULL,
                              converted_amount    DECIMAL(18,2)      NULL,
                              dest_currency       currency_type      NULL,
                              commission          DECIMAL(18,2)      NOT NULL DEFAULT 0,
                              status              transaction_status NOT NULL DEFAULT 'success',
                              idempotency_key     UUID               NOT NULL,
                              correlation_id      UUID               NOT NULL,
                              description         VARCHAR(255)       NULL,
                              created_at          TIMESTAMPTZ        NOT NULL DEFAULT NOW(),
                              CONSTRAINT fk_transactions_source FOREIGN KEY (source_account_id) REFERENCES accounts (id),
                              CONSTRAINT fk_transactions_dest FOREIGN KEY (dest_account_id) REFERENCES accounts (id),
                              CONSTRAINT uq_transactions_idempotency UNIQUE (idempotency_key),
                              CONSTRAINT chk_transactions_amount CHECK (original_amount > 0)
);

CREATE INDEX ix_accounts_user_id ON accounts (user_id);
CREATE INDEX ix_accounts_status ON accounts (status);
CREATE INDEX ix_transactions_source ON transactions (source_account_id);
CREATE INDEX ix_transactions_dest ON transactions (dest_account_id);
CREATE INDEX ix_transactions_created ON transactions (created_at DESC);
CREATE INDEX ix_transactions_type ON transactions (type);