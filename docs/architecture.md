# Architecture

## Target architecture

```text
WinUI 3 desktop client
  ├─ MVVM presentation and accessibility
  ├─ application/contracts
  ├─ HTTPS API client
  └─ SQLite local outbox/cache (after policy and protection approval)
           │ HTTPS
           ▼
ASP.NET Core API
  ├─ authentication and MFA
  ├─ role and object authorization
  ├─ validation and use cases
  └─ audit and synchronization boundaries
           │ server-side connection only
           ▼
MySQL authoritative database
```

The desktop application never connects directly to central MySQL. The API derives identity and permissions from authenticated server-side state and validates every requested object. SQLite is not an authorization source and must contain only approved, minimized local data.

## Repository components

| Project                     | Responsibility                              |
| --------------------------- | ------------------------------------------- |
| `src/Desktop`               | WinUI 3 client and MVVM views               |
| `src/Application`           | Application/use-case layer                  |
| `src/Domain`                | Domain models and rules                     |
| `src/Contracts`             | API request/response contracts              |
| `src/Infrastructure`        | HTTP API client and local SQLite foundation |
| `src/Server`                | ASP.NET Core API composition and endpoints  |
| `src/Server.Infrastructure` | MySQL persistence                           |
| `tests/*`                   | Unit and integration test projects          |

Current MySQL persistence uses Dapper with MySqlConnector; the server does not use EF Core. The initial implementation pins these dependencies and keeps connection creation/repositories in `src/Server.Infrastructure`. No database migration runner is enabled. The desktop currently contains the WinUI shell and references local/HTTP infrastructure; it does not receive central connection settings.

## Current implementation versus target

The current client has an accessible shell with dashboard, profile, project, task, sync and settings navigation states. The API has health, bootstrap and a credential-first/MFA-gated sign-in boundary; it does not issue a session before the approved TOTP design exists. The initial administrator role is derived from the reserved database employee ID 0; account status and MFA metadata are not represented in the original central schema and require approved migrations for persistent production use. Local persistence creates only an `outbox` and `cache_metadata`; it does not claim full offline cache or synchronization.

Do not claim the target architecture is implemented until its security, accessibility, data-integrity and end-to-end acceptance tests pass. See [requirements.md](./requirements.md), [Database Schema.md](./Database%20Schema.md), and [synchronization.md](./synchronization.md).

## Constraints

- Nullable reference types, async I/O and cancellation for network/database operations.
- Keep UI, domain/application, API contracts and infrastructure separated.
- Use parameterized SQL and explicit transactions for multi-write operations.
- Never add schema elements or run migrations without an approved migration/backup/rollback plan.
- Support VS Code and the .NET CLI; no Visual Studio IDE workflow is required.
