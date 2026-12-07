# ADR 001: TOTP MFA Policy (Superseded)

## Status

Superseded by the owner on 2026-11-23. TOTP MFA is not part of the current application.

## Context

An earlier decision required TOTP for the two application roles. The owner has since withdrawn that requirement.

## Superseding decision

Use the existing username/password flow with secure password hashing, account lockout, role/object authorization, and revocable server sessions. Do not enroll, request, persist, or verify TOTP codes.

## Consequences

- The superseding decision does not authorize weakening password hashing, lockout, session revocation, or API authorization.
- The authentication migration must not create MFA columns, secrets, or recovery-code tables.
