# Implementation Progress

Updated: 2026-11-22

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

- The original central schema had no persistent account status, lockout, roles, sessions/revocation, audit, idempotency, versions or tombstones; see the reviewed additive migration proposal.
- The API uses username/password and issues revocable JWT sessions after credential, enabled-account and lockout checks.
- Project/task endpoints and offline record permissions remain gated by the unresolved authorization matrix and numeric field semantics.
- SQLite stores only the current minimal outbox/metadata foundation. Real employee/project/task caching requires an approved cache scope and at-rest protection design.
- MySQL integration requires a secret-managed connection string and a disposable test database; no database credentials are present in the repository.

## Next safe milestone

1. Run clean build and all test projects.
2. Verify the API health/OpenAPI smoke path without a MySQL connection.
3. Review the proposed migration, offline policy, conflict policy and project/task authorization matrix with the owner.
4. After backup/restore verification, apply the schema-backed account/session migration and add focused MySQL integration coverage.

## Phase 0 Project/Task assessment — 2026-11-22

- Reviewed the mandatory documentation, checked-in central/local SQL, complete C# solution, existing repositories/endpoints/contracts, WinUI shell, and tests.
- Recorded the actual missing Project/Task implementation in [phase-0-assessment.md](./phase-0-assessment.md). The code contains read-only baseline Project/Task records and placeholder UI, not usable Project/Task workflows.
- Added [migration 002 proposal](./database-migrations/002-project-task-foundation.proposal.md). It is non-executable and unapplied; it defines the required data survey, additive schema proposal, status-conversion gate, deployment order, backup/rollback, and separate audit proposal.
- Ran `dotnet build ProjectManagement.slnx --nologo -v:minimal` and `dotnet test ProjectManagement.slnx --no-build --nologo -v:minimal`. The build completed successfully and all 7 tests passed; no Project/Task test exists yet.
- No database, source feature, API behavior, SQLite schema, or authentication migration was changed. The server development MySQL connection string remains empty, so a live database was not inspected.

## Project/Task implementation slice — 2026-11-22

- Added executable MySQL migration [002_project_task_foundation.sql](database-migrations/sql-history/002_project_task_foundation.sql). It creates Project categories, shared stable statuses and completion mappings, allowed currencies, Project/Task archive and concurrency fields, the approved assignee relationship, audit storage, and idempotent sync-operation storage. It remains unapplied; the draft is preserved as history and must be reviewed before use.
- Implemented Project/Task domain rules, contracts, application services, Dapper repositories, categories/statuses/currency configuration, active employee lookup, archive/restore/delete checks, task-status completion calculation, and weighted Project progress recalculation.
- Added protected minimal API endpoints for Projects, Tasks, shared configuration, active employee lookup, logout, and idempotent offline Task-status synchronization. Added username/password authentication, lockout counters, JWT access tokens, and server-side session revocation.
- Added a WinUI username/password sign-in screen and a functional MVVM Project workspace with Project form, list, assigned-task grid, Task details/editor, archive/restore/delete actions, server validation feedback, and keyboard-accessible native controls. The desktop reaches central data only through the HTTP API.
- Extended SQLite with an account-scoped Project/Task/status cache and transactional outbox. Offline Employee Task-status changes update cache and queue one UUID operation together; reconnect sends it idempotently, records conflict state without data loss, and refreshes server-authoritative progress on the next load.
- Verified: `dotnet build ProjectManagement.slnx --nologo -v:minimal` passed with 0 warnings/0 errors; `dotnet test ProjectManagement.slnx --no-build --nologo -v:minimal` passed 13 tests (0 failures, 0 skipped); API `/health` and `/openapi/v1.json` returned 200 and OpenAPI included Project, Task, and sync paths.
- Still unverified: migration execution/rollback on disposable MySQL, authentication/session flow against a migrated MySQL database, API-to-desktop workflow using real credentials, manual Narrator/NVDA/high-contrast verification, and full offline support beyond the permitted Employee Task-status operation. Local cache at-rest encryption requires an approved SQLite encryption/key-protection deployment choice before real sensitive production data is cached.

## Login connectivity fix — 2026-11-22

- Root cause: WinUI targeted `https://localhost:7051`, but the default ASP.NET Core run profile was HTTP-only on `5206`, and the desktop launch did not start the API. After aligning the default server profile to HTTPS `7051` (also HTTP `5206`), HTTPS health reached the API.
- Follow-up root cause: the server Development connection string was empty, XAMPP's `my.ini` specifies port `3306`, but nothing was listening on `3306` (or `3307/3308`) in this environment. No `.env` or MySQL/JWT environment variables were present. Therefore login cannot authenticate here; no successful login is claimed.
- Added an ignored-local `.env` launch path, `.env.example`, a combined PowerShell API/Desktop launcher, and a DB readiness probe. Missing/unreachable MySQL now returns a generic `503` Problem Details response and logs no exception/connection string details.
- Verified: HTTPS `/health` 200, `/health/ready` 503, `/api/auth/sign-in` 503 with no database credentials in the response; Server and Infrastructure Release builds passed. Focused Server integration tests passed: 5 passed, 0 failed.
- Desktop build was attempted in Debug and Release but the local WinUI XAML compiler stalled/failed while its intermediate output was locked by concurrent editor/compiler processes; Desktop binary build is not verified for this turn. Retry after the existing VS Code/XAML compiler activity releases its output.
- Next task: start XAMPP MySQL and configure the real ignored `.env` values, verify `/health/ready` becomes 200, then test enrollment/login against a real account. Re-run the Desktop build when the XAML compiler lock clears.

## Username/password authentication and database follow-up — 2026-11-23

- Confirmed with the live XAMPP database (read-only inspection) that migration 002's categories, statuses, currencies, archive/version columns, audit/sync tables, and Project/Task foreign keys already exist. No migration ledger exists, so migration 002 was not re-run. Existing five Projects still have null category and currency values.
- Confirmed migration 001 is not applied: `employees` still has only baseline columns, including no role/enabled/lockout fields. The additive account/session migration remains required for database-backed lockout and revocable sessions; no data was altered.
- Reproduced the generic validation warning: a short sign-in password returns HTTP 400 with a `Password` minimum-length error. The desktop now validates locally and displays API `ValidationProblemDetails.errors` field messages without echoing submitted secrets.
- Removed second-factor contracts, endpoints, services, DI registration, database fields/table from the unapplied auth migration, and the WinUI enrollment/challenge UI. Login now follows username/password only; password hashing, lockout, roles, JWT lifetime, and revocable sessions remain.
- Added bcrypt verification with one-time successful-login rehash into ASP.NET Identity format because all 10 inspected existing employee hashes use bcrypt. Password hashes and user data were not modified during inspection.
- Verified migration 002's tables, columns, seeds, and constraints already exist in XAMPP; no history table exists, so it was not rerun. Five existing Projects still have NULL category/currency. XAMPP MySQL is reachable at 127.0.0.1:3306, and development appsettings now point to `project_management`.
- Verified: API/Test Release suites cover password-only DTO validation and bcrypt-to-Identity rehash; Desktop Release build passed before this removal slice. API-to-database sign-in remains blocked until the additive account/session migration is backed up, applied and tracked, and a JWT signing key is supplied through user-secrets/environment.
- Next task: perform a verified backup/restore rehearsal, apply the additive account/session migration once, set a development JWT signing key via .NET User Secrets, and verify login with an owner-provided credential.

## Profile completion slice — 2026-11-22

- Replaced the Profile placeholder with an authenticated WinUI profile/account screen and protected API routes for reading/updating the current profile, changing username, and changing password. Password changes revoke all server sessions and return the desktop to sign-in.
- Removed the now-unreachable generic shell placeholder and updated the dashboard copy to reflect the implemented Projects, Tasks, profile, and synchronization screens.
- Verified: `dotnet build src/Desktop/Desktop.csproj --no-restore --nologo -v:minimal` and `dotnet build src/Server/Server.csproj --no-restore --nologo -v:minimal` passed with 0 warnings/0 errors. Focused Server integration tests passed: 3 passed, 0 failed. Application unit tests passed: 3 passed, 0 failed.
- Next unfinished task: run migrations 001 and 002 against a disposable MySQL 8 instance, then add MySQL-backed CRUD/authentication/synchronization integration tests. This requires a disposable connection string and an externally configured JWT signing key; neither is present in the workspace.

## Password-only authentication and XAMPP database verification — 2026-11-23

- Removed the TOTP/MFA feature from desktop sign-in, API contracts/endpoints/services, DI, and the authentication migration. No MFA tables/columns exist in the migrated database; password hashing, lockout, Administrator/Employee roles, JWT sessions and revocation remain.
- Verified the configured development target (`127.0.0.1:3306`, `project_management`, XAMPP `root` with its locally configured empty password) against MariaDB 10.4.32. The API's `/health/ready`, bootstrap-status and password sign-in endpoints successfully queried the live database. A deliberately nonexistent username was rejected without issuing a token; a real successful login was not tested because no owner credential was supplied.
- Root cause of the apparent connectivity failure: TCP/MySQL connectivity was healthy; the live `employees` table lacked the authentication-state columns and session tables required by the API, and the exception handler logged missing schema with the same message as connection failure. Updated the log message to distinguish the two safely.
- Took an ACL-restricted SQL backup and rehearsed the additive MFA-free authentication migration on a disposable restored schema; migration and employee/project/task row-count preservation (10/5/30) passed. Applied migration 001 once to the live database via the guarded runner; recorded 002 as `adopted_verified` because its schema was already present. Live row counts remain 10/5/30, with one enabled Administrator and nine Employees. No Project/Task migration was rerun or data dropped.
- Fixed the guarded migration runner's output parsing and temporary-schema cleanup ordering. Backup retained under the current user's local application-data backup directory.
- Verification: full Release solution build passed (0 warnings/errors); full Release test suite passed (21 tests, 0 failures). Live API readiness returned `ready`, sign-in rejected invalid credentials, and an unauthenticated Projects request returned 401.
- Next unfinished task: test a successful username/password login and Administrator/Employee authorization with owner-provided credentials; then add disposable-MySQL CRUD/authentication/synchronization integration coverage. Configure a least-privilege MySQL account for deployment (the empty-password XAMPP root setting is development-only).

## Desktop/API runtime stabilization — 2026-11-23

- The `MySql:ConnectionString is missing` test log is intentional: `TestApiFactory` overrides the setting with an empty value to verify the 503 path. The live Development API used the configured value and connected successfully to XAMPP.
- Windows .NET Runtime events confirm the Server crashes were startup `IOException`s because a second `Server.exe` tried to bind the already-occupied HTTPS 7051 port. The desktop itself does not launch the API. Updated [Start-Development.ps1](../scripts/Start-Development.ps1) to reuse a ready API, identify a busy but non-ready port without selecting a random port, honor the selected API URL for both processes, and write timestamped startup logs locally. Added separate-terminal startup guidance in [README.md](../README.md).
- Updated WinUI exception handling: sign-in timeouts and API errors remain on the login page; workspace navigation failures clear the uncommitted local session and show a recovery message; global, project/task, profile, sync and sign-out exceptions are logged locally with credential-field redaction. Logs are under `%LOCALAPPDATA%\ProjectManagement\logs`.
- Extended the password-authentication test to assert that reserved Administrator employee ID `0` is returned as a valid identity. The current XAMPP data still has one enabled Administrator and nine enabled Employees; bcrypt support is covered by existing tests.
- Added [JwtTokenIssuerTests.cs](../tests/Server.IntegrationTests/JwtTokenIssuerTests.cs), which verifies token signature, issuer, audience, reserved employee ID `0`, Administrator role, session ID, and expiry precision.
- Verified Development startup using `ASPNETCORE_URLS` with no launch profile on both HTTP 5206 and HTTPS 7051: `/health/ready` returned ready/available. OpenAPI returned 200, invalid username/password returned a rejected result without a token, and protected Projects returned 401. The occupied-port guard and PowerShell parser checks passed.
- Windows Error Reporting recorded recent native Desktop fail-fast crashes (`0xc000027b`, `CoreMessagingXP.dll`); the available managed stack stops at `Microsoft.UI.Xaml.Application.Start` and does not identify a source-level cause. A fresh Debug build passed, and the Debug desktop process remained alive in a four-second startup smoke test. The actual credentialed login was not tested.
- `dotnet build ProjectManagement.slnx --configuration Release --no-restore` passed with 0 warnings/errors; all 22 tests passed. Interactive sign-in, successful login with the owner’s actual admin password, and authenticated Administrator/Employee workflows remain unverified.
- Next task: test the Debug desktop login with the owner’s credential and inspect the new local diagnostic log if the native crash recurs; verify authenticated Administrator/Employee workflows. If it recurs without a managed log, collect a fresh dump for WinUI analysis.

## Desktop API connectivity and sign-in response correction — 2026-11-23

- Confirmed the desktop resolves `https://localhost:7051/`; the live API listens on 7051/5206. A health request issued by the actual WinUI process returned HTTP 200 and was recorded in the local diagnostics log.
- Root cause of sign-in failure: the API serializes `AuthenticationStage` as a JSON string, but the desktop client's `JsonSerializerOptions` lacked `JsonStringEnumConverter`. Its health request succeeded, then sign-in response parsing threw `JsonException` at `$.stage`. Added the matching converter and a safe, specific message/log for future response-contract mismatches.
- The sign-in screen now performs an unauthenticated health request at load and displays the actual HTTP result. Connection-refused, DNS, TLS, and timeout conditions get distinct safe messages; exception type/message/inner stack are locally logged with redaction.
- Verified through the actual Debug WinUI process: health returned HTTP 200, a synthetic nonexistent-user sign-in POST reached the API, the API's rejected-credentials response was displayed, and the desktop remained running. No real account credentials were used.
- Added client tests for string-enum sign-in response deserialization and connection-refused diagnostics. Full Release solution build passed with 0 warnings/errors; all 24 tests passed. Debug Desktop build also passed with 0 warnings/errors. No database changes were made.
- Next task: verify successful Administrator login and role-specific operations using the owner’s credentials; the synthetic rejection check does not prove valid-account login.

## Password length policy update — 2026-11-23

- Changed the minimum password length from 12 to 6 (maximum remains 256) for sign-in, administrator bootstrap, and current/new password changes. Updated local sign-in validation and the API validation fixture.
- Added boundary coverage confirming six characters and 256 characters are accepted while five and 257 are rejected across the password request types.
- Verified: full Release solution build passed with 0 warnings/errors; all 25 tests passed. No database changes.

## Temporary login removal — 2026-11-23

- Removed the WinUI sign-in and profile/password screens, login/bootstrap/logout API routes, JWT authentication middleware and token services, password verification service, and API endpoint authorization. The desktop now opens directly to the workspace. Login routes return 404; project/task routes execute without bearer tokens.
- Unauthenticated API calls are deliberately attributed to reserved Administrator employee ID 0. All administrative operations and employee/project/task data are therefore exposed to any reachable API caller; the desktop displays a warning and must remain on an isolated trusted development machine until login/authorization is restored.
- Removed JWT/BCrypt package/configuration references and replaced the API `.http` examples with no-token calls. Preserved MySQL employee rows, password hashes, auth schema/tables and all other database data; no migration or database update was run.
- Added coverage for removed login/profile routes, no-login API execution reaching database readiness behavior, and the temporary Administrator actor identity. Build and complete test results are recorded below after verification.

- Verification complete: `dotnet restore ProjectManagement.slnx` passed; full Release solution build passed with 0 warnings/errors; all 18 remaining tests passed. Live Development `/health/ready` returned ready/available; an unauthenticated GET to `/api/projects?page=1&pageSize=25&includeArchived=false` returned 200; `/api/auth/sign-in` returned 404. A desktop smoke test opened the workspace directly, displayed the no-login warning, and contained no Sign in control.
- No database write, migration, account update, password/hash change, or employee/project/task deletion was performed.
- Login, authorization, employee self-service, and password update remain unimplemented until reintroduced. Do not expose the currently open API beyond an isolated trusted development machine.

## Administrator authentication diagnosis — 2026-11-23

- Verified `Development` loads the configured `MySql:ConnectionString`: the API started with the Development launch profile, listened on HTTPS 7051/HTTP 5206, and `/health/ready` returned `ready` / `available` against XAMPP MariaDB 10.4.32. Test output saying the setting is missing is expected: `TestApiFactory` intentionally clears it to exercise the unavailable-database response.
- Read-only inspection confirmed exactly one `admin` row: employee ID 0, `Administrator`, enabled, using the `employees.username` / `employees.password_hash` columns queried by the repository. `$2y$` hash shape is valid (60 characters); the row currently has 33 failed attempts and its lockout timestamp is expired.
- Read-only bcrypt verification of that exact stored hash against the supplied plaintext returned false. Thus database connectivity, username lookup, ID 0 filtering, and role/status mapping are not the source of this rejection; the stored credential does not match the supplied password. No login request was sent to the live account, so its failed-attempt state was not changed.
- Existing verifier uses `BCrypt.Net.BCrypt.Verify` for `$2...` prefixes and does not re-hash before verification. Added authentication tests for valid `$2y$` hash with ID-0 Administrator, invalid password, and missing user; the successful bcrypt path upgrades only after verification. All focused tests pass.
- Verification: live API readiness passed; full Release solution build passed with 0 warnings/errors; all 27 tests passed. No database changes were made.
- Remaining action: cannot make the supplied plaintext authenticate without changing the stored password hash, which was explicitly prohibited. Owner must authorize a password-hash reset/recovery or provide the plaintext matching the existing hash. Do not continue retrying the live account while its failed-attempt counter is high.

## Authentication flow diagnostics — 2026-11-23

- Added secret-safe diagnostics at the sign-in endpoint, MySQL connection factory, authentication repository, and authentication service. Logs identify request/response stage, setting presence (not value), connection result, lookup match/ID, password comparison boolean, account enabled/lockout/role, and final decision. No username, submitted password, hash, connection string, token, or credential value is logged.
- Confirmed Development API startup on HTTPS 7051 and HTTP 5206; `/health/ready` and a synthetic HTTP sign-in request reached XAMPP and produced the expected log chain. The generic rejection is intentional externally; logs now distinguish no account, bad password, inactive/locked account, and unavailable/schema errors internally.
- Added tests for database-unavailable propagation, missing user, invalid password, valid credentials, actual `IdentityPasswordService` handling of `$2y$`, and Administrator ID 0. Full Release build passed (0 warnings/errors); all 28 tests passed.
- A synthetic WinUI UI Automation attempt was not reliable enough to attribute its API identity; a subsequent read-only DB check observed the Administrator failed-attempt count move from 33 to 34 and lockout active. No hash/account reset was performed; no further live login attempt should be made until lockout expires and the owner authorizes it. Cause of the counter increment is undetermined (could be a concurrent/automation attempt).
- The earlier read-only bcrypt verification of the stored `$2y$` hash against the supplied plaintext returned false. Successful Administrator login remains unverified; resolving it requires the matching existing plaintext or explicit authorization to update the password hash after lockout expiry.

## Administrator rejection warning refinement — 2026-11-23

- Read-only comparison confirmed the live ID-0 Administrator hash exactly matches the checked-in seed row, and bcrypt verification reports that it does not match the supplied plaintext. The current live account was enabled and Administrator, but has 42 failures and an active lockout ending 2026-11-23 08:26:14 UTC. No password, hash, account, or lockout state was changed by this check.
- Refined the authentication warning to include only `MatchFound`, employee ID, `PasswordMatch`, `Enabled`, and `Locked` booleans/values, so diagnostic reasons are available even if Information-level logging is filtered. Client-visible rejection remains generic.
- Release solution build passed (0 warnings/errors); all 28 tests passed. Login was not retried while the lockout was active.

## Employee CRUD implementation batch — 2026-11-28

- Added Employee directory API CRUD without changing login, authentication, MFA, password verification, or existing account records. `GET /api/employees` supports search and inactive records; `GET /{id}`, `POST`, `PUT`, and safe `DELETE` (deactivate) are now available. The active-directory endpoint used by Project/Task selectors remains intact.
- Added the Employee navigation section and desktop directory/editor: persisted list/search, create, details-on-select, edit/reactivate, deactivate, loading state, API/database error feedback, and active-only assignment behavior. Employee creation deliberately excludes credentials; the baseline non-null hash column receives an opaque non-login marker that must be replaced only by a future dedicated authentication workflow.
- Safety rules: duplicate username/email validation; no permanent Employee deletion; reserved Administrator cannot be deactivated; referenced Employees must be reassigned before deactivation.
- Verification: solution and Desktop builds passed with 0 warnings/errors before and during this batch. Focused Application unit tests passed (6/6), including employee create, duplicate-email rejection, and referenced-employee deactivation protection. Live `/health/ready` was unreachable during this run, so MySQL persistence, live API calls, and WinUI interaction remain **not verified**. No database migration or live database write was performed.
- CRUD checklist: Employees — Create/Read/Update/Deactivate implemented; database/API/UI verification pending live API + dedicated test database. Project Categories — API Create/Read/Update exists, desktop/delete/deactivation workflow incomplete. Projects and Tasks — existing API/UI CRUD requires live persistence verification. Sync — status screen only, not a CRUD section. Settings/Home — informational, no persisted management model.
- Previous next task (Project Category UI) is complete. Next: verify Employee and Category CRUD on a disposable MySQL database and a live Desktop/API run.

## Project category management continuation — 2026-11-28

- Completed the next missing management surface without schema changes: added a category management panel within the existing Settings section, using existing persisted category endpoints for list, create, rename, deactivate, and reactivate. Categories are deactivated, not physically deleted, preserving foreign-key references and historical Project display. Active/inactive filtering and API error/loading feedback are included.
- Extended the desktop API client with active/inactive category listing and create/update calls. Updated CRUD API request examples.
- Added a ProjectConfigurationService test covering category create/read/rename/deactivate/reactivate and stable ID preservation. This test uses an in-memory fake repository and does not verify MySQL persistence.
- Verification: `dotnet build ProjectManagement.slnx --no-restore` passed with 0 warnings/errors. Full `dotnet test ProjectManagement.slnx --no-restore` passed: 22 tests (Domain 6, Application 7, Infrastructure 3, Server integration 6). `git diff --check` passed. Live checks found MySQL TCP 127.0.0.1:3306 unavailable and API `/health/ready` unreachable; no real database CRUD or desktop/API runtime workflow was executed. No migration or database write was made.
- Current CRUD status: Employees — implementation in service/API/UI, unit-tested, persistence/runtime not verified. Categories — implementation in service/API/UI, unit-tested, persistence/runtime not verified. Projects/Tasks — existing service/API/UI present, CRUD tests and live DB/UI integration remain unverified. Home, Sync status, and Settings are informational/operational views; Settings now contains category management.
- Exact next continuation point: get XAMPP MySQL and the API running with existing development configuration, then exercise Employee and Category CRUD only on a disposable MySQL test database; proceed to focused Projects/Tasks API/UI CRUD verification after that environment is available.

## Employee and category verification follow-up — 2026-11-29

- Defects fixed from focused review: Employee UI now round-trips every optional profile field, avoiding nulling hidden values on edit; Employee management changes (profile, username, enabled flag) now persist in one repository transaction; reserved Administrator ID 0 is protected from deactivation through both DELETE and PUT; DB unique-key races map to safe 409 conflict responses. Category updates now report success for existing unchanged rows (rather than relying on MySQL affected-row count), and duplicate names are validated case-insensitively including inactive categories; database unique-key conflicts map to 409.
- Test coverage added/expanded: employee create/read-by-ID/list/search, duplicate email and username, update/reactivation of full profile, deactivate/inactive listing, referenced-record protection, reserved Administrator protection; category active/inactive filtering, duplicate validation including inactive entries, stable category ID through deactivate/reactivate; desktop HTTP-client method/route checks; API test-host route and validation behavior. API test host deliberately has no MySQL connection string, so valid writes are asserted to stop at the 503 persistence boundary and malformed Employee input at 400.
- Verification: `dotnet build ProjectManagement.slnx` passed with 0 warnings/errors. `dotnet test ProjectManagement.slnx` passed: 31 tests (Domain 6, Application 12, Infrastructure 4, Server integration 9). `git diff --check` passed.
- Environment/isolation: MySQL secret configuration exists, but its database name does not identify a disposable/test target; environment override is absent. MySQL TCP 127.0.0.1:3306 and API `/health/ready` were unavailable. Therefore no MySQL repository CRUD, real API persistence, Project-reference FK behavior, or live WinUI/API workflow was exercised; no DB statements that mutate data, migrations, or records were run. Desktop API-client behavior was tested with a stub HTTP handler only.
- Employee/Category status: implementation and service/API/client tests verified; actual MySQL persistence and interactive UI remain unverified. Next stage: verify Projects and Tasks CRUD against an available disposable MySQL test database, then add any missing focused CRUD/API/UI coverage. Do not use the configured non-disposable database for destructive verification.

### Read-only runtime recheck

- Re-ran `dotnet build ProjectManagement.slnx` (passed, 0 warnings/errors), `dotnet test ProjectManagement.slnx` (31 passed, 0 failed), and `git diff --check` (passed; only line-ending notices).
- The API/MySQL are now reachable: MySQL TCP 127.0.0.1:3306 succeeded and `/health/ready` returned HTTP 200. Read-only API checks returned HTTP 200 for employee list (11 records), employee ID 0, a no-match search (0 records), and active/all category lists (1 record each). No employee/category response data was printed. No CRUD mutation was issued.
- This does not verify MySQL writes, duplicate/FK enforcement, deactivation/reactivation, or Desktop interactive flows. The configured database has not been verified as disposable, so mutation tests remain blocked; existing test coverage remains service fakes, HTTP test host without MySQL, and stubbed Desktop HTTP client.
- Next continuation point: configure and independently verify a disposable MySQL test schema, then exercise Employee and Category create/update/deactivate/reactivate and Project-reference preservation end-to-end before proceeding to Projects and Tasks CRUD verification. Keep authentication postponed.

## Projects lookup and Add Task root-cause fix — 2026-11-29

- Confirmed runtime cause for all four empty Project selectors: `ProjectWorkspaceViewModel.LoadConfigurationAsync` requests employees, categories, statuses, then currencies and only replaces any selector collection after all four succeed. The desktop omitted `includeInactive` on `/api/project-task-statuses` and `/api/currencies`; both exact requests returned HTTP 500 while their explicit `?includeInactive=false` forms returned the configured records. The first exception therefore prevented even the successful Employee/Category results from populating and stopped the subsequent Project list load.
- Fixed the desktop client to request active statuses/currencies explicitly and made omitted API `includeInactive` default to false. Regression tests cover the client request paths and API handling of omitted filters.
- Runtime investigation also found all existing Project rows have nullable Category/Currency fields unset (the migration seeded lookup rows but did not backfill these fields). The detail service incorrectly converted a missing Category into `KeyNotFoundException`, so each listed Project detail returned 404. Project/category/currency response and persistence-read models now represent these legacy nullable values accurately; opening a legacy Project no longer fails, and the form displays a warning requiring an explicit Category and Currency selection instead of inventing defaults. Project save validates selected active lookup IDs.
- Add Task was correctly bound to the generated `NewTaskCommand` and the editor/save path uses the selected `ProjectId`, posts via the API client, then reloads tasks and projects. Its observed non-action was downstream of the failed workspace initialization: no Project could load, so `ProjectId` remained 0 and the command correctly displayed “Save the Project before adding a Task.” It now also reports missing Employee/Status lookup lists explicitly.
- Verification: `dotnet restore ProjectManagement.slnx` passed; full build passed with 0 warnings/errors; tests passed (34 total: 6 Domain, 13 Application, 5 Infrastructure, 10 Server integration); `git diff --check` passed. Development API on HTTPS 7051 connected to MySQL and returned HTTP 200 for active Employees (10), Categories (1), Statuses (5), Currencies (5), Project list, Project detail, and project-task list. Both Status/Currency lookup routes also returned HTTP 200 with the filter omitted, matching the API defaults. A legacy Project detail preserved manager/status but correctly reports no stored Category/Currency. No database writes or migrations were performed.
- Desktop interaction is not automated in this environment. Add Task opening/cancel/save and selection display still require manual UI verification; successful task persistence was not tested because the connected database is not verified disposable. To check safely, run the Desktop against a disposable MySQL schema, open Projects, confirm lookup labels/values, select an existing Project, choose Category/Currency where the legacy warning is shown, click Add Task, then Save and confirm the task appears in its grid; also open Add Task and Cancel to confirm no write. Do not use the configured live database for test writes.
- Next continuation point: perform the above WinUI flow and task create/refresh on an isolated disposable schema; then continue Projects and Tasks CRUD verification. Login/authentication remain postponed.

## Development database configuration and API startup — 2026-11-29

- Removed the redundant MySQL connection-string entries from checked-in `appsettings.json` and `appsettings.Development.json`; no database password is stored in source configuration. The Server project already has a `UserSecretsId`, and the local secret store contains the expected `MySql:ConnectionString` key (its value was not displayed).
- Added a Development startup warning with the exact User Secrets command if `MySql:ConnectionString` is absent. The API remains available for process health/OpenAPI, while database-backed endpoints correctly remain unavailable; no database failure is hidden.
- Documented local User Secrets setup and non-revealing key-name verification in README. The Desktop default remains `https://localhost:7051/`, matching the API `https` launch profile. Do not start a duplicate API: the existing startup script reuses a ready instance and refuses occupied unhealthy ports.
- Integration tests intentionally clear `MySql:ConnectionString`; their 503 assertions cover database-unavailable behavior, so missing-configuration error logs are expected and are not fixed by connecting tests to a real database or weakening assertions.
- Verification: XAMPP MySQL listens on port 3306; HTTPS 7051/HTTP 5206 were free before startup. Started one API using the `https` Development launch profile; it listened on both configured addresses. A real `GET http://localhost:5206/health/ready` returned `status=ready`, `database=available`; safe logs confirmed the configured setting and successful MySQL connection without printing the connection string. The launched API currently owns both ports; reuse it or stop that known instance before a new manual start.
- Verification commands: `dotnet restore ProjectManagement.slnx` passed; `dotnet build ProjectManagement.slnx --no-restore` passed with 0 warnings/errors; `dotnet test ProjectManagement.slnx --no-build` passed (34/34); `git diff --check` passed (only existing CRLF normalization notices). No database writes or migrations were run. Desktop process/API login flow was not tested in this configuration task; its base address remains aligned with the HTTPS launch profile.

## Integrated workspace/settings/dashboard UI follow-up — 2026-11-30

- Removed the standalone Tasks navigation item (task domain/API remain); moved Projects search and New Project to the project sidebar; task summaries expand for more fields; task editor now overlays as a responsive right-side panel with a scrollable form. MainPage loads real dashboard counts/deadlines on initial display and refresh, distinguishing active, completed, deferred/waiting, total/pending, and overdue from returned API records. Chat remains disabled with an explicit no-backend message.
- Replaced the Priority Settings placeholder with API/service/repository/UI read and rename/activate/deactivate for fixed stable priority IDs 1–3. Project and Task writes reject inactive priorities; Project responses use configured labels. Added only a separate additive/manual script at `database-migrations/sql-history/create_project_priorities.manual.sql`; it seeds IDs 1/2/3 idempotently and was not executed. No existing database records were modified.
- Verification: `dotnet restore ProjectManagement.slnx` succeeded; full `dotnet build ProjectManagement.slnx` succeeded (0 warnings/errors); `dotnet test ProjectManagement.slnx` passed (34/34); `git diff --check` passed (line-ending notices only). A read-only `GET http://localhost:5206/health/ready` attempt failed because no API was reachable, so current API/MySQL/priority table and interactive WinUI behavior were not runtime-verified.
- Remaining/next at that time: review and, after backup, manually apply the priority setup script now archived at `database-migrations/sql-history/create_project_priorities.manual.sql` to an isolated development schema. Authentication remains postponed; the shell warns that current API authorization grants Administrator access to all callers, so keep it isolated and trusted.
- Follow-up verification: replaced remaining labeled desktop action buttons with native `AppBarButton` icon+label controls (including Employee, Category, Sync, Project, Task, Settings, dashboard refresh, and disabled chat actions); added request examples for priority list/update/invalid-ID routes in `src/Server/ProjectManagement.Api.http` and an API-client route test. Full build passes with 0 warnings/errors; all 35 tests pass (6 Domain, 13 Application, 6 Infrastructure, 10 Server integration); `git diff --check` passes with line-ending normalization notices only. API health still cannot be reached in this environment, so database-backed priority route and desktop interactive behavior remain unverified. Next: install the additive priority table only after reviewing/backup, start API/MySQL, then perform the manual workflow checks above; update this note with observed runtime outcomes.

## WinUI Desktop startup failure — 2026-11-30

- Root cause: `dotnet run` did invoke the WinUI app, which created `MainWindow` and navigated to `MainPage`; XAML parsing then threw `XamlParseException` because the Archive `AppBarButton` icon was not a valid WinUI `Symbol` (`IconElement` conversion failed). With the `WinExe` output type, the exception was not printed to the console, so the command appeared to return without a window. The existing `UnhandledException` diagnostic handler wrote the exception and stack to `%LOCALAPPDATA%\ProjectManagement\logs\desktop-errors.log`.
- Fix: replaced both unsupported Archive icon values with the valid `Folder` symbol while preserving Archive labels/commands in `src/Desktop/Views/ProjectWorkspace.xaml`. No entry-point, window, API, authentication, or schema changes.
- Runtime verification: `dotnet run --project src/Desktop/Desktop.csproj --no-build` remained running; process 10696 had title `Project Workspace`, a nonzero window handle, `IsWindowVisible=True`, and `Responding=True`. Desktop config uses `ApiClientOptions.BaseAddress` `https://localhost:7051/` (overridable only by `PROJECT_MANAGEMENT_API_URL`); `GET https://localhost:7051/health/ready` returned HTTP 200. The post-fix process did not exit with the prior XAML error.
- Verification: `dotnet build src/Desktop/Desktop.csproj` and `dotnet build ProjectManagement.slnx` passed with 0 warnings/errors; `dotnet test ProjectManagement.slnx` passed (35 total: 6 Domain, 13 Application, 6 Infrastructure, 10 Server integration). A separate, nonfatal existing SQLite cache error was also logged during workspace data load: `task_cache.currency_code` rejects NULL for legacy records without currency. It did not prevent the window from appearing; left unchanged because database/schema work is out of scope. API connectivity was verified by health endpoint only; successful database-backed UI flows were not verified.

## CRUD and Projects/Tasks UI correction batch — 2026-11-30

- Root cause fixed: MySQL API responses permit a NULL project currency for legacy records, but the existing SQLite project/task cache columns are `NOT NULL`. Cache writes therefore failed after successful reads and made Desktop read/refresh flows appear broken. Cache parameters now preserve those records with an empty local currency value (no schema change); focused SQLite tests cover both Project and Task legacy NULL currency.
- Final runtime smoke test exposed a second Projects-form defect: nullable lookup values (notably a legacy Project's missing `CategoryId`) were bound back into non-nullable `int` ViewModel properties, producing a `NullReferenceException` in generated WinUI two-way binding code. Project/Task lookup selection state is now nullable and validated before request construction. After rebuild, the Desktop window launched and remained responsive with the API/database ready; no new diagnostic exception was recorded.
- Fixed Employee Management's ID-0 edit bug: ID 0 was treated as the “new employee” sentinel, so saving the reserved Administrator profile could issue POST instead of PUT. Create/update selection now keys off whether a list record is selected; ID 0 update route has a focused API-client regression assertion. Deactivation remains blocked for the reserved Administrator.
- Project refresh now rebinds selected records to refreshed list objects and resets the form when filtering removes the selected record. Task rows are compact summaries with separate Details/Edit actions; the right-side panel has an opaque card background and distinct read-only details/edit modes, retaining employee status-only editing. Project/task date pickers request a full year; task list dates use an explicit four-digit-year format. Project form sections stack at narrow widths and retain end padding. AppBar actions now use icon-first, right-label CommandBars; existing navigation icons remain.
- Verification: `dotnet restore ProjectManagement.slnx` succeeded; final `dotnet build ProjectManagement.slnx --no-restore` passed with 0 warnings/errors; final `dotnet test ProjectManagement.slnx --no-build` passed 37/37 (Domain 6, Application 13, Infrastructure 8, Server integration 10); `git diff --check` passed (line-ending notices only). Development API `/health/ready` returned HTTP 200 with database available; read-only GETs for Projects, Tasks, Employees, categories, statuses, currencies, and priorities returned HTTP 200. The final Desktop process opened a visible, responding “Project Workspace” window against the running API without adding a new diagnostic exception.
- Runtime boundary: no MySQL writes were tested because the configured database was not independently verified as disposable; Employee/Category/Project/Task create-update-delete database persistence remains unverified. The window was launched but these CRUD actions, responsive sizes/DPI, and task Details/Edit interactions were not automated or manually exercised. No schema/migration changes or database writes were made.
- Next: perform CRUD mutation workflows on an isolated disposable MySQL schema, then manually exercise Desktop Employee, Settings/Category, Project and Task flows including Details/Edit, resize/DPI, and delete/deactivation confirmation. Authentication remains postponed.

## Archive/activity and repository organization continuation — 2026-12-06

- Added state-aware Project and Task archive/restore button visibility: active records show Archive, archived records show Restore; existing commands still call the corresponding API transition. No schema/data changed.
- Made Task preview background explicitly opaque dark with white foreground in both read-only Details and edit panel states.
- Added Employee service test exercising false on create, true reactivation, then false update and inactive-list behavior. Existing DTOs and MySQL update already carry non-null `bool IsEnabled` directly through `is_enabled`; false is not treated as absent.
- Added concise canonical AI, requirements, architecture, database, development, and testing references, plus root `AGENTS.md`. Existing long-form docs/decision history remain available.
- Organized `/db`: current central reference remains `project_management.sql`, seed file renamed to `insert_data.sql`; retired baseline/local proposal, numbered migration SQL, and priority manual script were moved under `docs/database-migrations/sql-history/`. The runtime SQLite schema remains code-managed; no `local_db.sql` is needed. References were updated. No SQL was executed and no history was deleted.
- Verification: Application unit tests passed 14/14, including new false/true Employee activity coverage. Full restore succeeded, but full/Desktop builds are blocked by the already-running Desktop and Server processes holding their output assemblies; a direct Desktop build also reported WinUI `Border.Foreground` unsupported, which was corrected by styling nested TextBlocks. Rebuild once both app processes are closed. No full-suite test run after this batch.
- Runtime/database limits: the Desktop/Server processes were confirmed running, not stopped to avoid interrupting the user's sessions. No MySQL mutation occurred. Project/Task state-aware UI transitions and dark preview require a manual visual check; Employee false/true behavior is service-tested but DB/API round-trip not verified. Migration/reference SQL was moved, not applied. The legacy SQL dumps still contain credential-like demo hashes and personal-looking sample records; treat all SQL files as untrusted manual references and do not import until reviewed/sanitized. Authentication remains out of scope.
