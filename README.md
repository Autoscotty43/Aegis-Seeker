# Aegis Seeker

A local-first Windows app for understanding PC performance and security-relevant system changes.

## Current features

- WPF desktop shell targeting .NET 10.
- Brand styling uses the supplied Aegis Seeker logo with selectable Light/Dark palettes, high-contrast controls, responsive cards, and subtle motion that respects Windows client-area animation preferences. The Dark palette uses `#210033`, `#004FA3`, and `#1D0326`; the Light palette uses `#E8E8E8`, `#7EAFCD`, and `#455E6E`.
- Alert Hub presents concise performance/security observations with their source, last-seen time, possible meaning, limits, suggested manual next step, repeat count, and a local dismiss/restore control. History is kept in SQLite and pruned using the configured retention period; it does not diagnose threats or inspect connection contents.
- Security overview of selected Windows Defender/Firewall settings plus read-only Secure Boot, TPM, BitLocker protection, and local Windows Update history checks. Check results include their source and last capture time; unavailable data stays unknown.
- A user-requested point-in-time IPv4 TCP/UDP endpoint inventory associated with process IDs, with explicit direction and coverage limitations.
- Read-only performance dashboard refreshed every two seconds with system-wide CPU use, physical memory use, and free space on the Windows system drive.
- Per-process CPU estimates, working-set memory, and cumulative read/write I/O where Windows permits access. Protected processes may have missing values; I/O is not a current disk-speed measurement.
- Optional Game Mode slows only Aegis Seeker's performance sampling to at most once every 30 seconds; it does not change games or Windows behavior.
- Plain-language indicators for sustained high CPU or memory use and low system-drive space, with manual troubleshooting guidance. These are quick indicators, not a diagnosis; the app makes no system changes.
- Local Settings for theme, performance refresh cadence, pausing while minimized, Alert Hub performance/security observations, local timeline retention, and optional local assistant use.
- Optional current-user launch-on-sign-in (off by default, no elevation) and minimize-to-tray (off by default; closing the window still exits).
- A confirmed clear-data action that removes Aegis Seeker inventory/timeline records, preferences, current in-memory chat/security snapshot, and only its own current-user startup registration. It leaves the empty SQLite database for reuse and does not touch unrelated files, registry values, Ollama models, or Windows settings.
- Optional local chat through Ollama on `127.0.0.1:11434`, grounded in the latest performance snapshot and up to 10 startup timeline events. Chat history exists only in app memory for the current session.
- Scans the current user's and machine-wide `Run` and `RunOnce` registry keys without elevation or modifying them.
- Saves the latest inventory and an observed-change timeline in SQLite under `%LOCALAPPDATA%\AegisSeeker\inventory.db`.
- The first scan establishes a baseline. Later scans record added, removed, and changed startup entries; unchanged scans are also recorded.
- The app does not remove startup entries, run as administrator, or install a background service.

Performance readings, security checks, connection metadata, settings, alert history, and startup inventory are processed locally. Preferences are stored in `%LOCALAPPDATA%\AegisSeeker\settings.json`; retained timeline events and alert history are pruned from the local database. Settings affect Aegis Seeker only except the explicitly opted-in current-user startup entry; this does not require elevation. Security inventory is captured when requested and is not continuous monitoring; connections are not persisted. The connection table contains IPv4 endpoint/process metadata only, not traffic contents; established TCP direction can be indeterminate and UDP has no remote endpoint in this snapshot. File-company metadata is not signature verification. Secure Boot, TPM, BitLocker, and update-history readings are best-effort Windows-reported checks; unavailable provider data remains unknown, and update history is not a pending-update scan.

The current change timeline covers selected Run/RunOnce registry entries only; services and scheduled tasks are not currently inventoried. Alert Hub stores one rolling history record per alert type, supports dismissal/restoration, and counts repeated observations; configurable alert thresholds are not yet available. GPU readings, startup impact estimates, and performance trends are not currently provided because this milestone does not have a supported collection path for them.

Aegis Seeker complements, but does not replace, antivirus, firewall, or other security products. Its inventory cannot prove a device is safe or detect every threat. An unfamiliar process or endpoint is not, by itself, evidence of malicious activity.

The interface presents evidence and limitations alongside each snapshot so users can make informed decisions. Any future system-changing action should require explicit user approval, a safe preview, and a clear way to undo it; this app currently performs no system-changing actions.

## Optional local assistant

Install Ollama on this PC and install a model, for example:

```powershell
ollama pull llama3.2
```

Keep the Ollama runtime available on its default local API at `127.0.0.1:11434`. The app uses that loopback address only, does not use a proxy or cloud model, and reports when Ollama or the selected model is unavailable. The local model may use substantial CPU, memory, or GPU while generating replies; disabling the assistant in Settings stops Aegis Seeker requests but does not stop or manage the Ollama process. Chat history is not saved across app restarts.

## Run

Install the .NET 10 SDK, then from the repository root run:

```powershell
dotnet run --project src\AegisSeeker.App
```

Run the focused core tests with:

```powershell
dotnet test tests\AegisSeeker.Core.Tests
```
