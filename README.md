# Aegis Seeker

A local-first Windows app for understanding PC performance and security-relevant system changes.

## Current features

- WPF desktop shell targeting .NET 10.
- Brand styling uses the supplied Aegis Seeker logo with a dark purple/blue/brown palette, high-contrast controls, responsive cards, and subtle motion that respects Windows client-area animation preferences.
- Security overview of selected Windows Defender/Firewall settings, the existing startup change timeline, and a user-requested point-in-time IPv4 TCP/UDP endpoint inventory associated with process IDs.
- Read-only performance dashboard refreshed every two seconds with system-wide CPU use, physical memory use, and free space on the Windows system drive.
- Plain-language indicators for sustained high CPU or memory use and low system-drive space, with manual troubleshooting guidance. These are quick indicators, not a diagnosis; the app makes no system changes.
- Local Settings for performance refresh cadence, pausing while minimized, in-app alerts, and local timeline retention.
- Optional local chat through Ollama on `127.0.0.1:11434`, grounded in the latest performance snapshot and up to 10 startup timeline events. Chat history exists only in app memory for the current session.
- Scans the current user's and machine-wide `Run` and `RunOnce` registry keys without elevation or modifying them.
- Saves the latest inventory and an observed-change timeline in SQLite under `%LOCALAPPDATA%\AegisSeeker\inventory.db`.
- The first scan establishes a baseline. Later scans record added, removed, and changed startup entries; unchanged scans are also recorded.
- The app does not remove startup entries, run as administrator, or install a background service.

Performance readings, security checks, connection metadata, settings, and startup inventory are processed locally. Preferences are stored in `%LOCALAPPDATA%\AegisSeeker\settings.json`; retained timeline events are pruned from the local database. Settings affect Aegis Seeker only and do not alter Windows configuration. Security inventory is captured when requested and is not continuous monitoring; connections are not persisted. The connection table contains IPv4 endpoint/process metadata only, not traffic contents; established TCP direction can be indeterminate and UDP has no remote endpoint in this snapshot. Only selected Windows settings are checked, so unknown status is not proof protection is absent.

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
