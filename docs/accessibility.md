# Accessibility Requirements and Verification

Accessibility is a release requirement, not a visual polish pass. Target Windows Narrator and NVDA, and verify manually in addition to automated checks.

## Required behavior

- Every workflow is usable by keyboard, with logical Tab order, visible focus, and predictable focus entry/return.
- Meaningful controls expose accessible names, roles, states, values and descriptions through UI Automation. A placeholder is not a label.
- Validation summaries and field errors are associated with fields and announced accessibly.
- Lists/tables expose meaningful headers, selection, empty/loading/error states and keyboard interactions.
- Dialogs, notifications, progress and online/offline/sync/conflict states are keyboard-accessible and announced appropriately.
- Respect Windows High Contrast, system light/dark theme, display scaling and enlarged text. Keep layouts resizable and responsive.
- Never use color alone to convey priority, status, error or success. Pair color with clear text/icon/state.
- Avoid unnecessary motion and do not require animation to understand state.

## Verification checklist

- Complete sign-in, profile, project/task and administrator workflows using keyboard only.
- Inspect focus visibility and order in light, dark and High Contrast settings.
- Test large text/scaling and narrow/resized windows; verify actions remain reachable.
- Use Narrator and NVDA to inspect labels, errors, dialogs, tables and state announcements.
- Verify local-save versus server-synced wording separately when synchronization is implemented.

## Current status

The application currently contains only an early sign-in shell. Narrator/NVDA, High Contrast, scaling, keyboard-only full workflows and manual accessibility acceptance have not been verified. Do not claim accessibility completion from XAML properties or automated tests alone.
