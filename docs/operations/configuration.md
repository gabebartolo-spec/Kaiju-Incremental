---
command: intake:document-config
verified: be6a27b1
sources:
  - unity/Assets/Editor/SliceBuild.cs
  - unity/Assets/Scripts/Game/SettingsApply.cs
  - unity/Assets/Scripts/Game/GameFlow.cs
  - unity/Assets/Scripts/Game/GameFlow.Paths.cs
  - unity/Assets/Scripts/GameLogic/PlayerSettings.cs
  - unity/Assets/Scripts/GameLogic/FirstLoad.cs
  - unity/Assets/Scripts/SliceData.cs
  - unity/Assets/StreamingAssets/*.json
  - unity/ProjectSettings/ProjectSettings.asset
  - unity/ProjectSettings/ProjectVersion.txt
  - unity/Packages/manifest.json
  - unity/SimTests/Program.cs
  - unity/native/build.bat
  - unity/.gitignore
  - tools/unity/build_release.py
  - tools/unity/bake_slice.sh
  - tools/unity/regen_sim.sh
  - tools/unity/typecheck/Typecheck.csproj
  - tools/build_release.py
  - tools/export_windows.sh
  - tools/run_tests.sh
  - tools/run_touched.py
  - tools/prepush.sh
  - tools/speed_gate.sh
  - tools/native_dll.sh
  - tools/wt_setup.sh
  - tools/ci_select_suites.py
  - tools/lint/push_gate.sh
  - tools/lint/prepush_picks.py
  - tools/lint/log_smoke.sh
  - .github/workflows/*.yml
  - project.godot
  - export_presets.cfg
  - autoload/settings.gd
  - version.txt
related: [architecture/api-reference.md, architecture/data-model.md, architecture/external-integrations.md, architecture/file-tree.md, security/security.md, domain/features.md, operations/analytics-events.md, system-description.md]
---
# Configuration

Kaiju Incremental is an offline Windows game. It is configured by JSON data files, the player's own settings file, launch flags and the Unity project settings that the build script forces; it reads no environment variable at run time. This doc maps those inputs for the Unity port, the build and test tooling around it, and the Godot game it ports from.

**Sources of truth (read these if this doc and the code disagree):**
- `unity/Assets/Editor/SliceBuild.cs`: the player settings every Unity build forces, and what the game build bundles.
- `tools/unity/build_release.py`: the Unity release (bake, build, stage, zip) and its environment inputs.
- `unity/Assets/Scripts/Game/SettingsApply.cs` and `unity/Assets/Scripts/GameLogic/PlayerSettings.cs`: how the player's settings and the window flags reach the engine.
- `unity/Assets/Scripts/Game/GameFlow.cs`: where data and the player folder are found at boot.
- `data/tuning.json` (with `data/schemas/`) and `unity/Assets/StreamingAssets/tuning.json`: the numbers.
- `.github/workflows/*.yml`: what CI runs and with which environment.
- `project.godot`, `export_presets.cfg`, `tools/build_release.py`: the Godot reference build.

> Related: the settings file's keys and validation are in [data-model.md](../architecture/data-model.md); every launch flag is an operation in [api-reference.md](../architecture/api-reference.md#command-line-flags-op-032-to-op-063) (OP-032 to OP-069, Godot OP-077 and OP-078); network use and CI services are in [external-integrations.md](../architecture/external-integrations.md); secrets and CI permissions are in [security.md](../security/security.md); the folder layout is in [file-tree.md](../architecture/file-tree.md). There is no setup runbook beyond `unity/README.md` and `docs/HANDOFF.md`.

## Environment model

There is one target: a Windows x64 Unity player, `KaijuRampage.exe`. There is no dev, staging or production split and no server. What changes between runs is decided by four things, none of them an environment variable:

| Concern | How it is determined | File |
|---|---|---|
| Editor or built player | `Application.isEditor`. A build starts fullscreen, the editor windowed (`SettingsApply.Boot` passes `!Application.isEditor` to `PlayerSettings.LoadSaved`) | `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.Boot` |
| Where data comes from | `GameFlow.DataRoot`: `StreamingAssets/res` when it holds a `data/` folder (a built player), else the repo root two levels above `Assets` (the editor) | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.DataRoot`, also `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.DataRoot` |
| Demo or full game | tuning `demo.enabled` in `data/tuning.json` (true at this commit, `demo.species` `["reptilian"]`). The build copies the file in, so the choice is fixed per build. No build flag selects it | `data/tuning.json` (`demo`), read by `unity/Assets/Scripts/Sim/Game/Demo.cs` |
| Developer, capture and test runs | Launch flags (`-flow-smoke`, any `-rampage-*`, `-windowed`, `-graphics`, ...). A release player honours every one | `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ReadFlags`, [api-reference.md](../architecture/api-reference.md#command-line-flags-op-032-to-op-063) |

There are no scripting define symbols (`scriptingDefineSymbols: {}` in `ProjectSettings.asset`) and the only `#if` in the game is `UNITY_STANDALONE_WIN && !UNITY_EDITOR` in `unity/Assets/Scripts/Game/QuietWindow.cs`. The game build uses `BuildOptions.None`, so it is not a Unity Development Build.

The Godot game makes the same editor-or-export split with `OS.has_feature("template")` (`autoload/settings.gd`), reads data from `res://`, and writes to `user://` under `Godot/app_userdata/Kaiju Incremental` (`config/custom_user_dir_name` in `project.godot`).

> Undetermined: what Unity resolves `Application.persistentDataPath` to on a player's PC is the engine's, from the company and product names (see [data-model.md](../architecture/data-model.md)). Whether a built player contacts Unity because of `submitAnalytics: 1` is unconfirmed (F-016, Open question 1). No secret is supplied to the game.

## Settings

### Environment variables

The shipped game, in both engines, reads none: the only `Environment.GetEnvironmentVariable` calls in `unity/` are in `unity/SimTests/Program.cs` and `unity/SimTests/IntakeGuard.cs`, and Godot's `OS.get_environment` appears only in `tests/` and `tools/unity/dump_sim_log.gd`. Everything below belongs to tooling: **54 distinct names**, in five groups (3 Unity build, 4 Godot build, 22 test, 16 developer gate, 9 CI). A name read by several scripts is counted once, in its first group.

Out of scope: the art-authoring scripts under `tools/blender/`, `tools/cascadeur/` and `tools/kaiju_skin/` read their own variables (`MT_RES`, `KAIJU_FIT_DATA`, `TOEFLAT` and others). They make assets and neither build nor run the game, so they are not listed.

**Unity build and release (3)**

| Setting | Controls | Source | Default | Required | Read in |
|---|---|---|---|---|---|
| `UNITY` | Path to `Unity.exe` for the batch build | env | `C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe` | Only when that path is wrong; the build stops with "no Unity at ... (set UNITY)" | `tools/unity/build_release.py` (`UNITY`) |
| `KAIJU_CROC` | Folder of the croc export for the slice bake | env (or `--croc`) | "" | Yes for a build: `tools/unity/build_release.py::build` stops without it. `bake_slice.sh` then writes only the city files | `tools/unity/build_release.py::main`, `tools/unity/bake_slice.sh` |
| `UnityEditorData` | The editor's `Data` folder the type check compiles against | MSBuild property (an environment variable of that name sets it) | `C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Data` | No | `tools/unity/typecheck/Typecheck.csproj` |

**Godot build and release, the reference (4)**

| Setting | Controls | Source | Default | Required | Read in |
|---|---|---|---|---|---|
| `GODOT` | The Godot binary | env | `godot`; `wt_setup.sh` falls back to `C:/kt/godotbin/godot` | When `godot` isn't on `PATH` | `tools/export_windows.sh`, `tools/run_tests.sh`, `tools/prepush.sh`, `tools/lint/log_smoke.sh`, `tools/wt_setup.sh` |
| `TEMPLATES` | Windows export templates folder | env | `$APPDATA/Godot/export_templates/<version>` | When templates live elsewhere | `tools/export_windows.sh` |
| `APPDATA` | Base for the `TEMPLATES` default; the scripts that start Godot overwrite it with a scratch folder for the child process | env | the OS's | No | `tools/export_windows.sh`, `tools/run_tests.sh`, `tools/unity/regen_sim.sh`, `tools/lint/log_smoke.sh` |
| `BUTLER_API_KEY` | The itch.io upload credential | env (secret) | none | Only for `--push` | `tools/build_release.py::push` |

**Test runs (22)**

| Setting | Controls | Source | Default | Required | Read in |
|---|---|---|---|---|---|
| `SIM_NATIVE` | `on`: fail if `kaiju_core.dll` is missing; `off`: C# passes only; unset: the DLL when present | env | unset | No (CI sets both) | `unity/SimTests/Program.cs::Program.Main`; set by `tools/run_touched.py::main` and `unity.yml` |
| `SIM_LOG_TEXT` | Folder for text logs of a failed golden replay | env | unset (none written) | No | `unity/SimTests/Program.cs::Program.Main`, `unity/SimTests/IntakeGuard.cs::IntakeGuard.Report` (must exist and hold no tracked file), `tools/unity/dump_sim_log.gd` |
| `KAIJU_NATIVE_REQUIRED` | `1`: a Godot native suite fails instead of skipping without the DLL | env | unset | No (CI sets `1`) | `tests/run_native_tests.gd` and four other `tests/run_*_tests.gd` |
| `EXTRAS_ONLY` | Run only the harness self-test | env | `0` | No | `tools/run_tests.sh` |
| `IMPORT_TIMEOUT` | Seconds for the project import | env | `600` | No | `tools/run_tests.sh` |
| `LANES` | Suites run at once | env | `1` | No | `tools/run_tests.sh` |
| `LOG_DIR` | Where suite logs go | env | a new temp dir | No | `tools/run_tests.sh` |
| `QUICK` | Skip the import | env | `0` | No | `tools/run_tests.sh` |
| `RUNNER_DIR` | Folder holding `run_<suite>_tests.gd` | env | `tests` | No | `tools/run_tests.sh` |
| `SPEED_GATE_WAITED` | Running total of speed-gate waits, printed at the end | env (set by `speed_gate.sh`) | `0` | No | `tools/run_tests.sh`, `tools/speed_gate.sh` |
| `SUITES_ONLY` | Skip the harness self-test | env | `0` | No | `tools/run_tests.sh`; set by `tools/run_touched.py` |
| `SUITE_TIMEOUT` | Seconds per suite | env | `900` | No | `tools/run_tests.sh` |
| `TIMINGS_FILE` | Write measured suite times there | env | "" | No | `tools/run_tests.sh` |
| `VERBOSE` | Print every suite's line | env | `0` | No | `tools/run_tests.sh` |
| `SIM_REGEN_APPDATA` | Scratch user folder for the golden regeneration | env | `$PWD/.godot/regen_appdata` | No | `tools/unity/regen_sim.sh` |
| `SMOKE_TIMEOUT` | Seconds per log-smoke run | env | `1200` | No | `tools/lint/log_smoke.sh` |
| `LOGS` | Keep the raw log-smoke logs there | env | a temp dir, removed | No | `tools/lint/log_smoke.sh` |
| `ONLY` | One log-smoke kind (`demo`, `rampage`, `street`, `audio`) | env | all | No | `tools/lint/log_smoke.sh` |
| `AUDIO_ARGS` | Extra arguments for the audio runs | env | "" | No | `tools/lint/log_smoke.sh` |
| `BEFORE_ENGINE` | A command that must succeed before each engine start | env | none | No | `tools/lint/log_smoke.sh` |
| `INTAKE_LOGS` | Folder for the intake layer logs | env | a new temp dir | No | `tools/intake/test.sh` |
| `GODOT_SUITE` | The Godot suite the intake unit layer runs | env | `campaign` | No | `tools/intake/test.sh` |

**Developer gates (16)**

| Setting | Controls | Source | Default | Required | Read in |
|---|---|---|---|---|---|
| `BASE` | Branch the change is compared with | env | `origin/main` | No | `tools/prepush.sh`, `tools/lint/push_gate.sh` |
| `RANGE` | Diff range for a dry run | env | `$BASE...HEAD` | No | `tools/prepush.sh` |
| `PREPUSH_DRY` | `1`: print the picked suites and exit | env | `0` | No | `tools/prepush.sh` |
| `SUITES` | Extra suites to run | env | "" | No | `tools/prepush.sh` |
| `PREPUSH_DEPTH` | How many files deep a suite is followed | env | `1` | No | `tools/lint/prepush_picks.py` |
| `NEW_REF` | The newer end of the range | env (set by `prepush.sh`) | none | No | `tools/lint/prepush_picks.py` |
| `BASE_REF` | The older end of the range | env (set by `prepush.sh`) | `origin/main` | No | `tools/lint/prepush_picks.py` |
| `SPEED_GATE` | Script that blocks while a speed run holds the PC | env | `C:/kt/wait_window.sh`; no file means no gate | No | `tools/speed_gate.sh` |
| `MIN_FREE_MB` | RAM floor before Godot starts | env | `6144`; `tools/intake/test.sh` passes `2048` when unset | No | `tools/speed_gate.sh` |
| `RAM_POLL_SECS` | Seconds between RAM reads | env | `5` | No | `tools/speed_gate.sh` |
| `FREE_RAM_CMD` | Command printing free RAM in MB | env | Windows free physical memory through PowerShell | No | `tools/speed_gate.sh` |
| `GPU_SLOT` | Wrapper for windowed Godot runs | env | `C:/kt/gpu_slot.sh` | No | `tools/wt_setup.sh` |
| `REF` | Branch whose CI DLL is compared | env | `origin/main` | No | `tools/native_dll.sh` |
| `KAIJU_NATIVE_CACHE` | Cache folder for CI DLLs | env | `$HOME/.cache/kaiju-native` | No | `tools/native_dll.sh` |
| `RUNS` | Recent CI builds searched | env | `12` | No | `tools/native_dll.sh` |
| `TMPDIR` | Scratch for a status file | env | `/tmp` | No | `tools/native_dll.sh` |

**CI (9)**

| Setting | Controls | Source | Default | Required | Read in |
|---|---|---|---|---|---|
| `GITHUB_ACTIONS` | Print errors as Actions annotations | runner | unset locally | No | `tools/run_tests.sh`, `tools/lint/cs_source.py`, `tools/lint/data_schemas.py`, `tools/lint/licence_register.py` |
| `GITHUB_STEP_SUMMARY` | Where the test summary is appended | runner | unset locally | No | `tools/run_tests.sh` |
| `GITHUB_REPOSITORY` | Repo for the `gh api` calls | runner | none | Yes in CI | `tools/ci_select_suites.py` |
| `GITHUB_RUN_ID` | This run, left out of the earlier-run search | runner | "" | No | `tools/ci_select_suites.py` |
| `GITHUB_OUTPUT` | Step outputs | runner | unset (printed) | No | `tools/ci_select_suites.py` |
| `GH_TOKEN` | `gh` authentication | workflow `env:` from `github.token` (secret) | none | Yes for the suite pick | `.github/workflows/tests.yml` |
| `GODOT_VERSION` | Godot version downloaded | workflow `env:` | `4.7.2` | Yes | `build.yml`, `capture.yml`, `release.yml` |
| `GITLEAKS_VERSION` | gitleaks release downloaded | workflow `env:` | `8.30.1` | Yes | `lint.yml` |
| `GITLEAKS_SHA256` | Checksum of that download | workflow `env:` | pinned in the file | Yes | `lint.yml` |

Step-level `env:` blocks in `tests.yml`, `pacing.yml` and `capture.yml` (`IS_DRAFT`, `PR_HEAD`, `ONLY`, `PLAN` and the like) only pass values between jobs and steps of one workflow; they are not inputs.

### Launch flags

31 Unity player flags, the framework's own player arguments, `-kaijuVersion` for the editor build and 2 Godot flags. Each is an operation in [api-reference.md](../architecture/api-reference.md#command-line-flags-op-032-to-op-063), which owns their meaning and defaults. Two touch configuration directly: `-windowed` (and `-flow-smoke`, and any `-rampage-*`) force a 1920x1080 window and block F11 (`SettingsApply.ForcedWindowed`), and `-graphics <level>` overrides the saved preset (F-027: quitting then saves it).

### Player settings (settings.json)

The 16 persisted keys plus key bindings, their types, ranges and validation are in [data-model.md](../architecture/data-model.md#settings-settingsjson-godot-settingscfg). Several defaults are not in the code but in tuning, read at use:

| Player setting | Unset value | Default comes from | Value at this commit | Read in |
|---|---|---|---|---|
| SFX volume | `-1` | `sfx.default_volume` | 0.9 | `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::Kaiju.Game.PlayerSettings.Sfx` |
| Camera motion | `-1` | `camera_shake.default_motion` | 1.0 | `PlayerSettings.Motion` |
| Frame cap | `-1` | `display.fps_default`; on a screen at least `display.graphics_default.min_height` tall, `graphics_default.large_fps` | 120; 60 at 2160 px and up | `PlayerSettings.Cap` |
| Frame cap choices | | `display.fps_caps` | 60, 120, 0 (unlimited) | `PlayerSettings.Caps` |
| Menus and pause cap | | `display.menu_fps` | 60 | `PlayerSettings.FrameCap` |
| Graphics level | `""` | `display.graphics_default.small` / `.large` (by `min_height`) | `high`; `medium` at 2160 px and up | `PlayerSettings.GraphicsLevel` |
| Graphics levels | | keys of `display.graphics` | `potato`, `low`, `medium`, `high`, `max` | `PlayerSettings.Levels` |
| Renamed level | | `display.graphics_renamed` | `balanced` becomes `medium` | `PlayerSettings.LoadSaved` |
| Reduce flashing strength | | `accessibility.flash_scale` | 0.3 | `PlayerSettings.FlashScale` |

Fixed in code: the volume default 0.8, the UI scale steps 1.0, 1.15 and 1.25 (`PlayerSettings.UI_SCALES`), the seven languages (`PlayerSettings.LANGUAGES`), and in `SettingsApply` the forced window of 1920x1080 (`WINDOW_WIDTH`, `WINDOW_HEIGHT`) and `VSYNC_MAX` 4. The game's graphics levels are tuning rows applied onto HDRP by `unity/Assets/Scripts/Game/GraphicsView.cs::GraphicsView.Apply`; the six Unity quality levels in `QualitySettings.asset` are never switched by the code.

### Data and tuning files

| File | Holds | Validated | Read by |
|---|---|---|---|
| `data/*.json` (10 files; `tuning.json` has 68 sections) | Content and balance, shared with Godot | `tools/lint/data_schemas.py` against `data/schemas/` (CI preflight, `prepush.sh`) | `unity/Assets/Scripts/Sim/Game/Content.cs::Kaiju.Sim.Content` through `S.FileAccess.Root`; entity details in [data-model.md](../architecture/data-model.md) |
| `data/i18n/strings.csv` | The text table | none | `GameFlow.Boot` (`Tr.Load`) |
| `unity/Assets/StreamingAssets/tuning.json` (84 keys) | Unity-only rampage, title and lab numbers (debris, aircraft, light matching, ...) | none (F-029) | `unity/Assets/Scripts/SliceData.cs::SliceData.LoadTuning`, `JsonUtility` into `Tuning`; a key missing from the file takes the C# field initializer |
| `unity/Assets/StreamingAssets/fire.json` | Fire numbers ported from `scenes/fire.gd` | none | `unity/Assets/Scripts/Fires.cs` |
| `version.txt` | The release version (`0.1-demo`) | `tools/lint/tests/test_godot_mirror.py` keeps it equal to `project.godot`'s `config/version` | `tools/unity/build_release.py::project_version`, `SliceBuild.BuildVersion` |

Config sources that disagree:

- **Two version values.** `version.txt` says `0.1-demo` and reaches the player as `res/version.txt` (`unity/Assets/Scripts/GameLogic/FeedbackReport.cs::Kaiju.Game.FeedbackReport.BuildVersion`). Unity's `Application.version` is `bundleVersion: 1.0` in `ProjectSettings.asset`, which no build step changes. The first-load note keys on the second one (F-028). Godot's export preset has a third, `application/file_version` and `product_version` `0.1.0.0`.
- **StreamingAssets tuning defaults.** Six `Tuning` field initializers differ from the file (`debris_keep_every` 2 vs 8, `debris_burst` 7 vs 1.5, `debris_up` 5 vs 1.5, `debris_scatter` 4 vs 1, `debris_size` 0.11 vs 0.25, `debris_tint_mix` 0.55 vs 0.3). The file wins while the key is present. `settle_per_tick` (2) has no key and no reader (F-029).

### Unity project settings

`SliceBuild.SetupPlayer` sets 14 player settings on every build, whatever the committed asset says:

| Setting | Value |
|---|---|
| Colour space | Linear |
| Default graphics APIs | off; Direct3D 12 only (Windows x64) |
| Frame timing stats | on |
| Scripting backend | Mono |
| Fullscreen mode | Windowed (the game then switches; see Environment model) |
| Default screen size | 1920 x 1080 |
| Resizable window | on |
| Run in background | on |
| Product name | `Kaiju Unity Slice` (names the persistent data folder) |
| Company name | `Kaiju Incremental` |
| Splash screen | off |
| Input handler | `activeInputHandler` 0, the old Input Manager |

`SetupRendering` creates or reuses `Assets/Settings/SliceHdrp.asset` as the default and quality pipeline and registers the AgX and post-fx passes. The committed `ProjectSettings.asset` already holds the same values. Settings no build step touches: `bundleVersion` 1.0, `useDeterministicCompilation` 1, `allowUnsafeCode` 0, `submitAnalytics` 1 (F-016). The editor version is `6000.3.23f1` (`ProjectVersion.txt`). Packages are pinned in `unity/Packages/manifest.json` and `packages-lock.json` and listed in [external-integrations.md](../architecture/external-integrations.md).

### Godot reference

`project.godot`: name `Kaiju Evolution`, `config/version` `0.1-demo`, main scene `res://scenes/main.tscn`, six autoloads (`Rng`, `GameData`, `EventBus`, `SaveSystem`, `Settings`, `Debug`), a 1920x1080 viewport with `canvas_items` stretch, `vsync_mode` 2, and GDScript warnings for untyped and unsafe code raised to errors. `autoload/debug.gd` has one switch, `verbose`, off. The player's settings are `user://settings.cfg` with the same sections and keys as Unity's file. Godot differs from Unity in reading its version from `project.godot` and in having no first-load mark.

## Secrets

The game holds no secret. The tooling uses two credentials, named here only; [security.md](../security/security.md#secrets-and-attestation) owns their handling.

- `BUTLER_API_KEY`: in the developer's environment, read by `butler` itself, needed only by `tools/build_release.py --push`. The Unity release script has no upload step.
- `GH_TOKEN`: GitHub's per-run `github.token`, set in a `tests.yml` step.

No workflow references `secrets.`, and no secret is hardcoded in the files this doc covers. The Unity editor licence lives with the local Unity install, outside the repo.

## Build / deploy profiles

| Profile | Selected by | Differences | Notes |
|---|---|---|---|
| Unity game build | `-executeMethod SliceBuild.BuildRampage [-kaijuVersion <v>]` (OP-067), usually through `tools/unity/build_release.py` | Copies every `data/**/*.json`, `strings.csv`, the version, the carved models and the run-time assets into `StreamingAssets/res`, fonts into `Assets/Resources/Fonts`; makes `Assets/Game.unity` holding `GameFlow` alone (F-013); builds `Build/KaijuRampage.exe` | Run locally only: no workflow builds the Unity player. Without `-kaijuVersion` it reads `version.txt`, else "unversioned" |
| Unity release zip | `KAIJU_CROC=<dir> python tools/unity/build_release.py` (`--skip-build` stages an existing build) | Licence lint with `--release`, `git lfs pull`, `bake_slice.sh`, the batch build; the log must say "rampage: build Succeeded" with no `error CS`; stages `dist/KaijuEvolution-<v>-windows-unity.zip` with the exe, `UnityPlayer.dll`, the crash handler and `KaijuRampage_Data` | Ships whatever `kaiju_core.dll` is on the PC (F-024). Never uploads |
| Unity slice build (U4) | `-executeMethod SliceBuild.Build`, menu Slice/Build (OP-065) | `Assets/Slice.unity` with `SliceGame`; `Build/KaijuSlice.exe` | The release leaves it out. `SliceBuild.Setup` runs the setup only, `SliceBuild.Ping` proves the editor starts |
| Native core (Unity) | `unity\native\build.bat` | MSVC `/O2 /GL /MT`, C++17, `kaiju_core.cpp` and `kaiju_sim.cpp` into `Assets/Plugins/x86_64/kaiju_core.dll` (git-ignored) | Needs Visual Studio, found with `vswhere` |
| Godot release zip | `python tools/build_release.py` | `export_windows.sh --release` ("Windows Desktop" preset: embedded pack, console wrapper, excludes `tests/*`, `tools/*`, `data/schemas/*`, `docs/*` and others), `pck_check.py`, stage `dist/KaijuEvolution-<v>-windows.zip` | `--push <user/game>` with `BUTLER_API_KEY` uploads |
| CI | workflow triggers below | Godot and C# checks; the Godot exe and DLL artifacts | No workflow uses a repository secret |

CI workflows:

| Workflow | Runs on | Does |
|---|---|---|
| `unity.yml` | every PR, push to main | `gd2cs.py --check`, `build.bat`, SimTests with `SIM_NATIVE=on` then `off`, `bake_slice.sh assets/kaiju/reptilian_adult`, `check_core.py` (windows-latest, Python 3.11, .NET 10) |
| `tests.yml` | PRs (not drafts), push to main, dispatch | Godot preflight and sharded suites; sim suites on PRs, engine suites on main |
| `lint.yml` | PRs | doc caps, project lints, gdlint, gitleaks, licence register |
| `build.yml` | push to main (not `docs/**`, `**/*.md`, `unity/**`, `tools/unity/**`), dispatch | Godot Windows export and a headless launch |
| `release.yml` | `v*` tags, dispatch | the Godot release zip as an artifact; no upload |
| `native-cache.yml` | push to main touching `native/**`, dispatch | caches the Godot native build |
| `pacing.yml` | `pacing-run/**` branches, dispatch | the balance run |
| `capture.yml` | dispatch only | renders a capture script under xvfb (not audited here) |

## Library security settings

None apply. The project installs no authentication, account, token, admin, API framework, CORS or rate-limit library. `unity/Packages/manifest.json` lists Burst, Collections, Mathematics, `com.unity.pipeline`, HDRP, Shader Graph, uGUI, VFX Graph and built-in engine modules (including `unitywebrequest`, which no game code calls; see [external-integrations.md](../architecture/external-integrations.md)). The Godot side uses only the engine and the project's own GDExtension. The settings that bear on security in this repo are the CI permissions and the secret scan, covered in [security.md](../security/security.md).

## Security settings: test versus deployed

Test settings: `unity/SimTests/Program.cs` (dotnet, no Unity) with `SaveCheck` and `LoadingCheck` pointing `UserDir.Root` at temp folders; the `-flow-smoke` run (`unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBoot`); the Godot suites through `tools/run_tests.sh`. Deployed settings: the player `SliceBuild.BuildRampage` builds, selected by running that build. There are no web controls (debug pages, CORS, hosts, cookies, CSRF, password rules, mail); the rows are the settings that do differ.

| Setting | Test value | Deployed value | Differs | Effect on tests |
|---|---|---|---|---|
| Data root | the repo (`FileAccess.Root = repoRoot`) | `StreamingAssets/res`, copied at build | yes | No test proves the copy is complete; `tools/unity/build_release.py::stage` checks only that `res/data` and `res/version.txt` exist |
| Player folder | temp folders (SimTests), `temporaryCachePath/<smoke dir>` (`-flow-smoke`), scratch `APPDATA` (Godot) | `Application.persistentDataPath` | yes | The real folder's permissions and location are not exercised |
| Native DLL | `SIM_NATIVE` on and off, DLL built from `unity/native` in CI | whatever `kaiju_core.dll` is on the build PC | yes | The shipped DLL is never tested (F-024) |
| City seed | `SaveFile.PinnedSeed` 0 (smoke) or pinned per check | random per save (`SaveFile.FreshSeed`) | yes | Intended: replays are deterministic |
| Window | forced windowed 1920x1080 (`-flow-smoke`, `-rampage-*`), or no window | fullscreen at the desktop's size, F11 toggles | yes | Window switching is not covered by any automated run |
| Version passed to the first-load mark | `"1.0"` then `"1.1"` in `LoadingCheck.FirstLoads` | `Application.version`, always `1.0` | yes | The check passes while the shipped note never returns (F-028) |
| Launch flags honoured | yes | yes | no | A player can start any developer mode ([security.md](../security/security.md)) |
| Development build | n/a (no Unity in SimTests) | no (`BuildOptions.None`) | n/a | none |
| Unity analytics | n/a | `submitAnalytics: 1`, effect unconfirmed | n/a | Open question 1 (F-016) |

## Scripts

| Script | Command | Purpose |
|---|---|---|
| Unity release | `KAIJU_CROC=<dir>/reptilian_adult python tools/unity/build_release.py` | Bake, build, stage and zip the Unity player |
| Unity build only | `Unity.exe -batchmode -quit -projectPath unity -executeMethod SliceBuild.BuildRampage -logFile <log> -kaijuVersion <v>` | What the release script runs |
| Slice bake | `bash tools/unity/bake_slice.sh [<croc dir>] [--out=<dir>]` | Writes the git-ignored `StreamingAssets/slice/` with no Godot |
| Native DLL | `unity\native\build.bat` | Builds `kaiju_core.dll` for Unity |
| C# sim checks | `dotnet run --project unity/SimTests -c Release` | Golden replays and checks (as CI's `sim-csharp`) |
| Regenerate the C# sim | `bash tools/unity/regen_sim.sh` | `gd2cs.py` output and golden logs from `sim/` |
| Type check | `bash tools/unity/typecheck.sh` | Compiles `Assets/Scripts` against the editor's assemblies; needs `unity/Library` |
| Touched tests | `python tools/run_touched.py [--list] [--engine]` | The suites nearest a change, SimTests included (CLAUDE.md, D-403) |
| Intake test layers | `bash tools/intake/test.sh <unit\|integration\|e2e\|all>` | SimTests off and on, the tool tests, the native build, slice bake and core digests, one Godot suite and the Godot demo smoke; the Unity `-flow-smoke` is reported BLOCKED, and no workflow runs it (F-030) |
| Godot suites | `tools/run_tests.sh [suites]` | Every Godot check CI runs |
| Pre-push | `tools/prepush.sh`, `tools/lint/push_gate.sh` | Lints, picked suites and the Unity type check before a push |
| Data schemas | `python tools/lint/data_schemas.py` | Checks `data/*.json` against `data/schemas/` |
| Godot release | `python tools/build_release.py [--skip-export] [--push <user/game>]` | Export, stage and zip the Godot game |
| Status board | `python tools/status.py` | Generates `docs/STATUS.md` |

## Local dev setup

1. Install the Unity editor `6000.3.23f1` at the default Hub path (or set `UNITY` and `UnityEditorData`), .NET 10, Python 3.11 or newer, Git LFS, bash and Visual Studio with the C++ tools. Run `git lfs pull`.
2. Build the native core: `unity\native\build.bat`.
3. Bake the slice: `bash tools/unity/bake_slice.sh <dir>/reptilian_adult` (or set `KAIJU_CROC`). Without a croc, only the city files are written.
4. Open `unity/` in the editor. Play reads `data/` from the repo and saves under the persistent data path, windowed.
5. For a player: `python tools/unity/build_release.py`. No secret is needed; `BUTLER_API_KEY` matters only for the Godot upload.

For the Godot reference, set `GODOT`, and for an export the templates (`TEMPLATES`); CLAUDE.md routes windowed runs through `C:/kt/gpu_slot.sh`.

## Gotchas for implementers

1. **Editor and player read different data.** The editor reads `data/` live; a player reads the copy made at build time. A change to `data/` needs a rebuild, and a player missing `StreamingAssets/res/data` falls back to a folder two levels above its `_Data` folder.
2. **Demo or full game is a data value.** Flip `demo.enabled` in `data/tuning.json` and rebuild; no build option exists (see Open question 3 for Endless).
3. **`Application.version` is not the release version.** It stays `1.0`. Use `FeedbackReport.BuildVersion` for anything that must change per release (F-028).
4. **The product name places the saves.** Changing `productName` or `companyName` in `SliceBuild.SetupPlayer` moves every player's saves and settings to a new folder.
5. **The build rewrites settings.** `SliceBuild` overwrites the 14 player settings and the build scene list on every build, so an edit made in the editor's Player Settings window is lost unless it is made in `SetupPlayer`.
6. **Two tuning files.** Unity-only numbers go to `StreamingAssets/tuning.json`, which has no schema and falls back to C# initializers that differ (F-029). Shared numbers go to `data/tuning.json`.
7. **Release players honour developer flags.** `-flow-smoke` and `-rampage-*` change the player folder, window and pacing in a shipped exe.
8. **Nothing in CI builds the Unity player.** `unity.yml` checks the sim and the DLL; the view code is only type-checked locally (`push_gate.sh`).

## Accuracy audit

2026-12-03, against `be6a27b1` on `intake/2026-12-03`.

- **Environment variables:** `git grep` for `GetEnvironmentVariable`, `os.environ`, `os.getenv`, `OS.get_environment` and `${{ env.|secrets.|vars. }}` across `*.cs`, `*.py`, `*.gd`, `*.yml`, `*.sh`, `*.bat`; every `${NAME:-default}` and `$NAME` in the shell scripts listed, and each name checked as read from outside (assigned-only variables dropped). 52 names counted once each. `Typecheck.csproj` and `SliceBake.csproj` read for MSBuild properties.
- **Player settings:** `PlayerSettings.cs` and `SettingsApply.cs` read in full; tuning values read from `data/tuning.json` with Python. `GraphicsView` header read; `QualitySettings.` grepped (only `vSyncCount` is set).
- **Data roots and version:** `GameFlow.Boot`, `GameFlow.DataRoot`, `RampageGame.DataRoot`, `GameFlow.SmokeBoot`, `FeedbackReport.BuildVersion`, `SliceBuild.WriteVersion` and `BuildVersion` read; `Application.version` grepped (two uses, both in `Loading.cs`).
- **StreamingAssets tuning:** the `Tuning` class's 79 fields parsed and compared with the file's 84 keys by script; six differ, `settle_per_tick` has no key and no reader. `data_schemas.py` run: "10 data files match their schemas".
- **Build profiles:** `SliceBuild.cs`, `tools/unity/build_release.py`, `tools/build_release.py`, `export_windows.sh` (header and variables), `build.bat`, `export_presets.cfg` and the `ProjectSettings.asset` keys named above read; each workflow's `on:` and workflow-level `env:` read.
- **Test versus deployed:** `Program.Main`, `SaveCheck` (temp root), `LoadingCheck.FirstLoads`, `SaveFile.FreshSeed` and `ClassDB.UseNative` read.
- **Not checked:** `tools/capture/` (capture-gate hook; `capture.yml` read for its trigger only); a built player; the art-authoring scripts (out of scope, director 2026-12-03); repository settings on GitHub.
- **No secret value** appears in this doc; the two credentials are named with their storage only.
- **Human-voice pass:** by hand.
- **Findings raised:** F-028, F-029. Cited: F-013, F-016, F-024, F-027.

2026-12-03, `intake:testing-setup`: `tools/intake/test.sh` added two test variables (`INTAKE_LOGS`, `GODOT_SUITE`; 52 names became 54) and a `MIN_FREE_MB` default of 2048, and a row in Scripts. `unity/SimTests/Program.cs` now reads `SIM_LOG_TEXT` in the intake guard too (`unity/SimTests/IntakeGuard.cs::IntakeGuard.Report`), which stops the run when the folder is missing or holds tracked files.
