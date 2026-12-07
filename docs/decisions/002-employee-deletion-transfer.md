# ADR 002: Employee Deletion and Record Transfer

## Status

Approved

## Context

Deleting an employee who is referenced by projects or tasks can break referential integrity or lose ownership context. The supplied schema does not define project/task status values, so the application cannot reliably distinguish active from inactive records using a guessed status.

## Decision

Do not allow direct employee deletion while dependent project/task records remain. An administrator must explicitly reassign or transfer those records to another employee before retrying deletion. Preserve the documented foreign keys and do not infer that `tasks.assigned_to` is a foreign key; that relationship needs separate approval.

## Consequences and implementation status

- The application must check dependencies on the server and handle database foreign-key rejection safely.
- This decision does not define archival/retention policy or authorize cascading deletion.
- The current scaffold does not implement a complete transfer workflow or audited deletion flow.
