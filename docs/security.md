# Security Baseline and Implementation Status

## Required controls

> **Temporary development exception:** login and API authorization were removed at the owner's direction. Every API caller currently receives Administrator privileges. This is unsafe for production or untrusted networks; keep the API on an isolated development machine and restore authentication/authorization before deployment. Existing account records and password hashes are retained, not used for access control.

The controls below describe the required target for the future login implementation; they are **not enforced by the current temporary no-login build**.

- Hash passwords with a supported ASP.NET Core Identity password hasher. Never store or log plaintext passwords.
- Use the approved username/password sign-in flow with ASP.NET Core Identity password hashing, account lockout, short-lived JWTs, and revocable server sessions. MFA is not required or supported; see the superseding [ADR 001](./decisions/001-mfa-policy.md).
- Enforce authentication, role checks and object-level authorization on every protected API request. Derive the actor from the verified principal, never from a client-supplied ID or cached role.
- Use HTTPS for all remote API traffic, validate JWT issuer/audience/signature/lifetime, use short-lived credentials, and design session revocation.
- Apply server-side validation, parameterized SQL, rate limiting and an approved login lockout policy. Do not reveal whether arbitrary accounts exist during login/recovery.
- Store server secrets outside source control. Use a least-privilege MySQL service account. Do not put central DB credentials in the desktop app.
- Protect any local credentials with Windows-protected storage. Minimize local personal data and approve/test at-rest protection before caching it.
- Audit security-relevant operations without recording passwords, tokens, or sensitive payloads.
- Avoid insecure defaults and production demo accounts. The initial administrator is the reserved database row with `employee_id = 0`; the login endpoint issues the Administrator claim only after verifying that row's stored password hash.

## Schema and policy boundaries

The supplied central schema has only `employees`, `projects`, and `tasks`; it does not store roles, account status, lockouts, sessions, audit events or synchronization versions. The current application convention reserves the `employees` row with `employee_id = 0` for the initial Administrator. The additive account-state migration is unapplied in the inspected XAMPP database. Never trust a client-supplied ID or role.

The `tasks.assigned_to` field has no documented foreign-key meaning. Do not use it as an authorization relationship until approved.

Offline login, cache scope, outbox payload protection, revocation delay and conflict handling are not approved implementation policies. See [synchronization.md](./synchronization.md).

## Current status and gaps

The current code uses password hashing, parameterized Dapper queries, JWT sessions and server-side session checks, but these require the unapplied account-state/session migration. Robust login throttling, complete audit, protected offline cache/synchronization, and production deployment remain incomplete. These gaps mean the scaffold is not production-ready.

The local `.env` file is for development only and is Git-ignored. Production must use an appropriate secrets manager/environment injection, strong unique credentials and protected transport.
