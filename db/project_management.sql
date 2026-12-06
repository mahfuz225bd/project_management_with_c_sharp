
CREATE DATABASE IF NOT EXISTS `project_management`
  DEFAULT CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `project_management`;

-- Employees
CREATE TABLE `employees` (
    `employee_id` INT NOT NULL AUTO_INCREMENT,
    `first_name` VARCHAR(255) NOT NULL,
    `last_name` VARCHAR(255) NOT NULL,
    `email` VARCHAR(320) NOT NULL,
    `job_title` VARCHAR(25) NOT NULL,
    `business_phone` VARCHAR(15) DEFAULT NULL,
    `home_phone` VARCHAR(15) DEFAULT NULL,
    `mobile_phone` VARCHAR(15) DEFAULT NULL,
    `address` TEXT DEFAULT NULL,
    `city` VARCHAR(50) DEFAULT NULL,
    `state/province` VARCHAR(50) DEFAULT NULL,
    `zip/postal_code` VARCHAR(10) DEFAULT NULL,
    `country/region` VARCHAR(50) DEFAULT NULL,
    `notes` TEXT DEFAULT NULL,
    `username` VARCHAR(255) NOT NULL,
    `password_hash` LONGTEXT NOT NULL,
    `role` VARCHAR(32) NOT NULL DEFAULT 'Employee',
    `is_enabled` TINYINT(1) NOT NULL DEFAULT 1,
    `failed_login_attempts` INT UNSIGNED NOT NULL DEFAULT 0,
    `lockout_end_time` DATETIME(6) DEFAULT NULL,
    `email_verified_at` DATETIME(6) DEFAULT NULL,

    PRIMARY KEY (`employee_id`),
    UNIQUE KEY `uq_employees_username` (`username`),
    UNIQUE KEY `uq_employees_email` (`email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Currencies
CREATE TABLE `currencies` (
    `currency_code` CHAR(3) NOT NULL,
    `currency_name` VARCHAR(100) NOT NULL,
    `is_active` TINYINT(1) NOT NULL DEFAULT 1,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
        ON UPDATE CURRENT_TIMESTAMP(6),

    PRIMARY KEY (`currency_code`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Project categories
CREATE TABLE `project_categories` (
    `category_id` INT NOT NULL AUTO_INCREMENT,
    `category_name` VARCHAR(255) NOT NULL,
    `is_active` TINYINT(1) NOT NULL DEFAULT 1,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
        ON UPDATE CURRENT_TIMESTAMP(6),

    PRIMARY KEY (`category_id`),
    UNIQUE KEY `uq_project_categories_name` (`category_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Project and task statuses
CREATE TABLE `project_task_statuses` (
    `status_id` INT NOT NULL AUTO_INCREMENT,
    `status_name` VARCHAR(100) NOT NULL,
    `completion_percentage` DECIMAL(5,2) NOT NULL,
    `is_active` TINYINT(1) NOT NULL DEFAULT 1,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
        ON UPDATE CURRENT_TIMESTAMP(6),

    PRIMARY KEY (`status_id`),
    UNIQUE KEY `uq_project_task_statuses_name` (`status_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Shared task priorities: 1=Low, 2=Medium, 3=High
CREATE TABLE `project_task_priorities` (
    `priority_id` TINYINT UNSIGNED NOT NULL,
    `priority_name` VARCHAR(50) NOT NULL,
    `is_active` TINYINT(1) NOT NULL DEFAULT 1,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
        ON UPDATE CURRENT_TIMESTAMP(6),

    PRIMARY KEY (`priority_id`),
    UNIQUE KEY `uq_project_task_priorities_name` (`priority_name`),
    CONSTRAINT `chk_project_task_priorities_stable_ids`
        CHECK (`priority_id` IN (1, 2, 3))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Projects
CREATE TABLE `projects` (
    `project_id` INT NOT NULL AUTO_INCREMENT,
    `project_name` VARCHAR(255) NOT NULL,
    `priority` INT DEFAULT NULL,
    `status` INT DEFAULT NULL,
    `begin_date` DATE DEFAULT NULL,
    `end_date` DATE DEFAULT NULL,
    `budget_in_days` DECIMAL(15,2) DEFAULT NULL,
    `budget` DECIMAL(15,2) DEFAULT NULL,
    `notes` TEXT DEFAULT NULL,
    `employee_id` INT DEFAULT NULL,
    `category_id` INT DEFAULT NULL,
    `percentage_of_completion` DECIMAL(5,2) NOT NULL DEFAULT 0.00,
    `location` VARCHAR(500) DEFAULT NULL,
    `currency_code` CHAR(3) DEFAULT NULL,
    `is_archived` TINYINT(1) NOT NULL DEFAULT 0,
    `archived_at` DATETIME(6) DEFAULT NULL,
    `archived_by_employee_id` INT DEFAULT NULL,
    `record_version` BIGINT UNSIGNED NOT NULL DEFAULT 1,

    PRIMARY KEY (`project_id`),
    KEY `ix_projects_active` (`is_archived`, `project_id`),
    KEY `ix_projects_category` (`category_id`),
    KEY `ix_projects_archived_by` (`archived_by_employee_id`),
    KEY `fk_projects_employee` (`employee_id`),
    KEY `fk_projects_currency` (`currency_code`),
    KEY `fk_projects_status` (`status`),

    CONSTRAINT `fk_projects_employee`
        FOREIGN KEY (`employee_id`)
        REFERENCES `employees` (`employee_id`),

    CONSTRAINT `fk_projects_category`
        FOREIGN KEY (`category_id`)
        REFERENCES `project_categories` (`category_id`),

    CONSTRAINT `fk_projects_currency`
        FOREIGN KEY (`currency_code`)
        REFERENCES `currencies` (`currency_code`),

    CONSTRAINT `fk_projects_status`
        FOREIGN KEY (`status`)
        REFERENCES `project_task_statuses` (`status_id`),

    CONSTRAINT `fk_projects_archived_by`
        FOREIGN KEY (`archived_by_employee_id`)
        REFERENCES `employees` (`employee_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Tasks
CREATE TABLE `tasks` (
    `task_id` INT NOT NULL AUTO_INCREMENT,
    `project_id` INT NOT NULL,
    `title` VARCHAR(255) NOT NULL,
    `priority` INT DEFAULT NULL,
    `status` INT DEFAULT NULL,
    `cost` DECIMAL(15,2) DEFAULT NULL,
    `cost_in_days` DECIMAL(15,2) DEFAULT NULL,
    `percentage_of_completion` DECIMAL(5,2) DEFAULT NULL,
    `assigned_to` INT DEFAULT NULL,
    `description` VARCHAR(500) DEFAULT NULL,
    `start_date` DATE DEFAULT NULL,
    `due_date` DATE DEFAULT NULL,
    `employee_id` INT DEFAULT NULL,
    `is_archived` TINYINT(1) NOT NULL DEFAULT 0,
    `archived_at` DATETIME(6) DEFAULT NULL,
    `archived_by_employee_id` INT DEFAULT NULL,
    `record_version` BIGINT UNSIGNED NOT NULL DEFAULT 1,

    PRIMARY KEY (`task_id`),
    KEY `ix_tasks_project_active` (`project_id`, `is_archived`),
    KEY `ix_tasks_assignee_active` (`assigned_to`, `is_archived`),
    KEY `ix_tasks_archived_by` (`archived_by_employee_id`),
    KEY `fk_tasks_employee` (`employee_id`),
    KEY `fk_tasks_status` (`status`),

    CONSTRAINT `fk_tasks_project`
        FOREIGN KEY (`project_id`)
        REFERENCES `projects` (`project_id`),

    CONSTRAINT `fk_tasks_assigned_to`
        FOREIGN KEY (`assigned_to`)
        REFERENCES `employees` (`employee_id`),

    CONSTRAINT `fk_tasks_employee`
        FOREIGN KEY (`employee_id`)
        REFERENCES `employees` (`employee_id`),

    CONSTRAINT `fk_tasks_status`
        FOREIGN KEY (`status`)
        REFERENCES `project_task_statuses` (`status_id`),

    CONSTRAINT `fk_tasks_archived_by`
        FOREIGN KEY (`archived_by_employee_id`)
        REFERENCES `employees` (`employee_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Authentication sessions
CREATE TABLE `auth_sessions` (
    `session_id` BINARY(16) NOT NULL,
    `employee_id` INT NOT NULL,
    `created_at` DATETIME(6) NOT NULL,
    `expires_at` DATETIME(6) NOT NULL,
    `revoked_at` DATETIME(6) DEFAULT NULL,

    PRIMARY KEY (`session_id`),
    KEY `ix_auth_sessions_employee_expiry` (`employee_id`, `expires_at`),
    KEY `ix_auth_sessions_expiry` (`expires_at`),

    CONSTRAINT `fk_auth_sessions_employee`
        FOREIGN KEY (`employee_id`)
        REFERENCES `employees` (`employee_id`)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Password reset tokens
CREATE TABLE `password_reset_tokens` (
    `token_hash` BINARY(32) NOT NULL,
    `employee_id` INT NOT NULL,
    `created_at` DATETIME(6) NOT NULL,
    `expires_at` DATETIME(6) NOT NULL,
    `consumed_at` DATETIME(6) DEFAULT NULL,

    PRIMARY KEY (`token_hash`),
    KEY `ix_password_reset_tokens_employee_expiry` (`employee_id`, `expires_at`),

    CONSTRAINT `fk_password_reset_tokens_employee`
        FOREIGN KEY (`employee_id`)
        REFERENCES `employees` (`employee_id`)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Audit events
CREATE TABLE `project_task_audit_events` (
    `audit_event_id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `occurred_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `actor_employee_id` INT DEFAULT NULL,
    `actor_display_name` VARCHAR(255) DEFAULT NULL,
    `action_name` VARCHAR(100) NOT NULL,
    `target_type` VARCHAR(32) NOT NULL,
    `target_id` INT NOT NULL,
    `outcome` VARCHAR(32) NOT NULL,
    `project_id` INT DEFAULT NULL,
    `task_id` INT DEFAULT NULL,
    `before_summary` LONGTEXT CHARACTER SET utf8mb4 COLLATE utf8mb4_bin
        DEFAULT NULL CHECK (JSON_VALID(`before_summary`)),
    `after_summary` LONGTEXT CHARACTER SET utf8mb4 COLLATE utf8mb4_bin
        DEFAULT NULL CHECK (JSON_VALID(`after_summary`)),
    `correlation_id` CHAR(36) DEFAULT NULL,

    PRIMARY KEY (`audit_event_id`),
    KEY `ix_audit_target` (`target_type`, `target_id`, `occurred_at`),
    KEY `ix_audit_project` (`project_id`, `occurred_at`),
    KEY `ix_audit_task` (`task_id`, `occurred_at`),
    KEY `ix_audit_actor` (`actor_employee_id`, `occurred_at`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Synchronization operations
CREATE TABLE `sync_operations` (
    `operation_id` CHAR(36) NOT NULL,
    `employee_id` INT NOT NULL,
    `operation_type` VARCHAR(100) NOT NULL,
    `request_hash` BINARY(32) NOT NULL,
    `result_json` LONGTEXT CHARACTER SET utf8mb4 COLLATE utf8mb4_bin
        DEFAULT NULL CHECK (JSON_VALID(`result_json`)),
    `status` VARCHAR(32) NOT NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `completed_at` DATETIME(6) DEFAULT NULL,

    PRIMARY KEY (`operation_id`),
    KEY `ix_sync_operations_employee` (`employee_id`, `created_at`),

    CONSTRAINT `fk_sync_operations_employee`
        FOREIGN KEY (`employee_id`)
        REFERENCES `employees` (`employee_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Schema migrations
CREATE TABLE `schema_migrations` (
    `migration_id` VARCHAR(100) NOT NULL,
    `checksum_sha256` CHAR(64) NOT NULL,
    `state` VARCHAR(32) NOT NULL,
    `recorded_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    PRIMARY KEY (`migration_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Common Tasks
CREATE TABLE `common_tasks` (
    `common_task_id` INT NOT NULL AUTO_INCREMENT,
    `title` VARCHAR(255) NOT NULL,
    `description` VARCHAR(500) DEFAULT NULL,
    `priority` TINYINT UNSIGNED DEFAULT 2,
    `status` INT DEFAULT NULL,
    `estimated_cost` DECIMAL(15,2) DEFAULT NULL,
    `estimated_days` DECIMAL(15,2) DEFAULT NULL,
    `percentage_of_completion` DECIMAL(5,2) NOT NULL DEFAULT 0.00,
    `is_active` TINYINT(1) NOT NULL DEFAULT 1,
    `created_by_employee_id` INT DEFAULT NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
        ON UPDATE CURRENT_TIMESTAMP(6),

    PRIMARY KEY (`common_task_id`),
    KEY `ix_common_tasks_priority` (`priority`),
    KEY `ix_common_tasks_status` (`status`),
    KEY `ix_common_tasks_created_by` (`created_by_employee_id`),

    CONSTRAINT `fk_common_tasks_priority`
        FOREIGN KEY (`priority`)
        REFERENCES `project_task_priorities` (`priority_id`),

    CONSTRAINT `fk_common_tasks_status`
        FOREIGN KEY (`status`)
        REFERENCES `project_task_statuses` (`status_id`),

    CONSTRAINT `fk_common_tasks_created_by`
        FOREIGN KEY (`created_by_employee_id`)
        REFERENCES `employees` (`employee_id`)
) ENGINE=InnoDB
  DEFAULT CHARSET=utf8mb4
  COLLATE=utf8mb4_unicode_ci;