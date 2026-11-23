# Architecture Decisions

## ADR 003 — Layered .NET solution and server-only MySQL access

**Status:** Adopted for the scaffold.

The repository now uses separate Domain, Contracts, Application, Infrastructure, Server.Infrastructure, Server and Desktop projects. MySQL access is confined to `Server.Infrastructure`; the desktop references the HTTP/local infrastructure only. This preserves the boundary required by the existing architecture specification and keeps provider-specific SQL testable.

## ADR 004 — .NET 10 LTS and Windows App SDK 2.7.0 baseline

**Status:** Adopted for the current environment; recheck before release.

The installed .NET SDK is 10.0.403. The WinUI project targets `net10.0-windows10.0.19041.0` with Windows App SDK 2.7.0 and pinned Windows SDK build tools. The minimum Windows build is still a deployment decision; the project target is a technical compatibility floor, not a tested release matrix.

## ADR 005 — Username/password authentication without MFA (supersedes ADR 001)

**Status:** Adopted by owner on 2026-11-23.

The owner removed the TOTP requirement. Authentication uses username/password, existing password hashing, server-side lockout/account state, and short-lived JWTs backed by revocable sessions. The API does not request or persist MFA data. Existing roles and authorization checks remain in force.

## ADR 006 — Minimal local outbox before cache approval

**Status:** Adopted.

The first local implementation creates only `outbox` and `cache_metadata`, with UUID operation IDs, durable statuses, attempt counts and errors. It does not create the proposed employee/project/task cache or store credentials/secrets. This is the smallest safe foundation consistent with the existing synchronization gate.

## Open decisions carried forward

- Approve the account-state/session migration and its backup/rollback plan.
- Approve offline sign-in duration, cache scope, local at-rest protection, conflict resolution and revocation delay.
- Approve project/task visibility/editing matrix and the meaning of `assigned_to`, `priority`, `status`, currency and day-based amounts.
- Approve deletion retention/transfer behavior and production email provider/deployment model.
