# Documentation index

Start with [AI_CONTEXT.md](./AI_CONTEXT.md), then use [PROJECT_REQUIREMENTS.md](./PROJECT_REQUIREMENTS.md), [architecture-overview.md](./architecture-overview.md), [DATABASE.md](./DATABASE.md), [DEVELOPMENT.md](./DEVELOPMENT.md), and [TESTING.md](./TESTING.md) as the canonical concise project guide. The legacy detailed requirements and decision records below remain historical supporting material where they do not conflict with the current implementation status.

The initial product/approval-gate prompt is retained at [Master Prompt.md](./Master%20Prompt.md); it is not an assertion that every proposed feature is implemented.

## Product and architecture

- [requirements.md](./requirements.md) — confirmed requirements, approved decisions, open items and implementation status.
- [architecture-overview.md](./architecture-overview.md) — current boundaries and implementation status.
- [architecture.md](./architecture.md) — historical target architecture and original scaffold assumptions.
- [DATABASE.md](./DATABASE.md) — current MySQL schema, SQLite runtime schema, and SQL script guidance.
- [Database Schema.md](./Database%20Schema.md) and [Database Schema - Local Database.md](./Database%20Schema%20-%20Local%20Database.md) — legacy schema notes, retained for historical details.
- [synchronization.md](./synchronization.md) — offline policy proposal, sync design and approvals required.

## Quality and operations

- [security.md](./security.md) — security baseline and implementation gaps.
- [accessibility.md](./accessibility.md) — accessibility requirements and verification checklist.
- [deployment.md](./deployment.md) — development deployment notes and production runbook gaps.
- [database-migrations/migration-notes.md](./database-migrations/migration-notes.md) — migration approval gates and history status.
- [database-migrations/authentication-migration-proposal.md](./database-migrations/authentication-migration-proposal.md) — unapproved authentication schema proposal and DDL draft.
- [decisions/](./decisions/) — accepted decisions and their scope.

The SQL scripts in `../db/` are not migrations. Do not apply database/schema changes until the owner has approved the migration and backup/rollback plan.
