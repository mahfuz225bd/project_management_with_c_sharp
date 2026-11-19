# Security Baseline and Implementation Status

## Required controls

- Hash passwords with a supported ASP.NET Core Identity password hasher. Never store or log plaintext passwords.
- Require TOTP MFA for both initial roles as approved by [ADR 001](./decisions/001-mfa-policy.md). Design enrollment, recovery codes, secret encryption and rollout before production use.
- Enforce authentication, role checks and object-level authorization on every protected API request. Derive the actor from the verified principal, never from a client-supplied ID or cached role.
- Use HTTPS for all remote API traffic, validate JWT issuer/audience/signature/lifetime, use short-lived credentials, and design session revocation.
- Apply server-side validation, parameterized SQL, rate limiting and an approved login lockout policy. Do not reveal whether arbitrary accounts exist during login/recovery.
- Store server secrets outside source control. Use a least-privilege MySQL service account. Do not put central DB credentials in the desktop app.
- Protect any local credentials with Windows-protected storage. Minimize local personal data and approve/test at-rest protection before caching it.
- Audit security-relevant operations without recording passwords, tokens, MFA seeds, recovery codes or sensitive payloads.
- Avoid insecure defaults and production demo accounts. The initial administrator is the reserved database row with `employee_id = 0`; the login endpoint issues the Administrator claim only after verifying that row's stored password hash.

## Schema and policy boundaries

The supplied central schema has only `employees`, `projects`, and `tasks`; it does not store roles, account status, lockouts, MFA, sessions, audit events or synchronization versions. The current application convention reserves the `employees` row with `employee_id = 0` as the sole initial administrator; it does not add a schema column. The bootstrap endpoint creates this row only when `employees` is empty, and normal login derives the role from the database-returned employee ID after password verification. Never trust a client-supplied ID or role. Existing databases are not automatically migrated to this convention. Additional administrator assignment and account controls need an approved persistent role design.

The `tasks.assigned_to` field has no documented foreign-key meaning. Do not use it as an authorization relationship until approved.

Offline login, cache scope, outbox payload protection, revocation delay and conflict handling are not approved implementation policies. See [synchronization.md](./synchronization.md).

## Current status and gaps

The current scaffold uses password hashing, JWT bearer authentication, TOTP verification when an account is marked MFA-enabled, and parameterized Dapper queries in parts of the API. It does not yet provide complete MFA enrollment/recovery, persistent role/account-state enforcement on the base schema, robust lockout/rate limiting, session revocation, complete audit, or protected offline cache/synchronization. Project/task routes return `501 Not Implemented` until their authorization matrix is approved. No authorization logic may treat `tasks.assigned_to` as an employee relationship without separate approval. These gaps mean the scaffold is not production-ready.

The local `.env` file is for development only and is Git-ignored. Production must use an appropriate secrets manager/environment injection, strong unique credentials and protected transport.
