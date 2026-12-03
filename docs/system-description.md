---
command: intake:create-system-description
verified: a3739ce7
sources:
  - unity/Assets/Scripts/*.asmdef
  - unity/Assets/Scripts/Sim/*.asmdef
  - unity/Assets/Scripts/Game/GameFlow.cs
  - unity/Assets/Scripts/Rampage/RampageGame.cs
  - unity/Assets/Scripts/Sim/Game/RampageSim.cs
  - unity/Assets/Scripts/GameLogic/SaveFile.cs
  - unity/Assets/Scripts/GameLogic/UserDir.cs
  - unity/Assets/Scripts/GameLogic/FeedbackReport.cs
  - unity/Assets/Editor/SliceBuild.cs
  - unity/native/build.bat
  - tools/unity/build_release.py
  - .github/workflows/*.yml
  - project.godot
related: [architecture/file-tree.md, architecture/data-model.md, architecture/external-integrations.md, architecture/api-reference.md, domain/features.md, domain/user-model.md, domain/glossary.md, security/security.md, security/authorization.md, flows/user-flow.md, operations/configuration.md, operations/analytics-events.md]
---
# System Description

Kaiju Incremental is an offline, single-player Windows game: the player grows a kaiju between short rampages through a seeded voxel city and spends the biomass they bank on an evolution tree. This document describes the Unity 6000.3.23f1 HDRP port as the system, with the Godot 4.7.2 game it ports from as the reference (D-470, D-472; scope ruling 2026-12-03).

**Sources:** the intake docs under `docs/` (listed in `related:` and named per section), the spec index [specs/INDEX.md](specs/INDEX.md) and its one completed spec, `baseline`. **Last updated:** 2026-12-03 at a3739ce7

## 1. Purpose and scope

*Sources: [README.md](README.md), [domain/features.md](domain/features.md), [architecture/file-tree.md](architecture/file-tree.md).*

The game is one local process with no server, no accounts and no network calls of its own. A run goes title, creation lab, globe, rampage, results, evolution tree, and around again until the demo ends. The features, area by area, are in [features.md](domain/features.md); the journeys are in [flows/user-flow.md](flows/user-flow.md).

The repo holds two engines over the same `data/` and `assets/`:

- **The Unity port** (`unity/`, `unity/native/`, `tools/unity/`) is the system described here. It plays the whole loop with saves, but no workflow builds it and it has not been released (section 8).
- **The Godot game** (`sim/`, `scenes/`, `autoload/`, `native/`, `tests/`) is the reference. It is the build CI exports and releases, and it takes bug fixes only until the switch ([U6_SWITCH.md](U6_SWITCH.md)).

The project's hard rules shape the architecture: no runtime AI, a deterministic and seeded sim, the sim as the only authority over outcomes, and content and balance kept in `data/` ([CLAUDE.md](../CLAUDE.md)).

## 2. Components

*Sources: [architecture/file-tree.md](architecture/file-tree.md), [architecture/api-reference.md](architecture/api-reference.md), [architecture/external-integrations.md](architecture/external-integrations.md), [operations/configuration.md](operations/configuration.md).*

```mermaid
flowchart TB
  subgraph Player["Unity player: KaijuRampage.exe (one process)"]
    Flow["GameFlow + screens (Game/)"]
    Hud["HUD + audio (Game/Hud, Game/Audio)"]
    Rampage["RampageGame + views (Rampage/)"]
    Logic["Kaiju.Game rules (GameLogic/)"]
    Sim["Kaiju.Sim: RampageSim (Sim/Game, generated) + Sim/Runtime"]
    SliceShared["Slice shared code (Scripts/*.cs: City, Croc, SliceData, Native)"]
    Core["kaiju_core.dll (unity/native)"]
  end
  subgraph Stores["Files"]
    Res[("StreamingAssets/res: data/, strings, assets")]
    SliceFiles[("StreamingAssets/slice + tuning.json, fire.json")]
    User[("User folder: save slots, settings.json, first_load_done, reports/")]
  end
  subgraph Tooling["Build and test tooling"]
    Gd2cs["tools/unity/gd2cs.py"]
    Bake["tools/unity/bake_slice.sh + slicebake"]
    Build["SliceBuild.BuildRampage via tools/unity/build_release.py"]
    SimTests["unity/SimTests (.NET 10)"]
    CI["GitHub Actions (8 workflows)"]
  end
  subgraph Godot["Godot reference (wired in the Godot release)"]
    GSim["sim/*.gd"]
    GScenes["scenes/ + autoload/"]
    GCarve["kaiju_carve GDExtension (native/)"]
  end
  SliceScene["SliceGame / Slice.unity (U0-U3 slice)"]

  Flow --> Logic
  Flow --> Rampage
  Flow --> Hud
  Rampage --> Sim
  Rampage --> SliceShared
  Rampage --> Hud
  Sim -->|"P/Invoke, KaijuNative"| Core
  SliceShared -->|"P/Invoke, Native"| Core
  Logic --> User
  Flow --> Res
  Sim --> Res
  SliceShared --> SliceFiles
  GSim -->|"translated by"| Gd2cs
  Gd2cs --> Sim
  Bake --> SliceFiles
  Build --> Res
  SimTests --> Sim
  SimTests --> Logic
  CI --> SimTests
  CI --> GScenes
  GScenes --> GSim
  GScenes --> GCarve
```

Status follows three labels: `wired` is on a running path (the player's, or a CI or release job), `built, not wired` has code but nothing on such a path calls it, `planned` is named only by an outstanding spec. No outstanding spec exists, so nothing here is `planned`.

| Component | What it does | Status |
|---|---|---|
| `GameFlow` and screens (`unity/Assets/Scripts/Game/`) | The only object in the game scene. Holds the flow state (`Title`, `Creation`, `Globe`, `Rampage`, `Results`, `Tree`, `DemoEnd`), shows one screen per state and makes every save write from the menus (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow`) | wired |
| HUD and audio (`Game/Hud/`, `Game/Audio/`) | The rampage HUD and the sound host, reading sim events | wired |
| `RampageGame` and views (`unity/Assets/Scripts/Rampage/`) | Runs one rampage: steps the sim at a fixed 1/60 s tick and fans each event to the views (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame`) | wired |
| `Kaiju.Game` rules (`unity/Assets/Scripts/GameLogic/`) | Engine-free rules: save slots, settings, key binds, menu rows, HUD text, results, the tree, the feedback report (`unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile`) | wired |
| `Kaiju.Sim` (`unity/Assets/Scripts/Sim/`) | The headless sim. `Sim/Game` is generated from `sim/*.gd` by `tools/unity/gd2cs.py` and is never edited by hand; `Sim/Runtime`, `Rng.cs` and `GodotHash.cs` give GDScript's meaning in C#. `noEngineReferences: true` keeps Unity out (`unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim`) | wired |
| Slice shared code (`unity/Assets/Scripts/*.cs`) | City, croc, debris, fires and voxel body code from the U0-U3 slice that the rampage reuses; `SliceData` reads the baked slice files | wired |
| `kaiju_core.dll` (`unity/native/`) | Our C++17 core: carving, islands, toppling, meshing, debris, settle and water. 25 C exports, reached through two facades, `Native` for views and `KaijuNative` for the sim. Git-ignored, built by `unity/native/build.bat` (F-024) | wired |
| `SliceGame`, `Slice.unity` (`unity/Assets/Scripts/SliceGame.cs::SliceGame`) | The U0-U3 slice scene, built by `SliceBuild.Build` into `KaijuSlice.exe`. The release leaves it out | built, not wired |
| Content and assets (`StreamingAssets/res/`) | `data/**/*.json`, `data/i18n/strings.csv`, the version and the run-time assets, copied in by `unity/Assets/Editor/SliceBuild.cs::SliceBuild.BuildRampage`. The editor reads the repo's `data/` instead | wired |
| Slice files and slice tuning (`StreamingAssets/slice/`, `tuning.json`, `fire.json`) | The baked city block and croc rig, skin and clips (git-ignored, made by the bake); two tracked JSON files of slice-only numbers with no schema (F-029) | wired |
| User folder (`Application.persistentDataPath`) | Save slots `save_slot_{n}.json` (v6), `settings.json`, `first_load_done` (F-028), `reports/`. Every save and settings write goes through `unity/Assets/Scripts/GameLogic/UserDir.cs::Kaiju.Game.UserDir.WriteText` | wired |
| `tools/unity/gd2cs.py` | Translates `sim/*.gd` into `Sim/Game` (110 files from 111); CI's `gd2cs.py --check` fails when the output is stale | wired |
| `tools/unity/bake_slice.sh` + `slicebake/` | Writes `StreamingAssets/slice/` without Godot; run by CI and by the release script | wired |
| `tools/unity/build_release.py` | Licence lint, LFS pull, bake, batch build through `SliceBuild.BuildRampage`, then a zip in `dist/`. Run on a PC only; never uploads | wired |
| `unity/SimTests` | .NET 10 console runner: the C# sim and `GameLogic` against Godot's golden outputs, plus 37 named `Rampage/` files and the intake checks. Does not build `Game/` (F-030) | wired |
| `Kaiju.Sim.Verify` (`unity/Assets/Scripts/Sim/Verify/SimLog.cs::Kaiju.Sim.SimLog`) | Editor-only assembly that replays Godot's sim logs tick by tick; compiled by SimTests | wired |
| GitHub Actions (`.github/workflows/`) | 8 workflows: the C# sim job, Godot suites, lints, the Godot export and release zip, caches, pacing and capture | wired |
| Godot `sim/`, `scenes/`, `autoload/` | The reference game: headless sim, presentation and six autoloads (`project.godot`) | reference, wired in the Godot release |
| Godot `kaiju_carve` GDExtension (`native/`) | The reference game's C++ core, 7 classes | reference, wired in the Godot release |

The Unity runtime rows are `wired` because they sit on the path of the player `SliceBuild.BuildRampage` builds. Two limits apply to that label: CI compiles only `Sim/`, `GameLogic/` and 37 `Rampage/` files, so `Game/` and most of `Rampage/` compile only in a local editor, and no script or workflow runs the Unity player (F-030); the build players receive today is the Godot one.

There is no service, queue or cache beyond the Godot reference's `user://facade_cache` ([data-model.md](architecture/data-model.md)). Owner plans that would change this picture (U4 look polish, U5 game flow, the U6 switch) are in [HANDOFF.md](HANDOFF.md) and [U6_SWITCH.md](U6_SWITCH.md); they are not specs and are not drawn here.

## 3. Data flow

*Sources: [architecture/data-model.md](architecture/data-model.md), [architecture/api-reference.md](architecture/api-reference.md) (OP-026 to OP-031, OP-082 to OP-096), [flows/user-flow.md](flows/user-flow.md), [domain/user-model.md](domain/user-model.md), [operations/analytics-events.md](operations/analytics-events.md).*

```mermaid
flowchart LR
  Data[("data/ in the repo")] -->|"SliceBuild.BuildRampage copies"| Res[("StreamingAssets/res")]
  Bake["bake_slice.sh"] --> Slice[("StreamingAssets/slice")]
  Res -->|"Content load"| SimData["Kaiju.Sim.Content"]
  Save[("save_slot_n.json")] -->|"SaveFile.LoadGame"| Flow["GameFlow"]
  Settings[("settings.json")] -->|"PlayerSettings.LoadSaved"| Flow
  Flow -->|"RunStart.Prepare: RunRequest"| Rampage["RampageGame"]
  Input["Keyboard, mouse, XInput pad"] --> Rampage
  Slice -->|"SliceData.LoadJson"| Rampage
  SimData --> Sim["RampageSim.Step, seeded by Seeds.Make"]
  Rampage -->|"input each tick"| Sim
  Sim -->|"event stream"| Views["Views, HUD, audio"]
  Sim -->|"RunTally.Result"| Flow
  Flow -->|"SaveFile.Bank, SaveFile.SaveGame"| Save
  Flow -->|"quit: settings only"| Settings
  Views -->|"FeedbackReport.Write"| Reports[("reports/stamp: report.txt, screenshot.png")]
  Flow -.->|"Application.OpenURL, player starts it"| Shell["Browser (itch page), file manager"]
```

- **In.** Content and balance enter at build time: the build copies `data/` into `StreamingAssets/res`, and the bake writes the slice files. At run time the game reads the save slots and `settings.json` from the user folder, and input from the keyboard, mouse and an XInput pad.
- **Through.** `RunStart.Prepare` builds a `RunRequest` from the save (`unity/Assets/Scripts/GameLogic/RunStart.cs::Kaiju.Game.RunStart.Prepare`), which is never written to disk. `RampageGame` steps `RampageSim` at a fixed tick; the sim decides every outcome and returns events that the views draw and never write back (OP-031). The sim's randomness comes from named seeded streams (`unity/Assets/Scripts/Sim/Game/Seeds.cs::Kaiju.Sim.Seeds.Make`).
- **Stored.** When a run finishes, `GameFlow.OnFinished` banks part of the result (`unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Bank`) and saves the slot. Menu actions save the slot too (OP-082 to OP-096). Writes are atomic: a temp file swapped in. Quitting mid-rampage saves settings only and banks nothing from that run ([Open question 5](intake-findings.md#open-questions)).
- **Out.** Nothing leaves the machine on the game's own initiative. The two shell hand-offs open the itch page in the browser and the report folder in the file manager when the player presses the button. Whether a built player contacts Unity because of `submitAnalytics: 1` is unconfirmed (F-016, [Open question 1](intake-findings.md#open-questions)).

**Personal data.** The game has no accounts and no identifiers ([analytics-events.md](operations/analytics-events.md)). The only personal data it handles is in a feedback report the player chooses to write: their typed text (capped at tuning `feedback.max_chars`), a screenshot, and the machine's OS, GPU name and resolution (`unity/Assets/Scripts/GameLogic/FeedbackReport.cs::Kaiju.Game.FeedbackReport.Facts`). It stays in the user folder. Saves and settings hold game progress and preferences only.

Open findings on this flow: F-014 (`noise_log` never written), F-016, F-029 (slice tuning outside `data/`).

## 4. Security architecture

*Sources: [security/security.md](security/security.md), [security/authorization.md](security/authorization.md), [operations/configuration.md](operations/configuration.md).*

- **Authentication.** None. There are no accounts, sessions or tokens; the save belongs to whoever runs the game under that Windows user. The director has ruled that the unsigned save is the player's own, so editing it changes only that player's progress.
- **Authorization.** No authorization layer. Operations are gated by state checks at the screens (and in the handler for `UpgradeTree.Buy` and `Campaign.Conquer`); [authorization.md](security/authorization.md) holds the 96-row access matrix, and every cell is a SimTests row.
- **Input hardening.** Inside the game, checks keep a bad file from crashing it rather than guard a boundary: atomic writes, a non-throwing JSON read, the save version gate (versions 1 to 6), and clamps and allow-lists on every setting. The JSON parser has no nesting limit, so a deeply nested save or settings file crashes the game at the title (F-032). A bad numeric launch flag throws (F-018). The shipped player honours every developer flag.
- **Native boundary.** `kaiju_core.dll` caps what it writes into output buffers, but can't check the sizes its caller passes. The release ships whatever DLL is on the build PC, unchecked (F-024).
- **Secrets.** The game holds none. Tooling uses `GH_TOKEN` (from `github.token`), `BUTLER_API_KEY` (Godot upload only), the Unity licence and the developer's `gh` login, by name only. No workflow references a repository secret.
- **Encryption and signing.** None: no encryption of saves or settings, no code signing of the exe or the DLL, no integrity check on the install folder.
- **CI controls.** Each workflow sets `permissions: contents: read` (plus two read scopes in `tests.yml`); gitleaks scans each PR's commit range; the licence lint guards `assets/`, `unity/Assets/` and `unity/native/` on PRs and before a Unity release.

Open security-relevant findings: F-016, F-018, F-024, F-025 (licence lint skips `tools/`), F-026 (Godot download unchecked, actions tag-pinned, pip not exact-pinned), F-027 (`-graphics` level saved on quit), F-032. All are Low.

## 5. API surface

*Source: [architecture/api-reference.md](architecture/api-reference.md), the full reference of OP-001 to OP-096.*

The game has no web API. Its callable surface is all in-process or at launch:

| Group | Operations | What it is |
|---|---|---|
| C ABI | OP-001 to OP-025 | The `kc_*` exports of `kaiju_core.dll`, called through P/Invoke |
| Sim lifecycle | OP-026 to OP-030 | `new RampageSim`, `Step`, `End`, `Result`, `Dispose` |
| Sim event stream | OP-031 | The events `RampageSim.Step` returns, 88 types |
| Launch flags | OP-032 to OP-063 | `-flow-*`, `-rampage-*`, `-slice-*`, display flags and Unity's own arguments; no registry ([Open questions 2 and 6](intake-findings.md#open-questions)) |
| Editor entry points | OP-064 to OP-069 | `SliceBuild` and `SliceShot` methods run with `-executeMethod` |
| Godot reference | OP-070 to OP-081 | GDExtension classes, two flags and three `EventBus` signals nothing connects to (F-017) |
| Game flow | OP-082 to OP-096 | The player's actions that change a save slot, from CONTINUE to the first-load mark |

No operation authenticates its caller; each runs with the rights of the local process.

## 6. External dependencies

*Source: [architecture/external-integrations.md](architecture/external-integrations.md), which lists versions, where each is configured and where its credentials live.*

| Dependency | Used for | What breaks without it |
|---|---|---|
| Unity 6000.3.23f1, HDRP 17.3.0 and the manifest's packages | Engine, renderer, uGUI | The player can't be built; view code can't be type-checked (`typecheck.sh` needs a filled `unity/Library`) |
| `kaiju_core.dll` (ours) | Carving, meshing, settle, water | The sim falls back where `KaijuNative.Available` is false; the views' `Native` facade has no probe. SimTests with `SIM_NATIVE=on` fail at once |
| Windows XInput (`xinput1_4.dll`) | Pad input and rumble | Pad input and rumble |
| Win32 `user32`/`kernel32` | `-quiet-window` only | That flag |
| Windows shell | The itch link and the report folder | Those two buttons |
| .NET 10 SDK | SimTests, slicebake | The C# checks and the CI bake |
| Git LFS on GitHub | Fonts and binary assets | A build from a fresh clone |
| GitHub Actions | Every CI check | PR checks and the Godot release zip |
| Visual Studio C++ tools (MSVC) | `unity/native/build.bat` | Building the DLL |
| Godot 4.7.2 (reference) | The released game, golden outputs for SimTests, `regen_sim.sh` | The Godot release, and regenerating golden files |
| butler / itch.io (Godot only) | Manual upload with `--push` | The Godot upload; the Unity release has no upload step |
| Blender, Cascadeur, offline asset providers | Making assets on a PC | Asset rebakes only; the game reads baked files |

No runtime network service is integrated, and the game ships no AI model.

## 7. Infrastructure and operations

*Sources: [operations/configuration.md](operations/configuration.md), [operations/analytics-events.md](operations/analytics-events.md), [architecture/file-tree.md](architecture/file-tree.md).*

- **Environments.** One target, a Windows x64 player. There is no dev, staging or production split and no server. Four things decide a run's behaviour: editor or built player (`Application.isEditor`), the data root (`GameFlow.DataRoot`: `StreamingAssets/res` in a build, the repo in the editor), demo or full game (tuning `demo.enabled`, fixed per build), and launch flags.
- **Configuration.** Content and balance in `data/` (schema-checked in CI), slice-only numbers in `StreamingAssets/tuning.json` and `fire.json` (F-029), player settings in `settings.json`, Unity project settings, and environment variables read only by tooling, never by the game.
- **Build and deploy.** `unity/native/build.bat` builds the DLL; `tools/unity/build_release.py` bakes, builds and zips the Unity player into `dist/` on a PC and never uploads. The committed build settings list the slice scene, which the game build rewrites (F-013). The first-load note keys on `bundleVersion` 1.0 for every build (F-028). In CI, `build.yml` and `release.yml` export the Godot game; no workflow builds the Unity player.
- **Monitoring.** None. No analytics, crash reporting or telemetry; the local outputs are Unity's player log, `-rampage-stats` and `-audio-log` when passed, and the player's feedback reports.
- **Tests.** `unity/SimTests` (2428 checks, 0 failed, 0 ticks differ against Godot's logs; intake checks 942 passed, 0 failed, 6 expected-fail, 59 blocked with the DLL, and 913/0/6/84 without), the Godot suites, and `tools/intake/test.sh <unit|integration|e2e|all>`. The Unity player and its view code are not run by any test (F-030).

## 8. Change management

*Sources: [CLAUDE.md](../CLAUDE.md), [operations/configuration.md](operations/configuration.md) (CI workflows, Scripts), `tools/lint/push_gate.sh`, `tools/gh/merge_on_green.sh`.*

- **Branches.** Work happens on `claude/<topic>` branches in worktrees beside the main checkout; main takes no direct push and requires checks. Branch protection settings themselves are not in the repo and were not checked.
- **Before a push.** `tools/lint/push_gate.sh`, run by the project's Claude Code hook, runs the suites nearest the change (`tools/run_touched.py`) and, when `unity/Assets/` changed, the local Unity type check.
- **CI gates on a PR.** `unity.yml` (gd2cs `--check`, DLL build, SimTests with and without the DLL, slice bake, `check_core.py`), `tests.yml` (Godot sim suites; engine suites run on main), and `lint.yml` (doc caps, project lints, gdlint, gitleaks, licence register).
- **Merge.** `tools/gh/merge_on_green.sh` squash-merges only when every check is green at the named head and the head merged with current main passes the cheap gates again.
- **Rulings and status.** The director's rulings go into [DECISIONS.md](DECISIONS.md) in the PR that acts on them, with [DESIGN.md](DESIGN.md) when a ruling changes the game; [STATUS.md](STATUS.md) is generated by `python tools/status.py`.
- **Release.** The released game is Godot: `release.yml` builds the zip as an artifact, and `tools/build_release.py --push` uploads it by hand with `BUTLER_API_KEY`. The Unity release zip is built and kept locally. The port's remaining stages (U4 to U6) are tracked in [HANDOFF.md](HANDOFF.md) and [U6_SWITCH.md](U6_SWITCH.md).
- **Spec workflow.** From this point, changes are planned as specs under `docs/specs/`. The `baseline` spec records the system at intake, and [specs/INDEX.md](specs/INDEX.md) is generated by `guard spec-index`. A completed spec is folded into this document and gets a row below.

## Change history

| Spec | Folded in | Sections changed |
|------|-----------|------------------|
| baseline | 2026-12-03 | all |

## Accuracy audit

2026-12-03, against `a3739ce7` on `intake/2026-12-03`.

- **Inputs:** the 12 intake docs in `related:`, [intake-findings.md](intake-findings.md) (F-001 to F-032, Open questions 1 to 7) and [intake-checklist.md](intake-checklist.md). No completed spec besides `baseline` and no outstanding spec exist, so no component is `planned`.
- **Components:** each row was checked against the code. The asmdef files for assemblies and `noEngineReferences`; `RampageGame.TICK` (1/60) and the `RampageSim.Step` call in `RampageGame.Update`; `GameFlow.Boot` for the data root and `persistentDataPath`; `SliceBuild.BuildRampage` for what the build copies; `SliceGame` for the slice scene. CI's compile scope and the absence of a Unity player job come from `.github/workflows/unity.yml` and `build.yml`.
- **Data flow:** `RunStart.Prepare`, `SaveFile.Bank`, `GameFlow.OnFinished`, `GameFlow.WantsToQuit`, `UserDir.WriteText`, `Seeds.Make`, `RunTally.Result` and `FeedbackReport.Write` were read. The report's contents (OS, GPU, resolution, typed text, screenshot) come from `FeedbackReport.FactsOf` and its call in `unity/Assets/Scripts/Game/Screens/FeedbackKeys.cs`.
- **Security, API, dependencies, operations:** taken from the owner intake docs and not restated in detail; counts (25 C exports, 88 event types, 96 operations, 8 workflows) match those docs. F-032 is cited by id and its committed description only.
- **Change management:** `tools/lint/push_gate.sh` (type check when `unity/Assets/` changed), `tools/gh/merge_on_green.sh` header, the `on:` triggers of `unity.yml`, and the hooks in `.claude/settings.json` were read. Branch protection was not checked.
- **Human-voice pass:** by hand, wording only.
- **Findings raised:** none.
