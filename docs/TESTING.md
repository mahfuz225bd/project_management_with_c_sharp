# Build and test

```powershell
dotnet restore ProjectManagement.slnx
dotnet build ProjectManagement.slnx
dotnet test ProjectManagement.slnx
git diff --check
```

Tests cover domain rules, application services, SQLite/local HTTP behavior, and API-host integration. API-host tests avoid production MySQL; fakes/stubs do not verify MySQL writes.

For live CRUD, configure an isolated disposable MySQL schema and confirm the target before mutation. Test create/read/update/archive/restore/delete guard and inspect persistence after each action. Never use production or an unidentified database for destructive tests. Desktop checks require launching WinUI and exercising forms, lookup selection, task Details/Edit, archive toggles, employee true/false activity, keyboard access, and narrow/high-DPI layouts.

Record results in [Progress.md](Progress.md), distinguishing compile/test/API/read-only checks from DB mutations and interactive UI verification.
