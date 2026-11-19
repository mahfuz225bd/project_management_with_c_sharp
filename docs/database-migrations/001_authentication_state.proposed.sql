-- PROPOSED migration; review and back up before use.
USE project_management;

ALTER TABLE employees
    ADD COLUMN role VARCHAR(32) NOT NULL DEFAULT 'Employee',
    ADD CONSTRAINT ck_employees_role
        CHECK (role IN ('Administrator', 'Employee')),
    ADD COLUMN is_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    ADD COLUMN failed_login_attempts INT UNSIGNED NOT NULL DEFAULT 0,
    ADD COLUMN lockout_end_time DATETIME(6) NULL,
    ADD COLUMN email_verified_at DATETIME(6) NULL,
    ADD COLUMN mfa_enabled BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN mfa_secret_encrypted VARBINARY(512) NULL,
    ADD COLUMN mfa_last_accepted_step BIGINT UNSIGNED NULL;

CREATE TABLE mfa_recovery_codes (
    recovery_code_id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    employee_id INT NOT NULL,
    code_hash BINARY(32) NOT NULL,
    created_at DATETIME(6) NOT NULL,
    used_at DATETIME(6) NULL,
    PRIMARY KEY (recovery_code_id),
    UNIQUE KEY uq_mfa_recovery_codes_employee_hash (employee_id, code_hash),
    CONSTRAINT fk_mfa_recovery_codes_employee
        FOREIGN KEY (employee_id) REFERENCES employees(employee_id)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE auth_sessions (
    session_id BINARY(16) NOT NULL,
    employee_id INT NOT NULL,
    created_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NOT NULL,
    revoked_at DATETIME(6) NULL,
    PRIMARY KEY (session_id),
    KEY ix_auth_sessions_employee_expiry (employee_id, expires_at),
    KEY ix_auth_sessions_expiry (expires_at),
    CONSTRAINT fk_auth_sessions_employee
        FOREIGN KEY (employee_id) REFERENCES employees(employee_id)
        ON DELETE CASCADE,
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
    CONSTRAINT fk_password_reset_tokens_employee
        FOREIGN KEY (employee_id) REFERENCES employees(employee_id)
        ON DELETE CASCADE,
    CONSTRAINT ck_password_reset_tokens_expiry CHECK (expires_at > created_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
