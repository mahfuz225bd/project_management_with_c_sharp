# Local SQLite Schema

**Historical SQL proposal:** [legacy_sqlite_cache_proposal.sql](./database-migrations/sql-history/legacy_sqlite_cache_proposal.sql). Runtime SQLite schema is maintained in C#.

## Status and distinction

This document describes a historical local schema proposal. It is not the current runtime SQLite schema; see [DATABASE.md](./DATABASE.md). It is separate from the central MySQL schema described in [Database Schema.md](./Database%20Schema.md).

The current C# `Infrastructure.SqliteLocalStore` creates a narrower, versioned local schema at runtime: `outbox`, `cache_metadata`, `project_cache`, `task_cache`, and `status_cache`. It intentionally does not use this proposal's `employees_cache` or `pending_profile_changes` tables. The implemented offline flow is limited to an authenticated Employee queuing a status update for their own assigned Task; Project/Task metadata and administrative configuration remain online-only.

SQLite is device-local and never authoritative. The desktop client must never connect directly to central MySQL.

## Tables proposed by the archived local schema SQL

The cache tables mirror the central tables' common column names, order, required/nullable status, and employee username/email uniqueness where practical. The local schema uses SQLite-compatible type declarations that correspond to the MySQL types. SQLite does not enforce `VARCHAR` lengths, `DECIMAL` precision/scale, or `DATE` formats; the application must validate those values. Store dates in a consistent ISO 8601 form.

The cache tables are intended to store IDs received from the central API. SQLite's `INTEGER PRIMARY KEY` can generate a row ID when one is omitted, so application code must supply the central ID when inserting cached records.

### `employees_cache`

The common profile fields match the central schema, except its `password_hash LONGTEXT` column is intentionally omitted. Credentials and password hashes must not be cached.

| Column            | SQLite type    | Constraint                                    |
| ----------------- | -------------- | --------------------------------------------- |
| `employee_id`     | `INTEGER`      | Primary key                                   |
| `first_name`      | `VARCHAR(255)` | `NOT NULL`                                    |
| `last_name`       | `VARCHAR(255)` | `NOT NULL`                                    |
| `email`           | `VARCHAR(320)` | `NOT NULL`, unique                            |
| `job_title`       | `VARCHAR(25)`  | `NOT NULL`                                    |
| `business_phone`  | `VARCHAR(15)`  | `NULL`                                        |
| `home_phone`      | `VARCHAR(15)`  | `NULL`                                        |
| `mobile_phone`    | `VARCHAR(15)`  | `NULL`                                        |
| `address`         | `TEXT`         | `NULL`                                        |
| `city`            | `VARCHAR(50)`  | `NULL`                                        |
| `state/province`  | `VARCHAR(50)`  | `NULL`                                        |
| `zip/postal_code` | `VARCHAR(10)`  | `NULL`                                        |
| `country/region`  | `VARCHAR(50)`  | `NULL`                                        |
| `notes`           | `TEXT`         | `NULL`                                        |
| `username`        | `VARCHAR(255)` | `NOT NULL`, unique                            |
| `profile_version` | `INTEGER`      | `NULL`; added for proposed version-aware sync |
| `cached_at`       | `TEXT`         | `NOT NULL`; local cache timestamp             |

The unique constraints are named `uq_employees_username` and `uq_employees_email` in the SQL. A `NULL` profile version means the client has not received an authoritative version from the server. A production decision is still needed on whether the profile may be cached, how it is encrypted, its lifetime and cleanup, and how account/device binding is protected.

### `projects_cache` and `tasks_cache`

These tables use the same common column names, order, and required/nullable status as their central counterparts. Each adds a local `cached_at` timestamp.

| Table            | Column                     | SQLite type     | Constraint                                  |
| ---------------- | -------------------------- | --------------- | ------------------------------------------- |
| `projects_cache` | `project_id`               | `INTEGER`       | Primary key                                 |
| `projects_cache` | `project_name`             | `VARCHAR(255)`  | `NOT NULL`                                  |
| `projects_cache` | `priority`                 | `INTEGER`       | `NULL`; allowed values unspecified          |
| `projects_cache` | `status`                   | `INTEGER`       | `NULL`; allowed values unspecified          |
| `projects_cache` | `begin_date`               | `DATE`          | `NULL`                                      |
| `projects_cache` | `end_date`                 | `DATE`          | `NULL`                                      |
| `projects_cache` | `budget_in_days`           | `DECIMAL(15,2)` | `NULL`; unit semantics need confirmation    |
| `projects_cache` | `budget`                   | `DECIMAL(15,2)` | `NULL`; currency unspecified                |
| `projects_cache` | `notes`                    | `TEXT`          | `NULL`                                      |
| `projects_cache` | `employee_id`              | `INTEGER`       | `NULL`                                      |
| `projects_cache` | `cached_at`                | `TEXT`          | `NOT NULL`; local cache timestamp           |
| `tasks_cache`    | `task_id`                  | `INTEGER`       | Primary key                                 |
| `tasks_cache`    | `project_id`               | `INTEGER`       | `NOT NULL`                                  |
| `tasks_cache`    | `title`                    | `VARCHAR(255)`  | `NOT NULL`                                  |
| `tasks_cache`    | `priority`                 | `INTEGER`       | `NULL`; allowed values unspecified          |
| `tasks_cache`    | `status`                   | `INTEGER`       | `NULL`; allowed values unspecified          |
| `tasks_cache`    | `cost`                     | `DECIMAL(15,2)` | `NULL`; currency unspecified                |
| `tasks_cache`    | `cost_in_days`             | `DECIMAL(15,2)` | `NULL`; unit semantics need confirmation    |
| `tasks_cache`    | `percentage_of_completion` | `DECIMAL(5,2)`  | `NULL`; range/validation needs confirmation |
| `tasks_cache`    | `assigned_to`              | `INTEGER`       | `NULL`; not a foreign key                   |
| `tasks_cache`    | `description`              | `VARCHAR(500)`  | `NULL`                                      |
| `tasks_cache`    | `start_date`               | `DATE`          | `NULL`                                      |
| `tasks_cache`    | `due_date`                 | `DATE`          | `NULL`                                      |
| `tasks_cache`    | `employee_id`              | `INTEGER`       | `NULL`                                      |
| `tasks_cache`    | `cached_at`                | `TEXT`          | `NOT NULL`; local cache timestamp           |

The local cache does not copy the central foreign-key constraints because it may contain only a partial, independently authorized set of records; the API remains authoritative. Caching a row does not grant access to it. Employee project/task visibility and task assignment meaning are unresolved; `assigned_to` must not be interpreted as a foreign key without approval.

### `pending_profile_changes`

| Column                | SQLite type | Constraint                                                                                                    |
| --------------------- | ----------- | ------------------------------------------------------------------------------------------------------------- |
| `operation_id`        | `TEXT`      | `NOT NULL`, primary key                                                                                       |
| `employee_id`         | `INTEGER`   | `NOT NULL`; local context only                                                                                |
| `base_version`        | `INTEGER`   | `NOT NULL`                                                                                                    |
| `changed_fields_json` | `TEXT`      | `NOT NULL`                                                                                                    |
| `client_created_at`   | `TEXT`      | `NOT NULL`                                                                                                    |
| `sync_status`         | `TEXT`      | `NOT NULL`, defaults to `pending`; check allows `pending`, `processing`, `conflict`, `failed`, `acknowledged` |
| `attempt_count`       | `INTEGER`   | `NOT NULL`, defaults to `0`, must be nonnegative                                                              |
| `last_error`          | `TEXT`      | `NULL`                                                                                                        |

The API must derive the actor from its authenticated principal and must not trust the local `employee_id` for authorization. Offline editing of permitted fields in the employee's own profile is a confirmed minimum requirement; exact field policy and implementation remain subject to the offline security/conflict decisions. The central schema has no profile version field or idempotency ledger, so version checking and server-side deduplication require an approved migration.

### `cache_metadata`

| Column  | SQLite type | Constraint              |
| ------- | ----------- | ----------------------- |
| `key`   | `TEXT`      | `NOT NULL`, primary key |
| `value` | `TEXT`      | `NOT NULL`              |

This table is also created by the current `OfflineStore` code.

## Security and integrity requirements

- Never store passwords, password hashes, reset tokens, access tokens or server credentials in SQLite.
- Do not treat cached identity, role or permissions as authoritative.
- Protect personal cache and queued payloads at rest before using real employee data.
- Write a local data change and its outbox operation in one SQLite transaction.
- Preserve queued operations through transient failures; warn before any action could clear them.
- Cache only minimum data that the API authorizes for the current account.
- Clearing SQLite must never delete central MySQL data.

## SQL and implementation gap

The local SQL script is not a migration and does not match the current C# schema in full. The C# implementation owns its local schema upgrade, uses a durable outbox, retry state, server-issued record versions, and conflict status for approved Task-status synchronization. It does not yet provide SQLite at-rest encryption, offline sign-in, profile caching, arbitrary Project/Task offline editing, or a general conflict-resolution UI. Do not cache real sensitive production data until an at-rest protection approach has been approved and tested.
