# Authentication and Account-State Migration Proposal

## Status

**Updated proposal; not applied.** The owner has removed MFA. This migration contains only account roles/state, lockout, password-reset tokens, and revocable sessions; it does not add MFA fields or recovery-code tables.

## Goal

Add persistent data needed for the `Administrator` and `Employee` roles, enabled/disabled accounts, login lockout, password recovery, and session revocation. Authentication is username/password only. Keep `employees.password_hash LONGTEXT` unchanged. The desktop client must continue to communicate only with the API.

This proposal does not cover audit storage, offline synchronization/versioning, project/task permissions, or email-provider selection. Those require separate decisions and proposals.

## Proposed schema

The proposed DDL is in [001_authentication_state.proposed.sql](./001_authentication_state.proposed.sql). It targets MySQL 8.0.16+ for enforced `CHECK` constraints. It is a review draft, not an approved or applied migration. Confirm MySQL version, existing data, deployment compatibility, and backup/rollback before use.

### Data and secret handling

- The current application convention reserves `employee_id = 0` for the sole initial administrator. A future role migration must explicitly backfill additional administrator assignments from an owner-reviewed account list; do not infer them from username or environment configuration.
- Backfill existing accounts as enabled only after checking account ownership and duplicate email/username data. Preserve the reserved employee ID 0 Administrator mapping unless an owner-reviewed account list specifies otherwise.
- Store password-reset tokens only as keyed hashes; show/send each raw value once. Consume each reset token atomically and only once.
- Generate a random session ID for each login, put it in the access token, and check its revocation state on protected requests. Revoke sessions on logout, account disablement, password reset, and security-sensitive account changes.
- Keep lockout increments, reset-on-success, expiry checks, and session revocation server-side.
- The proposed cascades apply only to sessions and reset tokens. They require approval; central project/task foreign-key behavior is unchanged.

## Application changes required after approval

1. Read role, account state, and lockout from MySQL.
2. Verify username/password credentials and account state before issuing a short-lived access token and revocable server session.
3. Implement bounded lockout and safe account enable/disable behavior.
4. Implement session creation/revocation and password-reset token consumption.
5. Implement password reset only after an email-sender provider and email-verification policy are approved.
6. Add migration, rollback, and integration tests using a disposable MySQL database.
7. Update bootstrap and migrate the initial administrator assignment to the persistent role representation.

## Rollout, compatibility, and rollback

- Inventory existing employees, email verification, duplicate usernames/emails, and the current bootstrap account. Record and approve the role assignment before backfill.
- Deploy compatible schema changes before API code that requires the new fields.
- Back up and verify restore before applying the reviewed migration. Test the migration and rollback on a disposable copy first.
- MySQL DDL implicitly commits; do not rely on a transaction to roll back this script.
- Rollback must preserve the original three-table data and must not silently re-enable password-only login. Prefer rolling application code back while retaining additive security columns/tables; destructive schema rollback needs a separate data-retention review.

## Decisions required before implementation

- Approve the exact columns, tables, indexes, constraints, and backfill for the reviewed migration.
- Confirm role assignment for every existing account and designate the initial administrator.
- Select the email provider and approve email verification and reset-token expiry/retention.
- Confirm access-token/session lifetime and revocation behavior.
- Confirm MySQL version and environment-specific backup, deployment, and rollback procedures.

Until the remaining account-state migration is backed up, tested, and applied, the API cannot use its database-backed lockout/session workflow. Do not apply a destructive rollback.
