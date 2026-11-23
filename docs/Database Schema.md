# Central MySQL Schema

**SQL file:** [project_management_db.sql](../db/project_management_db.sql) — MySQL clean-install schema.

## Status and scope

This document describes the central schema implemented by `db/project_management_db.sql`. It contains only the three business tables: `employees`, `projects`, and `tasks`. It does not describe the separate local SQLite proposal; see [Database Schema - Local Database.md](./Database%20Schema%20-%20Local%20Database.md) for that schema.

The SQL file is a clean-install script. It does not update, migrate, or remove objects in an existing database. Review and approve a separate migration plan before changing an existing database.

The application requirements include security and synchronization capabilities that are not represented by this schema. Those are gaps, not permission to add tables or columns. See [Master Prompt.md](./Master%20Prompt.md), [database-migrations/migration-notes.md](./database-migrations/migration-notes.md), and [synchronization.md](./synchronization.md).

## 1. Tables

### 1.1 `employees`

Stores employee contact/profile information and the login username and password hash.

| Column            | Type           | SQL constraint/nullability                                      |
| ----------------- | -------------- | --------------------------------------------------------------- |
| `employee_id`     | `INT`          | `NOT NULL`, `AUTO_INCREMENT`, primary key                       |
| `first_name`      | `VARCHAR(255)` | `NOT NULL`                                                      |
| `last_name`       | `VARCHAR(255)` | `NOT NULL`                                                      |
| `email`           | `VARCHAR(320)` | `NOT NULL`, unique                                              |
| `job_title`       | `VARCHAR(25)`  | `NOT NULL`                                                      |
| `business_phone`  | `VARCHAR(15)`  | `NULL`                                                          |
| `home_phone`      | `VARCHAR(15)`  | `NULL`                                                          |
| `mobile_phone`    | `VARCHAR(15)`  | `NULL`                                                          |
| `address`         | `TEXT`         | `NULL`                                                          |
| `city`            | `VARCHAR(50)`  | `NULL`                                                          |
| `state/province`  | `VARCHAR(50)`  | `NULL`                                                          |
| `zip/postal_code` | `VARCHAR(10)`  | `NULL`                                                          |
| `country/region`  | `VARCHAR(50)`  | `NULL`                                                          |
| `notes`           | `TEXT`         | `NULL`                                                          |
| `username`        | `VARCHAR(255)` | `NOT NULL`, unique                                              |
| `password_hash`   | `LONGTEXT`     | `NOT NULL`; password hash only, never plaintext                 |

The SQL defines unique constraints named `uq_employees_username` and `uq_employees_email`.

The user-entered password is not stored; the trusted backend stores a non-null password hash in `password_hash`. Employee names, email, job title, username, and password hash are required. The other employee profile/contact fields are nullable. No defaults are defined.

The schema does not include account roles, account enablement, lockout state, email verification, audit history, or synchronization versions. The current application uses username/password authentication and does not require or support an additional authentication factor. The required unique columns `username` and `email` cannot be `NULL`; MySQL may permit multiple `NULL` values for any future nullable unique column.

### 1.2 `projects`

| Column           | Type            | SQL constraint/nullability                                    |
| ---------------- | --------------- | ------------------------------------------------------------- |
| `project_id`     | `INT`           | `NOT NULL`, `AUTO_INCREMENT`, primary key                     |
| `project_name`   | `VARCHAR(255)`  | `NOT NULL`                                                    |
| `priority`       | `INT`           | `NULL`; allowed values unspecified                            |
| `status`         | `INT`           | `NULL`; allowed values unspecified                            |
| `begin_date`     | `DATE`          | `NULL`                                                        |
| `end_date`       | `DATE`          | `NULL`                                                        |
| `budget_in_days` | `DECIMAL(15,2)` | `NULL`; unit semantics need confirmation                     |
| `budget`         | `DECIMAL(15,2)` | `NULL`; currency unspecified                                  |
| `notes`          | `TEXT`          | `NULL`                                                        |
| `employee_id`    | `INT`           | `NULL`; foreign key to `employees.employee_id`               |

The foreign key is named `fk_projects_employee`.

### 1.3 `tasks`

| Column                     | Type            | SQL constraint/nullability                                         |
| -------------------------- | --------------- | ------------------------------------------------------------------ |
| `task_id`                  | `INT`           | `NOT NULL`, `AUTO_INCREMENT`, primary key                          |
| `project_id`               | `INT`           | `NOT NULL`; foreign key to `projects.project_id`                   |
| `title`                    | `VARCHAR(255)`  | `NOT NULL`                                                         |
| `priority`                 | `INT`           | `NULL`; allowed values unspecified                                 |
| `status`                   | `INT`           | `NULL`; allowed values unspecified                                 |
| `cost`                     | `DECIMAL(15,2)` | `NULL`; currency unspecified                                       |
| `cost_in_days`             | `DECIMAL(15,2)` | `NULL`; unit semantics need confirmation                           |
| `percentage_of_completion` | `DECIMAL(5,2)`  | `NULL`; range/validation needs confirmation                        |
| `assigned_to`              | `INT`           | `NULL`; assignment meaning/FK is unspecified                       |
| `description`              | `VARCHAR(500)`  | `NULL`                                                             |
| `start_date`               | `DATE`          | `NULL`                                                             |
| `due_date`                 | `DATE`          | `NULL`                                                             |
| `employee_id`              | `INT`           | `NULL`; foreign key to `employees.employee_id`                    |

The foreign keys are named `fk_tasks_project` and `fk_tasks_employee`.

`INT(1)` in a legacy diagram, if present, is not a one-digit value constraint in MySQL. The allowed priority and status values remain unspecified.

## 2. Documented relationships

| Parent                  | Child                  | Relationship                                      |
| ----------------------- | ---------------------- | ------------------------------------------------- |
| `employees.employee_id` | `projects.employee_id` | One employee may be associated with many projects |
| `projects.project_id`   | `tasks.project_id`     | One project may contain many tasks                |
| `employees.employee_id` | `tasks.employee_id`    | One employee may be associated with many tasks    |

The `tasks.assigned_to` column is an integer only. Do not treat it as an employee foreign key until that relationship is explicitly approved. The schema does not specify cascade behavior; the DDL leaves MySQL's default restrictive foreign-key behavior in place.

## 3. MySQL clean-install SQL

`db/project_management_db.sql` creates the database and these tables. It uses `AUTO_INCREMENT` for integer primary keys so inserts can obtain generated IDs. The script does not add roles, authentication metadata, security tables, audit tables, sync/version columns, triggers, or an `assigned_to` foreign key.

It is safe to use as an initial schema on a new database. `CREATE TABLE IF NOT EXISTS` does not reconcile an existing table with this definition. Do not interpret rerunning it as a migration.

## 4. Security and business rules outside this schema

- Passwords must be hashed by the trusted backend; `password_hash` must never be returned to the desktop client or written to logs.
- The database enforces username and email uniqueness. The API must handle duplicate-key errors safely.
- The supplied schema has no role column or role table. The current application convention reserves `employees.employee_id = 0` for its sole initial administrator; all other employee IDs map to `Employee`. This is an application convention, not a MySQL role constraint. Bootstrap inserts ID 0 explicitly, and existing databases are not automatically migrated.
- Account status, lockout, password-reset tokens, session revocation, audit records, and synchronization concurrency/idempotency are not stored in these three tables.
- Priority/status values, currency, defaults, and delete/cascade rules remain unspecified. Required fields are exactly those marked `NOT NULL` in this document and in the clean-install SQL.
- Preserve the slash-containing names exactly and quote them as MySQL identifiers: `` `state/province` ``, `` `zip/postal_code` ``, `` `country/region` ``.

## 5. Migration approval gate

Before any existing database is changed, provide a migration proposal that identifies each table/column/index/constraint, purpose, compatibility and backfill needs, backup/rollback plan, and deployment order. Obtain owner approval and verify existing data before applying it. Never run this clean-install script against production as a substitute for a reviewed migration.
