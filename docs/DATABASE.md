# Database guide

## Runtime stores

- Central authoritative database: MySQL/MariaDB (XAMPP locally), accessed only by `src/Server.Infrastructure` through Dapper/MySqlConnector.
- Device-local database: SQLite, initialized by `src/Infrastructure/Local/SqliteLocalStore.cs`; runtime schema is embedded in C# and includes outbox, project/task cache, status cache, and metadata. The older local SQL file is a proposal, not the runtime schema.

## Main relationships

- `employees.employee_id` is the key; active state is `is_enabled`.
- `projects.employee_id` identifies project manager; `category_id` references categories.
- `tasks.project_id` references projects; `tasks.employee_id` is creator; `tasks.assigned_to` is assignee.
- Tasks inherit parent project currency. Task completion comes from status configuration; project completion is weighted by positive task effort.
- Archive preserves records; it is distinct from permanent deletion.

## Script safety

`../db/project_management.sql` is the maintained central clean-install/reference SQL (contains DDL and seed statements; it is not pure DML or an upgrade migration). `../db/insert_data.sql` is optional sample data. Do not run either against an existing DB without review and backup. Runtime SQLite schema is code-managed; no separate local SQL is required.

Versioned migration history/proposals and manual additive scripts are under `database-migrations/`; none are automatically applied. Review backup, compatibility, and rollback before use. Never blindly repeat a migration or drop/reset the database.
