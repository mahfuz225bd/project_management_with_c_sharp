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

1. Review [DATABASE.md](./DATABASE.md) and [db/project_management.sql](../db/project_management.sql). The SQL is for clean-install/reference use only, not an upgrade.
2. Configure the API's MySQL connection string using an ignored local `.env` for development or a secure configuration provider. Do not put administrator credentials or profile data in `.env`.
3. Start the API using the configured development launch profile. It currently listens on `https://localhost:7051` and `http://localhost:5206`.
4. Run `dotnet restore ProjectManagement.slnx`, `dotnet build ProjectManagement.slnx`, and `dotnet test ProjectManagement.slnx`.

The login feature, API authentication, and endpoint authorization are intentionally removed at the owner's direction for temporary development. All API callers are assigned the reserved Administrator actor (employee ID 0), so all project/task/employee data and administrative operations are exposed to anyone who can reach the API. Bind it only to an isolated trusted development machine. Do not deploy or expose it to a LAN or the internet until authentication and authorization are reimplemented. Existing employee records and password hashes remain in the database; no migration deletes them.

## Production topics requiring an approved runbook

Before release, specify and test:

- API hosting/network architecture for LAN and internet access, DNS, TLS certificates and firewall rules.
- Secure secrets injection, least-privilege database credentials, key rotation and administrator bootstrap removal/rotation.
- Packaged client prerequisites, signing, installation, upgrades and uninstall behavior.
- Encrypted backup retention, access controls, integrity verification and restore drills. No backup/restore procedure is currently verified.
- Database migration ordering, compatibility, backup and rollback. Never apply clean-install SQL to an existing production database as a migration.
- Monitoring, security/audit log retention, incident response and operational ownership.
