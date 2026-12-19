# SilkTrail · 丝迹

SilkTrail is an experimental offline trail recorder and viewer for the Windows Steam build of *Hollow Knight: Silksong* 1.1.33404. It samples visited rooms, positions when readable, and selected inventory or milestone changes. It starts only after you click Start. It does not modify the game or saves, does not inject code, and does not start the game. It refuses unverified versions; an observation gap is not a route. It cannot reconstruct play before recording or prove every pickup or fight.

## Build and launch (Windows x64)

1. Open PowerShell in this directory and run `powershell -NoProfile -File .\build.ps1`. The script builds the authored x64 application with the built-in Windows .NET Framework 4.x compiler. No official game file is needed to compile.
2. Start `SilkTrail-local-build.exe` from this folder so the source viewers stay alongside it. For Steam's conventional install location, the exact executable and runtime fingerprints are checked automatically. For a custom installation, set `$env:SILKTRAIL_GAME_DIR = 'D:\Games\SteamLibrary\steamapps\common\Hollow Knight Silksong'` to your own game directory and start `.\SilkTrail-local-build.exe` in that same PowerShell session. Do not use administrator privileges for this tool. If access is denied or the game version doesn't match, stop.
3. The app writes its own JSONL records under `%LOCALAPPDATA%\SilkTrail\standalone`. View a recording by explicitly selecting its file in the offline viewer. Starting mid-game only records from that point. The scene-local viewer works without maps; the small bundled route geometry/labels in the regular viewer are explicitly synthetic demonstration data, not a map or your run.
4. For optional HD use, select your own copy of the supported local map or cache. A valid background is not proof of alignment. This source edition includes no built-in room calibration or geometry/point catalogue. Import a log with a supported native room-dimension witness, then use the manual calibration companion and choose its local profile to show the corresponding HD samples. Without suitable evidence it stays room-local. Offline file handlers never download map assets for you.

## Data you supply

Do not commit your traces, saves, map images or caches. This source snapshot intentionally excludes the Team Cherry map art, the RainingChain/IdoManti map and point dataset, private room projection data/calibration, and any personal files. Obtain optional local assets from their rights holders or your authorized installed game; nothing in this repository grants redistribution rights over those materials. Standard fingerprints, supported build numbers and the file schema are not asset payloads.

## Notices and limitations

Silksong belongs to Team Cherry. Optional community map art belongs to its respective authors. Adapted ASR and autosplitter source attributions and MIT terms are preserved in the included notices. No new project-wide license is declared for the original SilkTrail source in this snapshot. This source edition is not the same as a local, data-bearing build, and only source-era synthetic/viewer QA is claimed. No guarantee of compatibility with other platforms, game updates or another player's build.

Quick checks: the included `viewer.test.cjs` runs with Node.js. The test folder contains synthetic state/geometry only.
