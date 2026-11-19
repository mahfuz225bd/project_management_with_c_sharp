# ADR 001: Mandatory TOTP MFA for All Users

## Status
Approved

## Context
The application requires a consistent strong sign-in policy for both approved account roles. The supplied central schema has no MFA storage, enrollment, recovery-code or verification state.

## Decision
Require time-based one-time password (TOTP) MFA for all accounts with either approved role: `Administrator` and `Employee`.

## Consequences and implementation status

- Enrollment and recovery flows must be designed before an account is treated as production-ready. Never store or log plaintext MFA seeds or recovery codes.
- Persisting encrypted MFA secrets, enrollment state and hashed, single-use recovery codes requires a separately approved schema migration.
- Bootstrap must establish MFA safely; do not silently create an account that bypasses the policy.
- This policy is approved, but the current application scaffold does not implement full MFA enrollment or recovery and is not production-ready.
