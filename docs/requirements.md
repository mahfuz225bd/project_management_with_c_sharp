# Requirements and Decision Status

## Confirmed product requirements

- Native Windows desktop application using C#/.NET and WinUI 3, developed with VS Code and CLI tooling (no Visual Studio IDE dependency).
- Central MySQL database and ASP.NET Core API; the desktop client must not connect directly to central MySQL.
- The data model retains the two roles `Administrator` and `Employee`. As a temporary owner-directed development change, login and API authorization are currently removed; every request receives the reserved Administrator actor.
- Employee profile self-service and account operations are unavailable until authentication is reimplemented.
- Secure password hashing and account lockout remain requirements for the future login implementation. Existing employee password hashes and account data are preserved.
- Keyboard operation, assistive-technology support, visible focus, high contrast, text scaling and accessible status/error communication are release requirements.
- The database names and relationships in [Database Schema.md](./Database%20Schema.md) remain the central-schema baseline. Unapproved schema extensions must not be applied.

## Approved decisions

- **Temporary login removal:** the owner directed removal of desktop login, API sign-in/session handling, and endpoint authorization. This intentionally exposes all APIs with Administrator-level operations on the reserved actor. It is only for isolated development; do not deploy or expose the API to an untrusted network. Existing employee rows and password hashes are retained for later implementation.
- **Employee deletion:** block deletion while dependent project/task records remain; the administrator must reassign/transfer those records first, per [ADR 002](./decisions/002-employee-deletion-transfer.md). Do not treat `tasks.assigned_to` as a foreign key without a separate approval.
- **Project/Task direction:** the current owner-approved implementation prompt now approves `tasks.assigned_to -> employees.employee_id`, shared stable Project/Task status IDs, the three-value priority scale, Project/Task archiving, Project categories, Project currency/location fields, and Administrator-only configuration management. The upgrade path is proposed in [migration 002](./database-migrations/002-project-task-foundation.proposal.md); it is not applied.
- **Employee Project/Task actions:** Administrators manage all approved Project/Task records. Employees may view their assigned work and update only the status of a task assigned to them. The exact Project visibility rule remains an approval gate described in the Phase 0 assessment.

## Open decisions and schema gaps

- The central three-table schema has no role, account status, lockout, audit/session, or sync-version storage. The remaining account-state changes are outlined in an unapplied [migration proposal](./database-migrations/authentication-migration-proposal.md); review and back up before applying.
- `employees.email` and `employees.username` are unique in the documented schema, but email verification state and recovery flow are not defined. Email delivery provider remains undecided.
- The confirmed minimum offline edit is an employee updating permitted fields in their own profile. Offline authentication duration, cache scope, field-level policy, conflict behavior and local-data retention still need approval before synchronization is implemented. Project/task offline edits remain undecided. See [synchronization.md](./synchronization.md).
- Completion percentages for the shared status catalog, legacy status conversion, the currency-catalog source, Project visibility rule, audit retention, location provider, and the full offline policy need owner decisions.
- Production hosting, packaging, database credentials, backups and restoration operations require deployment-specific approval.

## Implementation status (not a release claim)

The repository is a development scaffold, not a complete production system. The current implementation contains a layered WinUI shell, domain/application boundaries, Dapper/MySQL repositories, SQLite outbox, and ASP.NET Core username/password sign-in with JWT sessions. Current XAMPP schema still lacks account-state/session columns required by the API. Account management, persistent lockout/session schema, audit, protected offline cache/sync, project/task workflows and production deployment remain incomplete or require migration/setup.

Do not describe a requirement as delivered based only on a document, scaffold, or successful build.
