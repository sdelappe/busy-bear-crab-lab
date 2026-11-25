# Busy Bear

A C# console app that turns school data exports (attendance, grades, schedules and advisor lists) into a formatted PDF progress report for each student, including a weekly absence chart.

The app was originally a Windows-only .NET Framework 4.7.2 tool. This repository is a modernized version: ported to .NET 10, made cross-platform, and containerized so it can run on Linux and be deployed automatically.

> **Data privacy:** this repository contains only anonymized, synthetic test data. No real student information is stored in the code, the test files, or the Git history.

## What it does

1. Reads CSV exports for attendance, grades, schedules, advisors and total absences
2. Uploads the records to SQL Server
3. Loads the combined data back from the database
4. Generates a PDF report with per-student attendance charts

## Tech stack

| Area | Choice |
|---|---|
| Language / runtime | C# on .NET 10 |
| Database | SQL Server (`Microsoft.Data.SqlClient`) |
| PDF generation | PDFsharp / MigraDoc 6 |
| Charts | OxyPlot with ImageSharp rendering |
| Fonts | Liberation Sans (bundled, SIL Open Font License) |
| Containers | Docker (multi-stage build) |

## Configuration

All settings come from environment variables, so no secrets or machine-specific paths live in the code.

| Variable | Required | Purpose | Default |
|---|---|---|---|
| `BUSYBEAR_SQL_CONNECTION` | Yes | SQL Server connection string | none |
| `BUSYBEAR_DATA_DIR` | No | Folder containing the input CSV files | `Assets/Data` next to the app |
| `BUSYBEAR_OUTPUT_DIR` | No | Base folder for reports (a dated subfolder is created per run) | `Desktop/Reports` |
| `BUSYBEAR_BUNDLED_FONTS` | No | Set to `1` to use the bundled fonts on Windows (to test the Linux font path) | Windows fonts on Windows, bundled fonts elsewhere |
| `BUSYBEAR_NO_PAUSE` | No | Set to `1` to skip the "Press Enter to exit" prompt | Pauses only when run interactively |

The app exits with code `0` on success and `1` on a fatal error, so schedulers and CI pipelines can detect failures.

## Running locally

Requires the .NET 10 SDK and access to a SQL Server database with the expected schema.

```powershell
$env:BUSYBEAR_SQL_CONNECTION = "Server=...;Database=...;User ID=...;Password=...;TrustServerCertificate=True"
cd busy_bear_console_app_v3
dotnet run
```

## Running with Docker

```bash
docker build -t busy-bear .
docker run --rm \
  -e BUSYBEAR_SQL_CONNECTION="Server=...;Database=...;User ID=...;Password=...;TrustServerCertificate=True" \
  -v "$(pwd)/output:/app/output" \
  busy-bear
```

The image runs as a non-root user and includes the anonymized test data, so it can run end to end without extra input files. Reports are written to `/app/output`; mount a host folder there to keep them.

## Modernization highlights

- Ported from .NET Framework 4.7.2 to .NET 10 (SDK-style project, `Microsoft.Data.SqlClient`)
- Removed hard-coded secrets: the connection string moved to an environment variable
- Removed Windows-only assumptions: configurable input/output folders, bundled fonts with a custom PDFsharp font resolver, Windows-only calls guarded
- Fixed date parsing (explicit formats, culture-independent) so results are the same on any machine
- Unattended-friendly: proper exit codes and no keyboard prompt when nothing is attached
- Dependency audit: vulnerable packages updated; remaining ImageSharp 2.x advisories reviewed and documented as unreachable (see the project file)

## Roadmap

- [x] Port to .NET 10 and run on Linux
- [x] Dockerfile
- [ ] SQL Server in a container alongside the app (Docker Compose)
- [ ] CI/CD pipeline: build, test, dependency audit, image publish and deploy
- [ ] Unit tests (starting with CSV date parsing)
- [ ] Count per-record errors so partial failures exit with a failure code
- [ ] Make repeated runs safe (no duplicated schedule rows)
- [ ] Consolidate the PDF generator classes
