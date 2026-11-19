# Project Management

This repository is a VS Code/.NET CLI-first scaffold for the native WinUI 3 project-management application described in `docs/`. The supplied MySQL schema remains authoritative and is not modified by the development scaffold.

## Solution layout

- `src/Desktop` — WinUI 3 desktop shell and MVVM presentation.
- `src/Server` — ASP.NET Core REST API and OpenAPI boundary.
- `src/Domain` / `src/Application` / `src/Contracts` — business rules, use cases and API contracts.
- `src/Server.Infrastructure` — server-only Dapper/MySqlConnector persistence and password hashing.
- `src/Infrastructure` — desktop-local SQLite outbox and HTTP boundary.
- `tests/` — domain, application, SQLite and API health tests.

## CLI workflow

Prerequisite: Windows 10/11, .NET SDK 10.0.403 or a compatible .NET 10 SDK, and the Windows App SDK packages restored by NuGet.

```powershell
dotnet restore ProjectManagement.slnx
dotnet build ProjectManagement.slnx
dotnet test ProjectManagement.slnx
dotnet run --project src/Server/Server.csproj
dotnet run --project .\src\Desktop\Desktop.csproj
```

The API health check is available at `http://localhost:5206/health` in the development profile. OpenAPI is available at `/openapi/v1.json` when the API runs in Development. The desktop defaults to an unpackaged, self-contained Windows App SDK launch for VS Code/.NET CLI use. A MySQL connection string must be supplied through secret-managed configuration before using bootstrap or database-backed routes.

Do not run the clean-install SQL against an existing database. Review `docs/database-migrations/` and obtain approval before any schema change. See `docs/Progress.md` for current implementation and known gates.
