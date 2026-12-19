# Busy Bear

A C# console app that turns school data exports (attendance, grades, schedules and advisor lists) into a formatted PDF progress report for each student, including a weekly absence chart.

The app was originally a Windows-only .NET Framework 4.7.2 tool. This repository is a modernized version: ported to .NET 10, made cross-platform, and containerized so it can run on Linux and be deployed automatically.

> **Data privacy:** this repository contains only anonymized, synthetic test data. No real student information is stored in the code, the test files, or the Git history.

## What it does

1. Reads CSV exports for attendance, grades, schedules, advisors and total absences, and classifies each attendance code as Excused, Unexcused or Tardy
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
| Containers | Docker (multi-stage build), Docker Compose |
| Database container | SQL Server 2025 Express on Linux |
| Testing | xUnit, run in the pipeline as a gate before the image is built |
| CI/CD | GitHub Actions, with Dependabot keeping the workflow's actions up to date |
| Image registry | GitHub Container Registry (GHCR, private) |
| Deployment network | Tailscale (OIDC workload identity, ACL-restricted) |

## Configuration

All settings come from environment variables, so no secrets or machine-specific paths live in the code.

| Variable | Required | Purpose | Default |
|---|---|---|---|
| `BUSYBEAR_SQL_CONNECTION` | Yes | SQL Server connection string | none |
| `BUSYBEAR_DATA_DIR` | No | Folder containing the input CSV files | `Assets/Data` next to the app |
| `BUSYBEAR_OUTPUT_DIR` | No | Base folder for reports (a dated subfolder is created per run) | `Desktop/Reports` |
| `BUSYBEAR_BUNDLED_FONTS` | No | Set to `1` to use the bundled fonts on Windows (to test the Linux font path) | Windows fonts on Windows, bundled fonts elsewhere |
| `BUSYBEAR_NO_PAUSE` | No | Set to `1` to skip the "Press Enter to exit" prompt | Pauses only when run interactively |
| `BUSYBEAR_ALLOW_LARGE_DELETE` | No | Set to `1` for one run to allow removing more than the safety limit of rows no longer in an export (for example at the start of a new school year); see [Re-runs and removed records](#re-runs-and-removed-records) | Large removals are refused |

The app exits with code `0` only when every record was processed. It exits `1` if any record failed or a fatal error stopped the run, so schedulers and CI pipelines can detect partial failures too (see [Error handling](#error-handling)).

## Running locally

Requires the .NET 10 SDK and access to a SQL Server database with the expected schema.

```powershell
$env:BUSYBEAR_SQL_CONNECTION = "Server=...;Database=...;User ID=...;Password=...;TrustServerCertificate=True"
cd busy_bear_console_app_v3
dotnet run
```

To run the unit tests (no database needed), from the repository root:

```powershell
dotnet test
```

## Running with Docker

```bash
docker build -t busy-bear-app .
docker run --rm \
  -e BUSYBEAR_SQL_CONNECTION="Server=...;Database=...;User ID=...;Password=...;TrustServerCertificate=True" \
  -v "$(pwd)/output:/app/output" \
  busy-bear-app
```

The image runs as a non-root user and includes the anonymized test data, so it can run end to end without extra input files. Reports are written to `/app/output`; mount a host folder there to keep them.

## Database

The schema lives in [`db/schema.sql`](db/schema.sql) (tables and foreign keys only, no data), so a fresh database can be built anywhere:

1. Create an empty database (for example `BusyBear`)
2. Run `db/schema.sql` against it
3. Run each script in [`db/migrations/`](db/migrations) in numbered order
4. Create a login for the app with only `db_datareader` and `db_datawriter`, so the app can read and write rows but cannot change the schema or manage accounts

### Migrations

`schema.sql` is the baseline. Every later change to the database's structure is a numbered, committed migration script, applied in order on top of it:

| Migration | Change |
|---|---|
| `001_add_unique_keys.sql` | Unique constraints on each table's natural key, so the database itself rejects duplicate rows |
| `002_add_last_import_id.sql` | `LastImportId` on attendance and schedule records, used to find rows that are no longer in an export |

Every migration is idempotent: it checks whether its change already exists first, so running it again changes nothing. Migrations run as the database admin, since the app's own login deliberately can't change the schema. A migration is applied **before** merging any code that depends on it. A migration that's already been applied is never edited; corrections go in a new one.

## Attendance codes

Each attendance cell in the export has the form `[TYPE]-[REASON]`, for example `T-UX`. The type decides how the period is counted; the reason must be on the school's reason list or blank (`T` or `T-`). Values with any other type or reason come from other schools and are ignored.

| Type | Meaning | Counted as |
|---|---|---|
| `E` | Absent excused | Excused |
| `S` | Suspension | Excused |
| `X` | Expulsion | Excused |
| `O` | Other absence, school related | Excused |
| `U` | Absent unexcused | Unexcused |
| `W` | Teacher entered absence | Unexcused |
| `L` | Teacher entered tardy | Tardy |
| `R` | Tardy excused | Tardy |
| `T` | Tardy unexcused | Tardy |

The rules and the full reason list live in [`AttendanceCodeClassifier.cs`](busy_bear_console_app_v3/AttendanceCodeClassifier.cs). Only periods 1–7 are read; the export's period 8 and 9 columns are ignored on purpose.

## Error handling

A run never reports success while data quietly went missing.

| Situation | What happens |
|---|---|
| A CSV line can't be parsed (bad date, too few columns, missing Student ID or date in attendance, malformed name) | Logged as `<File> line N: <reason>` and skipped; the rest of the file is still read |
| An input file can't be read | Logged as an error; that file is treated as empty |
| A record fails to upload, or a total-absences name matches no student | Logged with its position (`record 15 of 640`); the rest of the upload continues |
| The database can't be reached, or data can't be loaded back | Fatal: the run stops immediately rather than producing empty or wrong reports |
| An attendance code from another school | Not an error; ignored by design |

Reports are still generated from the good data. At the end, the app prints a summary of every error and exits `1` if there were any. On Windows, rising tones mean success and falling tones mean the run finished with errors.

Line numbers match a spreadsheet (the header is line 1). Error messages identify records by line number or position, never by name or student ID, so logs, including CI logs, don't contain personal data.

All five parsers share one per-line loop (`CsvImporter.ForEachDataLine`) and all uploads share one per-record loop (`SqlServerUploader.UploadEach`), so these rules are written once and apply everywhere.

## Re-runs and removed records

Running the import again is safe. Every upload matches existing rows on the table's natural key (for example student, period and term for schedules) and updates them instead of adding copies, and the database's unique constraints reject any duplicate the code might attempt.

Each export is the complete current picture of its data, so some tables are kept identical to their latest export:

| Data | After an import |
|---|---|
| Attendance, schedules | Match the export exactly: rows that are no longer in it are removed |
| Advisors | Match the export (a student missing from the advisor file has their advisor cleared) |
| Grades | Added and updated, never removed, so earlier semesters are kept |
| Total absences, students | Added and updated, never removed, so a student who has left keeps their last known total |

Each run has a unique import ID, and every attendance and schedule row it inserts or updates is marked with it. Rows still carrying an older ID are the ones no longer in the export. They're removed only when it's clearly safe:

1. The export was read and has at least one record. An empty export never wipes a table.
2. The export parsed and uploaded with zero errors. Otherwise a line that failed to parse would look like a removed row.
3. The removal isn't suspiciously large: more than **100 rows and more than 25%** of the table is refused, unless `BUSYBEAR_ALLOW_LARGE_DELETE=1` is set for that run. Requiring both keeps small tables early in the school year correctable, while catching something like an accidentally date-filtered export later in the year.

A refusal is an error, so the run exits `1` and the pipeline fails before any data is removed.

## Tests

The `busy_bear_console_app_v3.Tests` project uses xUnit. Tests cover the logic most likely to break silently:

| Area | What the tests check |
|---|---|
| `CsvDateParser` | Single- and double-digit dates, leap days, surrounding spaces, rejection of invalid dates and other formats, and a regression test for a past bug where the month was read as minutes |
| `AttendanceCodeClassifier` | Every attendance type, blank reasons, codes from other schools and malformed values being ignored, and a regression test for unexcused reasons ending in "L" once being counted as excused |
| `CsvImporter` | The shared per-line rules (line numbers, blank lines, too few columns, missing files), each parser's own columns, and regression tests for bugs fixed along the way: one bad line discarding every student, one bad line stopping the advisor list, and malformed lines being skipped silently |
| `ErrorLog` and `Program.ExitCodeFor` | Errors are recorded in order, and any error makes the run exit `1` |
| `StaleRowCleanup` | When removing rows that are no longer in an export is allowed or refused, including the exact boundaries of the safety limit (100 rows, 101 rows at exactly 25%, 101 rows just over 25%) |

The uploader and the SQL it runs aren't unit tested, because they need a real database. They're covered by end-to-end runs: locally against a development database (clean data exits `0`; data with a bad row and an unmatched name exits `1` with both errors listed), by the deploy smoke test on every push, and by checks on the server's database after each database change (for example: a deliberate duplicate insert rejected by the unique constraints, one extra schedule row removed by the next import, and 101 extra rows refused by the safety limit until the override was set).

How the attendance rules were changed safely: the original regular-expression rules were first pinned down with characterization tests that recorded what they did. The correct rules were then written as tests, confirmed failing against the old code, and made to pass by the rewrite. Only the intended behavior changed.

Tests run on every push and pull request (see below). A failing test stops the pipeline before an image is published, so it can't reach the server.

On Windows, Smart App Control can block freshly built, unsigned test assemblies (`0x800711C7`, "An Application Control policy has blocked this file"). It has no per-app exceptions; either turn it off on the development machine or run the tests in a Linux container or WSL.

## CI/CD pipeline

Every push to `main` builds, tests, checks, publishes and deploys the app automatically, then runs it as a smoke test. The workflow is [`.github/workflows/ci-cd.yml`](.github/workflows/ci-cd.yml).

```mermaid
flowchart LR
    Dev[Pull request merged to main] --> Build

    subgraph GH["GitHub Actions (GitHub-hosted runners)"]
        Build["Build job<br/>restore + dependency audit<br/>Release build<br/>unit tests<br/>Docker build"]
        Approve{{"Approval<br/>production environment"}}
        Deploy["Deploy job<br/>join tailnet as tag:ci<br/>SSH as deploy"]
    end

    Build -- "push :commit-sha, :latest" --> GHCR[(GHCR<br/>private registry)]
    Build -- "needs: build" --> Approve --> Deploy
    Deploy -- "Tailscale, SSH port 22 only" --> Server

    subgraph Server["crablab01 (home lab)"]
        Script["busy-bear-deploy<br/>forced command"] --> Run["docker compose run app<br/>+ SQL Server container"]
    end

    GHCR -- "pull image (read-only token)" --> Script
    Run -- "exit code 0 / non-zero" --> Deploy
```

### How a change reaches the server

Every change follows the same path, and GitHub enforces each step:

**branch → pull request → build and tests pass → merge → approval → deploy**

- **`main` is protected by a ruleset:** changes must come through a pull request, the build job (`Build, audit and publish image`) must pass, and force pushes and branch deletion are blocked. There's no bypass, including for the repository owner.
- **Deploys need an approval.** The deploy job runs in the `production` environment, which requires a reviewer and only accepts deployments from `main`. A deploy waits until it's approved, so merging and releasing are separate decisions.

![A direct push to main rejected by the branch ruleset](docs/images/push-to-main-rejected.png)
![The deploy job waiting for approval in the production environment](docs/images/deploy-waiting-for-approval.png)
![A complete run: build and tests, approval, then deploy, all green](docs/images/pipeline-run-approved.png)

Documentation-only pull requests run the pipeline too. `[skip ci]` isn't used, because a skipped build never reports the required check, so the pull request couldn't be merged.

### Build job

1. Restore packages for the whole solution (app and tests) with NuGet's security audit; any vulnerability warning (`NU1901`–`NU1904`) fails the build. Advisories reviewed and found unreachable are suppressed in [`Directory.Build.props`](Directory.Build.props), shared by both projects, with a documented reason
2. Build in Release
3. Run the unit tests against that Release build. Any failure stops the job here, so nothing is published or deployed
4. Build the Docker image and push it to GHCR, tagged with the commit SHA (for traceability and rollbacks) and `latest`

Pull requests run the build, audit, tests and Docker build, but never publish or deploy, so a pull request shows whether a change is safe before it's merged.

### Deploy job

Runs only on `main`, only after the build succeeds, only after an approval in the `production` environment, and one at a time (`concurrency`).

1. **Join the lab network.** The runner joins the Tailscale tailnet as a temporary, ephemeral `tag:ci` device. Authentication uses **OIDC workload identity federation**: GitHub presents a short-lived signed token, and Tailscale accepts it only from this repository's `production` environment, which means only after the deploy has been approved. No Tailscale secret is stored anywhere.
2. **Connect.** SSH to the server as a dedicated `deploy` service account, verifying the server's host key against a pinned value.
3. **Deploy and smoke test.** The commit SHA is passed as the only input. On the server, a **forced command** runs a root-owned deploy script that validates the tag, pulls that exact image, and runs the app once. The app's exit code becomes the job's result, so a run in which any record failed fails the deploy job.

### Security design

| Control | What it limits |
|---|---|
| Branch ruleset | Nothing reaches `main` without a pull request and a passing build; no force pushes or deletions, and no bypass |
| Deployment approval | The deploy job waits for a reviewer in the `production` environment, which only accepts deployments from `main` |
| Tailscale ACLs | `tag:ci` devices can reach only TCP port 22 on the deploy server; policy tests enforce this on every policy change |
| OIDC subject pinning | Only jobs in this repo's `production` environment (matched by immutable owner and repo IDs) can join the tailnet, so an unapproved job can't reach the server |
| Forced-command SSH key | The pipeline's key can only run the deploy script: no shell, no port forwarding. Other commands are refused |
| Input validation | The deploy script accepts only `latest` or a 40-character commit SHA |
| Service account | Deploys run as `deploy`, not a personal account |
| Least-privilege tokens | The workflow's token can only read code and write packages; the server's registry token can only read packages |
| Pinned host key | The pipeline refuses to connect if the server's SSH host key doesn't match |
| Least-privilege database login | The app can read and write rows, but not change the schema or manage logins |

### Secrets

| Name | Purpose |
|---|---|
| `TS_OAUTH_CLIENT_ID`, `TS_AUDIENCE` | Identify the Tailscale OIDC trust credential (not secret values, kept out of the workflow file) |
| `DEPLOY_SSH_KEY` | Private key for the `deploy` account (the only copy; the server keeps only the public half) |
| `DEPLOY_KNOWN_HOSTS` | The deploy server's public SSH host key |

`GITHUB_TOKEN` is created automatically per run and used to push to GHCR.

### Keeping the pipeline current

Dependabot ([`.github/dependabot.yml`](.github/dependabot.yml)) checks the workflow's actions weekly and opens a pull request for each new major version. Each update runs through the build and tests before it's merged, and the release notes are reviewed for breaking changes. NuGet packages aren't covered yet, because Dependabot would keep proposing ImageSharp 4.x, which requires a paid license.

## Deployment environment

The app runs on a home lab server ("Crab Lab") with Docker Compose, alongside a SQL Server 2025 Express container:

- The database runs in its own container with its files on a named Docker volume, and is reachable only from the app container (no published ports)
- The app connects with the least-privilege login above; passwords live in an untracked `.env` file on the server
- The app runs as a one-off batch job (`docker compose run --rm app`), writes reports to a mounted folder, and returns its exit code to the caller

The Compose file and server setup are documented in the separate Crab Lab infrastructure repository.

## Modernization highlights

- Ported from .NET Framework 4.7.2 to .NET 10 (SDK-style project, `Microsoft.Data.SqlClient`)
- Removed hard-coded secrets: the connection string moved to an environment variable
- Removed Windows-only assumptions: configurable input/output folders, bundled fonts with a custom PDFsharp font resolver, Windows-only calls guarded
- Fixed date parsing (explicit formats, culture-independent) so results are the same on any machine, and moved it into one tested helper
- Per-record error counting: every bad line or failed upload is reported, and any failure makes the run exit `1` instead of silently succeeding
- Safe re-runs: uploads match on each table's natural key, the database enforces those keys with unique constraints, and attendance and schedules mirror their export with guarded removal of rows that disappeared
- Fixed schedules losing a semester: a student's classes in the same period in S1 and S2 were collapsed into one row
- Replaced hard-to-read regular-expression attendance rules with an explicit type table and reason list, fixing unexcused absences that were counted as excused
- Unattended-friendly: proper exit codes and no keyboard prompt when nothing is attached
- Dependency audit: vulnerable packages updated; remaining ImageSharp 2.x advisories reviewed and documented as unreachable (see `Directory.Build.props`)
- Charts render the same on Windows and Linux (explicit chart font instead of relying on installed Windows fonts)
- Runs through the signed `dotnet` host rather than a generated `.exe`, matching how it runs in the container

## Roadmap

- [x] Port to .NET 10 and run on Linux
- [x] Dockerfile
- [x] SQL Server in a container alongside the app (Docker Compose)
- [x] Deployed to the Crab Lab home server
- [x] CI/CD pipeline: build, dependency audit, image publish, deploy over Tailscale, smoke test
- [x] Update workflow actions to their Node.js 24 versions, with Dependabot for future updates
- [x] Unit tests for date parsing and attendance code classification
- [x] Run unit tests in the pipeline before publishing the image
- [x] Count per-record errors so partial failures exit with a failure code
- [x] Make repeated runs safe: natural-key matching, unique constraints (migration 001), and guarded removal of records no longer in an export (migration 002)
- [x] Branch protection (ruleset) and a required approval before deploys (GitHub Environments)
- [ ] Scan the image for vulnerabilities before publishing it
- [ ] Apply database migrations automatically on deploy
- [ ] Show grades from more than one semester (needs a term for each grade; the grade export doesn't include one)
- [ ] Mark students who no longer appear in any export as inactive and leave them out of the reports, without deleting their history
- [ ] Pull request template, and `gh` CLI with auto-merge once checks pass
- [ ] Consolidate the PDF generator classes
