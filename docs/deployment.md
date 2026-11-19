# Development Deployment and Operations

## Status

This is a development setup guide. Production hosting, packaging, security operations, backup schedules and restore procedures have not been approved or verified. Do not treat this document as a production deployment runbook.

## Prerequisites

- Windows for building/running the WinUI client.
- .NET 10 SDK.
- MySQL compatible with the reviewed schema.
- VS Code and C# tooling; Visual Studio IDE is not required.
- A trusted HTTPS development certificate for local API testing.

The WinUI project currently targets `net10.0-windows10.0.26100.0`; its project file declares a minimum target of `10.0.17763.0`. Verify Windows App SDK/runtime prerequisites and supported OS builds before publishing.

## Local development

1. Review [Database Schema.md](./Database%20Schema.md) and [db/project_management_db.sql](../db/project_management_db.sql). The SQL is for a clean install only and contains no security extensions.
2. Create a least-privilege development database/user. Do not use the MySQL root account for the API.
3. Configure the API's MySQL connection string, JWT issuer/audience/key and one-time bootstrap secret using ignored local `.env` for development or a secure configuration provider. Do not put administrator credentials or profile data in `.env`.
4. Create the initial administrator through `POST /api/auth/bootstrap` over HTTPS. Supply the profile, username, and password in the request body; the API hashes the password and creates the reserved database row with `employee_id = 0`. Bootstrap succeeds only when the employees table is empty. The account ID convention does not add a role column to the schema and is not a substitute for complete production identity controls.
5. Start the API using the configured development launch profile. The desktop currently expects `https://localhost:7247`; confirm the launch URL before running.
6. Run `dotnet restore ProjectManagement.slnx`, `dotnet build ProjectManagement.slnx`, and `dotnet test ProjectManagement.slnx`.

The current code is a scaffold; a successful build does not mean login, role persistence, MFA enrollment, all management workflows, offline synchronization, packaging or production deployment are complete.

## Production topics requiring an approved runbook

Before release, specify and test:

- API hosting/network architecture for LAN and internet access, DNS, TLS certificates and firewall rules.
- Secure secrets injection, least-privilege database credentials, key rotation and administrator bootstrap removal/rotation.
- Packaged client prerequisites, signing, installation, upgrades and uninstall behavior.
- Encrypted backup retention, access controls, integrity verification and restore drills. No backup/restore procedure is currently verified.
- Database migration ordering, compatibility, backup and rollback. Never apply clean-install SQL to an existing production database as a migration.
- Monitoring, security/audit log retention, incident response and operational ownership.
