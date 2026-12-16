# Aegis Seeker

A local-first Windows app for understanding PC performance and security-relevant system changes.

## Current features

- WPF desktop shell targeting .NET 10.
- Read-only performance dashboard refreshed every two seconds with system-wide CPU use, physical memory use, and free space on the Windows system drive.
- Plain-language indicators for sustained high CPU or memory use and low system-drive space, with manual troubleshooting guidance. These are quick indicators, not a diagnosis; the app makes no system changes.
- Local Settings for performance refresh cadence, pausing while minimized, in-app alerts, and local timeline retention.
- Optional local chat through Ollama on `127.0.0.1:11434`, grounded in the latest performance snapshot and up to 10 startup timeline events. Chat history exists only in app memory for the current session.
- Scans the current user's and machine-wide `Run` and `RunOnce` registry keys without elevation or modifying them.
- Saves the latest inventory and an observed-change timeline in SQLite under `%LOCALAPPDATA%\AegisSeeker\inventory.db`.
- The first scan establishes a baseline. Later scans record added, removed, and changed startup entries; unchanged scans are also recorded.
- The app does not remove startup entries, run as administrator, or install a background service.

Performance readings, settings, and startup inventory are processed locally. Preferences are stored in `%LOCALAPPDATA%\AegisSeeker\settings.json`; retained timeline events are pruned from the local database. Settings affect Aegis Seeker only and do not alter Windows configuration. The performance screen does not inspect process contents or network traffic.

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
