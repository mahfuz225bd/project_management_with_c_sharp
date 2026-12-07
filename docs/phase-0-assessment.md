# Phase 0 — Source Code and Implementation Assessment

**Assessment date:** 2026-11-22  
**Scope:** source, checked-in SQL, required documentation, solution configuration, and non-destructive build/test verification.  
**Database state:** not inspected live. The server's development connection string is empty, so no central-database credentials or live connection were used.

## Outcome

The repository preserves the intended layered solution and contains a sound scaffold, but the Project and Task modules are not partially implemented business modules. They are schema-shaped read models plus disabled navigation. Implementing the approved Project workflow requires new domain, application, API, persistence, UI, migration, and test code; it should extend the existing layers rather than replace them.

## Actual implementation state

| Area                 | Present                                                                          | Missing for the approved Project/Task requirements                                                                                                    |
| -------------------- | -------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------- |
| Domain               | Employee validation and baseline `Project`/`TaskItem` records                    | Project/category/status/archive models, priority/date/money validation, task completion and weighted-progress rules                                   |
| Application          | Employee profile, bootstrap, outbox and profile authorization services           | Project/task use cases, authorization decisions, category/status management, audit abstraction, progress calculation                                  |
| Contracts            | Baseline project/task response records                                           | Create/update/list/detail/archive/delete contracts, validation contracts, categories, statuses, audit and pagination/filtering contracts              |
| MySQL infrastructure | Dapper/MySqlConnector connection factory and read-only project/task repositories | All writes, filtering, transactions, employee/category/status lookup, archive/delete checks, audit insertion and progress recalculation               |
| API                  | Health, bootstrap, username/password sign-in, and revocable sessions             | Every Project/Task/category/status/audit endpoint and server-side policy enforcement                                                                  |
| Desktop              | Accessible WinUI shell, navigation and placeholder states                        | MVVM Project workspace, Project Information Form, selectors, task components, details panel, validation, loading/error states and API client services |
| SQLite/sync          | Minimal durable outbox and metadata tables                                       | Approved cache, data protection, versioning/idempotency server support, conflict resolution and synchronization UI                                    |
| Tests                | 7 unit/health tests                                                              | Project/task domain, API, MySQL integration, authorization, migration, UI workflow and accessibility coverage                                         |

### Existing reusable implementation

- The project boundaries in `src/` already match the required architecture. Dapper/MySqlConnector is correctly restricted to `Server.Infrastructure`; the desktop has no MySQL reference.
- `MySqlConnectionFactory`, parameterized Dapper patterns, RFC 7807 exception handling, `SqliteLocalStore`, and CommunityToolkit.Mvvm are appropriate foundations to extend.
- The shell's `NavigationView`, native `TextBox`, `InfoBar`, and theme resources are useful accessibility-oriented starting points, but are not a Project workspace.

### Incomplete or incompatible components

- `IProjectRepository` and `ITaskRepository` have only unrestricted read methods. Their implementations expose baseline columns only and have no authorization filter, write path, transaction, archive, delete, category, or status support.
- `Project`, `TaskItem`, and `ProjectContracts` intentionally preserve the old unapproved schema. They lack all approved extensions, including category, currency, location, archive metadata, and Project progress.
- `AuthorizationService.CanAccessProjectsOrTasks` always returns `false`. There are no Project or Task endpoint files; the API currently maps only `/health` and `/api/auth/*`.
- Authentication initially used an enrollment gate; the owner has since removed it. The API now uses username/password sign-in, but the live database still lacks the account-state/session migration columns.
- `MainPage.xaml` renders Projects and Tasks only as a generic placeholder. Its view model is constructed directly, so the desktop has no DI composition, HTTP Project client, Project view model, or reusable Task component.
- The archived `docs/database-migrations/sql-history/legacy_three_table_clean_install.sql` is a clean-install baseline, not an upgrade path. The current `db/project_management.sql` is the fuller install/reference file; neither is an upgrade path.
- The seed script contains legacy status values `0`, `1`, and `2`; task rows with the same status have differing completion percentages. That conflicts with the newly approved stable status IDs and automatic completion rule, so an explicit legacy mapping and backfill are mandatory.
- The seed script contains a well-known example bcrypt password hash, while the current server uses ASP.NET Core Identity hashing. It must never be treated as a usable production account or as a compatible authentication fixture.
- The expected disposable MySQL integration-test project does not exist. `tests/Infrastructure.UnitTests` tests SQLite only.

## Documentation reconciliation

The current owner-approved implementation prompt supersedes older documentation that calls `tasks.assigned_to`, priorities, statuses, currencies, Project/Task visibility, and archive behavior unresolved. The following remain intentionally unresolved and must not be guessed in code:

1. Completion percentages for **In Progress**, **Deferred**, and **Waiting on Someone Else**, plus the approved conversion of legacy statuses/progress.
2. Approval and rollout of the separate account-state/authentication migration. It is required before an API can identify active employees or enforce authenticated Project/Task permissions.
3. Audit retention, access policy, and the final audit-event schema.
4. Currency catalog source/version and whether administrators manage an allowed-currency catalog or only select a valid code per Project.
5. Location-suggestion provider, account/key, cost, privacy terms, and activation. A manual-entry fallback can be implemented without an external provider.
6. Confirmation of the recommended Employee Project visibility rule: Project Manager **or** at least one task assigned to the Employee; task grids still expose only that Employee's tasks.
7. The nine offline-policy decisions in `synchronization.md`; Project/Task offline writes must stay disabled until they are approved.

## Baseline verification

- `dotnet build ProjectManagement.slnx --nologo -v:minimal` completed successfully with no reported warnings or errors.
- `dotnet test ProjectManagement.slnx --no-build --nologo -v:minimal` passed: 7 passed, 0 failed, 0 skipped.
- Environment: .NET SDK 10.0.403, Windows 11 (10.0.22631), no .NET workloads listed. The WinUI project restores Windows App SDK through NuGet.
- `src/Server/appsettings.Development.json` has an empty MySQL connection string. A MySQL client is installed, but no database action was attempted.

## Phase 1 entry criteria

Before executing the Project schema migration or exposing Project endpoints, approve the companion proposal in `docs/database-migrations/002-project-task-foundation.proposal.md`, including its status migration/backfill plan. The separate authentication/account-state migration remains a prerequisite for the active-employee requirement and authenticated authorization; it is not included in Project/Task migration 002.

After approval, Phase 1 can implement online Administrator Project management incrementally. Any screen that requires status percentage mapping, active-account state, audit retention, or external location suggestions will remain explicitly gated until the corresponding decision is approved.
