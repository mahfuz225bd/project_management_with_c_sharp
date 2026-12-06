# Architecture

```text
WinUI 3 Desktop (MVVM) → HTTP API client → ASP.NET Core minimal API
  → Application services/validation → Domain rules
  → Server.Infrastructure (Dapper/MySqlConnector) → MySQL

Desktop local Infrastructure → SQLite cache/outbox → API sync endpoints
```

- `Contracts` carries shared API request/response shapes.
- `Desktop` owns views, ViewModels, navigation, and HTTP client composition; no central DB credentials/provider.
- `Server` composes endpoints, request actor, exception handling, and database health check.
- `Application` owns use cases, validation, and repository interfaces; `Domain` owns entities and rules.
- `Server.Infrastructure` owns central MySQL repositories; `Infrastructure` owns desktop HTTP, SQLite, and sync coordination.

The application currently runs as a trusted-development scaffold with API authorization/login disabled. Do not expose it to untrusted networks. Authentication is deferred by owner instruction.
