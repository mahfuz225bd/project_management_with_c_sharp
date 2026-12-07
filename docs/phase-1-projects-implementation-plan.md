# Phase 1 — Projects Implementation Plan

**Status:** Planned; do not start until the entry decisions below are approved.  
**Goal:** deliver the online, authorized Project workflow without coupling the Projects workspace to the future Task editor. Task management and weighted progress integration remain Phases 2 and 3.

## Entry decisions and dependencies

| Dependency                             | Why it blocks or constrains Phase 1                                                                              | Recommended action                                                                                                  |
| -------------------------------------- | ---------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| Migration 002 approval                 | Categories, status IDs, Project fields, archive state and `assigned_to` relationship need a safe upgrade         | Approve [migration 002](./database-migrations/002-project-task-foundation.proposal.md) and its backup/rollback plan |
| Legacy status mapping                  | Existing `0/1/2` values conflict with stable IDs `1..5`; Project progress must not be fabricated                 | Approve conversion and every status completion percentage before progress recalculation                             |
| Authentication/account-state migration | API needs a real session, roles and enabled-account state before it can restrict routes or show active employees | Apply the reviewed additive account/session migration; username/password is the only sign-in factor                 |
| Project visibility rule                | Employee Project list must be authorized server-side                                                             | Confirm the recommended Manager-or-assigned-task rule                                                               |
| Currency catalog                       | A selector needs an authoritative, versioned valid-code source                                                   | Approve a pinned ISO 4217 source and update process; do not convert amounts                                         |
| Location provider                      | Suggestions need a provider/account/privacy/cost decision                                                        | Build manual-entry fallback and provider abstraction; enable a provider only after approval                         |
| Audit retention                        | Audit history needs an immutable schema and retention rule                                                       | Approve the separate audit proposal before enabling auditable Project writes                                        |

## Existing files to extend

- `src/Domain/Entities/Project.cs` and `src/Contracts/Projects/ProjectContracts.cs` gain the approved Project shape and explicit request/response contracts.
- `src/Application/Abstractions/IProjectRepository.cs`, `IEmployeeRepository.cs`, and `src/Application/Services/AuthorizationService.cs` gain Project-specific queries and policy decisions; new application services contain use cases and validation.
- `src/Server.Infrastructure/MySql/MySqlProjectRepository.cs` becomes transaction-aware and receives category/status repository companions; `DependencyInjection.cs` registers them.
- `src/Server/Program.cs` and new endpoint registration files expose protected Project/category/status routes and OpenAPI metadata.
- `src/Desktop/MainPage.xaml` is reduced to navigation composition. New MVVM views/components own Project form, lists, selectors, validation, and the reusable task-grid boundary.
- Existing `docs/` files are updated only with implemented, tested facts; the migration proposal remains separate from applied migration history.

## New source areas

| Area                                                                                                                                                                    | Planned responsibility                                                                         |
| ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------- |
| `Domain/Entities/ProjectCategory.cs`, `ProjectTaskStatus.cs`                                                                                                            | Configuration entities and invariants                                                          |
| `Domain/ValueObjects/ProjectDraft.cs`                                                                                                                                   | Name, dates, money, priority, category/status, currency and location validation                |
| `Application/Services/ProjectService.cs`                                                                                                                                | Authorization, CRUD, archive/restore/delete dependency checks, audit boundary and transactions |
| `Application/Abstractions/IProjectCategoryRepository.cs`, `IProjectTaskStatusRepository.cs`, `IAuditWriter.cs`, `ICurrencyCatalog.cs`, `ILocationSuggestionProvider.cs` | Testable provider and persistence boundaries                                                   |
| `Server/Endpoints/ProjectEndpoints.cs`, `ProjectCategoryEndpoints.cs`, `ProjectTaskStatusEndpoints.cs`                                                                  | Correct HTTP semantics, OpenAPI metadata and server authorization                              |
| `Desktop/ViewModels/Projects/*`                                                                                                                                         | Project list/form workspace and status/priority selector view models                           |
| `Desktop/Views/Projects/*`                                                                                                                                              | Accessible Project Information Form plus independent, empty-state-ready task-grid host         |
| `tests/Domain.UnitTests/*`, `tests/Application.UnitTests/*`, `tests/Server.IntegrationTests/*`, `tests/Infrastructure.IntegrationTests/*`                               | Rules, authorization, API, migration and disposable-MySQL coverage                             |

## Implementation sequence

1. **Migration rehearsal.** Back up and restore a disposable MySQL copy; execute the approved migration in its safe deployment order; preserve data counts and validate constraints. Do not touch a production database at this stage.
2. **Domain and contract slice.** Introduce validated request types, priority `1..3`, status/category references, date/money/currency rules, archive metadata, paged/filterable list contracts, and neutral problem responses. Project progress is server-owned/read-only and begins at `0.00` on a newly created Project with no eligible tasks.
3. **Application and authorization slice.** Implement Administrator Project/category/status actions and object-level list/detail filtering. Employee mutations stay denied. Enable Employee list/detail only after the Project visibility rule and real authenticated identity are available. Validate Project Manager/category/status as active on every write.
4. **Server/API and persistence slice.** Implement parameterized Dapper repositories and explicit transactions for create/update/archive/restore/delete plus audit insertion. Permanent deletion rejects a Project with Tasks; no cascades. Expose list search/filter/page, details, create/update, archive/restore, and delete endpoints with `401`, `403`, `404`, `409`, and validation responses documented through OpenAPI.
5. **Desktop Project workspace.** Use a dedicated view model and service, not code-behind. Implement the vertically stacked form, accessible search/select controls, compact text-plus-visual priority/status selectors, read-only progress display, save/cancel/unsaved-change confirmation, success/error `InfoBar`s, responsive layout and keyboard focus behavior. Location uses manual entry until an approved provider can return suggestions. Currency uses only the approved catalog.
6. **Reusable task-grid boundary.** Add an independently testable Project task-grid component with loading, empty, error, filter/search/sort/paging contracts. In Phase 1 it has no task-creation/editor behavior; Phase 2 supplies those operations without rebuilding the Project panel.
7. **Verification and documentation.** Run focused unit/API/database tests, full solution build/tests, manual keyboard/high-contrast/text-scale checks, and record exact results. Narrator/NVDA verification remains a manual acceptance activity, not a build claim.

## Planned API surface

These routes are design targets; they are not currently mapped.

| Method                 | Route                                              | Authorization                                                                   |
| ---------------------- | -------------------------------------------------- | ------------------------------------------------------------------------------- |
| `GET`                  | `/api/projects`                                    | Administrator: all matching rows; Employee: server-authorized visible rows only |
| `GET`                  | `/api/projects/{projectId}`                        | Object-level visibility check                                                   |
| `POST`                 | `/api/projects`                                    | Administrator                                                                   |
| `PUT`                  | `/api/projects/{projectId}`                        | Administrator                                                                   |
| `POST`                 | `/api/projects/{projectId}/archive`                | Administrator                                                                   |
| `POST`                 | `/api/projects/{projectId}/restore`                | Administrator                                                                   |
| `DELETE`               | `/api/projects/{projectId}`                        | Administrator; rejects dependent Tasks                                          |
| `GET` / `POST` / `PUT` | `/api/project-categories`                          | Read: authenticated; write: Administrator                                       |
| `POST`                 | `/api/project-categories/{categoryId}/deactivate`  | Administrator                                                                   |
| `GET` / `POST` / `PUT` | `/api/project-task-statuses`                       | Read: authenticated; write: Administrator                                       |
| `POST`                 | `/api/project-task-statuses/{statusId}/deactivate` | Administrator                                                                   |

No endpoint accepts an actor ID, role, archive actor, or Project progress from the desktop. The server derives identity from the authenticated principal, records the actor itself, and rejects any attempt to choose inactive configuration or account records.

## Tests that define Phase 1 completion

- Project name, priority, category/status, date, money, currency, archive and permanent-delete validation unit tests.
- Authorization tests for Administrator actions, Employee denial of mutations, and the approved object-level Project visibility rule.
- Disposable-MySQL migration tests for backfill, foreign keys, constraints, restrictive delete, archived-list filtering and rollback/restore rehearsal.
- API integration tests for CRUD, category/status management, audit recording, malformed/unauthorized requests, pagination/filtering, conflict/dependency responses, and active-employee/category/status references.
- Desktop tests where supported plus manual keyboard-only form workflow, focus restoration after dialogs/panels, text scaling, high contrast, light/dark themes, Narrator and NVDA checks.

## Deliberately deferred

- Task creation/editing/details/actions and weighted Project progress recalculation (Phases 2–3).
- Project/Task caching, offline edits, synchronization, conflict UI and local-data protection (Phase 4 after policy approval).
- Enabling any external location-suggestion provider.
- Any authentication, password, session, account-state, or account-role schema change outside its separate reviewed migration.
