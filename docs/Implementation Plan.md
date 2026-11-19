# Implementation Plan

The plan follows the existing specifications and their approval gates. “Implemented” means code and relevant tests exist; it does not mean production acceptance has been granted.

| Milestone | Scope | Status | Acceptance evidence |
| --- | --- | --- | --- |
| 1. Repository analysis | Read source docs/SQL; identify gaps and risks | Complete | `docs/Progress.md`, existing specification files |
| 2. Architecture/scaffold | Layered .NET solution, package pinning, CLI workflow | Foundation complete | Restore and full solution build pass with 0 warnings/0 errors |
| 3. Domain/application | Schema-shaped domain, validation, profile authorization boundaries | Foundation complete | Domain/application tests pass (5 tests) |
| 4. MySQL infrastructure | Dapper repositories, quoted identifiers, server-only connection | Foundation complete | Disposable MySQL integration tests still required |
| 5. SQLite infrastructure | Minimal WAL outbox/metadata, durable retry state | Foundation complete | SQLite outbox test passes; encryption/cache scope gated |
| 6. REST API | Health, OpenAPI, bootstrap boundary, MFA-gated sign-in boundary | Foundation complete | Health integration and live health/OpenAPI smoke checks pass; full auth gated |
| 7. Synchronization | Cursors, idempotency, versions, conflict UI, tombstones, retry coordinator | Blocked by approval | Requires migration/offline/conflict approval |
| 8. WinUI design system | Fluent shell, keyboard navigation, accessible states, light/dark system resources | Foundation complete | Build passes; Narrator/NVDA manual verification pending |
| 9. Business modules | Employee management, projects, tasks, audit/export screens | Partially scaffolded | Employee workflows need identity migration; projects/tasks need permission decisions |
| 10. Integration/stabilization | End-to-end DB/API/client/offline testing, hardening | Not started | Requires approved schema and disposable environments |
| 11. Packaging/release | MSIX/unpackaged deployment, upgrades, TLS, backups and restore test | Not started | Owner deployment/hosting decisions required |

## Working rules

- Central MySQL remains authoritative; the desktop never connects to it directly.
- No database migration or destructive data operation is run from this plan without an owner-approved backup/rollback plan.
- No project/task permission, currency, status, priority, task assignment meaning or offline-login duration is invented in code.
- Every milestone records commands and actual results in `docs/Progress.md`.
