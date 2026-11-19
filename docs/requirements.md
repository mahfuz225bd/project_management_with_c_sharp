# Requirements and Decision Status

## Confirmed product requirements

- Native Windows desktop application using C#/.NET and WinUI 3, developed with VS Code and CLI tooling (no Visual Studio IDE dependency).
- Central MySQL database and ASP.NET Core API; the desktop client must not connect directly to central MySQL.
- Exactly two application roles: `Administrator` and `Employee`. Authorization is enforced by the trusted backend.
- Employee profile self-service is limited to the authenticated employee's own record. Administrators manage employee accounts, subject to the approved account-protection and deletion rules.
- Secure password hashing, MFA capability, safe bootstrap, account throttling/lockout, safe logout and session expiration/revocation are required.
- Keyboard operation, assistive-technology support, visible focus, high contrast, text scaling and accessible status/error communication are release requirements.
- The database names and relationships in [Database Schema.md](./Database%20Schema.md) remain the central-schema baseline. Unapproved schema extensions must not be applied.

## Approved decisions

- **MFA enforcement:** mandatory TOTP MFA for both initial roles is approved in [ADR 001](./decisions/001-mfa-policy.md). Enrollment, recovery-code handling, migration and rollout details still require secure design and testing.
- **Employee deletion:** block deletion while dependent project/task records remain; the administrator must reassign/transfer those records first, per [ADR 002](./decisions/002-employee-deletion-transfer.md). Do not treat `tasks.assigned_to` as a foreign key without a separate approval.

## Open decisions and schema gaps

- The central three-table schema has no role, account status, lockout, MFA, audit/session, or sync-version storage. The authentication changes are outlined in an unapproved [migration proposal](./database-migrations/authentication-migration-proposal.md); review and approve required schema migrations before applying them.
- `employees.email` and `employees.username` are unique in the documented schema, but email verification state and recovery flow are not defined. Email delivery provider remains undecided.
- The confirmed minimum offline edit is an employee updating permitted fields in their own profile. Offline authentication duration, cache scope, field-level policy, conflict behavior and local-data retention still need approval before synchronization is implemented. Project/task offline edits remain undecided. See [synchronization.md](./synchronization.md).
- Employee project/task visibility and modification permissions, `tasks.assigned_to` meaning, priority/status values, currencies, units, validation and deletion/cascade behavior need owner decisions.
- Production hosting, packaging, database credentials, backups and restoration operations require deployment-specific approval.

## Implementation status (not a release claim)

The repository is a development scaffold, not a complete production system. The current implementation now contains a layered WinUI shell, domain/application boundaries, Dapper/MySQL repository foundation, SQLite outbox foundation and an ASP.NET Core health/bootstrap/MFA-gated sign-in boundary. Project/task routes remain disabled until their authorization matrix is approved. Full account management, lockout, recovery, MFA enrollment/recovery, role persistence, audit, secure offline cache/sync, project/task workflows and production deployment remain incomplete or require approved migrations.

Do not describe a requirement as delivered based only on a document, scaffold, or successful build.
