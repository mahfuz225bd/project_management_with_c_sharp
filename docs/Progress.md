# Implementation Progress

Updated: 2026-11-19

This is an implementation log, not a release acceptance statement. The authoritative requirements and schema documents remain unchanged unless explicitly noted below.

## Baseline inspection

- The workspace initially contained only `docs/` and `db/`; there was no source solution, project file, test project, or runnable scaffold.
- The central SQL is preserved. No MySQL migration, clean-install script, seed script, or real database was modified or executed.
- The proposed authentication migration remains unapplied.
- The installed environment is Windows 11 build 22631 with .NET SDK 10.0.403. No .NET workloads were installed.

## Completed in this milestone

- Created `ProjectManagement.slnx` with Domain, Contracts, Application, Infrastructure, Server.Infrastructure, Server, Desktop, and four test projects.
- Added pinned central package management and a .NET 10 SDK pin.
- Added domain models for employees, projects, tasks and UUID-based sync operations.
- Preserved the reserved `employee_id = 0` administrator convention and kept `tasks.assigned_to` opaque.
- Added application boundaries for employee persistence, password hashing, profile use cases, bootstrap status and authorization decisions.
- Added Dapper/MySqlConnector repositories that quote the slash-containing MySQL identifiers correctly.
- Added an SQLite WAL outbox foundation with pending/processing/failed/acknowledged states, retry counts and durable failure messages.
- Added a minimal ASP.NET Core API with health, bootstrap and sign-in boundaries, RFC 7807 exception handling and built-in OpenAPI.
- Added an accessible WinUI 3 shell with keyboard-operable navigation, Fluent/Mica styling, dashboard cards, profile/security messaging and gated module states.
- Added unit and API health integration test coverage.

## Verification recorded

- `dotnet restore ProjectManagement.slnx` — passed after pinning compatible packages.
- `dotnet build src/Desktop/Desktop.csproj --no-restore --nologo` — passed on Windows App SDK 2.7.0 and Windows SDK build tools 10.0.28000.2957.
- `dotnet build ProjectManagement.slnx --no-restore --nologo -v:minimal` — passed with 0 warnings and 0 errors.
- `dotnet test ProjectManagement.slnx --no-build --no-restore --nologo` — passed: 7 tests, 0 failures, 0 skipped.
- Running the API with `dotnet run --project src/Server/Server.csproj --no-build --urls http://127.0.0.1:5206` returned `/health` 200 and `/openapi/v1.json` 200. The API was then stopped cleanly.
- Workspace diagnostics reported no errors.

## Intentionally incomplete/gated

- No central schema changes were applied. Persistent account status, lockout, TOTP state, recovery codes, sessions/revocation, audit, idempotency, versions and tombstones require the owner-approved migration process in `docs/database-migrations/`.
- The API does not issue an access token before mandatory TOTP is implemented; valid credentials return an MFA-enrollment-required stage.
- Project/task endpoints and offline record permissions remain gated by the unresolved authorization matrix and numeric field semantics.
- SQLite stores only the current minimal outbox/metadata foundation. Real employee/project/task caching requires an approved cache scope and at-rest protection design.
- MySQL integration requires a secret-managed connection string and a disposable test database; no database credentials are present in the repository.

## Next safe milestone

1. Run clean build and all test projects.
2. Verify the API health/OpenAPI smoke path without a MySQL connection.
3. Review the proposed migration, offline policy, conflict policy and project/task authorization matrix with the owner.
4. After approval, implement the schema-backed identity/session/MFA and synchronization slices in separate, tested migrations.
