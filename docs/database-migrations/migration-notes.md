# Database Migration Notes

## Status

No reviewed or owner-approved production migration is recorded here. The SQL files under `db/` are clean-install scripts, not migrations. In particular, `db/project_management_db.sql` describes only the documented three-table MySQL baseline.

Do not assume security or synchronization fields/tables have been added to an existing database. Do not apply migrations until the owner approves the proposal and backup/rollback plan.

The [authentication and account-state migration proposal](./authentication-migration-proposal.md) and its [proposed DDL](./001_authentication_state.proposed.sql) are not approved or applied.

## Schema gaps requiring proposals

The current product needs security and operational capabilities not stored in the baseline schema:

- Supporting additional role assignment beyond the current reserved `employee_id = 0` initial-administrator convention.
- Account enable/disable and lockout state.
- MFA enrollment state, encrypted TOTP secret storage and one-time recovery codes.
- Password recovery/session revocation mechanisms.
- Security/audit event retention.
- Synchronization operation idempotency and optimistic concurrency/versioning.

The email column is unique in the documented schema, but email ownership verification and recovery delivery are not defined. The `tasks.assigned_to` foreign key is not part of the baseline and needs separate approval.

## Required proposal template

For each proposed migration, document:

1. Purpose and requirement addressed.
2. Exact tables, columns, indexes, constraints and relationships.
3. Existing-data audit/backfill and duplicate/null handling.
4. Application compatibility and deployment order.
5. Backup, rollback, restore verification and failure handling.
6. Security, privacy, retention and operational impact.
7. Tests on a disposable database before any production change.

No production migration is documented as applied.
