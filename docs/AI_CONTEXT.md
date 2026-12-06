# AI context

## Stack and boundaries

- .NET 10, WinUI 3 desktop with MVVM, ASP.NET Core minimal API, MySQL/MariaDB central store via Dapper/MySqlConnector, and SQLite local outbox/cache.
- Desktop uses HTTP only; it never connects directly to MySQL.
- Flow: Desktop View/ViewModel → `ProjectManagementApiClient` → Server endpoint → Application service → repository → MySQL. SQLite is not an authorization authority.
- Projects: `src/Domain`, `src/Contracts`, `src/Application`, `src/Infrastructure`, `src/Server.Infrastructure`, `src/Server`, `src/Desktop`; tests are under `tests/`.

## Constraints

- Preserve records and FK behavior. Never reset/drop/truncate a database. Do not apply SQL automatically.
- `/db` contains manual setup/reference scripts only; migration drafts/history are under `docs/database-migrations/`.
- Lookup values are database-managed. Project/Task priorities use stable IDs 1–3; `tasks.employee_id` is creator and `assigned_to` is assignee.
- Login/authentication/MFA/password management are explicitly deferred. Do not add auth work or imply the current trusted-development API is safe to expose.
- Preserve existing worktree changes; avoid unrelated rewrites. Do not claim database/UI workflows passed without executing them.

## Start here

Read [PROJECT_REQUIREMENTS.md](PROJECT_REQUIREMENTS.md), [architecture-overview.md](architecture-overview.md), [DATABASE.md](DATABASE.md), [DEVELOPMENT.md](DEVELOPMENT.md), [TESTING.md](TESTING.md), and current status in [Progress.md](Progress.md). Historical decisions are indexed in [README.md](README.md).
