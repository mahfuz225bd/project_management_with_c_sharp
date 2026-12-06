-- Project/task foundation upgrade for MySQL 8.0.16+.
-- Prerequisites: verified backup, tested restore, migration 001 authentication state,
-- and a reviewed inventory of legacy priority/status/assignment values.
-- This script intentionally has no IF EXISTS guards: record its application in the
-- deployment ledger and never run it twice.

USE project_management;

CREATE TABLE project_categories (
    category_id INT NOT NULL AUTO_INCREMENT,
    category_name VARCHAR(255) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (category_id),
    CONSTRAINT uq_project_categories_name UNIQUE (category_name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE project_task_statuses (
    status_id INT NOT NULL AUTO_INCREMENT,
    status_name VARCHAR(100) NOT NULL,
    completion_percentage DECIMAL(5,2) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (status_id),
    CONSTRAINT uq_project_task_statuses_name UNIQUE (status_name),
    CONSTRAINT ck_project_task_statuses_completion CHECK (completion_percentage >= 0 AND completion_percentage <= 100)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- The initial configuration can be changed by an Administrator. IDs never change.
INSERT INTO project_task_statuses (status_id, status_name, completion_percentage, is_active)
VALUES
    (1, 'Not Started', 0.00, TRUE),
    (2, 'In Progress', 50.00, TRUE),
    (3, 'Completed', 100.00, TRUE),
    (4, 'Deferred', 0.00, TRUE),
    (5, 'Waiting on Someone Else', 0.00, TRUE);

INSERT INTO project_categories (category_name, is_active) VALUES ('General', TRUE);

CREATE TABLE currencies (
    currency_code CHAR(3) NOT NULL,
    currency_name VARCHAR(100) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),
    PRIMARY KEY (currency_code),
    CONSTRAINT ck_currencies_code CHECK (currency_code REGEXP '^[A-Z]{3}$')
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO currencies (currency_code, currency_name, is_active) VALUES
    ('USD', 'US Dollar', TRUE),
    ('EUR', 'Euro', TRUE),
    ('GBP', 'Pound Sterling', TRUE),
    ('BDT', 'Bangladeshi Taka', TRUE),
    ('JPY', 'Japanese Yen', TRUE);

ALTER TABLE projects
    ADD COLUMN category_id INT NULL AFTER employee_id,
    ADD COLUMN percentage_of_completion DECIMAL(5,2) NOT NULL DEFAULT 0.00 AFTER category_id,
    ADD COLUMN location VARCHAR(500) NULL AFTER percentage_of_completion,
    ADD COLUMN currency_code CHAR(3) NULL AFTER location,
    ADD COLUMN is_archived BOOLEAN NOT NULL DEFAULT FALSE AFTER currency_code,
    ADD COLUMN archived_at DATETIME(6) NULL AFTER is_archived,
    ADD COLUMN archived_by_employee_id INT NULL AFTER archived_at,
    ADD COLUMN record_version BIGINT UNSIGNED NOT NULL DEFAULT 1 AFTER archived_by_employee_id,
    ADD KEY ix_projects_active (is_archived, project_id),
    ADD KEY ix_projects_category (category_id),
    ADD KEY ix_projects_archived_by (archived_by_employee_id),
    ADD CONSTRAINT fk_projects_category FOREIGN KEY (category_id) REFERENCES project_categories(category_id) ON DELETE RESTRICT,
    ADD CONSTRAINT fk_projects_currency FOREIGN KEY (currency_code) REFERENCES currencies(currency_code) ON DELETE RESTRICT,
    ADD CONSTRAINT fk_projects_archived_by FOREIGN KEY (archived_by_employee_id) REFERENCES employees(employee_id) ON DELETE RESTRICT,
    ADD CONSTRAINT ck_projects_priority CHECK (priority IS NULL OR priority IN (1, 2, 3)),
    ADD CONSTRAINT ck_projects_dates CHECK (begin_date IS NULL OR end_date IS NULL OR end_date >= begin_date),
    ADD CONSTRAINT ck_projects_budget CHECK ((budget IS NULL OR budget >= 0) AND (budget_in_days IS NULL OR budget_in_days >= 0)),
    ADD CONSTRAINT ck_projects_completion CHECK (percentage_of_completion >= 0 AND percentage_of_completion <= 100);

ALTER TABLE tasks
    ADD COLUMN is_archived BOOLEAN NOT NULL DEFAULT FALSE AFTER employee_id,
    ADD COLUMN archived_at DATETIME(6) NULL AFTER is_archived,
    ADD COLUMN archived_by_employee_id INT NULL AFTER archived_at,
    ADD COLUMN record_version BIGINT UNSIGNED NOT NULL DEFAULT 1 AFTER archived_by_employee_id,
    ADD KEY ix_tasks_project_active (project_id, is_archived),
    ADD KEY ix_tasks_assignee_active (assigned_to, is_archived),
    ADD KEY ix_tasks_archived_by (archived_by_employee_id),
    ADD CONSTRAINT fk_tasks_assigned_to FOREIGN KEY (assigned_to) REFERENCES employees(employee_id) ON DELETE RESTRICT,
    ADD CONSTRAINT fk_tasks_archived_by FOREIGN KEY (archived_by_employee_id) REFERENCES employees(employee_id) ON DELETE RESTRICT,
    ADD CONSTRAINT ck_tasks_priority CHECK (priority IS NULL OR priority IN (1, 2, 3)),
    ADD CONSTRAINT ck_tasks_dates CHECK (start_date IS NULL OR due_date IS NULL OR due_date >= start_date),
    ADD CONSTRAINT ck_tasks_costs CHECK ((cost IS NULL OR cost >= 0) AND (cost_in_days IS NULL OR cost_in_days >= 0)),
    ADD CONSTRAINT ck_tasks_completion CHECK (percentage_of_completion IS NULL OR (percentage_of_completion >= 0 AND percentage_of_completion <= 100));

-- Approved legacy conversion: 0 = Not Started, 1 = In Progress, 2 = Completed.
UPDATE projects SET status = CASE status WHEN 0 THEN 1 WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE status END;
UPDATE tasks SET status = CASE status WHEN 0 THEN 1 WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE status END;

ALTER TABLE projects
    ADD CONSTRAINT fk_projects_status FOREIGN KEY (status) REFERENCES project_task_statuses(status_id) ON DELETE RESTRICT;
ALTER TABLE tasks
    ADD CONSTRAINT fk_tasks_status FOREIGN KEY (status) REFERENCES project_task_statuses(status_id) ON DELETE RESTRICT;

UPDATE tasks t
INNER JOIN project_task_statuses s ON s.status_id = t.status
SET t.percentage_of_completion = s.completion_percentage;

CREATE TABLE project_task_audit_events (
    audit_event_id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    occurred_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    actor_employee_id INT NULL,
    actor_display_name VARCHAR(255) NULL,
    action_name VARCHAR(100) NOT NULL,
    target_type VARCHAR(32) NOT NULL,
    target_id INT NOT NULL,
    outcome VARCHAR(32) NOT NULL,
    project_id INT NULL,
    task_id INT NULL,
    before_summary JSON NULL,
    after_summary JSON NULL,
    correlation_id CHAR(36) NULL,
    PRIMARY KEY (audit_event_id),
    KEY ix_audit_target (target_type, target_id, occurred_at),
    KEY ix_audit_project (project_id, occurred_at),
    KEY ix_audit_task (task_id, occurred_at),
    KEY ix_audit_actor (actor_employee_id, occurred_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE sync_operations (
    operation_id CHAR(36) NOT NULL,
    employee_id INT NOT NULL,
    operation_type VARCHAR(100) NOT NULL,
    request_hash BINARY(32) NOT NULL,
    result_json JSON NULL,
    status VARCHAR(32) NOT NULL,
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    completed_at DATETIME(6) NULL,
    PRIMARY KEY (operation_id),
    KEY ix_sync_operations_employee (employee_id, created_at),
    CONSTRAINT fk_sync_operations_employee FOREIGN KEY (employee_id) REFERENCES employees(employee_id) ON DELETE RESTRICT,
    CONSTRAINT ck_sync_operations_status CHECK (status IN ('Accepted', 'Conflict', 'Rejected'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
