-- Additive account/session migration. Apply only through scripts/Invoke-AuthenticationMigration.ps1.
-- This migration contains no second-factor fields or tables.
USE project_management;

ALTER TABLE employees
    ADD COLUMN role VARCHAR(32) NOT NULL DEFAULT 'Employee',
    ADD CONSTRAINT ck_employees_role CHECK (role IN ('Administrator', 'Employee')),
    ADD COLUMN is_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    ADD COLUMN failed_login_attempts INT UNSIGNED NOT NULL DEFAULT 0,
    ADD COLUMN lockout_end_time DATETIME(6) NULL,
    ADD COLUMN email_verified_at DATETIME(6) NULL;

-- Existing employee data is retained. Preserve the established reserved Administrator ID.
UPDATE employees SET role = 'Administrator' WHERE employee_id = 0;

CREATE TABLE auth_sessions (
    session_id BINARY(16) NOT NULL,
    employee_id INT NOT NULL,
    created_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NOT NULL,
    revoked_at DATETIME(6) NULL,
    PRIMARY KEY (session_id),
    KEY ix_auth_sessions_employee_expiry (employee_id, expires_at),
    KEY ix_auth_sessions_expiry (expires_at),
    CONSTRAINT fk_auth_sessions_employee FOREIGN KEY (employee_id) REFERENCES employees(employee_id) ON DELETE CASCADE,
    CONSTRAINT ck_auth_sessions_expiry CHECK (expires_at > created_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE password_reset_tokens (
    token_hash BINARY(32) NOT NULL,
    employee_id INT NOT NULL,
    created_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NOT NULL,
    consumed_at DATETIME(6) NULL,
    PRIMARY KEY (token_hash),
    KEY ix_password_reset_tokens_employee_expiry (employee_id, expires_at),
    CONSTRAINT fk_password_reset_tokens_employee FOREIGN KEY (employee_id) REFERENCES employees(employee_id) ON DELETE CASCADE,
    CONSTRAINT ck_password_reset_tokens_expiry CHECK (expires_at > created_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
