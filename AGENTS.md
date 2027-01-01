# AGENTS.md — MWCoop / My Seasons Car

Co-op mod for **My Winter Car (MWC)** and **My Summer Car (MSC)**. One host owns the world; up to 16 guests join over
UDP or Steam and replay the host's state machine changes. This repo is the `handingslider/MWCoop` fork of
`Parricidium/MWCoop`; releases and auto-updates are published from this fork.

## Layout

| Path | What it is |
|---|---|
| `src/MWCoop/` | The mod (`MWCoop.dll`, C#). `Net/` transport/sessions, `Sync/` per-feature replication, `UI/` in-game menus, `Autotest.cs` hidden test scenarios. |
| `loader/` | `version.dll` proxy loader (C++/asm) injected next to the game exe. |
| `rt/` | `MWCoopRT.dll`, native D3D12 ray-tracing plugin + HLSL shaders. |
| `launcher/` | `MWCoop.exe`, C++ Win32 launcher (UI, lobby, install, updates, WebView2). Localized strings in `*.inc` (en/fr/ru/ar). |
| `editor/` | Map editor, C# net48 WinForms + WebView2 + three.js (`editor/ui/`). |
| `mods/` | Separate MSCLoader mods (`Showroom`, `Voyage`). |
| `assets/`, `resources.rsp` | Embedded mod assets; add new ones to `resources.rsp`. |
| `dist/` | Release tooling (`make-release.ps1`), package metadata, `versions.json` (generated). |
| `run/` | Local test/dev scripts (test instances, chaos relay, converters). Not shipped. |
| `docs/` | Design notes, API docs for mod authors (`docs/API.md`), roadmap, reviews. |
| `build/` | Build output only — ignored, never commit. |

## Build

Requirements: Windows, Visual Studio 2022 Build Tools (C++ x64), Windows SDK 10.0.26100 (DXC), .NET SDK 8, and a
local copy of one of the games.

```bat
build.cmd            :: everything: loader, RT plugin, mod, launcher, editor
run\build-mod.cmd    :: mod only (calls build.cmd with MWC_SANSLANCEUR=1)
run\compile-mod.cmd <outdir>
```

- `MWC_JEU` overrides the game directory (otherwise it probes the default Steam paths, MSC first).
- `MWC_RELEASE_GAME=msc` / `mwc` forces the mod build channel (`MSC_BUILD` define); without it the define follows the
  detected game. The same sources build for both games.
- The mod compiles with Roslyn in `-langversion:7.3` against Unity 5's .NET 3.5 assemblies (`mscorlib`,
  `UnityEngine`, `Assembly-CSharp`, PlayMaker). No newer C# features or BCL APIs; keep both channels compiling.
- The launcher and loader are x64; `build.cmd` hardcodes the VS Build Tools path and fails loudly if missing.

## Tests and checks

There is **no unit-test framework and no CI**. Verification is manual/scripted on a machine with the game installed:

- `run\make-testinstances.ps1 [-Msc] [-Count N]` creates isolated off-screen player instances under
  `D:\Games\COOPTEST\...`; `run\test.ps1 -Players N -Seconds S [-Msc]` copies `build\` in, runs them and prints
  log tails. Profiles, saves and the real game install are left untouched.
- Hidden in-game scenarios are driven by `[Test]` keys in `mwcoop.ini` (see `src/MWCoop/Autotest.cs`; e.g.
  `Autotest=mscmeca`, capture flags). Use them rather than adding test-only user flows.
- `run\test-fork-updates.ps1` checks the launcher's release selection offline against `build\MWCoop.exe`.
- `run\chaos.py` is a local UDP relay for loss/ordering/latency tests between host and guest.
- For pure C++/C# logic changes, rebuild both release channels where applicable and state what was actually run and
  what still needs an in-game check.

## Releases and versions — do not hand-edit

Release streams are separate: `mwc` (`mwc-X.Y.Z`), `msc` (`msc-X.Y.Z`), `lanceur` (`lanceur-X.Y.Z`), `outils`
(`outils-X.Y.Z`). Only `dist\make-release.ps1` should change version numbers and publish:

```powershell
dist\make-release.ps1 -Jeu mwc|msc|lanceur|outils -Version X.Y.Z [-Publier -Notes "..."]
```

- It stamps `src\MWCoop\Version.cs` (`Summer` / `Winter`) or `launcher\version.txt`, builds, packages, tags, writes
  `dist\versions.json`, creates the GitHub release and announces to Discord. Do not edit those files by hand, and do
  not run `-Publier` unless explicitly asked.
- Release notes format: French, `---`, English, `---`, Russian, `---`, Arabic (same bullets, one line each).
- `-Publier` requires a clean tree, `HEAD == origin/main`, and pushes the version commit before creating the release.
- The launcher's updater must only accept assets from this repository and the right game channel (`versions.json`
  caches GitHub release feed data; keep it scoped).
- Issues are disabled on GitHub; PRs/releases come from the `main` branch only. Keep commits focused and descriptive
  (history mixes French upstream messages and English fork messages).

## Conventions and gotchas

- **Language**: source comments and log messages are mostly French upstream — keep new comments/messages in French
  in existing French files, preserve date/review references. Public `CoopApi` names and XML docs are English (see
  `docs/API.md`; bump `CoopApi.Version` when adding API members). Launcher UI has 4 languages (`*.inc`), in-game
  menus en/fr/ru, README is English then French.
- **Always check the game for existing assets first**: before adding content (models, textures, materials, sounds,
  animations, prefabs, etc.), inspect the installed game's scenes and resources, not just the mod source. Check MSC
  and MWC separately when targeting both. Reuse or adapt suitable assets at runtime from the player's own game;
  never bundle extracted game data. Create or import new assets only when existing ones cannot meet the need.
  If you cannot inspect a target game, say so rather than assuming the asset is missing.
- **Never commit game data or secrets**: `*.assets`, `*.resource`, `ref/*` (except `ref/LISEZMOI.md`),
  `dist/discord-webhook.txt`, `launcher/discord.local.h`, `build/`, `dist/out/`, test captures, dumps. The repo has
  no `LICENSE` file — game content belongs to Amistech Games.
- **Sync model**: host is authority (save, time, weather, traffic); guests replay FSMs/actions. New synced behavior
  needs: authority check, late-joiner snapshot/resync, replay guard (`Replay.Depth`), bounds/NaN validation on
  network input, and must not spam reliable messages. Follow patterns in nearby `Sync/*.cs` files.
- **Performance matters**: the mod runs inside Unity 5 at 60 fps; avoid per-frame `GetComponentsInChildren`, LINQ or
  allocations in hot paths; spread heavy work across frames where the code already does.
- **Two games**: My Winter Car and My Summer Car share one source tree. Check both `#if MSC_BUILD` and runtime
  game checks (`Game.Name` / `IsMySummerCar`) when changing shared code; in-game names are MWCoop (MWC) and
  MSCoop (MSC).
- `launcher/launcher.cpp` is a large single file with `#include`-ed `.inc` modules; when adding UI text update all
  language files, and keep `launcher/discord.local.h` optional (never required to build).
- `dist/versions.json` is generated data, not source; edit release tooling instead.
