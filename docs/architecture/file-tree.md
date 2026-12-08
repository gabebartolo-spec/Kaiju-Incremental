---
command: intake:document-file-tree
verified: bda89562
sources:
  - unity/Assets/Scripts/*.asmdef
  - unity/Assets/Scripts/Sim/*.asmdef
  - unity/Assets/Scripts/Sim/Verify/*.asmdef
  - unity/SimTests/SimTests.csproj
  - unity/Assets/Editor/SliceBuild.cs
  - unity/.gitignore
  - unity/Packages/manifest.json
  - unity/ProjectSettings/EditorBuildSettings.asset
  - tools/unity/gd2cs.py
  - tools/lint/cs_source.py
  - project.godot
  - .github/workflows/*.yml
related: [intake-existing-docs.md, architecture/data-model.md, architecture/external-integrations.md, architecture/api-reference.md, domain/features.md, operations/configuration.md, system-description.md]
---
# File Tree

Kaiju Incremental is moving from Godot to Unity. This map treats the Unity port (Unity 6000.3.23f1, HDRP, C#) as the system and the Godot 4.7.2 GDScript game as the reference it ports from. Both live in one repo and share `data/` and `assets/`.

**Sources of truth (read these if this doc and the repo disagree):**
- The assembly definitions `unity/Assets/Scripts/Slice.asmdef`, `unity/Assets/Scripts/Sim/Kaiju.Sim.asmdef` and `unity/Assets/Scripts/Sim/Verify/Kaiju.Sim.Verify.asmdef`, plus `unity/SimTests/SimTests.csproj` for what compiles outside Unity.
- `unity/Assets/Editor/SliceBuild.cs::SliceBuild.BuildRampage` (what the game build bundles and which scene it makes), `unity/.gitignore` (what is built on demand), `unity/Packages/manifest.json` and `unity/ProjectSettings/ProjectVersion.txt`.
- `tools/unity/gd2cs.py` (the generated sim) and `tools/lint/cs_source.py` (what counts as hand-written C#).
- For the Godot reference: `project.godot` (main scene, autoloads).

> Owner docs this one leans on rather than repeats: build steps in [unity/README.md](../../unity/README.md); the port's state, workflow and command-line flags in [HANDOFF.md](../HANDOFF.md); what leaves the repo at the switch in [U6_SWITCH.md](../U6_SWITCH.md); the Godot test suites in [tests/README.md](../../tests/README.md); the data files and schemas in [data/schemas/README.md](../../data/schemas/README.md). The inventory of every owner doc is [intake-existing-docs.md](../intake-existing-docs.md).

## Annotated directory tree

Counts are tracked files at `bda89562`. Generated, git-ignored and vendored paths are left out unless code depends on them being there.

```
unity/                              The Unity port (D-470). Unity 6000.3.23f1, HDRP 17.3.0
├── Assets/
│   ├── Scripts/
│   │   ├── Slice.asmdef            Assembly "Slice": everything below except Sim/ (refs HDRP, uGUI, Kaiju.Sim)
│   │   ├── Sim/                    Assembly "Kaiju.Sim", namespace Kaiju.Sim, no engine references
│   │   │   ├── Game/               GENERATED: 110 .cs from sim/*.gd by tools/unity/gd2cs.py. Don't edit by hand
│   │   │   ├── Runtime/            Hand-written GDScript semantics: Variant, Array/Dictionary, vectors, Gd globals,
│   │   │   │                       Godot shapes, and the sim's native calls (KaijuNative over kaiju_core.dll)
│   │   │   ├── Verify/SimLog.cs    Assembly "Kaiju.Sim.Verify" (Editor only): tick-by-tick replay of Godot's logs
│   │   │   ├── Rng.cs              Godot's RandomNumberGenerator (PCG32), bit for bit
│   │   │   ├── GodotHash.cs        Godot's hash(), bit for bit
│   │   │   └── GodotNoise.cs       Godot's FastNoiseLite, for the title smoke
│   │   ├── GameLogic/              Engine-free game rules, namespace Kaiju.Game (54 files): saves, settings,
│   │   │                           text table, menus, HUD text, results, tree, feedback report
│   │   ├── Game/                   The game flow and its screens (global namespace, 79 files)
│   │   │   ├── GameFlow.cs         The only object in Game.unity: title -> creation -> globe -> rampage -> tree
│   │   │   ├── Screens/            One class per screen (title, settings, creation, globe, loading, results, tree…)
│   │   │   ├── Ui/                 The uGUI kit built in code (UiKit, Kit*), plus screen views (lab, globe, title)
│   │   │   ├── Hud/                The rampage HUD
│   │   │   └── Audio/              Audio host, clips, rampage audio
│   │   ├── Rampage/                One rampage on screen (118 files): RampageGame and the views that draw sim events
│   │   └── *.cs                    The U0-U3 slice: SliceGame, City, Croc*, Debris, Fires, VoxelBody, SliceData,
│   │                               MiniJson, Native (kaiju_core.dll for views). The game reuses most of them
│   ├── Editor/                     Batch-mode entry points: SliceBuild (setup, builds), SliceShot (shader report, still)
│   ├── Resources/Shaders/          Shaders loaded by name through Resources.Load (27 files)
│   ├── StreamingAssets/            tuning.json and fire.json (slice-only numbers); slice/ and res/ are git-ignored
│   ├── Plugins/x86_64/             Only kaiju_core.dll.meta is tracked; the DLL is built by native/build.bat
│   ├── Settings/, HDRPDefaultResources/   HDRP pipeline assets
│   └── Slice.unity                 The slice scene (SliceGame alone). Game.unity is made by the build, git-ignored
├── SimTests/                       net10.0 console app: the C# sim and GameLogic checked against Godot, no Unity
│   ├── Program.cs                  The intake guard first, then every *Check.Run, the golden RNG/hash values, the log replay
│   ├── *Check.cs                   57 checks: 54 per feature, 3 intake smoke checks (Intake*Check.cs)
│   ├── IntakeGuard.cs, IntakeFixtures.cs   Intake safety guard; tally, expected-fail, BLOCKED, scratch user folder, saves
│   └── golden/                     Godot's own outputs (rng.json, log.json, *.txt) from tools/unity/dump_*.gd
├── native/                         kaiju_core.cpp + kaiju_sim.cpp -> one kaiju_core.dll (build.bat, MSVC, x64)
├── Packages/                       manifest.json and its lock
└── ProjectSettings/                Unity project settings (version, build scenes, HDRP, quality, input)

tools/unity/                        Port tooling (59 files)
├── gd2cs.py                        GDScript sim -> C# (writes Sim/Game; --check fails when stale)
├── regen_sim.sh                    gd2cs, then Godot's golden values and logs, then SimTests
├── dump_sim_golden.gd, dump_sim_log.gd, dump_*_golden.gd   Godot side of SimTests/golden
├── export_slice.gd, slice_digests.gd   Godot writes StreamingAssets/slice/ and the C++ digests
├── bake_slice.sh + slicebake/      The same slice files without Godot (C#, uses the generated sim)
├── check_core.py                   kaiju_core.dll against the digests
├── typecheck.sh + typecheck/       Compiles unity/Assets/Scripts against a local Unity install
├── build_lit_shader.py             Writes SliceLit.shader and SliceWater.shader from HDRP's Lit.shader
├── build_release.py                The Unity demo zip into dist/ (never uploads)
└── retire_godot.py                 U6 plan: what leaves main and what still reads it (prints only)

data/                               SHARED: content and balance JSON, schemas/, i18n/strings.csv
assets/                             SHARED media: models (.kvox), kaiju clips and skins, sfx, music, fonts, ui…

sim/                                Godot reference: the headless sim, 111 .gd, flat. Source of Sim/Game
scenes/                             Godot presentation: 316 .gd, 52 .gdshader, main.tscn, globe_view.tscn, ocean/
autoload/                           Godot singletons (project.godot [autoload]) and the save/settings scripts
native/                             Godot GDExtension C++ (src/, SConstruct, godot-cpp submodule)
tests/                              Godot suites: 93 run_*.gd, lib/ (362 files), fixtures/
tools/                              Everything else (603 files):
├── lint/                           Lints and the hook scripts; check_cs.sh holds the C# lints
├── intake/test.sh                  Intake test layers: unit, integration, e2e, all, over the runners above
├── run_tests.sh, run_touched.py    Godot suites; run_touched.py also runs SimTests when the Unity sim changes
├── capture/                        Stills and clips of the Godot game (README read, scripts not audited)
├── blender/, cascadeur/, kaiju_skin/, landmarks/, boats/, street_props/, port/   Model and motion pipelines
├── sfx/, music/, fonts/, ui/, i18n/   Sound, music, font, icon and text-table builders
├── release/, build_release.py, export_windows.sh   The Godot release
└── audit/, bench/, spikes/, gh/, overworld/   Asset audit, timing bench, throwaway spikes, merge helper, globe proof

docs/                               Owner docs (DESIGN, DECISIONS, ROADMAP, HANDOFF, U6_SWITCH…) and intake docs
.github/                            8 workflows, 3 composite actions, PR template
.claude/settings.json               Project hooks (push_gate_hook.py, roadmap_due_hook.py) and permissions
```

## Unity structure convention

Unity has no routes. The layout becomes code through assembly definitions, which set what each folder may reference, and through one generated scene per build, which holds a single root component.

| Convention | Meaning | Example in repo |
|---|---|---|
| Assembly definition in a folder | Every `.cs` under it compiles into that assembly | `unity/Assets/Scripts/Sim/Kaiju.Sim.asmdef` |
| `noEngineReferences: true` | The assembly can't use UnityEngine | `Kaiju.Sim`, `Kaiju.Sim.Verify` |
| `includePlatforms: ["Editor"]` | Compiled in the editor only | `Kaiju.Sim.Verify` (runs `unity/Assets/Scripts/Sim/Verify/SimLog.cs::Kaiju.Sim.SimLog`) |
| Folder `Editor/` with no asmdef | Unity's editor-only assembly | `unity/Assets/Editor/SliceBuild.cs::SliceBuild` |
| Folder `Resources/` | Loaded by path at run time | `Resources.Load<Shader>("Shaders/SliceLit")` in `unity/Assets/Editor/SliceShot.cs::SliceShot.ShaderErrors` |
| Folder `StreamingAssets/` | Copied as plain files into the build | `unity/Assets/Scripts/SliceData.cs::SliceData.Dir` reads `StreamingAssets/slice` |
| Scene made by the build | A build writes its scene with one root object, then builds it | `SliceBuild.BuildRampage` makes `Assets/Game.unity` holding `GameFlow`; `SliceBuild.Setup` makes `Assets/Slice.unity` holding `SliceGame` |
| `partial` classes split by file | One class spread over several files | `RampageGame` over ten `Rampage<Part>.cs` files (`RampageLoad.cs`, `RampageDeath.cs`…); `CityDraw` and `CityFx` over `CityDraw.*.cs` and `CityFx.*.cs` |

Assemblies and namespaces:

| Assembly | Folders | Namespace | Engine | Compiled by CI |
|---|---|---|---|---|
| `Kaiju.Sim` | `Scripts/Sim/` except `Verify/` | `Kaiju.Sim` | none | yes, through SimTests |
| `Kaiju.Sim.Verify` | `Scripts/Sim/Verify/` | `Kaiju.Sim` | none, Editor only | `SimLog.cs` yes, through SimTests |
| `Slice` | `Scripts/GameLogic/` | `Kaiju.Game` | none (no `using UnityEngine` in any file) | yes, through SimTests |
| `Slice` | `Scripts/Game/`, `Scripts/Rampage/`, `Scripts/*.cs` | global | UnityEngine, HDRP, uGUI | only the 37 `Rampage/` files `SimTests.csproj` names; the rest locally through `tools/unity/typecheck.sh` |
| Editor (implicit) | `Assets/Editor/` | global | UnityEditor | no |

How the game boots:

1. `SliceBuild.BuildRampage` copies `data/**/*.json`, `data/i18n/strings.csv`, the version file and the listed `assets/` kinds into `StreamingAssets/res/`, copies the fonts into `Assets/Resources/Fonts/`, makes `Assets/Game.unity` with one `GameFlow` and builds `Build/KaijuRampage.exe`.
2. `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Boot` picks the data root through `GameFlow.DataRoot`: `StreamingAssets/res` when it holds `data/`, else the repo root, so the editor reads `data/` and `assets/` straight from the repo. Saves and settings go to `Application.persistentDataPath` through `unity/Assets/Scripts/GameLogic/UserDir.cs::Kaiju.Game.UserDir.Root`.
3. `GameFlow` shows the screens. A rampage is `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame`, which steps the sim (`RampageSim` in `Sim/Game`) at a fixed tick and draws its events. Any `-rampage-*` flag runs `RampageGame` alone, with no flow. The flags are listed in [HANDOFF.md](../HANDOFF.md).
4. The rampage, the creation lab and the title read the slice files (`slice.json`, the croc's rig, skin and clips, `buildings.bin`) from `StreamingAssets/slice/` through `unity/Assets/Scripts/SliceData.cs::SliceData.LoadJson`. They come from `tools/unity/bake_slice.sh` or `tools/unity/export_slice.gd`.

### The generated sim

`unity/Assets/Scripts/Sim/Game/` is the output of `tools/unity/gd2cs.py`, which translates each `sim/*.gd` into one `.cs` (110 files from 111 scripts; `sim_teardown.gd` is skipped). Every file opens with `// Generated from sim/<name>.gd by tools/unity/gd2cs.py; do not edit until the switch (D-470 U6).` The `unity.yml` job runs `gd2cs.py --check` and fails when the files on disk are stale. `tools/lint/cs_source.py::hand_written` leaves the folder out of the C# lints. Hand-written code that gives GDScript's meaning in C# lives beside it in `Sim/Runtime/`, `Rng.cs`, `GodotHash.cs` and `GodotNoise.cs`. At the U6 switch the generated files become the source and `gd2cs.py` goes ([U6_SWITCH.md](../U6_SWITCH.md)).

### The Godot reference

`project.godot` sets `run/main_scene` to `res://scenes/main.tscn` and six autoloads: `Rng`, `GameData`, `EventBus`, `SaveSystem`, `Settings`, `Debug` (`autoload/*.gd`). `sim/` holds the headless sim, `scenes/` the presentation that reads its events, `native/` the GDExtension `kaiju_carve`, and `tests/` the suites `tools/run_tests.sh` runs. Godot takes bug fixes only until the switch (D-470, D-472).

## Where new code goes

| You are adding... | Put it in... | Notes |
|---|---|---|
| Sim behaviour (anything a rampage decides) | `sim/*.gd`, then `bash tools/unity/regen_sim.sh` | Never edit `Sim/Game/*.cs` by hand before U6: the next regen overwrites it and `gd2cs.py --check` fails CI |
| GDScript meaning the translator needs (a Godot type or global) | `unity/Assets/Scripts/Sim/Runtime/` | No UnityEngine: `Kaiju.Sim` has `noEngineReferences` |
| Game rules with no engine (save, settings, menu rows, HUD text) | `unity/Assets/Scripts/GameLogic/`, namespace `Kaiju.Game` | Add a `unity/SimTests/<Name>Check.cs` and call its `Run` from `unity/SimTests/Program.cs::Program.Main` |
| A screen | `unity/Assets/Scripts/Game/Screens/`, its widgets in `Game/Ui/` | Build controls through `unity/Assets/Scripts/Game/Ui/UiKit.cs::UiKit` |
| Something drawn in a rampage | `unity/Assets/Scripts/Rampage/`, often a `Rampage<Part>.cs` partial of `RampageGame` or a `*View.cs` | A file of pure logic that SimTests should check must be added by name to `unity/SimTests/SimTests.csproj` |
| HUD or audio | `unity/Assets/Scripts/Game/Hud/`, `Game/Audio/` | |
| A shader | `unity/Assets/Resources/Shaders/` | `SliceLit.shader` and `SliceWater.shader` are generated by `tools/unity/build_lit_shader.py`; edit `SliceSurface.hlsl` or `SliceWater.hlsl` instead |
| A native function | `unity/native/kaiju_core.cpp` or `kaiju_sim.cpp`, declared in `unity/Assets/Scripts/Native.cs::Native` (views) or `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative` (sim) | Rebuild with `unity/native/build.bat`; `tools/unity/check_core.py` and SimTests hold it to Godot |
| A batch-mode editor command | `unity/Assets/Editor/` | Run with `-executeMethod <Class>.<Method>` |
| Content or balance numbers | `data/*.json` with its schema in `data/schemas/` | Shared with Godot; slice-only numbers go in `unity/Assets/StreamingAssets/tuning.json` |
| Any Unity asset or folder | beside a tracked `.meta` | `tools/lint/cs_meta.py` fails a file or folder without one |
| A port of a Godot file | anywhere above | Cite the `.gd` file it ports in the file's header comment, as `GameFlow.cs` cites `scenes/main.gd` |

## Config files

| File | Purpose |
|---|---|
| `unity/ProjectSettings/ProjectVersion.txt` | Unity editor version (6000.3.23f1) |
| `unity/Packages/manifest.json` | Unity packages: HDRP, ShaderGraph and VFX Graph 17.3.0, Burst, Collections, Mathematics, uGUI |
| `unity/ProjectSettings/EditorBuildSettings.asset` | Build scene list; lists `Assets/Slice.unity`, rewritten by the game build (F-013) |
| `unity/Assets/Scripts/*.asmdef`, `Sim/**/*.asmdef` | The three assemblies above |
| `unity/SimTests/SimTests.csproj` | What compiles outside Unity: `Sim/**`, `GameLogic/**`, 37 named `Rampage/` files, 4 `tools/unity/slicebake/` files |
| `unity/Assets/StreamingAssets/tuning.json`, `fire.json` | Slice-only numbers (`unity/Assets/Scripts/SliceData.cs::SliceData.LoadTuning`, `unity/Assets/Scripts/Fires.cs`) |
| `unity/.gitignore` | Build output, `StreamingAssets/slice/` and `res/`, `kaiju_core.dll`, `Game.unity`, `Resources/Fonts/`, every `*.csproj` but SimTests |
| `version.txt` | The release version, read by `tools/unity/build_release.py::project_version` and written into the build by `SliceBuild.BuildRampage` |
| `project.godot` | Godot: name, main scene, autoloads, translations, 1920x1080 canvas, Jolt physics |
| `export_presets.cfg` | Godot Windows export |
| `.gdlintrc` | gdlint settings for the Godot code |
| `.gitattributes` | LFS and line-ending rules |
| `.gitmodules` | `native/godot-cpp` submodule |
| `.gitleaks.toml` | Secret scan settings for the `gitleaks` job in `lint.yml` |
| `.github/workflows/unity.yml` | `sim-csharp`: gd2cs `--check`, DLL build, SimTests with the DLL and without, slice bake, `check_core.py` |
| `.github/workflows/lint.yml` | `doc-caps`, `project-lints`, `gdlint`, `gitleaks`, `licence-register` |
| `.github/workflows/tests.yml`, `build.yml`, `release.yml` | The Godot suites, the Godot Windows export, the Godot itch zip |
| `.claude/settings.json` | Claude Code hooks and permissions for this repo |

## Gotchas for implementers

1. **CI ships Godot, not Unity.** `release.yml` and `build.yml` export the Godot game. The Unity release zip is built only on a PC with `tools/unity/build_release.py`.
2. **CI compiles a part of the Unity code.** `sim-csharp` builds SimTests: `Sim/`, `GameLogic/` and the 37 `Rampage/` files the project names. `Game/`, the rest of `Rampage/` and the slice files compile only in a local Unity editor, which `tools/lint/push_gate.sh` runs through `tools/unity/typecheck.sh` when a push touches `unity/Assets/`.
3. **Two `Native.cs`.** `unity/Assets/Scripts/Native.cs::Native` is the destruction core the views call. `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative` is the sim's calls into the same DLL. Both load `kaiju_core.dll`.
4. **The data root is chosen twice.** `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.DataRoot` and `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.DataRoot` are identical copies. A change to one needs the other.
5. **Built on demand, not in git:** `Assets/Game.unity`, `Assets/Rampage.unity` (no longer made), `StreamingAssets/slice/` and `res/`, `Assets/Resources/Fonts/`, `Assets/Plugins/x86_64/kaiju_core.dll` and every `*.csproj` but `SimTests.csproj`. A fresh clone runs the steps in [unity/README.md](../../unity/README.md) before the game starts.

Also flagged while mapping: a comment in `unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame` places `slice.json` under `data/`, where it isn't (F-012).

## Accuracy audit

2026-12-03, against `bda89562` on `intake/2026-12-03`.

- **Paths:** every path in the tree and tables was checked with `git ls-files` or, for git-ignored paths, against `unity/.gitignore`. File counts come from `git ls-files` at this commit.
- **Structure:** the three `.asmdef` files were read for name, references, platforms and `noEngineReferences`. Namespaces were counted with grep per folder. `GameLogic/` and `Sim/` have no file that uses UnityEngine.
- **Generated sim:** all 110 files in `Sim/Game/` carry the gd2cs header (grep for files without it found none). `sim/` has 111 `.gd`; `gd2cs.py` `SKIP` names `sim_teardown.gd`.
- **Boot path:** `SliceBuild.BuildRampage`, `SliceBuild.Setup`, `GameFlow.Boot`, `GameFlow.DataRoot`, `RampageGame.DataRoot` and `SliceData.LoadJson` were read.
- **SimTests:** 54 `*Check.cs` files, 54 `Check.Run` calls in `Program.cs`, 37 `Rampage/` and 4 `slicebake/` compile items in `SimTests.csproj`.
- **Placement rows** come from existing files of each kind; the `.meta` rule from `tools/lint/cs_meta.py`, the header rule from [HANDOFF.md](../HANDOFF.md) and the generated-folder rule from `tools/lint/cs_source.py`.
- **Not audited:** the scripts in `tools/capture/`. Only the first lines of its README were read; no hook refused anything in this item.
- **Corrected during the audit:** the checkpoint said 39 `Rampage/` files and 56 checks; the audit counted 37 and 54. The first draft named the `RampageGame` partials `RampageGame.<Part>.cs`; they are `Rampage<Part>.cs` (ten files, found by grep for `partial class RampageGame`).
- **Back-link:** [intake-existing-docs.md](../intake-existing-docs.md) now lists this doc in `related:`.
- **Findings raised:** F-012, F-013.
- **docs-check:** `guard docs-check` reports "docs consistent" after the last edit.

2026-12-03, `intake:testing-setup`: added the test trees that item made: `unity/SimTests/IntakeGuard.cs`, `IntakeFixtures.cs` and three `Intake*Check.cs` files, and `tools/intake/test.sh`. The SimTests count is now 57 `*Check.cs` files and 56 `Check.Run` calls in `Program.cs`; the first audit's "54 `Check.Run` calls" was 53, since `TitleCityCheck` is reached through `TitleCheck`, not called from `Program.cs`. `tools/` count recounted with `git ls-files` plus the new script. `SaveCheck` and `FarBeastCheck` now use per-run temp folders (F-031).
