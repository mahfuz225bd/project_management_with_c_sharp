# Migration 002 — Project and Task Foundation

**Status:** Proposal only — not approved, not executable, and not applied.  
**Purpose:** introduce the approved Project/Task configuration, relationship, and archive foundations while preserving existing records. It is an upgrade plan for an existing MySQL database, not a replacement for `db/project_management.sql`. Its historical SQL draft is retained at `sql-history/002_project_task_foundation.sql` and is not applied automatically.

## Scope and boundaries

This proposal covers the approved Project/Task schema extensions:

- Project categories and a shared project/task status catalog.
- The `tasks.assigned_to -> employees.employee_id` foreign key.
- Project category, progress, location, currency, and archive metadata.
- Task archive metadata.
- Foreign keys, validation constraints, and indexes required by the above.

It does **not** apply the separate authentication/account-state migration, add a location provider, implement offline cache/synchronization, select a currency-list source, or establish audit retention. Audit storage is intentionally a separate proposed migration because its retention and access rules are still pending.

## Proposed database objects

The exact DDL must be generated only after the preflight checks below succeed on a disposable copy. All timestamp values use UTC; deployment must set and verify the database/session time zone accordingly.

### New table: `project_categories`

| Column          | Proposed type and rule                                                                        |
| --------------- | --------------------------------------------------------------------------------------------- |
| `category_id`   | `INT NOT NULL AUTO_INCREMENT`, primary key                                                    |
| `category_name` | `VARCHAR(255) NOT NULL`, unique under the database's approved case-sensitivity/collation rule |
| `is_active`     | `BOOLEAN NOT NULL DEFAULT TRUE`                                                               |
| `created_at`    | `DATETIME(6) NOT NULL`                                                                        |
| `updated_at`    | `DATETIME(6) NOT NULL`                                                                        |

Administrators create, rename, and deactivate categories. There is no delete endpoint or `ON DELETE CASCADE`; categories referenced by a Project are retained.

### New table: `project_task_statuses`

| Column                  | Proposed type and rule                                    |
| ----------------------- | --------------------------------------------------------- |
| `status_id`             | `INT NOT NULL`, primary key; never renumbered             |
| `status_name`           | `VARCHAR(100) NOT NULL`, unique                           |
| `is_active`             | `BOOLEAN NOT NULL DEFAULT TRUE`                           |
| `completion_percentage` | `DECIMAL(5,2) NULL`, with a `0..100` check when populated |
| `created_at`            | `DATETIME(6) NOT NULL`                                    |
| `updated_at`            | `DATETIME(6) NOT NULL`                                    |

The name catalog is seeded idempotently with the approved stable IDs: `1 Not Started`, `2 In Progress`, `3 Completed`, `4 Deferred`, and `5 Waiting on Someone Else`. `completion_percentage` remains `NULL` for every seed row until the owner approves all mappings. This deliberately prevents the application from claiming automatic completion before its business rule is defined.

Referenced statuses are deactivated rather than deleted. The database foreign keys use `ON DELETE RESTRICT` and `ON UPDATE RESTRICT`.

### Changes to `projects`

| Change                         | Proposed rule                                                                                                 |
| ------------------------------ | ------------------------------------------------------------------------------------------------------------- |
| Add `category_id`              | `INT NULL`, foreign key to `project_categories(category_id)`, `ON DELETE RESTRICT`                            |
| Add `percentage_of_completion` | `DECIMAL(5,2) NOT NULL DEFAULT 0.00`, check `0..100`; server-owned calculated value                           |
| Add `location`                 | `VARCHAR(500) NULL`; formatted selected or manually entered location                                          |
| Add `currency_code`            | `CHAR(3) NULL`; uppercase ISO 4217 code validated by the server-approved catalog                              |
| Add `is_archived`              | `BOOLEAN NOT NULL DEFAULT FALSE`                                                                              |
| Add `archived_at`              | `DATETIME(6) NULL`                                                                                            |
| Add `archived_by_employee_id`  | `INT NULL`, foreign key to `employees(employee_id)`, `ON DELETE RESTRICT`                                     |
| Add status foreign key         | after legacy values are converted, `projects.status -> project_task_statuses.status_id`, `ON DELETE RESTRICT` |
| Add validation checks          | after data remediation: priority `IN (1,2,3)`, non-negative budgets, date ordering, and progress range        |

`category_id` and `currency_code` begin nullable only to preserve existing Projects. The API requires an active category and supported currency for all new or edited Projects. Existing Projects need an owner-approved category/currency backfill before either column is made mandatory.

### Changes to `tasks`

| Change                        | Proposed rule                                                                                                          |
| ----------------------------- | ---------------------------------------------------------------------------------------------------------------------- |
| Add `is_archived`             | `BOOLEAN NOT NULL DEFAULT FALSE`                                                                                       |
| Add `archived_at`             | `DATETIME(6) NULL`                                                                                                     |
| Add `archived_by_employee_id` | `INT NULL`, foreign key to `employees(employee_id)`, `ON DELETE RESTRICT`                                              |
| Add assignment foreign key    | `tasks.assigned_to -> employees.employee_id`, `ON DELETE RESTRICT`, after resolving orphan values                      |
| Add status foreign key        | after legacy values are converted, `tasks.status -> project_task_statuses.status_id`, `ON DELETE RESTRICT`             |
| Add validation checks         | after data remediation: priority `IN (1,2,3)`, non-negative `cost`/`cost_in_days`, date ordering, and percentage range |

`percentage_of_completion` remains nullable during the conversion. When the owner approves all status mappings and the server performs a verified recalculation, migration 002's follow-up can backfill it and change it to `NOT NULL`. The API, rather than a client or trigger, calculates and persists the percentage transactionally.

### Required indexes

- `projects(category_id)`, `projects(archived_by_employee_id)`, and a normal-list index beginning with `is_archived`.
- `tasks(project_id, is_archived)` for Project task grids and progress calculation.
- `tasks(assigned_to, is_archived)` for Employee visibility.
- `tasks(archived_by_employee_id)`.
- Unique category and status-name indexes described above.

Existing foreign-key indexes must be inspected before adding redundant indexes.

## Required preflight and data compatibility work

Run these checks against a restored disposable copy, record the counts, and resolve every non-zero result before constraints are added:

```sql
SELECT priority, COUNT(*) FROM projects GROUP BY priority;
SELECT priority, COUNT(*) FROM tasks GROUP BY priority;
SELECT status, COUNT(*) FROM projects GROUP BY status;
SELECT status, COUNT(*) FROM tasks GROUP BY status;
SELECT status, percentage_of_completion, COUNT(*)
FROM tasks GROUP BY status, percentage_of_completion ORDER BY status, percentage_of_completion;

SELECT p.project_id, p.employee_id
FROM projects p LEFT JOIN employees e ON e.employee_id = p.employee_id
WHERE p.employee_id IS NOT NULL AND e.employee_id IS NULL;
SELECT t.task_id, t.assigned_to
FROM tasks t LEFT JOIN employees e ON e.employee_id = t.assigned_to
WHERE t.assigned_to IS NOT NULL AND e.employee_id IS NULL;

SELECT project_id FROM projects
WHERE budget < 0 OR budget_in_days < 0
   OR (begin_date IS NOT NULL AND end_date IS NOT NULL AND end_date < begin_date);
SELECT task_id FROM tasks
WHERE cost < 0 OR cost_in_days < 0
   OR percentage_of_completion < 0 OR percentage_of_completion > 100
   OR (start_date IS NOT NULL AND due_date IS NOT NULL AND due_date < start_date);
```

The checked-in sample data demonstrates an important legacy conversion issue: it uses statuses `0`, `1`, and `2`, whereas the approved shared catalog reserves `1..5`. It also has variable task completion values for one legacy status. Do **not** infer the conversion. The owner must approve a mapping such as `legacy 0 -> new 1`, `legacy 1 -> new 2`, `legacy 2 -> new 3` (or an alternative based on the live data), and approve the resulting percentage backfill. Conversion occurs in one transaction before each status foreign key is added.

Existing orphan `assigned_to` values must be reassigned, set to `NULL` under a documented exception, or otherwise resolved before the approved foreign key is added. The application must not select an Employee as a Project Manager or task assignee until the separate account-state migration supplies an authoritative enabled/disabled state.

## Audit-history proposal (separate migration)

Create a later `project_task_audit_events` table only after the owner approves retention and access rules. Recommended fields are:

- immutable `audit_event_id` (`BIGINT`), authoritative `occurred_at`, action, outcome, target type and target ID;
- actor employee ID plus a safe actor-display snapshot; avoid a restrictive actor FK that would erase or block historical evidence;
- optional Project/task IDs where still applicable, correlation/operation ID, and structured redacted before/after summaries;
- no passwords, hashes, tokens, MFA data, recovery codes, or raw secret payloads.

The API service account inserts audit events in the same transaction as business updates. Ordinary Employee accounts receive no write or modification path. Recommended retention is **seven years**, subject to the owner's legal, operational, and storage approval; the exact duration must be approved before the table is migrated.

## Deployment order

1. Take a verified, encrypted backup and restore it into a disposable MySQL instance. Record MySQL version, server time zone, row counts, and preflight results.
2. Deploy an API version that remains compatible with the old schema and keeps new Project/Task endpoints disabled.
3. Create category/status catalogs and seed the approved status names. Do not set completion mappings yet.
4. Add nullable/additive columns and non-destructive indexes.
5. Perform owner-approved legacy status conversion, category/currency remediation, and orphan-assignment resolution. Recalculate only values whose status mapping is approved.
6. Add foreign keys and checks after validating the converted copy. Do not make Project Manager, category, assignee, or currency `NOT NULL` until all historic records are remediated.
7. Deploy the transaction-aware API implementation and then the desktop Phase 1 client. Enable Project endpoints only after authentication/session/account-state prerequisites are live.
8. Add the separate audited-operation migration only after its retention policy is approved. Apply offline version/idempotency schema in a later approved synchronization migration.

## Rollback and recovery

MySQL DDL implicitly commits; migration 002 cannot rely on an enclosing transaction. The primary rollback is restoration of the verified pre-migration backup to the same MySQL version, tested first on the disposable copy. Prefer an application rollback that leaves additive columns/tables in place over destructive `DROP COLUMN`/`DROP TABLE` actions. A destructive schema rollback is allowed only if no post-migration data exists or its export and loss implications are explicitly approved.

## Acceptance checks before production use

- Disposable-database migration and restoration succeed with preserved employee/project/task row counts.
- All new primary keys, unique constraints, foreign keys, checks, indexes, and restrictive delete behavior are verified.
- Invalid priorities, dates, money, effort, references, archive operations, and status assignments are rejected by server tests and by the database where proposed.
- Legacy status conversion and automatic percentage/progress recalculation are verified against an owner-approved fixture.
- No clean-install SQL, sample password hash, account/authentication migration, or local SQLite cache script is applied as part of this migration.
