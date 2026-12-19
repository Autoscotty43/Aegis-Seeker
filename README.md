# Aegis Seeker

Aegis Seeker is a local-first Windows companion for understanding selected PC performance readings and security-relevant observations. It complements antivirus and firewall tools; it does not replace them or claim to detect every threat.

## What it does

- Shows system-wide CPU use, physical memory use, and free space on the Windows system drive.
- Shows per-process CPU estimates, working-set memory, and cumulative read/write I/O where Windows permits access. Protected processes may have missing values; I/O totals are not current disk speed.
- Provides an optional Game Mode that slows only Aegis Seeker's own performance sampling to at most once every 30 seconds. It does not change games or Windows behavior.
- Presents concise performance and security observations in Alert Hub, with source, last-seen time, possible meaning, limitations, manual next steps, repeat counts, and local dismiss/restore controls. History uses the configured local retention period.
- Reads selected Windows Defender and firewall status, Secure Boot state, TPM status, BitLocker protection status, and local Windows Update history. Unavailable data remains unknown; update history is not a scan for pending updates.
- Captures a user-requested point-in-time IPv4 TCP/UDP endpoint inventory associated with process IDs. Process path, start time, and file-company metadata are included when accessible. File-company metadata is not digital-signature verification.
- Compares selected current-user and machine-wide `Run`/`RunOnce` registry entries across user-requested captures. The first capture establishes a baseline.
- Offers optional local chat through Ollama on `127.0.0.1:11434`, grounded in the latest readings and up to 10 startup timeline events. Chat history remains in app memory for the current session.
- Stores preferences, inventory, timeline records, and alert history locally.

The app does not inspect network traffic contents, upload diagnostic data, remove or block items, run as administrator, install a background service, or change Windows security settings. Opening Windows Security/Settings is user initiated. Optional launch-on-sign-in is off by default and uses the current user's startup registration.

## Requirements

- Windows 10 or later (WPF and the Windows APIs used by the app are Windows-specific).
- .NET 10 SDK.
- Git to clone the repository.
- Optional: [Ollama](https://ollama.com/) and a locally installed model to use chat.

No administrator privileges are required for normal development or app use. Some Windows-reported checks and process details may be unavailable to a standard user; the app should present unavailable readings as unknown rather than infer a disabled state.

## Get started

From PowerShell at the repository root:

```powershell
dotnet restore AegisSeeker.sln
dotnet build AegisSeeker.sln --configuration Release --no-restore
dotnet test AegisSeeker.sln --configuration Release --no-build
dotnet run --project src\AegisSeeker.App\AegisSeeker.App.csproj
```

The test project targets `net10.0`; Windows-specific integration tests skip their OS-dependent checks on non-Windows systems. The WPF application itself targets `net10.0-windows`.

## Optional local assistant

Install Ollama on the same PC and download a model, for example:

```powershell
ollama pull llama3.2
```

Keep the Ollama runtime available on its default local API at `127.0.0.1:11434`, then enable the assistant in Aegis Seeker Settings and choose the installed model. The client uses loopback only, disables proxies and redirects, and does not send requests to a cloud model. The model may use substantial CPU, memory, or GPU while generating replies. Turning off chat stops Aegis Seeker requests; it does not stop or manage the Ollama process. Chat history is not saved across app restarts.

## Project layout

```text
src/
  AegisSeeker.App/       WPF UI, theme, dialogs, tray behavior, app integration
  AegisSeeker.Core/      Settings, local persistence, advisors, and Windows readers
tests/
  AegisSeeker.Core.Tests/ Core logic, persistence, and Windows integration tests
```

The Core project contains the read-only collection and interpretation logic, small data models, and SQLite repositories. The App project composes those services into a WPF interface and owns user interactions. Tests focus on portable logic and local persistence; APIs that require Windows are guarded by Windows-specific tests.

## Showcase

<img width="1096" height="647" alt="Screenshot 2026-12-19 114556" src="https://github.com/user-attachments/assets/071fca92-d821-4b59-b998-7ffa573788b7" />

<img width="1101" height="786" alt="image" src="https://github.com/user-attachments/assets/d45c3376-5923-472a-b469-e91d3512dd8e" />

<img width="1098" height="791" alt="image" src="https://github.com/user-attachments/assets/6ae36ea3-b20b-40cb-a0a8-d2fdea49eb23" />

## Local data and coverage

App data is stored under `%LOCALAPPDATA%\AegisSeeker`:

- `settings.json` contains app preferences.
- `inventory.db` contains startup inventory/timeline records and Alert Hub history.

Timeline and alert records are pruned according to the selected retention period. Connection snapshots are not persisted. Chat history is in memory only. Clearing app data requires confirmation, resets preferences, clears the app's inventory and alert history, and removes only Aegis Seeker's own current-user startup registration. It leaves unrelated files, registry values, Ollama models, and Windows settings untouched.

Security inventory is captured when requested; it is not continuous monitoring. Network inventory is a point-in-time IPv4 endpoint/process-metadata snapshot, not packet or traffic-content inspection. A listening port does not prove a remote computer connected; established TCP direction can be indeterminate, UDP has no remote endpoint in this snapshot, and brief connections may be missed. Process metadata can be unavailable for protected or short-lived processes.

Security posture checks cover selected Windows-reported settings only. WMI/provider failures and access limits can produce unknown status. File-company metadata is descriptive file-version information, not a signature/trust verdict. Update history reports a local history entry; it does not establish that Windows has no pending updates. The startup timeline currently covers selected `Run`/`RunOnce` entries only, not services or scheduled tasks.

GPU readings, sustained trend history, startup-impact estimates, configurable alert thresholds, service/task inventory, and IPv6 connection inventory are not currently provided. The app does not diagnose malware, prove a PC is safe, or replace antivirus, firewall, or other security products. An unfamiliar process or endpoint alone is not evidence of malicious activity.

## Contributing and development

See [CONTRIBUTING.md](CONTRIBUTING.md) for the development workflow and [SECURITY.md](SECURITY.md) for vulnerability-reporting guidance.

CI builds and tests the solution on Windows with .NET 10. Run the same commands locally before opening a pull request. Keep changes focused, preserve the local-only and read-only product boundaries, add targeted tests for behavior changes, and update docs when collection coverage or privacy behavior changes.

## License

No license file is included yet. Do not assume permission to use, modify, or distribute this repository until its maintainer selects and adds a license.
