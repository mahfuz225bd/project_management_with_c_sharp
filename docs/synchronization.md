# Offline Work and Synchronization

## Status and authority

This document is the single source of truth for offline work and synchronization. It consolidates the former `offline-sync.md` and the detailed synchronization design.

**Status: design proposal; implementation and policy decisions are not approved.** The product requires useful offline support, but authentication lifetime, cached data, allowed offline edits, conflict handling, and related schema changes require owner approval. Do not treat proposed behavior below as approved policy.

Where this document conflicts with `Master Prompt.md` or `Database Schema.md`, those source-of-truth documents take precedence. In particular:

- The original MySQL schema does not define `sync_version`, profile-version fields, synchronization-history tables, or audit tables.
- `tasks.assigned_to` has no documented foreign-key meaning.
- Employee project/task permissions and offline project/task edits have not been approved.
- Do not add schema objects, run migrations, or implement sync until the owner approves the relevant policy and migration plan.

## 1. Goals and architecture

The goal is to let employees continue approved work during network interruptions without losing local changes or bypassing server authorization.

```text
WinUI 3 client
  ├─ accessible UI and application services
  ├─ local SQLite cache and transactional outbox
  └─ Windows-protected credential/token storage
           │ HTTPS
           ▼
ASP.NET Core API
  ├─ authentication and authorization
  ├─ validation, concurrency and idempotency
  └─ audit events
           │ server-only database connection
           ▼
Authoritative MySQL database
  └─ employees, projects, tasks, plus owner-approved extensions only
```

The client must never connect directly to central MySQL. MySQL remains authoritative; SQLite is a limited, device-local working copy and is never an authorization authority. The API must derive the actor and role from the authenticated server-side identity, not from client-supplied employee IDs or cached role values.

### Responsibilities

| Concern                                                  | API / MySQL                                       | Client / SQLite                                          |
| -------------------------------------------------------- | ------------------------------------------------- | -------------------------------------------------------- |
| Authentication, current account status and authorization | Authority                                         | No authority                                             |
| Shared records and accepted changes                      | Authority                                         | Minimum authorized cache only                            |
| Offline pending operations                               | Idempotent acceptance and authoritative receipt   | Durable outbox until acknowledged or explicitly resolved |
| Conflict detection and resolution                        | Validate against authoritative version and policy | Present the conflict and preserve the local proposal     |
| Audit history                                            | Server-controlled; secrets excluded               | No permanent audit authority                             |

## 2. Decisions required before implementation

Obtain explicit owner approval for each policy below. The defaults are recommendations, not decisions.

| Decision                    | Recommended default                                                                                                                                              | Trade-off / required clarification                                                                                                                                                                                                                |
| --------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Offline sign-in             | Require a live connection for sign-in initially; consider a narrowly time-limited offline unlock only after a threat review                                      | Offline unlock delays disablement and revocation. If approved, define maximum period, local proof protection, device trust and failed-attempt handling.                                                                                           |
| Cached records              | Cache only the signed-in employee's own profile and only other records expressly authorized by the approved permission matrix                                    | Less cache reduces device-loss exposure but limits offline usefulness.                                                                                                                                                                            |
| Offline changes             | Confirmed minimum requirement: allow an employee to edit permitted fields in their own profile. Keep project/task changes online until permissions are approved. | The exact profile fields, validation, caching, conflict and recovery behavior still require approval before implementation. Username/password, recovery, MFA, account controls, administration and role changes should require a live connection. |
| Conflict policy             | Detect conflicts using server-issued concurrency versions; show field-level differences and require explicit resolution for conflicting sensitive fields         | Requires version support in the authoritative schema/API. Do not use silent last-write-wins.                                                                                                                                                      |
| Revocation                  | Revalidate account, role and authorization on every online request; deny queued operations after disablement/revocation                                          | A fully offline device cannot receive immediate revocation. Limit offline access and explain that delay to users.                                                                                                                                 |
| Local protection and logout | Minimize and protect cached data; warn before clearing when unsynchronized operations exist                                                                      | Select and verify a supported encryption/protected-storage strategy before persisting sensitive data.                                                                                                                                             |
| Retention and audit         | Define retention, export, and pending-operation handling before production                                                                                       | Additional audit/sync tables or retention rules need approval and a migration/backup/rollback plan.                                                                                                                                               |

Project/task scope requires a separate approved authorization matrix: which records employees may see; who can create/edit projects and tasks; whether employees can update task progress; which progress fields; task assignment semantics; and whether `assigned_to` references an employee. Do not infer this from column names.

## 3. Authentication, authorization and revocation

- First-time authentication, password recovery/change, username change, MFA enrollment/recovery, employee creation, account enable/disable/delete, role changes and administrator operations require a live API connection.
- If offline sign-in is later approved, distinguish it from online authentication and use a bounded, device-protected offline proof. Do not rely on an expired access token as an offline password substitute.
- Never store password hashes, passwords, MFA seeds, recovery codes, raw reset tokens or server credentials in SQLite.
- Do not trust a cached role, employee ID or client-side access check. The API validates current identity, account status, role and object-level authorization on each request.
- On reconnect, invalidate access to records no longer authorized. Reject queued operations that are no longer permitted and show a clear reason without discarding the user's data.
- The current application reserves database employee ID 0 for the initial administrator. Derive that role only from the server's database result after successful authentication; never accept an employee ID or role supplied by the client as authority.
- State clearly that changes made while a device is offline cannot be revoked until that device reconnects. Limit offline capabilities accordingly.

## 4. Data cache and initial download

An online sign-in and successful MFA challenge may be followed by a server-authorized download, subject to the approved cache policy:

1. Authenticate and establish the server identity.
2. Read current account status and permissions from the server.
3. Fetch only the signed-in employee's own profile and any records expressly authorized for that user.
4. Persist permitted cache data and server version metadata transactionally.
5. Record a successful synchronization time only after the local transaction succeeds.

Never download the whole employee, project or task database to a client merely for convenience. Cache only the minimum fields needed for approved offline workflows. Do not cache credentials or secrets. Define cache expiration, logout behavior, device-loss response and treatment of pending operations before production use.

## 5. Local edits and transactional outbox

For any approved offline edit, saving the local record and its outbox operation must be one SQLite transaction. Show **Saved on this device — waiting to sync** only after that transaction commits. Do not say a change is synchronized until the server confirms acceptance.

An outbox operation should be designed to carry at least:

| Field                        | Purpose                                                                        |
| ---------------------------- | ------------------------------------------------------------------------------ |
| `operation_id`               | Random unique idempotency key generated once per logical edit                  |
| `operation_type`             | Whitelisted operation name                                                     |
| `payload`                    | Minimum changed fields, serialized with a versioned contract                   |
| `base_version`               | Server version the edit was based on; requires approved server version support |
| `created_utc`                | Client-recorded creation time, not authoritative server time                   |
| `status`                     | Pending, processing, conflict, failed or acknowledged                          |
| `retry_count` / `last_error` | Bounded retry tracking and actionable diagnostics                              |

Bind the operation to the local authenticated account, but never trust a client-supplied employee identity as authority. The server derives the actor from the authenticated request. Avoid storing redundant personal information in queued payloads; protect the local database and credentials at rest.

The server should persist each accepted operation ID and its result atomically with the associated data change and audit event. A retry with the same operation ID must return the prior result rather than apply the change twice. Keep pending, conflicting and rejected operations until they are acknowledged or the user explicitly resolves/discards them under an approved recovery policy.

## 6. Synchronization workflow and retry

Start synchronization when connectivity returns, the application opens online, the user requests Sync, or a retry becomes due.

1. Confirm connectivity and authenticate to the API.
2. Revalidate account status, session and current permissions.
3. Submit pending operations in a deterministic order using their original operation IDs and base versions.
4. Handle each server response: accepted, already accepted, conflict, rejected or transient failure.
5. Mark an operation acknowledged only after a valid server confirmation.
6. Download authorized changes and update the local cache transactionally.
7. Record the server receipt time and local successful-sync time separately.
8. Present the new pending count, sync time, conflicts and actionable errors.

A transient failure must never delete an operation. Use bounded exponential backoff with jitter (for example: initial retry, then approximately 5, 15, 30 and 60 seconds, capped at several minutes). Respect server retry guidance. Do not retry permanent validation or authorization failures forever; preserve them for user/admin attention. A manual retry path must remain available.

On application crash or restart, recover operations left in a processing state to a retryable state without generating a new operation ID.

## 7. Conflict detection and resolution

A conflict occurs when the authoritative record has changed since the queued edit's base version. The version must come from the server and be checked atomically with the update. The original schema has no version columns, so the concurrency mechanism and its required schema/API extension are a migration proposal that needs owner approval.

Do not silently overwrite server values or implement last-write-wins for profile or other sensitive fields. Present the affected field, the user's local value, the current server value and enough context to make a safe choice. Preserve both values until resolution. Only allow a user to resolve fields they are authorized to edit; otherwise require an administrator. Submit the resolution through the API and audit the authoritative outcome.

Concurrent edits from two devices follow the same rules as edits from an employee and an administrator. A server rejection or conflict must not be reported as a successful sync.

## 8. Removal, logout and failed operations

When a user logs out, removes a local account, or loses authorization:

- Follow the approved policy for clearing cached data.
- Warn if unsynchronized changes exist and state the risk of clearing them.
- Do not delete pending operations silently.
- Never let cache cleanup delete or alter central MySQL records.
- After reconnect, remove or invalidate records the server says are no longer authorized.

If an operation can no longer be accepted, retain its payload locally until it is safely resolved or explicitly discarded, subject to the approved sensitive-data retention policy. Make any export/recovery option authorization-aware and auditable.

## 9. User experience and accessibility

Expose a concise, keyboard-accessible sync status with:

- Online/offline state.
- Pending operation count.
- Last successful sync time.
- Progress and current phase when syncing.
- Actionable failure or conflict state and a retry/review action.

Use plain English and do not rely on color alone. Announce important state changes to assistive technology without repeatedly interrupting the user. Distinguish:

- **Saved on this device** — local transaction committed.
- **Synced** — server confirmed acceptance.
- **Needs attention** — conflict, authorization failure or another non-retryable issue.

Do not display success before local persistence succeeds. Avoid blocking the UI during network operations.

## 10. API contract proposals

The following routes are design suggestions, not implemented endpoints:

| Method | Route                                       | Purpose                                                   |
| ------ | ------------------------------------------- | --------------------------------------------------------- |
| `GET`  | `/api/sync/bootstrap`                       | Download the caller's authorized initial cache            |
| `GET`  | `/api/sync/changes`                         | Download authorized changes since a server cursor/version |
| `POST` | `/api/sync/operations`                      | Submit one or more idempotent queued operations           |
| `GET`  | `/api/sync/status`                          | Read sync-relevant account/session state                  |
| `POST` | `/api/sync/conflicts/{operationId}/resolve` | Submit an authorized conflict resolution                  |

Every endpoint must use HTTPS and enforce authentication, current authorization, input validation, concurrency, idempotency and audit requirements server-side. The API derives the employee ID from the authenticated principal, not the request body.

## 11. Data integrity, security and audit

### SQLite

- Commit an allowed local edit and its outbox row together.
- Use parameterized commands and transactions.
- Preserve pending operations across transient failures and restarts.
- Do not mark operations acknowledged before server confirmation.
- Protect locally cached personal information at rest; validate the selected encryption approach before production.

### MySQL/API

- Process data update, idempotency record, version check and required audit event atomically.
- Use transactions where multiple writes must succeed together.
- Server timestamps are authoritative receipt/acceptance times; client times are informational only.
- Audit sign-in/sync outcomes, accepted/rejected operations, conflicts and resolutions as approved.
- Never log passwords, tokens, MFA seeds, raw recovery codes or complete sensitive payloads.
- Restrict audit access and define retention before adding audit storage.

## 12. Verification plan

Before calling synchronization complete, test:

### Normal operation and persistence

- Online download contains only records authorized for that account.
- Approved profile change saves locally with its outbox row in one transaction.
- Reconnect uploads once, downloads authorized updates and records successful sync only after confirmation.
- Pending operations survive app termination, restart and transient connection loss.

### Retry and idempotency

- Connection drops before and after the server processes an operation.
- Retrying the same operation ID does not apply the edit twice.
- A permanent validation/authorization rejection is preserved and shown for attention.
- Failed local or server transactions leave no partial update or falsely acknowledged operation.

### Conflict and authorization

- An administrator or second device changes a record after the client's base version.
- The server detects a stale version and the client presents a resolvable conflict.
- A changed/disabled account cannot upload or download disallowed data after reconnect.
- Requests attempting to change another employee's profile, role, identity or security fields are rejected server-side.
- Project/task visibility and edit tests match the owner-approved matrix; do not assume permissions before approval.

### UX and security

- Offline, syncing, pending, conflict and failure states are announced accessibly and operable by keyboard.
- The UI distinguishes local save from server acceptance.
- No password, MFA secret, token, or sensitive payload appears in logs or SQLite cache.
- Device logout/cache cleanup warns before any pending operation could be lost.

## 13. Current implementation status

The C# `Infrastructure.OfflineStore` currently creates a minimal SQLite `outbox` table with operation ID, operation type, payload, creation time, retry count and last error, plus `cache_metadata`. `db/project_management_local_db.sql` separately contains a proposed profile/project/task cache and pending-profile-changes schema; those extra tables are not created by the current C# code and do not approve offline data policy.

The repository does **not** yet provide encrypted SQLite storage, a full authorized-record cache, offline sign-in, a synchronization coordinator, server idempotency storage, synchronization endpoints, approved concurrency/version support, conflict UI, or end-to-end synchronization tests.

The API and application must not describe synchronization as available until these pieces are implemented and validated. Complete the owner approval and migration gates before extending the current outbox foundation.

## 14. Design summary

MySQL is the source of truth. SQLite is a limited local working copy. The API is the trusted boundary. Download only authorized data, upload only approved changes, make retries idempotent, detect conflicts explicitly, preserve pending work, and never claim synchronization before server confirmation.
