# TooOldFor1Drive

Console application (.NET 9) that, once a month, scans the logged-in user's OneDrive
folder and moves files whose **last write time** is older than **10 years** to a local
archive folder, keeping the same subfolder structure.

The goal is to prevent the IT retention policy (set at 11 years) from automatically
deleting files on OneDrive that are still important.

## How it works

1. **First run**: an interactive command-line wizard asks for:
   - confirmation (or correction) of the OneDrive folder detected via the `OneDrive`
     environment variable;
   - the destination root folder for files that are "too old" (suggested default: a
     `TooOldFor1Drive` folder under your user profile, can be changed to anything);
   - the time for the daily check (default `09:00`).

   The answers are saved to `config.json`, next to the executable.

1a. **Debug builds**: right after startup, a banner is printed to the console stating
    clearly that this is a Debug build and that:
    1) no scheduled task will be registered in Windows Task Scheduler;
    2) files will **not** be moved or copied;
    3) cloud-only (OneDrive placeholder) files will **not** even be downloaded.
    This makes it safe to run/debug the application without making any real change on disk
    or in Task Scheduler.

2. **Release builds only**: on every start the application automatically
   registers/updates a daily task in Windows Task Scheduler (named `TooOldFor1Drive`)
   that relaunches the executable every day at the configured time. The task only runs
   while the user is logged on (required to access OneDrive). **Debug builds skip this
   registration entirely**, so running/debugging the app never touches the real Task
   Scheduler.

3. On every run, the app compares the current month/year with the last month/year the
   procedure completed successfully (saved in `config.json`). If they differ (including
   the very first run), the procedure is run again; otherwise the app exits immediately
   without doing anything.

4. **File-moving procedure**:
   - recursively scans the configured OneDrive folder (skipping symbolic links/junctions
     and OneDrive's internal system folders);
   - for every file whose `LastWriteTime` is older than 10 years:
     - **Release build**: if the file is still "online-only" (cloud placeholder, not
       downloaded), it tries to download it fully by opening it for reading (transparent
       OneDrive hydration); if the download fails the file is skipped and reported in the
       log instead of being lost; the file is then **moved** with `File.Move` (never copied).
     - **Debug build**: the download is **never** attempted, even for cloud-only files, and
       the file is only simulated (its path is printed on its own console line and logged),
       never actually moved.
     - computes the destination path keeping the structure relative to the OneDrive folder
       (e.g. `OneDrive\Documents\2010\file.pdf` → `<root>\Documents\2010\file.pdf`);
     - if a file with the same name already exists at the destination, a new name with a
       counter is used instead (e.g. `file (1).pdf`), so nothing is ever overwritten;
   - while scanning, the console prints one line per candidate file with:
     1) its relative path;
     2) the word `downloaded`, appended if the file had to be downloaded from the cloud
        (Release build only);
     3) the word `moved`, appended once the file has actually been moved (Release build
        only).
     In Debug builds, only the relative path is shown (no `downloaded`/`moved`, since
     nothing is actually downloaded or moved).
   - once finished, `config.json` is updated with the month/year of the successful run.

5. At the end of the run, the console window closes automatically if there was nothing
   relevant to show (no old files found, or the procedure already ran this month);
   otherwise — if at least one old file was found (moved, downloaded, or even skipped due
   to an error) or an error occurred — it stays open showing
   `Press Enter to close this window...`, so the user can review the output before
   closing it. Since this is not a background service but something the user only sees
   while logged on, there is no point pausing when there is nothing to review.

6. Every run also produces a diagnostic log file at `logs\TooOldFor1Drive_yyyyMMdd.log`,
   next to the executable, with the full detail of every operation. This file is written
   in both Debug and Release builds.

7. At the end of the procedure, a report file named `yyyyMMdd.log` (e.g. `20261217.log`
   for today) is also written to the same `logs\` folder. It summarizes every file moved
   during that run (source relative path and destination path), plus the summary
   counters. In Debug builds the files are listed as `[SIMULATED - DEBUG]`. This report is
   written in both Debug and Release builds.

## Configuration file (`config.json`)

```json
{
  "OneDrivePath": "C:\\Users\\user\\OneDrive",
  "DestinationRoot": "D:\\Archive\\TooOldFor1Drive",
  "LastRunYear": 2026,
  "LastRunMonth": 12,
  "DailyRunTime": "09:00"
}
```

To run the setup wizard again (e.g. after switching OneDrive account), simply delete
`config.json`.

## Build and publish

```powershell
cd TooOldFor1Drive
dotnet build -c Release

# Publish a standalone, single-file executable
dotnet publish .\TooOldFor1Drive\TooOldFor1Drive.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\publish
```

The published executable (`publish\TooOldFor1Drive.exe`) uses
`lizard1.ico` as its icon and is the one that should be used
as the Task Scheduler target in production (copy it to a stable folder of your choice,
since Task Scheduler points at the executable path that was in use at registration time).

**Note:** always use a **Release** build for real/production use, since only Release
builds actually move files and register the scheduled task. **Debug** builds only
simulate the procedure (nothing is moved, no scheduled task is created) and are meant for
development/testing.
