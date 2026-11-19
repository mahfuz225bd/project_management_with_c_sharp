# Authentication and Account-State Migration Proposal

## Status

**Draft; not approved or applied.** This proposal does not change the clean-install MySQL schema or authorize a production migration.

## Goal

Add persistent data needed for the approved `Administrator` and `Employee` roles, enabled/disabled accounts, login lockout, mandatory TOTP MFA, password recovery, and session revocation. Keep `employees.password_hash LONGTEXT` unchanged. The desktop client must continue to communicate only with the API.

This proposal does not cover audit storage, offline synchronization/versioning, project/task permissions, or email-provider selection. Those require separate decisions and proposals.

## Proposed schema

The proposed DDL is in [001_authentication_state.proposed.sql](./001_authentication_state.proposed.sql). It targets MySQL 8.0.16+ for enforced `CHECK` constraints. It is a review draft, not an approved or applied migration. Confirm MySQL version, existing data, deployment compatibility, and backup/rollback before use.

### Data and secret handling

- The current application convention reserves `employee_id = 0` for the sole initial administrator. A future role migration must explicitly backfill additional administrator assignments from an owner-reviewed account list; do not infer them from username or environment configuration.
- Backfill existing accounts as enabled only after checking account ownership and duplicate email/username data. TOTP remains unenrolled (`mfa_enabled = FALSE`) until each account completes enrollment; authentication must not bypass mandatory MFA.
- Encrypt `mfa_secret_encrypted` in the API with a key held outside MySQL in an approved secret store. Define key rotation and recovery before release.
- Store recovery codes and reset tokens only as keyed hashes; show/send each raw value once. Consume each recovery code or reset token atomically and only once.
- Generate a random session ID for each login, put it in the access token, and check its revocation state on protected requests. Revoke sessions on logout, account disablement, password reset, and security-sensitive account changes.
- Keep lockout increments, reset-on-success, expiry checks, and MFA replay prevention atomic and server-side.
- The proposed cascades apply only to recovery codes, sessions, and reset tokens. They require approval; central project/task foreign-key behavior is unchanged.

## Application changes required after approval

1. Replace the reserved-ID role convention with the approved persistent role field/table, and read role, account state, lockout, and MFA state from MySQL.
2. Require MFA enrollment and a valid TOTP challenge before issuing a normal access token.
3. Implement bounded lockout and safe account enable/disable behavior.
4. Implement one-time recovery-code consumption and session creation/revocation.
5. Implement password reset only after an email-sender provider and email-verification policy are approved.
6. Add migration, rollback, and integration tests using a disposable MySQL database.
7. Update bootstrap and migrate the initial administrator assignment to the persistent role representation; require secure MFA enrollment before normal use.

## Rollout, compatibility, and rollback

- Inventory existing employees, email verification, duplicate usernames/emails, and the current bootstrap account. Record and approve the role assignment before backfill.
- Deploy compatible schema changes before API code that requires the new fields. During rollout, prevent password-only access once the mandatory-MFA enforcement release is enabled.
- Provide an enrollment and recovery plan that does not create an MFA bypass for existing accounts.
- Back up and verify restore before applying the reviewed migration. Test the migration and rollback on a disposable copy first.
- MySQL DDL implicitly commits; do not rely on a transaction to roll back this script.
- Rollback must preserve the original three-table data and must not silently re-enable password-only login. Prefer rolling application code back while retaining additive security columns/tables; destructive schema rollback needs a separate data-retention review.

## Decisions required before implementation

- Approve the exact columns, tables, indexes, constraints, and backfill for the reviewed migration.
- Confirm role assignment for every existing account and designate the initial administrator.
- Approve TOTP secret encryption/key management, enrollment timing, recovery-code count/format, and emergency recovery process.
- Select the email provider and approve email verification and reset-token expiry/retention.
- Confirm access-token/session lifetime and revocation behavior.
- Confirm MySQL version and environment-specific backup, deployment, and rollback procedures.

Until these decisions are approved and the migration is reviewed, keep the current schema unchanged and do not treat the authentication scaffold as production-ready.
