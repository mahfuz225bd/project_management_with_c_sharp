# Project requirements and implementation status

This summarizes scoped requirements; it is not a claim of complete acceptance.

## Management sections

- Employees: directory CRUD, update/reactivate, safe deactivate; credential management is deferred.
- Projects: search, create/read/update/archive/restore/permanent-delete guard, database-managed category/currency/status/priority selectors, manager, dates, budget, location, weighted progress.
- Tasks: assigned-task summaries with Details/Edit, create/read/update/status/archive/restore/delete, creator distinct from assignee, project currency inheritance, dates/cost/effort validation, completion derived from status.
- Settings: categories, shared statuses and completion mappings, currencies, stable priorities.
- Home/dashboard and Sync Status are operational views, not CRUD entities.

## Rules

- MySQL is authoritative. SQLite stores local cache/outbox records; queued edits are not synchronized until server acknowledgement.
- Project progress is an effort-weighted average of eligible non-archived tasks; zero/NULL effort does not contribute.
- Archive preserves records. Permanent deletion is separate and must respect dependencies/FKs.
- Exactly two domain roles are modeled, but authentication/authorization is currently postponed/disabled. Keep the development API isolated and trusted.
- Inactive employees/categories/statuses/priorities remain available for historical reads but cannot be selected for new assignments.

See [Progress.md](Progress.md) for dated verification and blockers. Unit/API-host tests do not prove MySQL persistence or interactive WinUI behavior.
