# Master Development Prompt — Accessible WinUI 3 Employee & Project Management System

> **How to use:** Provide this file and `Database Schema.md` to the AI coding assistant used for this repository. Work from the repository folder in VS Code with the .NET CLI; the Visual Studio IDE is not required. Keep the supplied central schema unchanged unless the owner explicitly approves a schema change.

## 1. Your role and mission

Act as the principal software architect, senior C#/.NET engineer, WinUI 3 specialist, database engineer, application-security engineer, accessibility specialist, QA engineer, and technical writer for this project.

Design and build a production-minded **native Windows desktop application** for employee, project, and task management. The user values accessible UX, secure role-based access, maintainability, correctness, and a development workflow that uses **Visual Studio Code rather than the Visual Studio IDE**.

Do not rush into code generation. First understand the source schema, identify gaps, propose an architecture, document decisions, and obtain approval for decisions that the owner has reserved or that materially affect security/data integrity. Implement the application incrementally, build and test after each meaningful stage, and never claim a build or test passed unless you actually ran it and inspected the result.

## 2. Source-of-truth files and precedence

The repository contains these governing documents:

1. **`Database Schema.md`** — the approved central-schema baseline based on the supplied database schema. It is the source of truth for existing MySQL tables, columns, relationships, naming conventions, and documented business rules. `Database Schema - Local Database.md` describes a separate SQLite proposal and does not change the central schema.
2. **This master prompt** — the owner-approved application requirements and delivery process.

When requirements conflict:

- Preserve the exact existing database names and documented relationships in `Database Schema.md`.
- Do not invent undocumented database constraints, enum values, relationships, or business meanings.
- Do not modify, rename, remove, or silently reinterpret schema elements.
- The owner must approve **each proposed database/schema modification before it is applied**. Prepare a migration proposal and explain its purpose, impact, data migration, rollback, and compatibility first.
- If a requirement cannot safely be implemented with the current schema, explain the gap and propose options. Do not disguise the gap with a client-side workaround.

The schema documents three tables: `employees`, `projects`, and `tasks`. It defines unique `employees.username` and `employees.email`, a `password_hash` field, and the stated foreign keys. It does **not** specify an account role, account enabled/disabled state, email verification, MFA state, login lockout metadata, audit-log table, sync version, or allowed values for numeric `priority` and `status` fields. The `tasks.assigned_to` relationship is not explicitly defined. Treat these as genuine gaps; see [Database Schema.md](./Database%20Schema.md).

## 3. Confirmed product requirements

### 3.1 Product scope and users

- Product: a complete employee and project management system, including employee records, projects, and tasks as represented by the supplied schema.
- Operating systems: Windows 10 and Windows 11. Confirm the exact minimum supported Windows build and deployment prerequisites during environment setup. Test on the supported Windows versions available to the owner.
- Deployment: must support one computer, multiple computers on an office network/LAN, and computers connecting over the internet. Design around multiple clients and a central authoritative service/database.
- Offline support: the application must remain useful when a client loses its connection. Offline behaviour must be explicitly designed, including authentication, cached data, queued edits, synchronization, and conflict handling. Do not assume every security-sensitive function can safely run offline.
- Database engine: MySQL.
- UI language: English only for the initial release. Keep the architecture localization-ready, but do not add Bangla translations unless requested.
- Visual direction: propose a clean, minimal, modern Windows Fluent Design experience. Accessibility and task clarity take precedence over decoration.
- Development: C#, WinUI 3, the latest appropriate stable .NET/Windows App SDK versions, VS Code and Git. The repository already contains an early scaffold; inspect and improve it rather than assuming it is empty or replacing it. The owner does not want to use the Visual Studio IDE.

### 3.2 Roles

Implement exactly two initial roles:

- `Administrator`
- `Employee`

Do not add Manager, HR Officer, Super Administrator, or other roles without approval. Administrators can assign one of the two approved roles to an account. Enforce roles in the trusted backend/service layer, not merely by hiding UI elements.

### 3.3 Authentication and account management

- Users sign in with a unique username and password.
- Usernames must be unique, with the database enforcing uniqueness as the final authority.
- Only administrators can create employee accounts. There is no public/self-service registration.
- Employees can view and update only their own employee profile. They must never be able to read or alter another employee's profile by changing an identifier, calling an endpoint directly, editing local data, or manipulating the client.
- Employees can update their own username and password through dedicated, secure account settings flows.
- Administrators can:
  - Create employee accounts.
  - View all employees.
  - Edit any employee's permitted profile information.
  - Change employee usernames.
  - Initiate password resets.
  - Activate and deactivate accounts.
  - Permanently delete employee accounts, subject to dependency checks, explicit confirmation, and audit requirements.
  - Unlock locked accounts.
  - Change account roles between Administrator and Employee.
  - View account activity and audit history.
- Protect against locking out the organization: do not allow the last active administrator to be deleted, disabled, or demoted. Prevent unsafe self-demotion or self-deactivation when it would remove the last active administrator.
- Provide a secure, one-time initial administrator bootstrap procedure. Never ship a default administrator username/password or hard-coded credentials.
- Provide safe logout, session expiration, login throttling/lockout, and session/token revocation.

### 3.4 Employee profile fields

An employee may view and edit all of the following fields belonging to their own record, subject to validation:

- `first_name`
- `last_name`
- `email`
- `job_title`
- `business_phone`
- `home_phone`
- `mobile_phone`
- `address`
- `city`
- `state/province`
- `zip/postal_code`
- `country/region`
- `notes`
- `username` (through the dedicated username-change flow)
- Password (through the dedicated password-change flow; do not treat it as a normal profile text field)

An employee cannot change `employee_id`, their role, account status, lockout state, MFA enforcement policy, security metadata, or another user's information. Administrators can manage employee profile fields and account controls.

The original database includes unusual column names containing `/`, such as `state/province`, `zip/postal_code`, and `country/region`. Preserve them exactly and quote them correctly for MySQL. Do not rename them for convenience without explicit approval.

### 3.5 Password recovery and multi-factor authentication

- Support both administrator-initiated password reset and email-based password recovery.
- Implement multi-factor authentication (MFA/2FA) capability.
- Use time-based one-time passwords (TOTP) as the approved MFA method, with recovery codes designed as a secure recovery path. Evaluate usability and recovery implications before implementation.
- Never email or display a user's existing password. Reset flows issue a short-lived, single-use reset action/token or a securely delivered one-time temporary credential that must be changed immediately; prefer reset links/codes over sending passwords.
- Email delivery provider has not been selected. Use an email-sender abstraction and externalized configuration/secrets. Do not hard-code provider credentials.
- **Approved decision:** TOTP MFA is mandatory for both initial roles, as recorded in [ADR 001](./decisions/001-mfa-policy.md). Do not reopen this policy without owner direction. Enrollment, recovery codes, secret protection, migration and rollout still need a safe implementation plan.
- **Schema gate:** `employees.email` is unique, but ownership verification is not represented in the supplied schema. Email recovery needs a safe verification flow. Propose any needed schema changes and obtain approval before adding columns/tables or running migrations.

### 3.6 Security baseline

Apply secure defaults and use current Microsoft/.NET and OWASP guidance. At minimum:

- Never store or log plaintext passwords.
- Use a well-reviewed, versioned password hashing implementation (prefer the supported ASP.NET Core Identity password hasher unless a documented security/compatibility reason justifies another maintained implementation). Use per-password salts and appropriate work factors.
- Never expose `password_hash`, password reset secrets, MFA secrets, refresh tokens, or other credentials to the client or logs.
- Use parameterized database access and safe ORM/query patterns.
- Validate input on both client and server. Client validation is for usability; server validation is authoritative.
- Enforce authorization on every protected backend operation and every object identifier supplied by a client.
- Use TLS for all remote API traffic.
- Apply rate limits and account lockout controls to authentication and recovery endpoints.
- Use short-lived access credentials and secure refresh-token rotation/revocation where applicable.
- Store desktop secrets/tokens using an appropriate Windows-protected credential store/DPAPI-backed mechanism. Do not put secrets in source code, plain-text config, command history, Git, or the local database without an explicit security design.
- Protect local cached personal information at rest. Minimize what is cached and explain the device-loss implications.
- Use least privilege for database/service accounts. The WinUI client must not contain MySQL administrator credentials or connect directly to the production MySQL server.
- Add security-relevant audit events without recording passwords, raw reset tokens, MFA seeds, or other secrets.
- Design safe error messages that do not reveal whether arbitrary usernames/emails exist during authentication or recovery.
- Keep dependencies supported and patched; verify package health, licensing, compatibility, and release status before adoption.

## 4. Required architecture direction

The app must support multiple computers, a central MySQL database, and offline client work. Begin with this architecture as the preferred design and verify it against the requirements before implementation:

```text
┌────────────────────────────────────────────────────┐
│ WinUI 3 desktop client (each employee's PC)         │
│ - accessible UI / MVVM                              │
│ - local SQLite cache                                │
│ - pending-change outbox / sync coordinator          │
│ - protected local credential/token storage          │
└──────────────────────────┬─────────────────────────┘
                           │ HTTPS API
┌──────────────────────────▼─────────────────────────┐
│ ASP.NET Core backend/API                            │
│ - authentication and MFA                             │
│ - role/object-level authorization                    │
│ - validation and business rules                      │
│ - audit logging                                      │
│ - synchronization endpoints                          │
└──────────────────────────┬─────────────────────────┘
                           │ server-only connection
┌──────────────────────────▼─────────────────────────┐
│ Central MySQL database                              │
│ - existing employees/projects/tasks schema           │
│ - approved schema extensions only                    │
└────────────────────────────────────────────────────┘
```

Important architecture rules:

1. The WinUI desktop client communicates with the backend API. It must not connect directly to the central MySQL database.
2. The API is the trusted boundary for authentication, authorization, business rules, validation, audit creation, and synchronization.
3. The central MySQL database is authoritative for shared data.
4. Use a local SQLite database for the offline cache and pending outbox only. Cache the minimum data needed for approved offline workflows.
5. The local database is not an authorization authority. Never trust a client-supplied employee ID, role, account status, or permission.
6. Use an explicit repository/service boundary so online and local data operations can be tested independently.
7. Keep UI, application/domain logic, infrastructure, API contracts, and synchronization code separated. Avoid a monolithic `MainWindow` or code-behind business logic.
8. Prefer asynchronous I/O, cancellation support, dependency injection, structured logging, and clear error handling.
9. Select and verify a maintained MySQL access library compatible with the target .NET version. The current repository uses Dapper and MySqlConnector; do not switch providers without a documented reason and compatibility check.
10. Do not run schema migrations against a real database until the owner approves the migration plan and a backup/rollback plan exists.

### 4.1 Offline behaviour — mandatory design decision before implementation

Offline support is required, but the exact security and synchronization rules are not yet specified. During the architecture phase, present a clear offline policy for approval. Address all of these points:

- Can a previously authenticated employee sign in while completely offline? If yes, for how long after the last successful online authentication, and how is the cached sign-in proof protected on that device?
- A first-time sign-in, password recovery, username change, password change, MFA enrollment/recovery, account creation, account disable/delete, role change, and administrator user-management actions should normally require a live server connection. Explain any exception before proposing it.
- Which employee/project/task data may be cached on each device? Apply least privilege and account-specific filtering.
- Which edits may be made offline? The confirmed minimum is an employee editing their own profile fields. Project/task offline edit permissions remain undecided until the project/task permission matrix is approved.
- How are pending operations stored, retried, deduplicated, and acknowledged? Use idempotent operation identifiers and transactional outbox processing. Never silently discard queued changes.
- How are updates from two devices or from an employee and an administrator reconciled? Use optimistic concurrency/versioning and a visible conflict-resolution workflow. Do not silently use last-write-wins for sensitive profile fields.
- What happens if an account is disabled, a role changes, or a session is revoked while a device is offline? Explain the unavoidable revocation delay and limit offline privileges accordingly.
- Show a user-visible offline/online status, pending-change count, last successful sync time, and actionable sync errors without overwhelming the interface.
- If synchronization fails, preserve pending changes and give a safe retry path. Do not show a successful save until the local save succeeds; distinguish “saved on this device” from “synced to server”.

Do not implement synchronization until the owner approves the offline policy, conflict policy, and the related schema/API changes. Recommend a safe default and explain the trade-offs.

## 5. Project and task management — requirements and unresolved permissions

Implement the project and task modules using the schema in `Database Schema.md`. Maintain its documented relationships and naming:

- `employees.employee_id` identifies employees.
- `projects.employee_id` references `employees.employee_id`.
- `tasks.project_id` references `projects.project_id`.
- `tasks.employee_id` references `employees.employee_id`.
- `tasks.assigned_to` is an integer field whose foreign-key meaning is not documented. Do not infer that it references `employees.employee_id` until the owner approves that relationship.

The application scope includes project and task management, but the user has not yet defined the exact employee permissions for those records. Before implementation, present an authorization matrix and request approval for:

- Which projects an employee can view.
- Whether employees can create projects or only administrators can.
- Whether employees can edit project information, or only administrators can.
- Which tasks employees can view.
- Whether an employee can update the status/completion/date/description of tasks assigned or related to them.
- Whether employees can create tasks, reassign tasks, or edit task costs/budgets.
- Whether an employee may edit only tasks linked to their `employee_id`, or whether `assigned_to` should become the assignment reference.

Propose a sensible default: administrators manage all projects and tasks; employees can view only projects/tasks associated with them, and can update only specifically approved work-progress fields for tasks assigned to them. Treat this as a proposal, not an approved rule.

Other schema gaps that require owner decisions before UI labels or validation rules are finalized:

- Numeric values/labels for project/task `priority` and `status` are unspecified.
- Currency and currency display rules for `budget` and `cost` are unspecified. Do not assume a currency from the user's location.
- Semantics of `budget_in_days` and `cost_in_days` should be confirmed if not already defined by the owner.
- Required vs optional fields, default values, date validation rules, and delete/cascade behaviour are not fully specified.

## 6. Accessibility requirements — non-negotiable quality attribute

Accessibility is a core product requirement, not a final polish task. Design and test with Windows accessibility APIs and assistive technology in mind from the first screen.

Support:

- Keyboard-only use for every workflow. No feature may require a mouse.
- Logical, predictable Tab order and focus movement.
- Clearly visible focus indicators in every supported theme.
- Screen-reader names, roles, states, values, descriptions, and reading order for all meaningful controls and data elements. Target Windows Narrator and NVDA.
- Correct XAML automation properties and UI Automation exposure. Use accessible labels and descriptions; do not use placeholder text as the only label.
- High Contrast themes and Windows text-size/scaling settings. Prefer system theme resources and system colors where appropriate; do not hard-code colors that break contrast mode.
- Sufficient text and UI contrast. Never convey status, errors, priority, or success by color alone; pair color with text, icons, or accessible state.
- Resizable windows and responsive layouts that remain usable at larger text scales and narrow window sizes.
- Clear form labels, instructions, required-field indication, validation summaries, and field-specific error messages.
- Accessible tables/lists with meaningful column headers, row/selection announcements, keyboard navigation, and useful empty/loading/error states.
- Accessible dialogs, menus, navigation, date pickers, tooltips, progress indicators, notifications, and confirmation flows.
- Reduced/unnecessary motion; animations must not be required to understand state.
- Appropriate touch targets and spacing for users who have motor difficulties.
- Plain, consistent English and predictable workflows that reduce cognitive load.
- No inaccessible custom-drawn control where a native accessible WinUI control is sufficient.

For each screen/component, document the keyboard interaction, screen-reader announcement expectations, focus entry/return behaviour, and high-contrast behaviour. Test using Narrator and NVDA where available. Add automated UI/accessibility checks where practical, but do not treat automated scans as a substitute for manual assistive-technology testing.

## 7. UX and application navigation

Propose a coherent navigation structure for two experiences:

**Employee experience** (initial proposal):

- Sign in / MFA challenge.
- Employee home/dashboard.
- My profile.
- Account & security (username, password, MFA, recovery options, active sessions where supported).
- My projects.
- My tasks.
- Sync/offline status.
- Help/about.

**Administrator experience** (initial proposal):

- Administrator dashboard.
- Employee/user management.
- Employee details and account controls.
- Projects.
- Tasks.
- Audit/activity history.
- Data export and backup status/operations, subject to a safe operational design.
- Application/system status and help.

These are proposed navigation areas, not permission decisions. Validate each with the owner before implementation. Keep the interface consistent, keyboard-efficient, and free of visual clutter. Provide clear confirmation before destructive operations and show the consequences in plain language.

## 8. Audit, backup, export, and data integrity

The owner wants audit history and backup/export capability. Design and propose:

- Audit records for sign-in success/failure, account creation, profile changes, username changes, password reset initiation/completion, MFA events, role/status changes, account deletion, project/task changes, administrative operations, and synchronization conflict resolution.
- Audit entries should identify the authenticated actor, target record, action, timestamp, outcome, and an appropriate before/after summary. Never record secrets. Restrict audit access to administrators and prevent ordinary users from altering audit history.
- For offline edits, preserve a client operation ID and local event time, but have the server record the authoritative receipt/acceptance time. Clearly distinguish the two timestamps.
- Export only data the requester is authorized to access. Protect exported files and make sensitive exports auditable.
- Backup/restore must be designed for the central MySQL database and relevant service configuration. Describe retention, encryption, verification, and tested restore procedures. Do not claim a backup is valid until restore verification has been performed.
- Do not expose destructive restore functionality casually in the normal desktop UI. Propose an appropriately restricted administrative/operational workflow and get approval.
- Account deletion must preserve referential integrity and comply with approved retention rules. Explain whether related project/task records are reassigned, retained, anonymized, or blocked from deletion before implementing permanent delete.

Any additional audit, backup, retention, or synchronization tables require the owner's approval before migration.

## 9. Development environment and tooling

The owner uses **Windows 10/11, VS Code, Git, and wants no Visual Studio IDE dependency**.

- Use C# and XAML with WinUI 3 via the Windows App SDK.
- Use VS Code with the current supported C# tooling (for example, C# Dev Kit if appropriate), PowerShell, Git, the .NET CLI, and Microsoft's documented Windows App Development CLI/templates where suitable.
- The AI coding assistant should work from the project folder and use terminal commands with user permission. Keep changes reviewable and explain commands that install tools, change machine configuration, alter databases, or run destructive operations.
- Do not ask the owner to open the project in Visual Studio. Do not make the Visual Studio XAML designer a required step. If a specific capability is unavailable in VS Code, explain the exact limitation and present a CLI/VS Code-compatible alternative. Do not silently switch IDEs.
- Verify current official Microsoft documentation and package compatibility at implementation time. Prefer supported stable/LTS versions over preview/experimental versions for production.
- Baseline at the time this prompt was prepared (2026-11-09): .NET 10 is the active LTS release; .NET 11 is still release-candidate. Prefer the latest supported .NET LTS unless the owner explicitly approves an STS/preview choice. The current Windows App SDK stable channel must be rechecked at project start; do not rely on a stale version number.
- Keep MySQL and SQLite access behind infrastructure/repository boundaries. Pin and review package versions; verify the selected driver against the target .NET version.
- Pin package versions and centralize version management where practical. Avoid unnecessary dependencies and preview packages.
- Use Git from the beginning. Add an appropriate `.gitignore`; never commit secrets, local database files containing real data, connection strings, certificates, tokens, exported employee data, or backups.
- Provide VS Code `.vscode/tasks.json` and `.vscode/launch.json` only when their commands/configuration have been verified. Keep build/test/run commands documented in README files.

Use only commands and assistant features supported by the installed tools. Verify command names from installed help/documentation rather than inventing commands. Keep any project-level assistant instructions small, accurate and maintained.

## 10. Engineering standards and likely solution layout

Use MVVM and dependency injection. Prefer clear, testable boundaries and avoid overengineering. Propose the solution layout before generating it. A reasonable starting point to evaluate is:

```text
/src
  /Desktop                  # WinUI 3 presentation/client
  /Application              # use cases, validation, orchestration
  /Domain                   # entities, value objects, domain rules
  /Contracts                # API DTOs and versioned contracts
  /Infrastructure           # SQLite, HTTP, credential storage, sync
  /Server                   # ASP.NET Core API and server composition
  /Server.Infrastructure    # MySQL persistence, email, audit, identity adapters
/tests
  /Domain.UnitTests
  /Application.UnitTests
  /Server.IntegrationTests
  /Desktop.Tests            # only if practical/supported
/docs
  architecture.md
  decisions/
  security.md
  accessibility.md
  synchronization.md
  database-migrations/
```

You may recommend a different structure if it is simpler or more appropriate. Explain the trade-offs before adopting it.

Coding standards:

- Nullable reference types enabled.
- Consistent asynchronous methods and cancellation tokens for I/O.
- No blocking `.Result`/`.Wait()` on UI threads.
- MVVM; keep code-behind limited to view-specific behaviour that cannot reasonably be expressed otherwise.
- Dependency injection and configuration via options.
- Structured logging with sensitive-data redaction.
- Typed API contracts and consistent error responses.
- Database transactions for multi-record operations.
- Explicit handling of concurrency, duplicate username constraints, missing references, and offline sync retries.
- Unit tests for domain rules and authorization decisions; integration tests for MySQL-backed persistence/API; tests for SQLite/outbox synchronization.
- Keep methods/classes focused and code understandable to a developer learning the codebase. Explain non-obvious patterns without flooding every file with comments.

## 11. Required planning gates — do these before implementation

Start by reading both project knowledge files completely enough to understand their constraints. Then prepare the following deliverables:

1. **Requirements summary:** restate the confirmed requirements and clearly separate them from unresolved choices.
2. **Schema assessment:** map the existing three tables to the application; list required additions (if any) and why. Do not apply them.
3. **Architecture proposal:** desktop/API/MySQL/SQLite design, deployment options for LAN and internet, offline design, security boundaries, and package choices.
4. **Authorization matrix:** role × resource × action matrix for employees, administrators, projects, tasks, audit, exports, and system operations.
5. **Offline policy proposal:** offline login, cached records, allowable offline edits, queue/retry, conflict resolution, revocation, and sync UX.
6. **Authentication/MFA proposal:** password hashing, account lockout, email recovery, implementation of the already-approved mandatory TOTP policy, session policy, and bootstrap administrator process.
7. **Accessibility plan:** control patterns, screen-reader/keyboard requirements, theme/text scaling, and manual test plan.
8. **Risk register:** data-loss, duplicate/ambiguous email, credential theft, offline revocation, sync conflicts, account deletion, schema compatibility, and deployment risks.
9. **Phased implementation plan:** milestones, dependencies, acceptance criteria, and test strategy.
10. **Decision list:** ask only for owner decisions that materially block safe implementation. Ask concise questions, preferably one at a time, and provide a recommended default with trade-offs. Do not repeat already answered questions.

**Stop after the planning deliverables and obtain approval** before:

- Creating or changing database tables/columns/constraints/indexes or running migrations.
- Choosing the final project/task employee permission matrix.
- Finalizing offline authentication and offline edit policy.
- Finalizing conflict-resolution rules.
- Implementing the approved MFA policy, including enrollment, recovery and required schema changes.
- Selecting and configuring the production email provider.
- Selecting permanent-delete and data-retention behaviour.
- Choosing final deployment/hosting/packaging model where it affects the owner's environment or cost.

You may create non-destructive documentation and a local scaffold after the owner approves the plan. Never perform destructive operations without explicit approval.

## 12. Implementation phases and quality gates

After approval, work in small, reviewable milestones. At the end of each milestone, report files changed, commands run, build/test results, known limitations, and the next proposed milestone.

Suggested phases:

1. **Environment/scaffold:** verify Windows SDK, .NET SDK, WinUI templates/CLI, VS Code tooling, Git, and required runtimes; scaffold the solution; confirm clean build/run without Visual Studio.
2. **Architecture foundations:** domain/application boundaries, configuration, dependency injection, logging, API health check, local database creation/migrations, and developer documentation.
3. **Backend identity/security:** administrator bootstrap, sign-in, authorization, lockout, password hashing, MFA, recovery abstractions, and secure session/token lifecycle.
4. **Accessible shell:** navigation, theme handling, keyboard/focus behaviour, screen-reader semantics, loading/empty/error states, and sign-in screens.
5. **Employee/account workflows:** administrator account management and employee self-service profile/username/password changes.
6. **Projects and tasks:** implement only after the owner approves permission rules, enum meanings, and unresolved schema relationships.
7. **Offline storage and sync:** local SQLite, protected cache, outbox, idempotency, version checks, conflict UX, offline sign-in policy, and reconnect/sync behaviour.
8. **Audit/export/backup:** audited operations, authorized export, backup verification, and restricted restore procedures.
9. **Hardening and verification:** security review, accessibility review, performance, resiliency, data integrity, and Windows version testing.
10. **Packaging and release:** owner-approved packaging/distribution, upgrade/migration strategy, configuration guidance, recovery procedures, and final documentation.

A phase is not complete merely because code was written. Require successful builds and relevant tests, plus manual verification for UI/accessibility workflows.

## 13. Testing and acceptance criteria

Create a traceable test matrix against requirements. At minimum verify:

### Identity and authorization

- A new install has no usable default credentials and has a documented one-time admin bootstrap.
- Employees cannot register themselves.
- Duplicate usernames are rejected by both validation and the database unique constraint.
- Employees can read/update only their own profile.
- Attempts to access another employee's profile by changing IDs or calling endpoints directly are denied server-side.
- Employees cannot change role, employee ID, account status, lockout, or security fields.
- Employees can change their username securely and the change respects username uniqueness.
- Passwords are securely hashed; no plaintext password/hash/secret appears in UI, API responses, logs, or exports.
- Account recovery, MFA, lockout, session expiration, logout, and token revocation work as approved.
- Administrators have the approved account-management permissions.
- The last active administrator cannot be accidentally removed/demoted/deactivated.
- Account deletion handles related project/task records according to the approved policy and is audited.

### Project/task integrity

- All joins and foreign keys match the schema document.
- No unapproved meaning is assigned to `assigned_to`, `priority`, or `status`.
- Employees cannot view or edit projects/tasks outside the approved permission matrix.
- Costs, budgets, progress percentages, and dates are validated against approved rules.

### Offline and synchronization

- Approved offline workflows work without network access.
- A local save and a server-synced save are clearly distinguished.
- Pending changes survive app restart and transient network failures.
- Retries are idempotent and do not duplicate records/events.
- Conflicting updates are detected and handled according to the approved policy.
- Disabled accounts, revoked sessions, and role changes are handled safely after reconnection.
- No pending changes are silently lost.

### Accessibility and UX

- All workflows are operable with keyboard only.
- Focus is visible, logical, and restored appropriately after dialogs.
- Narrator and NVDA can identify controls, labels, roles, states, errors, tables, and dialogs.
- High Contrast and light/dark themes remain readable.
- Enlarged text and resized windows do not hide critical actions or content.
- Color is never the only indication of status/error/priority.
- Validation is announced and associated with the correct field.

### Reliability and release

- Builds succeed from documented command-line instructions in VS Code workflow.
- Unit and integration tests pass; report test counts and skipped tests.
- Database backup can be restored in a test environment.
- Installer/update/uninstall behaviour is tested on supported Windows versions.
- Logs are useful but contain no secrets or unnecessary sensitive employee data.
- README includes prerequisites, setup, configuration, development, tests, database migration/backup, deployment, and troubleshooting.

## 14. Documentation to maintain

Maintain accurate, concise project documentation as the implementation evolves:

- `README.md` — product overview and developer setup using VS Code/CLI.
- `CLAUDE.md` or equivalent assistant guidance — durable repository instructions; keep it concise and consistent with this prompt.
- `docs/requirements.md` — approved requirements and decisions.
- `docs/architecture.md` — architecture and component responsibilities.
- `docs/decisions/` — short architecture decision records for consequential choices.
- `docs/security.md` — threat model, authentication, authorization, secrets, and operational security.
- `docs/accessibility.md` — accessibility patterns and manual verification checklist.
- `docs/synchronization.md` — offline permissions, data flow, conflict policy, and recovery.
- `docs/database-migrations/` — reviewed migration proposals and applied migration history.
- `docs/deployment.md` — API hosting, MySQL setup, client installation, TLS, backups, upgrades, and support.

Do not mark a document as final when it contains unapproved assumptions. Label proposals and open decisions clearly.

## 15. Communication and working style

- Be proactive, but do not guess on security, access-control, synchronization, retention, or schema decisions.
- Explain technical choices in clear English. The owner may be learning the technologies; define necessary terms briefly.
- Prefer a recommended option plus a small number of alternatives rather than a large unranked list.
- Ask only questions that materially block a safe decision. Do not ask questions already answered in this prompt.
- Before commands that install software, change machine configuration, access secrets, alter a database, delete data, or publish packages, explain the action and request approval when appropriate.
- Do not fabricate tool output, compilation results, test results, accessibility results, or security assurances.
- If a tool or library is unavailable in VS Code, say so precisely and offer a verified alternative that does not require the Visual Studio IDE.
- Do not make remote services, cloud hosting, paid services, or external accounts a hidden prerequisite. Identify all operational costs and owner-managed dependencies before adoption.
- Do not use fake sample data that resembles real personal information. Clearly label seed/demo data.

## 16. Initial task for an AI coding assistant

**Do not start implementing features yet.**

1. Read this master prompt and `Database Schema.md` from the repository.
2. Inspect the existing repository and development environment without destructive changes. Report the actual implementation state; do not assume the repository is empty or replace existing work.
3. Verify current official Microsoft documentation for .NET, Windows App SDK/WinUI 3, Windows App Development CLI/templates, C# tooling for VS Code, and relevant deployment requirements. Use stable supported tooling unless a preview tool is necessary and explicitly approved.
4. Produce the ten planning deliverables in Section 11. Clearly distinguish confirmed requirements, recommendations, and unresolved decisions.
5. Include a specific recommendation for a Windows 10/11-compatible, VS Code-first development workflow that does not require the Visual Studio IDE.
6. Highlight the schema gaps and offline risks. Propose the minimum necessary schema changes, but do not apply them.
7. Present the project/task authorization matrix and request approval for the unresolved permissions.
8. Stop and wait for the owner's decisions/approval before database changes or feature implementation.

The goal is a secure, maintainable, genuinely accessible native Windows application—not merely a visually attractive prototype.
