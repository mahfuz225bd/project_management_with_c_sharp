# Development setup

Prerequisites: Windows 10/11, .NET 10 SDK, Git, XAMPP MySQL/MariaDB, and NuGet restore. Visual Studio IDE is not required.

1. Start XAMPP MySQL and provision the intended local schema separately. Clean-install SQL is not an upgrade.
2. Configure Server User Secrets (`MySql:ConnectionString`); never commit credentials:

```powershell
dotnet user-secrets set --project src/Server/Server.csproj "MySql:ConnectionString" "Server=127.0.0.1;Port=3306;Database=project_management;User ID=root;Password=<local-password>;"
```

3. Start API: `dotnet run --project src/Server/Server.csproj --launch-profile https` (HTTPS 7051, HTTP 5206).
4. Confirm `https://localhost:7051/health/ready` reports database available.
5. Start Desktop: `dotnet run --project src/Desktop/Desktop.csproj`.

Desktop defaults to `https://localhost:7051/`; `PROJECT_MANAGEMENT_API_URL` overrides it when intentionally matching another API address. `scripts/Start-Development.ps1` is the combined workflow. Authentication is deferred; keep this scaffold isolated and trusted.
