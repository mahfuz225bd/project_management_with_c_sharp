# Project Management

This repository is a VS Code/.NET CLI-first scaffold for the native WinUI 3 project-management application described in `docs/`. The supplied MySQL schema remains authoritative and is not modified by the development scaffold.

## Solution layout

- `src/Desktop` — WinUI 3 desktop shell and MVVM presentation.
- `src/Server` — ASP.NET Core REST API and OpenAPI boundary.
- `src/Domain` / `src/Application` / `src/Contracts` — business rules, use cases and API contracts.
- `src/Server.Infrastructure` — server-only Dapper/MySqlConnector persistence.
- `src/Infrastructure` — desktop-local SQLite outbox and HTTP boundary.
- `tests/` — domain, application, SQLite and API health tests.

## CLI workflow

Prerequisite: Windows 10/11, .NET SDK 10.0.403 or a compatible .NET 10 SDK, and the Windows App SDK packages restored by NuGet.

```powershell
dotnet restore ProjectManagement.slnx
dotnet build ProjectManagement.slnx
dotnet test ProjectManagement.slnx
dotnet run --project src/Server/Server.csproj
```

```powershell
dotnet run --project src/Desktop/Desktop.csproj
```

Live Preview:

```powershell
dotnet restore ProjectManagement.slnx
dotnet build ProjectManagement.slnx
dotnet test ProjectManagement.slnx
dotnet watch --project src/Server/Server.csproj
```

```powershell
dotnet run --project src/Desktop/Desktop.csproj
```

The API health check is available at `http://localhost:5206/health` in the development profile. OpenAPI is available at `/openapi/v1.json` when the API runs in Development. The desktop defaults to an unpackaged, self-contained Windows App SDK launch for VS Code/.NET CLI use. The login feature, API authentication, and endpoint authorization are currently removed for temporary development. **Every caller has Administrator-level access to employee, project, task, audit, and synchronization APIs. Do not expose the API beyond an isolated trusted development machine.** Employee records and stored password hashes remain in MySQL; no data was deleted.

For local Development, do not put database credentials in `appsettings*.json`. The API already has a .NET User Secrets identity. From the repository root, configure the connection string once (replace the placeholder with the XAMPP MySQL account's actual settings; this value is stored outside the repository):

```powershell
dotnet user-secrets set --project src/Server/Server.csproj "MySql:ConnectionString" "Server=127.0.0.1;Port=3306;Database=project_management;User ID=root;Password=<your-local-password>;"
```

Verify that the key exists without displaying its value:

```powershell
dotnet user-secrets list --project src/Server/Server.csproj | ForEach-Object { ($_ -split '=', 2)[0].Trim() }
```

Start only one API instance. If port 7051 is occupied, inspect the owning process or reuse the existing API rather than starting a duplicate.

For the combined API + desktop launcher, start XAMPP MySQL and set the User Secret above, then run:

```powershell
.\scripts\Start-Development.ps1
```

It reuses a ready API, refuses to choose a random port when the configured port is occupied, and only starts Desktop after `/health/ready` succeeds. `PROJECT_MANAGEMENT_API_URL` overrides the address consistently for both processes.

To run the applications in separate terminals:

1. Start MySQL in XAMPP. In Terminal 1, run `dotnet run --project src/Server/Server.csproj --launch-profile https`.
2. Confirm `https://localhost:7051/health/ready` returns `status: ready` and `database: available`.
3. In Terminal 2, run `dotnet run --project src/Desktop/Desktop.csproj`. The desktop opens directly to the workspace and uses the same HTTPS base address by default; set `PROJECT_MANAGEMENT_API_URL` in the desktop process only when the API is deliberately using another address.

If HTTPS development certificates are not trusted on the machine, run `dotnet dev-certs https --trust` once and restart the API and desktop.

Login and authorization must be implemented before this application is used with real data outside a trusted isolated development environment.

Do not run the clean-install SQL against an existing database. Review `docs/database-migrations/` and obtain approval before any schema change. See `docs/Progress.md` for current implementation and known gates.
