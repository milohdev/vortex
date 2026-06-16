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

CREATE TABLE tenants (
    id                    UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    name                  VARCHAR(100)  NOT NULL,
    slug                  VARCHAR(50)   NOT NULL,
    main_currency         VARCHAR(50)   NOT NULL DEFAULT 'COP',
    max_transaction_limit DECIMAL(18,2) NOT NULL DEFAULT 999999999,
    commission_type       VARCHAR(50)   NOT NULL DEFAULT 'fixed',
    commission_value      DECIMAL(18,4) NOT NULL DEFAULT 0,
    exchange_rates        JSONB         NOT NULL DEFAULT '{}',
    webhook_url           VARCHAR(500)  NULL,
    connection_string     VARCHAR(500)  NOT NULL,
    is_active             BOOLEAN       NOT NULL DEFAULT true,
    created_at            TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at            TIMESTAMPTZ   NULL,

    CONSTRAINT uq_tenants_slug UNIQUE (slug)
);

CREATE TABLE IF NOT EXISTS cross_tenant_transfers (
    id                UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    source_tenant_id  UUID          NOT NULL,
    source_account_id UUID          NOT NULL,
    dest_tenant_id    UUID          NOT NULL,
    dest_account_number VARCHAR(50) NOT NULL,
    amount            DECIMAL(18,2) NOT NULL,
    source_currency   VARCHAR(10)   NOT NULL,
    dest_currency     VARCHAR(10)   NOT NULL,
    exchange_rate     DECIMAL(18,6) NULL,
    commission        DECIMAL(18,2) NULL,
    status            VARCHAR(20)   NOT NULL DEFAULT 'success',
    description       TEXT          NULL,
    created_at        TIMESTAMP     NOT NULL DEFAULT NOW()
);

CREATE TABLE platform_admins (
    id             UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    email          VARCHAR(150) NOT NULL,
    password_hash  VARCHAR(255) NOT NULL,
    first_name     VARCHAR(100) NOT NULL,
    last_name      VARCHAR(100) NOT NULL,
    is_active      BOOLEAN      NOT NULL DEFAULT true,
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at     TIMESTAMPTZ  NULL,
    CONSTRAINT uq_platform_admins_email UNIQUE (email)
);

-- =============================================
-- BANKOS_TENANT_COOPERATIVA_ALFA
-- =============================================
\c bankos_tenant_cooperativa_alfa;

CREATE TABLE users (
    id             UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    email          VARCHAR(150) NOT NULL,
    password_hash  VARCHAR(255) NOT NULL,
    first_name     VARCHAR(100) NOT NULL,
    last_name      VARCHAR(100) NOT NULL,
    document_number VARCHAR(20) NOT NULL DEFAULT '' UNIQUE,
    role           VARCHAR(50)  NOT NULL DEFAULT 'client',
    is_active      BOOLEAN      NOT NULL DEFAULT true,
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at     TIMESTAMPTZ  NULL,
    CONSTRAINT uq_users_email UNIQUE (email)
);

CREATE TABLE accounts (
    id              UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         UUID          NOT NULL,
    account_number  VARCHAR(20)   NOT NULL,
    currency        VARCHAR(50)   NOT NULL DEFAULT 'COP',
    balance         DECIMAL(18,2) NOT NULL DEFAULT 0,
    status          VARCHAR(50)   NOT NULL DEFAULT 'active',
    created_at      TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ   NULL,
    CONSTRAINT fk_accounts_user   FOREIGN KEY (user_id) REFERENCES users (id),
    CONSTRAINT uq_accounts_number UNIQUE (account_number),
    CONSTRAINT chk_accounts_balance CHECK (balance >= 0)
);

CREATE TABLE transactions (
    id                UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    type              VARCHAR(50)   NOT NULL,
    source_account_id UUID          NULL,
    dest_account_id   UUID          NULL,
    original_amount   DECIMAL(18,2) NOT NULL,
    original_currency VARCHAR(50)   NOT NULL,
    exchange_rate     DECIMAL(18,6) NULL,
    converted_amount  DECIMAL(18,2) NULL,
    dest_currency     VARCHAR(50)   NULL,
    commission        DECIMAL(18,2) NOT NULL DEFAULT 0,
    status            VARCHAR(50)   NOT NULL DEFAULT 'success',
    idempotency_key   VARCHAR(256)  NOT NULL,
    correlation_id    VARCHAR(256)  NOT NULL,
    description       VARCHAR(255)  NULL,
    created_at        TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_transactions_source FOREIGN KEY (source_account_id) REFERENCES accounts (id),
    CONSTRAINT fk_transactions_dest   FOREIGN KEY (dest_account_id)   REFERENCES accounts (id),
    CONSTRAINT uq_transactions_idempotency UNIQUE (idempotency_key),
    CONSTRAINT chk_transactions_amount    CHECK (original_amount > 0)
);

CREATE TABLE correspondent_codes (
    id          UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    pin         VARCHAR(6)    NOT NULL,
    user_id     UUID          NOT NULL,
    account_id  UUID          NOT NULL,
    amount      DECIMAL(18,2) NOT NULL,
    type        VARCHAR(20)   NOT NULL,
    is_used     BOOLEAN       NOT NULL DEFAULT false,
    expires_at  TIMESTAMPTZ   NOT NULL,
    created_at  TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_cc_user    FOREIGN KEY (user_id)    REFERENCES users    (id),
    CONSTRAINT fk_cc_account FOREIGN KEY (account_id) REFERENCES accounts (id),
    CONSTRAINT uq_cc_pin     UNIQUE (pin, is_used)
);

CREATE INDEX ix_accounts_user_id      ON accounts             (user_id);
CREATE INDEX ix_accounts_status       ON accounts             (status);
CREATE INDEX ix_transactions_source   ON transactions         (source_account_id);
CREATE INDEX ix_transactions_dest     ON transactions         (dest_account_id);
CREATE INDEX ix_transactions_created  ON transactions         (created_at DESC);
CREATE INDEX ix_transactions_type     ON transactions         (type);
CREATE INDEX ix_cc_pin                ON correspondent_codes  (pin);
CREATE INDEX ix_cc_expires            ON correspondent_codes  (expires_at);

-- =============================================
-- BANKOS_TENANT_FINTECH_BETA
-- (misma estructura exacta)
-- =============================================
\c bankos_tenant_fintech_beta;

CREATE TABLE users (
    id             UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    email          VARCHAR(150) NOT NULL,
    password_hash  VARCHAR(255) NOT NULL,
    first_name     VARCHAR(100) NOT NULL,
    last_name      VARCHAR(100) NOT NULL,
    document_number VARCHAR(20) NOT NULL DEFAULT '' UNIQUE,
    role           VARCHAR(50)  NOT NULL DEFAULT 'client',
    is_active      BOOLEAN      NOT NULL DEFAULT true,
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at     TIMESTAMPTZ  NULL,
    CONSTRAINT uq_users_email UNIQUE (email)
);

CREATE TABLE accounts (
    id              UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         UUID          NOT NULL,
    account_number  VARCHAR(20)   NOT NULL,
    currency        VARCHAR(50)   NOT NULL DEFAULT 'COP',
    balance         DECIMAL(18,2) NOT NULL DEFAULT 0,
    status          VARCHAR(50)   NOT NULL DEFAULT 'active',
    created_at      TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    updated_at      TIMESTAMPTZ   NULL,
    CONSTRAINT fk_accounts_user   FOREIGN KEY (user_id) REFERENCES users (id),
    CONSTRAINT uq_accounts_number UNIQUE (account_number),
    CONSTRAINT chk_accounts_balance CHECK (balance >= 0)
);

CREATE TABLE transactions (
    id                UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    type              VARCHAR(50)   NOT NULL,
    source_account_id UUID          NULL,
    dest_account_id   UUID          NULL,
    original_amount   DECIMAL(18,2) NOT NULL,
    original_currency VARCHAR(50)   NOT NULL,
    exchange_rate     DECIMAL(18,6) NULL,
    converted_amount  DECIMAL(18,2) NULL,
    dest_currency     VARCHAR(50)   NULL,
    commission        DECIMAL(18,2) NOT NULL DEFAULT 0,
    status            VARCHAR(50)   NOT NULL DEFAULT 'success',
    idempotency_key   VARCHAR(256)  NOT NULL,
    correlation_id    VARCHAR(256)  NOT NULL,
    description       VARCHAR(255)  NULL,
    created_at        TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_transactions_source FOREIGN KEY (source_account_id) REFERENCES accounts (id),
    CONSTRAINT fk_transactions_dest   FOREIGN KEY (dest_account_id)   REFERENCES accounts (id),
    CONSTRAINT uq_transactions_idempotency UNIQUE (idempotency_key),
    CONSTRAINT chk_transactions_amount    CHECK (original_amount > 0)
);

CREATE TABLE correspondent_codes (
    id          UUID          PRIMARY KEY DEFAULT gen_random_uuid(),
    pin         VARCHAR(6)    NOT NULL,
    user_id     UUID          NOT NULL,
    account_id  UUID          NOT NULL,
    amount      DECIMAL(18,2) NOT NULL,
    type        VARCHAR(20)   NOT NULL,
    is_used     BOOLEAN       NOT NULL DEFAULT false,
    expires_at  TIMESTAMPTZ   NOT NULL,
    created_at  TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_cc_user    FOREIGN KEY (user_id)    REFERENCES users    (id),
    CONSTRAINT fk_cc_account FOREIGN KEY (account_id) REFERENCES accounts (id),
    CONSTRAINT uq_cc_pin     UNIQUE (pin, is_used)
);

CREATE INDEX ix_accounts_user_id      ON accounts             (user_id);
CREATE INDEX ix_accounts_status       ON accounts             (status);
CREATE INDEX ix_transactions_source   ON transactions         (source_account_id);
CREATE INDEX ix_transactions_dest     ON transactions         (dest_account_id);
CREATE INDEX ix_transactions_created  ON transactions         (created_at DESC);
CREATE INDEX ix_transactions_type     ON transactions         (type);
CREATE INDEX ix_cc_pin                ON correspondent_codes  (pin);
CREATE INDEX ix_cc_expires            ON correspondent_codes  (expires_at);
