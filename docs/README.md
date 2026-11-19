# Documentation index

Start with [Master Prompt.md](./Master%20Prompt.md) for product constraints and approval gates.

## Product and architecture

- [requirements.md](./requirements.md) — confirmed requirements, approved decisions, open items and implementation status.
- [architecture.md](./architecture.md) — target boundaries and current scaffold status.
- [Database Schema.md](./Database%20Schema.md) — central MySQL baseline.
- [Database Schema - Local Database.md](./Database%20Schema%20-%20Local%20Database.md) — proposed/local SQLite structure and implementation gaps.
- [synchronization.md](./synchronization.md) — offline policy proposal, sync design and approvals required.

## Quality and operations

- [security.md](./security.md) — security baseline and implementation gaps.
- [accessibility.md](./accessibility.md) — accessibility requirements and verification checklist.
- [deployment.md](./deployment.md) — development deployment notes and production runbook gaps.
- [database-migrations/migration-notes.md](./database-migrations/migration-notes.md) — migration approval gates and history status.
- [database-migrations/authentication-migration-proposal.md](./database-migrations/authentication-migration-proposal.md) — unapproved authentication schema proposal and DDL draft.
- [decisions/](./decisions/) — accepted decisions and their scope.

The SQL scripts in `../db/` are not migrations. Do not apply database/schema changes until the owner has approved the migration and backup/rollback plan.
