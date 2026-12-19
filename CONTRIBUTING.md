# Contributing

Thanks for helping improve Aegis Seeker. Contributions should preserve its local-first, read-only approach and describe both what the app observes and what it cannot conclude.

## Development setup

Use Windows 10 or later and install the .NET 10 SDK. Optional assistant development requires Ollama and a local model; core development and tests do not.

```powershell
git clone https://github.com/Autoscotty43/Aegis-Seeker.git
Set-Location Aegis-Seeker
dotnet restore AegisSeeker.sln
dotnet build AegisSeeker.sln --configuration Release --no-restore
dotnet test AegisSeeker.sln --configuration Release --no-build
dotnet run --project src\AegisSeeker.App\AegisSeeker.App.csproj
```

The solution contains a WPF app targeting `net10.0-windows`, a core library targeting `net10.0`, and core tests targeting `net10.0`. Windows-specific integration tests are guarded so portable core logic can still be tested elsewhere.

## Change guidelines

- Prefer small, focused changes that follow the existing project structure and naming.
- Add or update tests for behavior changes. Keep Windows API access behind focused reader/service code and cover unavailable or permission-limited data where practical.
- Keep collection local. Do not add telemetry, cloud AI, packet-content inspection, automatic blocking/cleanup, elevation, drivers, or background services without a separate product decision.
- Treat unfamiliar processes, files, and endpoints as observations, not verdicts. Clearly distinguish missing data from a negative result.
- Any future Windows-changing action must be user initiated, explicitly approved, safely previewed, narrowly scoped, and reversible.
- Update README or relevant docs when behavior, coverage, prerequisites, privacy, or limitations change.
- Do not commit credentials, local settings, generated build outputs, or machine-specific paths.

## Pull requests

Use the pull request template. Summarize the user-visible or internal change, list validation commands and results, note Windows-specific limitations, and call out any change to collected or persisted data. Keep unrelated formatting or generated-file churn out of the diff.
