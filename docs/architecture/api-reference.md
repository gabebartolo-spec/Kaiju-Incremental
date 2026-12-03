---
command: intake:document-api
verified: 7a0b7204
sources:
  - unity/native/kaiju_core.cpp
  - unity/native/kaiju_sim.cpp
  - unity/Assets/Scripts/Native.cs
  - unity/Assets/Scripts/Sim/Runtime/Native.cs
  - unity/Assets/Scripts/Sim/Runtime/Gd.cs
  - unity/Assets/Scripts/Sim/Game/RampageSim.cs
  - unity/Assets/Scripts/Rampage/RampageGame.cs
  - unity/Assets/Scripts/Rampage/RampageLoad.cs
  - unity/Assets/Scripts/Rampage/HeliDeathsCapture.cs
  - unity/Assets/Scripts/Game/GameFlow*.cs
  - unity/Assets/Scripts/Game/SettingsApply.cs
  - unity/Assets/Scripts/Game/FlowStills.cs
  - unity/Assets/Scripts/Game/QuietWindow.cs
  - unity/Assets/Scripts/Game/Sfx.cs
  - unity/Assets/Scripts/SliceGame.cs
  - unity/Assets/Editor/SliceBuild.cs
  - unity/Assets/Editor/SliceShot.cs
  - native/src/*.cpp
  - autoload/event_bus.gd
  - scenes/fx_pool.gd
  - scenes/voxel_skin.gd
  - sim/rampage_sim.gd
  - unity/Assets/Scripts/Game/Screens/TitleScreen.cs
  - unity/Assets/Scripts/Game/Screens/CreationScreen.cs
  - unity/Assets/Scripts/Game/Screens/CreationLabCard.cs
  - unity/Assets/Scripts/Game/Screens/Globe.cs
  - unity/Assets/Scripts/Game/Screens/GlobeMissionResult.cs
  - unity/Assets/Scripts/Game/Screens/PauseMenu.cs
  - unity/Assets/Scripts/Game/Screens/TreeScreen.cs
  - unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs
  - unity/Assets/Scripts/Game/Screens/Loading.cs
  - unity/Assets/Scripts/GameLogic/SaveFile*.cs
  - unity/Assets/Scripts/GameLogic/GlobeMissions.cs
  - unity/Assets/Scripts/GameLogic/TreeText.cs
  - unity/Assets/Scripts/GameLogic/FirstLoad.cs
  - scenes/main.gd
  - scenes/globe_missions.gd
  - autoload/save_file.gd
related: [architecture/file-tree.md, architecture/data-model.md, architecture/external-integrations.md, intake-existing-docs.md, domain/user-model.md, domain/features.md, domain/glossary.md, security/security.md, security/authorization.md, flows/user-flow.md, operations/configuration.md, operations/analytics-events.md, system-description.md]
---
# API Reference

Kaiju Incremental is an offline, single-player game, so it has no web API. Its callable surface is six things a caller can invoke: the C functions of the native core (in-process RPC through P/Invoke), the sim's lifecycle (one class the presentation drives), the sim's event stream, the command-line flags of the player builds, the editor entry points a batch build runs, and the game-flow actions a player takes on screen that change a save slot. The Unity port is the system and comes first; the Godot game is the reference it ports from and follows at the end.

**Sources of truth (read these if this doc and the code disagree):**
- `unity/native/kaiju_core.cpp` and `unity/native/kaiju_sim.cpp`: every exported C function, with a comment at each definition.
- `unity/Assets/Scripts/Native.cs::Native` and `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative`: the C# imports of those functions.
- `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim`, generated from `sim/rampage_sim.gd`: the sim's lifecycle and the events it returns.
- `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` and `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ReadFlags`: most of the command-line flags.
- `unity/Assets/Editor/SliceBuild.cs::SliceBuild`: the editor entry points.
- `native/src/register_types.cpp` and each class's `_bind_methods` in `native/src/*.cpp`: the Godot GDExtension.
- `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow` and the screens under `unity/Assets/Scripts/Game/Screens/`: the game-flow actions; `scenes/main.gd` and `scenes/globe_missions.gd` in Godot.

> Where these files live and how the build copies them: [file-tree.md](file-tree.md). The save and settings files the game writes: [data-model.md](data-model.md). How the DLL, XInput and the Win32 window calls are reached as outside dependencies: [external-integrations.md](external-integrations.md). Owner docs on the port and the tests: [intake-existing-docs.md](../intake-existing-docs.md).

## Runtime

| Property | Value | Source |
|---|---|---|
| API style(s) | In-process RPC over a C ABI (P/Invoke); a direct C# class API for the sim; an in-memory event stream; command-line flags; Unity `-executeMethod` entry points | `unity/Assets/Scripts/Native.cs::Native`, `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim`, `unity/Assets/Editor/SliceBuild.cs::SliceBuild` |
| Runtime | Unity 6000.3.23f1, C#; native core in C++17 built with MSVC (`/O2 /std:c++17 /MT /LD`) | `unity/ProjectSettings/ProjectVersion.txt`, `unity/native/build.bat` |
| Entry module | The game scene's `GameFlow`, which adds `RampageGame` for a run | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Awake` |
| Deploy | `tools/unity/build_release.py` runs the editor in batch mode on `SliceBuild.BuildRampage`, which writes `Build/KaijuRampage.exe`; `unity/native/build.bat` writes `Assets/Plugins/x86_64/kaiju_core.dll` | `tools/unity/build_release.py::build`, `unity/native/build.bat` |
| Reference runtime | Godot 4.7.2, GDScript, with the `kaiju_carve` GDExtension (`compatibility_minimum = "4.7"`) | `native/kaiju_carve.gdextension`, `native/src/register_types.cpp` |

**Authentication and permission, for every operation below.** There is none. Each operation runs inside, or at the launch of, a local process that the person who started the exe or the editor owns. No operation checks a caller, and no privilege boundary exists between caller and handler. The native functions run with the same rights as the managed code that calls them. Neither engine accepts a network connection ([external-integrations.md](external-integrations.md), Runtime check). The rows say "none (local process)" and "process owner (no check)" for this reason.

## Operations

There is no route table for an offline game, so each surface was listed with a command at `19565db2`:

- C ABI: `grep -c '^KC_API' unity/native/kaiju_core.cpp unity/native/kaiju_sim.cpp` lists 13 + 12 = **25** exports. A PE export dump of `unity/Assets/Plugins/x86_64/kaiju_core.dll` (a scratch Python reader of the export table) also lists 25 with the same names. That DLL is a local, git-ignored build from 2026-12-03 02:15; nothing proves it was built from HEAD, so the grep is the count of record.
- Sim lifecycle: the public constructor and the four public methods of `RampageSim` that the presentation calls (`grep -n "public RampageSim(\|public .* Step(\|public void End(\|public GDict Result(\|public void Dispose(" unity/Assets/Scripts/Sim/Game/RampageSim.cs`): **5**.
- Event types: `grep -rhoE '"type", "[a-z_]+"' unity/Assets/Scripts/Sim | sort -u` lists **88** types, the same 88 as `sim/*.gd`. They are one EVENT row; the catalogue below lists each type.
- Player flags: there is no flag registry, by design (D-486, [Open question 2](../intake-findings.md#open-questions)). `git grep -n -o '"-[a-z][a-z-]*"' -- unity/Assets/Scripts`, read by hand, gives **31** flags, plus one row for the engine's own player arguments.
- Editor entry points: the public static methods of `SliceBuild` and `SliceShot` (`grep -n "public static [a-z]* [A-Z][A-Za-z]*(" unity/Assets/Editor/*.cs`): **6**.
- Godot reference: `grep -c "ClassDB::bind_method" native/src/*.cpp` gives **33** bound methods on **7** registered classes (one row per class); `OS.get_cmdline_user_args` readers give **2** flags; `autoload/event_bus.gd` declares **3** signals.
- Game flow, added at `7a0b7204`: the screen actions and events that read or write a save slot, or the installation's first-load mark. There is no registry; the list was built by reading every `SaveFile.SaveGame`, `SaveFile.DeleteSave` and `FirstLoad.Done` call site (`git grep -n "SaveGame(\|DeleteSave(\|FirstLoad.Done" -- unity/Assets/Scripts`, which also catches the calls inside `SaveFile` itself) and following each back to the button or event that reaches it: **15** (13 UI or EVENT, 2 JOB). Pure navigation (the tree's RAMPAGE and MENU, Back in the lab, the title's settings and QUIT) writes nothing and has no row. Two call sites have no row because a player can't reach them: `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBuy` (the `-flow-smoke` run, OP-032) and `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Wipe` (tests). The settings file is written by the settings screen and is not a slot; see [data-model.md](data-model.md). Each row names the Godot handler it ports from.

| Id | Method | Path | Source | Handler | Authentication | Permission (resolved) |
|----|--------|------|--------|---------|----------------|------------------------|
| OP-001 | RPC | `kc_version` | app | `unity/native/kaiju_core.cpp::kc_version` | none (local process) | process owner (no check) |
| OP-002 | RPC | `kc_carve_sphere` | app | `unity/native/kaiju_core.cpp::kc_carve_sphere` | none (local process) | process owner (no check) |
| OP-003 | RPC | `kc_label` | app | `unity/native/kaiju_core.cpp::kc_label` | none (local process) | process owner (no check) |
| OP-004 | RPC | `kc_islands` | app | `unity/native/kaiju_core.cpp::kc_islands` | none (local process) | process owner (no check) |
| OP-005 | RPC | `kc_topple` | app | `unity/native/kaiju_core.cpp::kc_topple` | none (local process) | process owner (no check) |
| OP-006 | RPC | `kc_region_bbox` | app | `unity/native/kaiju_core.cpp::kc_region_bbox` | none (local process) | process owner (no check) |
| OP-007 | RPC | `kc_cells_bounds` | app | `unity/native/kaiju_core.cpp::kc_cells_bounds` | none (local process) | process owner (no check) |
| OP-008 | RPC | `kc_cells_move` | app | `unity/native/kaiju_core.cpp::kc_cells_move` | none (local process) | process owner (no check) |
| OP-009 | RPC | `kc_mesher_create` | app | `unity/native/kaiju_core.cpp::kc_mesher_create` | none (local process) | process owner (no check) |
| OP-010 | RPC | `kc_mesher_destroy` | app | `unity/native/kaiju_core.cpp::kc_mesher_destroy` | none (local process) | process owner (no check) |
| OP-011 | RPC | `kc_mesh_region` | app | `unity/native/kaiju_core.cpp::kc_mesh_region` | none (local process) | process owner (no check) |
| OP-012 | RPC | `kc_mesh_copy` | app | `unity/native/kaiju_core.cpp::kc_mesh_copy` | none (local process) | process owner (no check) |
| OP-013 | RPC | `kc_debris` | app | `unity/native/kaiju_core.cpp::kc_debris` | none (local process) | process owner (no check) |
| OP-014 | RPC | `kc_sim_version` | app | `unity/native/kaiju_sim.cpp::kc_sim_version` | none (local process) | process owner (no check) |
| OP-015 | RPC | `kc_floors` | app | `unity/native/kaiju_sim.cpp::kc_floors` | none (local process) | process owner (no check) |
| OP-016 | RPC | `kc_gather` | app | `unity/native/kaiju_sim.cpp::kc_gather` | none (local process) | process owner (no check) |
| OP-017 | RPC | `kc_land` | app | `unity/native/kaiju_sim.cpp::kc_land` | none (local process) | process owner (no check) |
| OP-018 | RPC | `kc_chunk_counts` | app | `unity/native/kaiju_sim.cpp::kc_chunk_counts` | none (local process) | process owner (no check) |
| OP-019 | RPC | `kc_part_info` | app | `unity/native/kaiju_sim.cpp::kc_part_info` | none (local process) | process owner (no check) |
| OP-020 | RPC | `kc_wear` | app | `unity/native/kaiju_sim.cpp::kc_wear` | none (local process) | process owner (no check) |
| OP-021 | RPC | `kc_wear_copy` | app | `unity/native/kaiju_sim.cpp::kc_wear_copy` | none (local process) | process owner (no check) |
| OP-022 | RPC | `kc_beam_at` | app | `unity/native/kaiju_sim.cpp::kc_beam_at` | none (local process) | process owner (no check) |
| OP-023 | RPC | `kc_cells` | app | `unity/native/kaiju_sim.cpp::kc_cells` | none (local process) | process owner (no check) |
| OP-024 | RPC | `kc_cells_copy` | app | `unity/native/kaiju_sim.cpp::kc_cells_copy` | none (local process) | process owner (no check) |
| OP-025 | RPC | `kc_water_step` | app | `unity/native/kaiju_sim.cpp::kc_water_step` | none (local process) | process owner (no check) |
| OP-026 | RPC | `new RampageSim(stats, tuning, layout, rng)` | app | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.RampageSim` | none (local process) | process owner (no check) |
| OP-027 | RPC | `RampageSim.Step` | app | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Step` | none (local process) | process owner (no check) |
| OP-028 | RPC | `RampageSim.End` | app | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.End` | none (local process) | process owner (no check) |
| OP-029 | RPC | `RampageSim.Result` | app | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Result` | none (local process) | process owner (no check) |
| OP-030 | RPC | `RampageSim.Dispose` | app | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Dispose` | none (local process) | process owner (no check) |
| OP-031 | EVENT | sim event stream (`GDict` with `"type"`, 88 types) | app | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Step` | none (local process) | process owner (no check) |
| OP-032 | CLI | `-flow-smoke` | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Boot` | none (local process) | process owner (no check) |
| OP-033 | CLI | `-flow-continue` | app | `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBoot` | none (local process) | process owner (no check) |
| OP-034 | CLI | `-flow-still <dir>` | app | `unity/Assets/Scripts/Game/FlowStills.cs::FlowStills.Boot` | none (local process) | process owner (no check) |
| OP-035 | CLI | `-ui-gallery` | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Boot` | none (local process) | process owner (no check) |
| OP-036 | CLI | `-quiet-window` | app | `unity/Assets/Scripts/Game/QuietWindow.cs::QuietWindow.Early` | none (local process) | process owner (no check) |
| OP-037 | CLI | `-windowed` | app | `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ReadFlags` | none (local process) | process owner (no check) |
| OP-038 | CLI | `-graphics <level>` | app | `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ReadFlags` | none (local process) | process owner (no check) |
| OP-039 | CLI | `-audio-log` | app | `unity/Assets/Scripts/Game/Sfx.cs::Sfx.Logging` | none (local process) | process owner (no check) |
| OP-040 | CLI | `-rampage-auto` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-041 | CLI | `-rampage-hud` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-042 | CLI | `-rampage-audio` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-043 | CLI | `-rampage-clip <dir>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-044 | CLI | `-rampage-own <id>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-045 | CLI | `-rampage-scout <path>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-046 | CLI | `-rampage-frames <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-047 | CLI | `-rampage-skip <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-048 | CLI | `-rampage-blasts <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-049 | CLI | `-rampage-leap <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-050 | CLI | `-rampage-stats <path>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-051 | CLI | `-rampage-seconds <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-052 | CLI | `-rampage-timeup <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-053 | CLI | `-rampage-derail <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-054 | CLI | `-rampage-eye <x,y,z,x,y,z>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-055 | CLI | `-rampage-stage <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-056 | CLI | `-rampage-seed <n>` | app | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` | none (local process) | process owner (no check) |
| OP-057 | CLI | `-rampage-time <id>` | app | `unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.SimStage` | none (local process) | process owner (no check) |
| OP-058 | CLI | `-rampage-weather <id>` | app | `unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.SimStage` | none (local process) | process owner (no check) |
| OP-059 | CLI | `-rampage-heli-deaths` | app | `unity/Assets/Scripts/Rampage/HeliDeathsCapture.cs::HeliDeathsCapture.From` | none (local process) | process owner (no check) |
| OP-060 | CLI | `-slice-auto` | app | `unity/Assets/Scripts/SliceGame.cs::SliceGame.Awake` | none (local process) | process owner (no check) |
| OP-061 | CLI | `-slice-shot <png>` | app | `unity/Assets/Scripts/SliceGame.cs::SliceGame.Awake` | none (local process) | process owner (no check) |
| OP-062 | CLI | `-slice-shot-at <s>` | app | `unity/Assets/Scripts/SliceGame.cs::SliceGame.Awake` | none (local process) | process owner (no check) |
| OP-063 | CLI | Unity player arguments (`-screen-width`, `-logFile` and the like) | framework | Unity player (not in the repo) | none (local process) | process owner (no check) (framework default) |
| OP-064 | CLI | `-executeMethod SliceBuild.Ping` | app | `unity/Assets/Editor/SliceBuild.cs::SliceBuild.Ping` | none (local process) | process owner (no check) |
| OP-065 | CLI | `-executeMethod SliceBuild.Build`, menu `Slice/Build` | app | `unity/Assets/Editor/SliceBuild.cs::SliceBuild.Build` | none (local process) | process owner (no check) |
| OP-066 | CLI | `-executeMethod SliceBuild.Setup` | app | `unity/Assets/Editor/SliceBuild.cs::SliceBuild.Setup` | none (local process) | process owner (no check) |
| OP-067 | CLI | `-executeMethod SliceBuild.BuildRampage [-kaijuVersion <v>]` | app | `unity/Assets/Editor/SliceBuild.cs::SliceBuild.BuildRampage` | none (local process) | process owner (no check) |
| OP-068 | CLI | editor static `SliceShot.ShaderErrors()` (no caller in the repo) | app | `unity/Assets/Editor/SliceShot.cs::SliceShot.ShaderErrors` | none (local process) | process owner (no check) |
| OP-069 | CLI | editor static `SliceShot.Still(path)` (no caller in the repo) | app | `unity/Assets/Editor/SliceShot.cs::SliceShot.Still` | none (local process) | process owner (no check) |
| OP-070 | RPC | Godot `KaijuBuckets` (8 methods) | app | `native/src/kaiju_buckets.cpp::KaijuBuckets::_bind_methods` | none (local process) | process owner (no check) |
| OP-071 | RPC | Godot `KaijuBuilding` (1 method) | app | `native/src/kaiju_building.cpp::KaijuBuilding::_bind_methods` | none (local process) | process owner (no check) |
| OP-072 | RPC | Godot `KaijuCarve` (5 methods) | app | `native/src/kaiju_carve.cpp::KaijuCarve::_bind_methods` | none (local process) | process owner (no check) |
| OP-073 | RPC | Godot `KaijuMesher` (4 methods) | app | `native/src/kaiju_mesher.cpp::KaijuMesher::_bind_methods` | none (local process) | process owner (no check) |
| OP-074 | RPC | Godot `KaijuSettle` (11 methods) | app | `native/src/kaiju_settle.cpp::KaijuSettle::_bind_methods` | none (local process) | process owner (no check) |
| OP-075 | RPC | Godot `KaijuWalk` (3 methods) | app | `native/src/kaiju_walk.cpp::KaijuWalk::_bind_methods` | none (local process) | process owner (no check) |
| OP-076 | RPC | Godot `KaijuWater` (1 method) | app | `native/src/kaiju_water.cpp::KaijuWater::_bind_methods` | none (local process) | process owner (no check) |
| OP-077 | CLI | Godot `--fx-pool-report` (after `--`) | app | `scenes/fx_pool.gd::_exit_tree` | none (local process) | process owner (no check) |
| OP-078 | CLI | Godot `--kaiju-rigid` (after `--`) | app | `scenes/voxel_skin.gd::show_rigid_voxels` | none (local process) | process owner (no check) |
| OP-079 | EVENT | Godot `EventBus.run_started(species_id)` | app | `autoload/event_bus.gd::run_started` | none (local process) | process owner (no check) |
| OP-080 | EVENT | Godot `EventBus.run_ended(result)` | app | `autoload/event_bus.gd::run_ended` | none (local process) | process owner (no check) |
| OP-081 | EVENT | Godot `EventBus.upgrade_bought(id)` | app | `autoload/event_bus.gd::upgrade_bought` | none (local process) | process owner (no check) |
| OP-082 | UI | Title CONTINUE GAME on slot n | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ContinueSlot`; Godot `scenes/main.gd::_continue_slot` | none (local process) | process owner (no check) |
| OP-083 | UI | Title NEW KAIJU on slot n (YES, START OVER on a taken slot) | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.NewGame`; Godot `scenes/main.gd::_new_game` | none (local process) | process owner (no check) |
| OP-084 | UI | Title DELETE then YES, DELETE on slot n | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.DeleteSlot`; Godot `scenes/main.gd::_delete_slot` | none (local process) | process owner (no check) |
| OP-085 | UI | Creation INJECT SPECIAL K (species id) | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnSpeciesChosen`; Godot `scenes/main.gd::_on_species_chosen` | none (local process) | process owner (no check) |
| OP-086 | UI | Globe LAUNCH on a continent whose city is real | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.StartRampage`; Godot `scenes/globe_missions.gd::_start_city` | none (local process) | process owner (no check) |
| OP-087 | UI | Globe LAUNCH on a stand-in continent, then WIN (or a bonus) / LOSE | app | `unity/Assets/Scripts/Game/Screens/GlobeMissionResult.cs::MissionResult.Show`, then `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowGlobe`; Godot `scenes/globe_missions.gd::_won` / `_lost`, then `scenes/main.gd::_on_globe_returned` | none (local process) | process owner (no check) |
| OP-088 | UI | Lab card read (the specimen card after a death) | app | `unity/Assets/Scripts/Game/Screens/CreationLabCard.cs::LabCard.Show`; Godot `scenes/specimen_card.gd::done` | none (local process) | process owner (no check) |
| OP-089 | UI | Pause END RAMPAGE then YES, END IT | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnPause`; Godot `scenes/rampage_hud.gd::_end_now` | none (local process) | process owner (no check) |
| OP-090 | EVENT | Rampage finished (the end beat is done) | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnFinished`; Godot `scenes/main.gd::_on_rampage_finished`, `scenes/globe_missions.gd::_city_over` | none (local process) | process owner (no check) |
| OP-091 | UI | Results BACK, then WIN (or a bonus) / LOSE after a real city | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnFinished` (its `MissionResult.Show` callback); Godot `scenes/globe_missions.gd::_back_to_globe`, then `_won` / `_lost` | none (local process) | process owner (no check) |
| OP-092 | UI | Tree node bought | app | `unity/Assets/Scripts/Game/Screens/TreeScreen.cs::TreeScreen.Bought`; Godot `scenes/main.gd::_on_bought` | none (local process) | process owner (no check) |
| OP-093 | UI | Tree ENDLESS MODE | app | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTree`; Godot `scenes/main.gd::_show_tree` | none (local process) | process owner (no check) |
| OP-094 | UI | Demo end TRY ENDLESS MODE / KEEP PLAYING | app | `unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs::DemoEndScreen.Show`; Godot `scenes/main.gd::_show_demo_end` | none (local process) | process owner (no check) |
| OP-095 | JOB | Legacy save adoption, on every slot check | app | `unity/Assets/Scripts/GameLogic/SaveFile.Legacy.cs::Kaiju.Game.SaveFile.AdoptLegacy`; Godot `autoload/save_file.gd::adopt_legacy` | none (local process) | process owner (no check) |
| OP-096 | JOB | First-load mark, when the loading screen hides | app | `unity/Assets/Scripts/Game/Screens/Loading.cs::Loading.HideWhenDrawn`; Godot has none | none (local process) | process owner (no check) |

Out of scope by the director's ruling: the Windows calls the game makes outward (XInput, user32, the shell; see [external-integrations.md](external-integrations.md)), the command lines of `tools/` scripts, `tools/capture/`, `unity/SimTests` and the internals of `GameLogic/`.

## Shared policy constants

| Constant | Value | Meaning |
|---|---|---|
| `REGION` (`unity/native/kaiju_core.cpp`) | 16 | Cells per side of a mesh region; `kc_region_bbox` and `kc_mesh_region` take region coordinates in these units |
| `KcVertex`, `KcTip`, `KcParticle` packing | 1 byte (`#pragma pack(push, 1)` in C++, `Pack = 1` in C#) | The three structs cross the ABI by value layout; a change on one side must be made on the other |
| Grid layout (`unity/Assets/Scripts/Native.cs::Native`) | index `x + z*w + y*w*d`, one byte per cell, 0 = empty | Every grid argument uses it |
| `RampageGame.TICK` | 1/60 s | The fixed sim step the game passes to `Step` |
| `RampageGame.MAX_STEPS` | 4 | The most sim steps run in one rendered frame |
| `RampageSim.HELD`, `ULTIMATE`, `Dash.BUTTON`, `BREATH` | 1, 2, 4, 8 | Bits of the `buttons` argument to `Step` |
| `GameFlow.SMOKE_TIMEUP` | 6 | Seconds into a `-flow-smoke` rampage at which the host forces time up |
| `GameFlow.SMOKE_DIR` | `flow_smoke` | Smoke-run save folder under `Application.temporaryCachePath` |
| `ClassDB.UseNative` (`unity/Assets/Scripts/Sim/Runtime/Gd.cs`) | `true` | Lets the sim use the DLL's passes; SimTests sets it from `SIM_NATIVE` |

## Operation details

### The C ABI (OP-001 to OP-025)

The managed side imports these with `[DllImport("kaiju_core")]` and the default calling convention. Each C# signature matches its C signature, argument for argument. Two classes import them:

- `unity/Assets/Scripts/Native.cs::Native` (the views) imports the 13 functions of `kaiju_core.cpp`. It has no load probe.
- `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative` (the sim) imports `kc_label`, `kc_islands` and the 12 functions of `kaiju_sim.cpp`. Its `Available` property calls `kc_sim_version` once and treats `DllNotFoundException` or `EntryPointNotFoundException` as "no DLL".

The sim never calls `KaijuNative` directly. The generated sim asks `Kaiju.Sim.ClassDB.ClassExists("KaijuSettle")` or `("KaijuWater")`, which is true only when `ClassDB.UseNative` is on and `KaijuNative.Available` is true. It then calls the Godot-shaped wrappers `Kaiju.Sim.KaijuSettle.Call(name, ...)` and `Kaiju.Sim.KaijuWater.Call("step", ...)`, which marshal the arguments and call the import. When the class doesn't exist, the sim takes its own C# pass, which the code says gives the same results.

The caller owns and sizes every buffer. The C side checks no length beyond the `cap` arguments (`unity/Assets/Scripts/Native.cs::Native`, header comment). A function with a result of unknown length keeps it in `thread_local` storage until a `_copy` call on the same thread hands it over.

`tools/unity/check_core.py` loads the DLL with `ctypes` and checks eight of these functions against Godot's results; `tools/unity/slicebake/SliceDigests.cs` calls both import classes for the slice's digests.

### OP-001 `kc_version`
RPC: `int kc_version()` (`unity/native/kaiju_core.cpp::kc_version`)

- **Triggers when:** the slice starts; `unity/Assets/Scripts/SliceGame.cs::SliceGame.Load` logs the core version.
- **Request / event read:** none.
- **Steps:** returns a constant.
- **Returns:** 1.
- **Side effects:** none.
- **Errors:** `DllNotFoundException` in the caller when the DLL is missing; `SliceGame.Awake` runs `Load` inside a try/catch that logs the exception.
- **Auth:** none; see Authentication above.

### OP-002 `kc_carve_sphere`
RPC: `int kc_carve_sphere(uint8_t *cells, uint8_t *drawn, int w, int h, int d, float cx, float cy, float cz, float r, int32_t *out, int cap)` (`unity/native/kaiju_core.cpp::kc_carve_sphere`)

- **Triggers when:** the slice carves a body (`unity/Assets/Scripts/City.cs::City.CarveBody`); `SliceDigests` also calls it.
- **Request / event read:** the grid and its size, a centre and radius in cell units, an optional `drawn` grid (may be null), an output index buffer and its `cap`.
- **Steps:** scans the box around the sphere, clamped to the grid; clears each cell whose centre lies within `r`, in `cells` and, when given, in `drawn`; writes removed indices until `cap` is reached.
- **Returns:** the number of cells removed, which can exceed `cap`. Only the first `cap` indices are written.
- **Side effects:** writes `cells`, `drawn` and `out` in place.
- **Errors:** none raised. A buffer smaller than the grid is undefined behaviour.
- **Auth:** none; see Authentication above.

### OP-003 `kc_label`
RPC: `int kc_label(const uint8_t *cells, const uint8_t *fix, int has_fixtures, int w, int h, int d, int32_t *lab)` (`unity/native/kaiju_core.cpp::kc_label`)

- **Triggers when:** a settle starts in the slice (`unity/Assets/Scripts/City.cs::City.StartSettle`), and when the sim builds its support (`unity/Assets/Scripts/Sim/Game/VoxelSupport.cs::Kaiju.Sim.VoxelSupport.VoxelSupport` through `KaijuSettle.Call("label")`).
- **Request / event read:** the cell grid, an optional fixture grid with its flag, the grid size and a label buffer of `w*h*d` ints.
- **Steps:** zeroes `lab`, then labels each grounded part 1, 2, … in scan order of its first ground cell; 0 means not grounded.
- **Returns:** the number of grounded parts.
- **Side effects:** writes `lab`.
- **Errors:** none raised. On the sim side `KaijuSettle` returns an empty result when the array sizes don't match the grid.
- **Auth:** none; see Authentication above.

### OP-004 `kc_islands`
RPC: `int kc_islands(const int32_t *lab, const uint8_t *cells, const uint8_t *fix, int has_fixtures, int w, int h, int d, int32_t *out, int out_cap, int32_t *sizes, int size_cap, int32_t *total)` (`unity/native/kaiju_core.cpp::kc_islands`)

- **Triggers when:** `City.StartSettle` in the slice; the sim's `VoxelSupport.Islands` through `KaijuSettle.Call("islands")`.
- **Request / event read:** the labels from `kc_label`, the grids, output buffers with their caps.
- **Steps:** walks the cells that are solid but not grounded, in scan order, floods each part, and packs its cells into `out` with its size in `sizes`.
- **Returns:** the number of parts written; `*total` receives the number of cells written.
- **Side effects:** writes `out`, `sizes` and `total`.
- **Errors:** none raised; output stops at the caps.
- **Auth:** none; see Authentication above.

### OP-005 `kc_topple`
RPC: `int kc_topple(const int32_t *lab, const uint8_t *cells, const uint8_t *fix, int w, int h, int d, int count, KcTip *out, int cap)` (`unity/native/kaiju_core.cpp::kc_topple`)

- **Triggers when:** `City.StartSettle` in the slice.
- **Request / event read:** the labels, grids and the part count from `kc_label`.
- **Steps:** for each grounded part, finds the lowest level whose load has its centre of mass outside the box of the cells standing on a structural cell there, and writes a `KcTip` (part, level, tip direction, pivot).
- **Returns:** the number of tips written; 0 when `count <= 0`.
- **Side effects:** writes `out`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-006 `kc_region_bbox`
RPC: `int kc_region_bbox(const uint8_t *cells, int w, int h, int d, int rx, int ry, int rz, int32_t *lo, int32_t *hi)` (`unity/native/kaiju_core.cpp::kc_region_bbox`)

- **Triggers when:** a region is remeshed (`unity/Assets/Scripts/City.cs::City.Remesh`, `unity/Assets/Scripts/Rampage/CityDraw.cs::CityDraw.Remesh`).
- **Request / event read:** the grid, its size and a region coordinate (in `REGION` units).
- **Steps:** counts the region's solid cells and their box.
- **Returns:** the solid count; `lo` (inclusive) and `hi` (exclusive) receive the box in cells.
- **Side effects:** writes `lo` and `hi`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-007 `kc_cells_bounds`
RPC: `void kc_cells_bounds(const int32_t *index, int n, int w, int d, int32_t *lo, int32_t *hi)` (`unity/native/kaiju_core.cpp::kc_cells_bounds`)

- **Triggers when:** a part splits off into its own body (`unity/Assets/Scripts/City.cs::City.Split`, `unity/Assets/Scripts/Rampage/CityDraw.BodyBite.cs::CityDraw.Lift`, `unity/Assets/Scripts/Rampage/CityDraw.cs::CityDraw.FallStart`).
- **Request / event read:** a list of cell indices and the grid's plan size.
- **Steps:** computes the box of the listed cells.
- **Returns:** nothing; `lo` (inclusive) and `hi` (exclusive) receive the box.
- **Side effects:** writes `lo` and `hi`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-008 `kc_cells_move`
RPC: `void kc_cells_move(uint8_t *cells, uint8_t *drawn, const uint8_t *looks, const int32_t *index, int n, int w, int d, const int32_t *lo, int nw, int nd, uint8_t *dst_cells, uint8_t *dst_drawn, uint8_t *dst_looks)` (`unity/native/kaiju_core.cpp::kc_cells_move`)

- **Triggers when:** the same three callers as OP-007, right after it.
- **Request / event read:** the source grids, the cell list, the box origin `lo` from OP-007 and the destination plan size.
- **Steps:** copies each listed cell into the smaller grid at `lo` and clears `cells` and `drawn` at the source.
- **Returns:** nothing.
- **Side effects:** writes both source and destination grids. The caller must zero-fill the destination grids first.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-009 `kc_mesher_create`
RPC: `KcMesher *kc_mesher_create(int w, int h, int d, int ox, int oy, int oz, float fx, float fy, float fz, float voxel, const uint8_t *looks, const uint8_t *palette_rgba, const uint8_t *finish, int mirror)` (`unity/native/kaiju_core.cpp::kc_mesher_create`)

- **Triggers when:** a body or city block gets a mesher (`unity/Assets/Scripts/City.cs::City.NewBody`, `unity/Assets/Scripts/Rampage/CityDraw.cs::CityDraw.Bake`, `CityDraw.Body`).
- **Request / event read:** grid size, origin, a float offset, voxel size, the looks grid, a 256-entry RGBA palette, a 256-entry finish table and a mirror flag.
- **Steps:** allocates a `KcMesher` with `new` and copies the tables into it. The mesher is read-only afterwards.
- **Returns:** an opaque handle (`IntPtr` in C#).
- **Side effects:** native heap allocation that only OP-010 frees.
- **Errors:** none raised by the code.
- **Auth:** none; see Authentication above.

### OP-010 `kc_mesher_destroy`
RPC: `void kc_mesher_destroy(KcMesher *m)` (`unity/native/kaiju_core.cpp::kc_mesher_destroy`)

- **Triggers when:** a body or the city goes away (`City.DestroyBody`, `City.Dispose`, `CityDraw.Bake`, `CityDraw.Free`).
- **Request / event read:** the handle.
- **Steps:** `delete m`.
- **Returns:** nothing.
- **Side effects:** frees the mesher. A handle used after this is undefined behaviour.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-011 `kc_mesh_region`
RPC: `void kc_mesh_region(const KcMesher *m, const uint8_t *g, int rx, int ry, int rz, int32_t *out_verts, int32_t *out_index)` (`unity/native/kaiju_core.cpp::kc_mesh_region`)

- **Triggers when:** a region is meshed, in a job (`City`'s and `CityDraw`'s nested `MeshJob.Execute`) or at bake time (`CityDraw.Bake`).
- **Request / event read:** the mesher, a drawn grid and a region coordinate.
- **Steps:** meshes the region into this thread's `tl_verts` and `tl_index` buffers.
- **Returns:** nothing; `out_verts` and `out_index` receive the counts, so the caller can size its mesh data before OP-012.
- **Side effects:** overwrites the calling thread's mesh buffers.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-012 `kc_mesh_copy`
RPC: `void kc_mesh_copy(KcVertex *dst_verts, uint32_t *dst_index)` (`unity/native/kaiju_core.cpp::kc_mesh_copy`)

- **Triggers when:** right after OP-011, on the same thread, by the same callers.
- **Request / event read:** two destination buffers sized from OP-011's counts.
- **Steps:** `memcpy` from the thread's buffers, skipping an empty one.
- **Returns:** nothing.
- **Side effects:** writes the destinations.
- **Errors:** none raised. Called on another thread, it copies that thread's buffers instead.
- **Auth:** none; see Authentication above.

### OP-013 `kc_debris`
RPC: `int kc_debris(const KcMesher *m, const int32_t *index, int n, const float *mat, const float *velocity, const float *centre, float burst, float up, float scatter, uint32_t tick, KcParticle *out, int cap)` (`unity/native/kaiju_core.cpp::kc_debris`)

- **Triggers when:** carved cells turn into debris (`unity/Assets/Scripts/Debris.cs::Debris.Spawn`, `Debris.SpawnAll`).
- **Request / event read:** the body's mesher (for size and palette), the carved cell indices, the body's column-major matrix in Unity axes, its velocity, a burst centre, the burst, up and scatter amounts, and a tick that seeds the scatter.
- **Steps:** for `min(n, cap)` cells, writes a world position, the palette colour, a velocity (the body's plus a seeded burst away from `centre`) and the hash used.
- **Returns:** the number of particles written.
- **Side effects:** writes `out`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-014 `kc_sim_version`
RPC: `int kc_sim_version()` (`unity/native/kaiju_sim.cpp::kc_sim_version`)

- **Triggers when:** the first read of `Kaiju.Sim.KaijuNative.Available`.
- **Request / event read:** none.
- **Steps:** returns a constant. The comment says it is present only in a DLL that has the sim's calls.
- **Returns:** 1. `Available` is true when the result is at least 1.
- **Side effects:** none; `Available` caches the result for the process.
- **Errors:** a missing DLL or entry point throws in the caller, and `KaijuNative.Probe` turns either into `false`.
- **Auth:** none; see Authentication above.

### OP-015 `kc_floors`
RPC: `void kc_floors(const int32_t *lab, const uint8_t *cells, const uint8_t *fix, int w, int h, int d, int count, int64_t *ms, int64_t *xs, int64_t *zs, int32_t *bx)` (`unity/native/kaiju_sim.cpp::kc_floors`)

- **Triggers when:** `unity/Assets/Scripts/Sim/Game/VoxelSupport.cs::Kaiju.Sim.VoxelSupport._Floors` through `KaijuSettle.Call("floors")`.
- **Request / event read:** labels, grids and the part count.
- **Steps:** sums, per part and level, the mass and its x and z moments, and the box of the cells standing on a structural cell.
- **Returns:** nothing. `ms`, `xs` and `zs` are `count*(h+1)` long; `bx` is `count*h*4`.
- **Side effects:** writes the four arrays.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-016 `kc_gather`
RPC: `int kc_gather(const int32_t *lab, const uint8_t *cells, int n, int from, int label, int32_t *out)` (`unity/native/kaiju_sim.cpp::kc_gather`)

- **Triggers when:** `unity/Assets/Scripts/Sim/Game/VoxelFrame.cs::Kaiju.Sim.VoxelFrame.Settle` through `KaijuSettle.Call("gather")`, which calls it twice: once to count, once to fill.
- **Request / event read:** labels, cells, a start index and a label.
- **Steps:** from `from` to `n`, finds the solid cells with that label; writes them only when `out` is not null.
- **Returns:** the number of cells found.
- **Side effects:** writes `out` when given.
- **Errors:** none raised. `KaijuSettle` returns an empty array when the label array's size is not `n` or `from < 0`.
- **Auth:** none; see Authentication above.

### OP-017 `kc_land`
RPC: `void kc_land(const int32_t *idx, int count, const uint8_t *cells, int w, int h, int d, int64_t *o)` (`unity/native/kaiju_sim.cpp::kc_land`)

- **Triggers when:** a fallen part lands (`unity/Assets/Scripts/Sim/Game/VoxelSupport.cs::Kaiju.Sim.VoxelSupport._LandNative` and `unity/Assets/Scripts/Sim/Game/CarvingCells.cs::Kaiju.Sim.CarvingCells.Drop`, through `KaijuSettle.Call("land")`).
- **Request / event read:** the part's cell indices and the grid.
- **Steps:** the C port of Godot's `KaijuSettle.land`, same scan order; the doc doesn't restate the nine output values, which `VoxelSupport._LandNative` and `CarvingCells.Drop` unpack.
- **Returns:** nothing; `o` (9 values, zeroed by the caller) receives the result.
- **Side effects:** writes `o`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-018 `kc_chunk_counts`
RPC: `void kc_chunk_counts(const uint8_t *cells, int64_t n, const int32_t *cx, const int32_t *cz, const int32_t *fy, const int32_t *geo, int chunks, int32_t *o)` (`unity/native/kaiju_sim.cpp::kc_chunk_counts`)

- **Triggers when:** `unity/Assets/Scripts/Sim/Game/CarvingCells.cs::Kaiju.Sim.CarvingCells.Counts` through `KaijuSettle.Call("chunk_counts")`.
- **Request / event read:** the cells, the chunk lookup tables, `geo = [w, d, h, bw, bd]`.
- **Steps:** counts the solid cells of each chunk.
- **Returns:** nothing; `o` (`chunks` long, zeroed by the caller) receives the counts.
- **Side effects:** writes `o`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-019 `kc_part_info`
RPC: `void kc_part_info(const int32_t *idx, int count, const uint8_t *cells, const int32_t *cx, const int32_t *cz, const int32_t *fy, const int32_t *geo, int32_t *lv, int32_t *o)` (`unity/native/kaiju_sim.cpp::kc_part_info`)

- **Triggers when:** a part falls (`unity/Assets/Scripts/Sim/Game/CarvingCells.cs::Kaiju.Sim.CarvingCells.Fallen` through `KaijuSettle.Call("part_info")`).
- **Request / event read:** the part's cells, the grid and chunk tables, and `lv`, the caller's copy of the live counts.
- **Steps:** the C port of Godot's `KaijuSettle.part_info`; `CarvingCells.Fallen` unpacks the 11 output values.
- **Returns:** nothing; `o` (11 values) receives the result.
- **Side effects:** updates `lv` in place.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-020 `kc_wear`
RPC: `int kc_wear(uint8_t *c, float *wr, const float *at, const float *amounts, int even, const int32_t *sp, int n_spans, const float *strength, const double *nums, const int32_t *ints, const int32_t *cx, const int32_t *cz, const int32_t *fy, int32_t *lv)` (`unity/native/kaiju_sim.cpp::kc_wear`)

- **Triggers when:** damage wears a building's cells (`unity/Assets/Scripts/Sim/Game/CarvingCells.cs::Kaiju.Sim.CarvingCells.Wear` through `KaijuSettle.Call("wear")`).
- **Request / event read:** the caller's copies of the cells `c`, the wear `wr` and the live counts `lv`; the damage per column (`at`) or per span (`amounts`, when `even` is set); spans and strengths; `nums = [damage, mult, hp, weakest]`; `ints = [w, d, h, bw, bd, floors, offset y, res]`.
- **Steps:** applies the wear and removes the cells it breaks.
- **Returns:** the number of cells removed. Their indices and materials wait in thread-local storage for OP-021.
- **Side effects:** updates `c`, `wr` and `lv` in place.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-021 `kc_wear_copy`
RPC: `void kc_wear_copy(int32_t *removed, uint8_t *mats)` (`unity/native/kaiju_sim.cpp::kc_wear_copy`)

- **Triggers when:** right after OP-020, on the same thread, inside `KaijuSettle`'s wear call.
- **Request / event read:** two buffers sized from OP-020's result.
- **Steps:** copies `removed_out` and `mats_out`.
- **Returns:** nothing.
- **Side effects:** writes the buffers.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-022 `kc_beam_at`
RPC: `void kc_beam_at(const int32_t *sp, int n_spans, const int32_t *ints, const double *nums, float *a)` (`unity/native/kaiju_sim.cpp::kc_beam_at`)

- **Triggers when:** a beam crosses a building (`unity/Assets/Scripts/Sim/Game/CarvingCells.cs::Kaiju.Sim.CarvingCells.BeamAt` through `KaijuSettle.Call("beam_at")`).
- **Request / event read:** spans, `ints = [w, d, offset x, offset z, res]`, `nums = [world x0, world z0, origin x, origin y, dir x, dir y, length, half]`.
- **Steps:** computes, per column, how much of the beam reaches it. The vector maths stays in float32, as Godot's `Vector2` does.
- **Returns:** nothing; `a` (`w*d` long) receives the amounts.
- **Side effects:** writes `a`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-023 `kc_cells`
RPC: `int64_t kc_cells(const int32_t *in, const double *nums, const int32_t *ids, int n_ids, int32_t *out6)` (`unity/native/kaiju_sim.cpp::kc_cells`)

- **Triggers when:** a building's cells are generated (`unity/Assets/Scripts/Sim/Game/BuildingCellsNative.cs::Kaiju.Sim.BuildingCellsNative.Fill` through `KaijuSettle.Call("cells")`).
- **Request / event read:** `ints = [w, d, floors, res, style, tier, column_bay, party side bits, neon count]`, `nums = [x, z, sign chance]` and the material ids.
- **Steps:** generates the building's cells into thread-local storage.
- **Returns:** the byte count for OP-024; `out6` receives the offset, then the dimensions. Returns -1 when an argument is invalid (a non-positive size or neon count, too few ids) or a cell falls outside the grid; the caller then uses its C# generation.
- **Side effects:** fills the thread's `cells_out` buffer.
- **Errors:** -1, handled by the caller as above.
- **Auth:** none; see Authentication above.

### OP-024 `kc_cells_copy`
RPC: `void kc_cells_copy(uint8_t *dst)` (`unity/native/kaiju_sim.cpp::kc_cells_copy`)

- **Triggers when:** right after a successful OP-023, on the same thread.
- **Request / event read:** a buffer of OP-023's byte count.
- **Steps:** copies `cells_out`.
- **Returns:** nothing.
- **Side effects:** writes `dst`.
- **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-025 `kc_water_step`
RPC: `double kc_water_step(const float *fl, float *d, const float *body, float *f, int64_t n, int64_t nx, int rx, int ry, int rw, int rh, int64_t subs, double h, double keep, double g, double cell, double rest, int open)` (`unity/native/kaiju_sim.cpp::kc_water_step`)

- **Triggers when:** the water moves each sim step (`unity/Assets/Scripts/Sim/Game/WaterSim.cs::Kaiju.Sim.WaterSim._StepNative` through `KaijuWater.Call("step")`).
- **Request / event read:** the floor heights, the caller's copies of depth `d` and flow `f`, the body mask, the grid size, a window `(rx, ry, rw, rh)`, the sub-step count and the physics constants.
- **Steps:** runs `subs` sub-steps over the window, with sums and products in doubles and columns stored in floats.
- **Returns:** the stir amount.
- **Side effects:** updates `d` and `f` in place.
- **Errors:** none raised. `KaijuWater.Call` throws `InvalidOperationException` for any name other than `step`.
- **Auth:** none; see Authentication above.

### The sim lifecycle (OP-026 to OP-030)

`Kaiju.Sim.RampageSim` is generated from `sim/rampage_sim.gd` and holds one rampage. The presentation builds it, steps it at a fixed tick, reads its public state and events, and ends it. The sim has no Unity dependency.

Read-only queries the presentation also calls, not listed as operations:

| Query | What it reads | Source |
|---|---|---|
| `Stat`, `SizeTier`, `BodyScale`, `StompRadius`, `AbilityReach`, `ReachHeight`, `ReachTop`, `Escalation`, `Destruction`, `LotBuildings`, `NearestStanding` | The run's stats and the city's state | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim` |
| `Content.Section`, `Look`, `SpeciesDef`, `Tuning` | Loaded game data ([data-model.md](data-model.md)) | `unity/Assets/Scripts/Sim/Game/Content.cs::Kaiju.Sim.Content` |
| `Seeds.Make` | A seeded `RandomNumberGenerator` per stream name | `Kaiju.Sim.Seeds` |
| `CityGen`, `CityGrowth.Layout` | A city layout for a stage and seed | `Kaiju.Sim.CityGrowth` |
| `Campaign.State`, `CarryUnlocks`, `UpgradeTree.RunStats` | Campaign and upgrade state | `Kaiju.Sim.Campaign`, `Kaiju.Sim.UpgradeTree` |
| `Demo.Allows`, `Demo.Enabled`, `Demo.FeedbackUrl` | Demo limits | `Kaiju.Sim.Demo` |
| `TimeOfDay` | The time-of-day look | `Kaiju.Sim.TimeOfDay` |

### OP-026 `new RampageSim(stats, tuning, layout, rng)`
RPC: `RampageSim(GDict pStats, GDict tuning, GArray<GDict> layout, RandomNumberGenerator rng)` (`unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.RampageSim`)

- **Triggers when:** a rampage loads (`unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.SimStage`, possibly on a `Task.Run` worker), the title screen builds its city (`unity/Assets/Scripts/Game/Ui/TitleCityView.cs::TitleCityView`, on `Task.Run`), and the stage reveal builds its tower (`unity/Assets/Scripts/Game/Ui/RevealStageView.cs::RevealStageView`). `unity/Assets/Scripts/Sim/Verify/SimLog.cs` builds one for the replay checks.
- **Request / event read:** the run's stats, the tuning section, the city layout and the army's seeded RNG (`Seeds.Make("army", seed)`).
- **Steps:** calls `SimTeardown.Note`; sets the stats, hp, `timeLeft = Stat("run_seconds")`, the buildings, the rail and bridge pieces and the grid; ends with `RampageSimParts.Make`, which builds the run's parts in order. A comment says to set `abilityType` before the first step.
- **Returns:** the sim.
- **Side effects:** none outside the object.
- **Errors:** none caught; a malformed layout or stats dictionary throws from the generated code.
- **Auth:** none; see Authentication above.

### OP-027 `RampageSim.Step`
RPC: `GArray<GDict> Step(double dt, Vector2 move, bool signaturePressed, long buttons = 0)` (`unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Step`)

- **Triggers when:** every fixed tick of a rampage, from `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Update` only (`TICK = 1/60`, at most `MAX_STEPS = 4` per frame), and in `SimLog` replays.
- **Request / event read:** the step length, the stick (`move`, limited to length 1, ignored below 0.05), the signature button and the button bits (`HELD`, `ULTIMATE`, `Dash.BUTTON`, `BREATH`).
- **Steps:** starts a new event list; steps the water; returns early while the death holds or the emergence runs; otherwise runs the clock and regen, the movement, the powers, the body (with the dash bit), the tail, strikes, stomp, `SignatureStrike.StepButtons`, the powers' step, collapse, explosives, the ground and the sky, the rail, `Endless.Step` and `news.Step`; finally calls `End(why)` when `Endless.OverReason` gives a reason.
- **Returns:** this step's events (OP-031).
- **Side effects:** mutates the whole sim. `RampageGame` passes the events to `city.FrameEvents`, then fans each one out to every view.
- **Errors:** none caught.
- **Auth:** none; see Authentication above.

### OP-028 `RampageSim.End`
RPC: `void End(string reason, bool now = false)` (`unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.End`)

- **Triggers when:** the pause menu's End Rampage (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow`, `game.Sim.End("ended")`); inside the sim from `Step` when `Endless.OverReason` returns a reason, and from `DeathOverload` with `now = true`.
- **Request / event read:** the reason and the `now` flag.
- **Steps:** unless `now`, asks `death.Begin(reason)`; if that starts the death overload it returns without ending. Otherwise sets `over` and `endReason`, clamps hp to at least 0 and appends a `run_over` event with the reason.
- **Returns:** nothing.
- **Side effects:** the sim is over; earnings are kept.
- **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-029 `RampageSim.Result`
RPC: `GDict Result()` (`unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Result`)

- **Triggers when:** the run is over (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.ResultNow`), and in `SimLog` replays.
- **Request / event read:** the sim's tallies.
- **Steps:** `RunTally.Result(this)` merged with `vip.Summary()`.
- **Returns:** the result dictionary. `ResultNow` adds `civilians` and `fled`, which only the view counts.
- **Side effects:** none.
- **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-030 `RampageSim.Dispose`
RPC: `void Dispose()` (`unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Dispose`)

- **Triggers when:** `TitleCityView` and `RevealStageView` tear down. `RampageGame` never calls it.
- **Request / event read:** none.
- **Steps:** calls `SimTeardown.Cut(this)`.
- **Returns:** nothing.
- **Side effects:** none in C#: `unity/Assets/Scripts/Sim/Runtime/Gd.cs::Kaiju.Sim.SimTeardown` has empty `Note` and `Cut`. In Godot it breaks the reference rings between the sim and its parts so the sim can be freed.
- **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-031 sim event stream
EVENT: each `GDict` in the list `RampageSim.Step` returns, keyed by `"type"` (`unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Step`)

- **Triggers when:** a sim part appends to the step's `_events` list; the catalogue below names each type's emitter.
- **Request / event read:** `"type"` plus fields that vary by type; each view reads the fields of the types it handles.
- **Steps:** `RampageGame.Update` hands the list to `city.FrameEvents`, then calls `RampageGame.Fan(e)` for each event, which passes it to every view (city, rubble, event effects, army, VIP, breath, thunder, rooftops, leap, slam, rail, strike, post effects, street, audio, HUD, slow motion, and the HUD rumble when hosted).
- **Returns:** nothing to the sim; delivery is one-way.
- **Side effects:** whatever each view draws or plays. The views never write back into the sim through events.
- **Errors:** a view that throws on an event throws out of `RampageGame.Update`; `RampageGame` has no catch for it.
- **Auth:** none; see Authentication above.

#### Event catalogue

88 types. The emitter is the generated C# method that appends the event; its Godot source is the same method in `sim/`. The last column lists the Unity presentation files that name the type, found by grep, so it shows who reacts, not a proven call path. "none" means no Unity presentation file names it.

| Type | Emitter | Unity presentation files naming it |
|------|---------|------------------------------------|
| `ability` | `unity/Assets/Scripts/Sim/Game/BreathCone.cs::Kaiju.Sim.BreathCone.Breathe`, `unity/Assets/Scripts/Sim/Game/SignatureStrike.cs::Kaiju.Sim.SignatureStrike.Fire` | BreathView, RampageAudio, RampageGame, RampageLoad, StreetView, Wildlife |
| `agent_died` | `unity/Assets/Scripts/Sim/Game/Taskforce.cs::Kaiju.Sim.Taskforce._Kill` | none |
| `airstrike` | `unity/Assets/Scripts/Sim/Game/FinalStrike.cs::Kaiju.Sim.FinalStrike.Start` | AirstrikeView, RampageAudio |
| `airstrike_bomb` | `unity/Assets/Scripts/Sim/Game/FinalStrike.cs::Kaiju.Sim.FinalStrike._Land` | EventFx, RampageAudio, RampageGame |
| `beam_end` | `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers._Beam`, `unity/Assets/Scripts/Sim/Game/TaskforceGas.cs::Kaiju.Sim.TaskforceGas._Lock` | RampageAudio, ThunderView |
| `beam_start` | `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers.StartBeam` | RampageAudio, ThunderView |
| `building_regrown` | `unity/Assets/Scripts/Sim/Game/Endless.cs::Kaiju.Sim.Endless.Regrow` | RubbleView |
| `cells_carved` | `unity/Assets/Scripts/Sim/Game/Carving.cs::Kaiju.Sim.Carving._Finish` | CityDraw |
| `cells_promoted` | `unity/Assets/Scripts/Sim/Game/CarvingPromote.cs::Kaiju.Sim.CarvingPromote._Announce` | CityDraw |
| `chunks_broken` | `unity/Assets/Scripts/Sim/Game/Carving.cs::Kaiju.Sim.Carving._Finish`, `unity/Assets/Scripts/Sim/Game/SimDamage.cs::Kaiju.Sim.SimDamage.Cells` | CityDraw.BodyBite, EventFx, RubbleView |
| `coated` | `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers.Coat` | EventFx |
| `death_begin` | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload._Stagger` | none |
| `death_blast` | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload._RunFront` | none |
| `death_shard` | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload._Land` | none |
| `death_shatter` | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload._Shatter` | none |
| `death_stone` | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload.Step` | none |
| `explosion` | `unity/Assets/Scripts/Sim/Game/Explosives.cs::Kaiju.Sim.Explosives._Blow` | EventFx, RampageAudio, RampageGame |
| `fall_land` | `unity/Assets/Scripts/Sim/Game/Collapse.cs::Kaiju.Sim.Collapse._Land` | CityDraw, EventFx, PostFxView, RampageAudio, RampageGame, RubbleView, StreetView, Wildlife |
| `fall_start` | `unity/Assets/Scripts/Sim/Game/Collapse.cs::Kaiju.Sim.Collapse._FallEvent` | CityDraw, EventFx, RubbleView, StreetView |
| `fire_burning` | `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread._Burn` | EventFx |
| `fire_burnt` | `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread._BurnOut` | none |
| `fire_glow` | `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread._Heating` | none |
| `firework_burst` | `unity/Assets/Scripts/Sim/Game/Explosives.cs::Kaiju.Sim.Explosives._StepBursts` | EventFx, RampageAudio, RampageGame |
| `frost_cracked` | `unity/Assets/Scripts/Sim/Game/TaskforceFrost.cs::Kaiju.Sim.TaskforceFrost._Crack` | none |
| `frost_hit` | `unity/Assets/Scripts/Sim/Game/TaskforceFrost.cs::Kaiju.Sim.TaskforceFrost._Land` | none |
| `frost_launched` | `unity/Assets/Scripts/Sim/Game/TaskforceFrost.cs::Kaiju.Sim.TaskforceFrost.Launch` | none |
| `gas_cleared` | `unity/Assets/Scripts/Sim/Game/TaskforceGas.cs::Kaiju.Sim.TaskforceGas.Step` | none |
| `gas_cloud` | `unity/Assets/Scripts/Sim/Game/TaskforceGas.cs::Kaiju.Sim.TaskforceGas._Cloud` | none |
| `gas_launched` | `unity/Assets/Scripts/Sim/Game/TaskforceGas.cs::Kaiju.Sim.TaskforceGas.Launch` | none |
| `gas_lock` | `unity/Assets/Scripts/Sim/Game/TaskforceGas.cs::Kaiju.Sim.TaskforceGas._Lock` | none |
| `gunship_destroyed` | `unity/Assets/Scripts/Sim/Game/TaskforceGunships.cs::Kaiju.Sim.TaskforceGunships._Down` | ArmyView, RampageAudio |
| `gunship_laser` | `unity/Assets/Scripts/Sim/Game/TaskforceGunships.cs::Kaiju.Sim.TaskforceGunships.Step` | none |
| `gunship_spawned` | `unity/Assets/Scripts/Sim/Game/TaskforceGunships.cs::Kaiju.Sim.TaskforceGunships.Spawn` | none |
| `hazard_armed` | `unity/Assets/Scripts/Sim/Game/Explosives.cs::Kaiju.Sim.Explosives.Damaged` | RampageAudio |
| `heli_crashed` | `unity/Assets/Scripts/Sim/Game/AirWing.cs::Kaiju.Sim.AirWing._Fall` | ArmyView, ArmyView.HeliWreck, RampageAudio |
| `heli_destroyed` | `unity/Assets/Scripts/Sim/Game/AirWing.cs::Kaiju.Sim.AirWing.ClearDead` | ArmyView, RampageAudio |
| `heli_fired` | `unity/Assets/Scripts/Sim/Game/AirWing.cs::Kaiju.Sim.AirWing.Step` | ArmyView, RampageAudio |
| `heli_spawned` | `unity/Assets/Scripts/Sim/Game/AirWing.cs::Kaiju.Sim.AirWing.Spawn` | ArmyView |
| `kaiju_emerged` | `unity/Assets/Scripts/Sim/Game/Emergence.cs::Kaiju.Sim.Emergence._Land` | none |
| `landmark_felled` | `unity/Assets/Scripts/Sim/Game/RunNews.cs::Kaiju.Sim.RunNews.Step` | none |
| `leap` | `unity/Assets/Scripts/Sim/Game/Dash.cs::Kaiju.Sim.Dash._Start` | RampageAudio, Wildlife |
| `leap_land` | `unity/Assets/Scripts/Sim/Game/Dash.cs::Kaiju.Sim.Dash._Land` | EventFx, LeapView, RampageAudio, RampageGame, StompCracks, StreetView |
| `leap_off` | `unity/Assets/Scripts/Sim/Game/Dash.cs::Kaiju.Sim.Dash._Next` | EventFx, LeapView, RampageAudio |
| `mech_bomb` | `unity/Assets/Scripts/Sim/Game/TaskforceMechs.cs::Kaiju.Sim.TaskforceMechs._LandBombs` | none |
| `mech_died` | `unity/Assets/Scripts/Sim/Game/TaskforceMechs.cs::Kaiju.Sim.TaskforceMechs._Kill` | none |
| `mech_spawned` | `unity/Assets/Scripts/Sim/Game/TaskforceMechs.cs::Kaiju.Sim.TaskforceMechs.Place` | none |
| `mech_volley` | `unity/Assets/Scripts/Sim/Game/TaskforceMechs.cs::Kaiju.Sim.TaskforceMechs._Volley` | none |
| `railgun_aim` | `unity/Assets/Scripts/Sim/Game/TaskforceVolley.cs::Kaiju.Sim.TaskforceVolley._StartAim` | none |
| `railgun_hit` | `unity/Assets/Scripts/Sim/Game/TaskforceVolley.cs::Kaiju.Sim.TaskforceVolley._Fire` | PostFxView |
| `railgun_locked` | `unity/Assets/Scripts/Sim/Game/TaskforceVolley.cs::Kaiju.Sim.TaskforceVolley._Lock` | none |
| `railgun_missed` | `unity/Assets/Scripts/Sim/Game/TaskforceVolley.cs::Kaiju.Sim.TaskforceVolley._Fire` | none |
| `rooftop_destroyed` | `unity/Assets/Scripts/Sim/Game/Army.cs::Kaiju.Sim.Army._ClearDeadSquads` | RooftopView |
| `rooftop_fired` | `unity/Assets/Scripts/Sim/Game/Army.cs::Kaiju.Sim.Army._StepSquads` | RampageAudio, RooftopView |
| `run_over` | `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.End` | none |
| `slam` | `unity/Assets/Scripts/Sim/Game/Momentum.cs::Kaiju.Sim.Momentum._Hit` | CameraShake, RampageAudio, SlamView |
| `station_broken` | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail.BreakTrack` | RailView |
| `stomp` | `unity/Assets/Scripts/Sim/Game/RampageStomp.cs::Kaiju.Sim.RampageStomp._Land` | EventFx, HudRumble, PostFxView, RampageAudio, RampageGame, RampageWildlife, StreetView, TitleCityView |
| `stray_landed` | `unity/Assets/Scripts/Sim/Game/Army.cs::Kaiju.Sim.Army._LandStrays` | ArmyView, RampageAudio, StreetView |
| `strike_windup` | `unity/Assets/Scripts/Sim/Game/Strikes.cs::Kaiju.Sim.Strikes._Begin` | BreathView, RampageAudio |
| `surface_break` | `unity/Assets/Scripts/Sim/Game/Emergence.cs::Kaiju.Sim.Emergence._Surface` | RampageAudio |
| `tail_auto` | `unity/Assets/Scripts/Sim/Game/TailSweep.cs::Kaiju.Sim.TailSweep._Sweep` | EventFx, RampageAudio, RampageGame, StreetView |
| `tail_auto_windup` | `unity/Assets/Scripts/Sim/Game/TailSweep.cs::Kaiju.Sim.TailSweep.Step` | RampageGame |
| `tail_sweep` | `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers.Lash` | EventFx, RampageGame |
| `tail_windup` | `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers.WindLash` | RampageGame |
| `tank_bounced` | `unity/Assets/Scripts/Sim/Game/TankFlight.cs::Kaiju.Sim.TankFlight._TouchDown` | none |
| `tank_destroyed` | `unity/Assets/Scripts/Sim/Game/Army.cs::Kaiju.Sim.Army.ClearDead` | ArmyView |
| `tank_fired` | `unity/Assets/Scripts/Sim/Game/Army.cs::Kaiju.Sim.Army.Shoot` | ArmyView, RampageAudio, RampageGame |
| `tank_flung` | `unity/Assets/Scripts/Sim/Game/Dash.cs::Kaiju.Sim.Dash._Fling` | none |
| `tank_hit_wall` | `unity/Assets/Scripts/Sim/Game/TankFlight.cs::Kaiju.Sim.TankFlight._Wall` | none |
| `tank_husk_down` | `unity/Assets/Scripts/Sim/Game/TankHold.cs::Kaiju.Sim.TankHold.Step` | ArmyView |
| `tank_knocked` | `unity/Assets/Scripts/Sim/Game/TankFlight.cs::Kaiju.Sim.TankFlight._Strike` | none |
| `tank_landed` | `unity/Assets/Scripts/Sim/Game/TankFlight.cs::Kaiju.Sim.TankFlight._TouchDown` | none |
| `tank_launched` | `unity/Assets/Scripts/Sim/Game/TankFlight.cs::Kaiju.Sim.TankFlight.Launch` | none |
| `tank_punched` | `unity/Assets/Scripts/Sim/Game/TankHold.cs::Kaiju.Sim.TankHold.Punch` | none |
| `tank_spawned` | `unity/Assets/Scripts/Sim/Game/Army.cs::Kaiju.Sim.Army._Spawn` | ArmyView |
| `tank_wedged` | `unity/Assets/Scripts/Sim/Game/TankHold.cs::Kaiju.Sim.TankHold.Bore` | none |
| `taskforce_deployed` | `unity/Assets/Scripts/Sim/Game/Taskforce.cs::Kaiju.Sim.Taskforce.SpawnSquad` | none |
| `towers_toppled` | `unity/Assets/Scripts/Sim/Game/RunNews.cs::Kaiju.Sim.RunNews.Step` | none |
| `toxic_cloud` | `unity/Assets/Scripts/Sim/Game/Explosives.cs::Kaiju.Sim.Explosives._Blow` | EventFx, RampageAudio |
| `track_broken` | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail.BreakTrack` | RailView |
| `train_derailed` | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail.Derail` | RailView, RampageAudio, WreckSurvivors |
| `train_spawned` | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail._Spawn` | none |
| `train_station` | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail._Arrive` | RampageAudio |
| `ultimate` | `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers.Ultimate` | Hud, RampageAudio, RampageGame, RampageInput, TreeNodeButton, Wildlife |
| `vip_down` | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli.Down` | ArmyView, RampageAudio, VipView |
| `vip_escaped` | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli._Fly` | VipView |
| `vip_killed` | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli.Down` | VipView |
| `vip_spawned` | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli._LiftOff` | VipView |

Four types are named by Godot scenes but by no Unity presentation file: `kaiju_emerged`, `landmark_felled`, `run_over` and `towers_toppled`. Unity reads the end of a run from `sim.over` instead of `run_over`. Many taskforce, death, tank and gas types are named by neither engine's presentation.

### Command-line flags (OP-032 to OP-063)

This section owns the flag contract; other docs link here. Every flag is read from `Environment.GetCommandLineArgs()`. A value flag takes the next argument. In `RampageGame`, `Arg` returns the fallback when the flag is last, and `ArgInt` parses with `int.Parse` and the invariant culture, with no try/catch (F-018). A flag the game doesn't know is ignored. Any argument that starts with `-rampage-` sets `SettingsApply.Standalone` and forces a window; `GameFlow.Awake` then adds `RampageGame` alone, with no title or menus.

### OP-032 `-flow-smoke`
CLI: `-flow-smoke` (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Boot`)

- **Triggers when:** the game is launched with it; also read by `SettingsApply.ReadFlags` (forces a window) and `CreationScreen.Open`.
- **Request / event read:** presence only.
- **Steps:** `GameFlow.SmokeBoot` plays the whole loop unattended on a throwaway save folder under `Application.temporaryCachePath/flow_smoke`, plants a cut-off file in slot 2 and a newer-version file in slot 3, pins the seed to 0 and sets `RampageGame.HostTimeUp` to `SMOKE_TIMEUP` (6 s).
- **Returns:** n/a.
- **Side effects:** writes the smoke folder; the real save folder is not used.
- **Errors:** `GameFlow.Awake` wraps `Boot` in a try/catch.
- **Auth:** none; see Authentication above.

### OP-033 `-flow-continue`
CLI: `-flow-continue` (`unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBoot`, const `SMOKE_KEEP`)

- **Triggers when:** given with `-flow-smoke`.
- **Request / event read:** presence only.
- **Steps:** keeps the smoke folder: the first smoke run empties it and plants the two unreadable slot files; a `-flow-continue` run plays on what that run left.
- **Returns:** n/a. **Side effects:** the smoke folder persists. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-034 `-flow-still <dir>`
CLI: `-flow-still <dir>` (`unity/Assets/Scripts/Game/FlowStills.cs::FlowStills.Boot`, const `FLAG`)

- **Triggers when:** the game is launched with it.
- **Request / event read:** the folder after the flag.
- **Steps:** a missing value, or one that starts with `-`, logs a warning and takes no stills. Otherwise creates the folder (inside a try/catch) and saves `<dir>/<screen>.png` as the flow reaches each of title, settings, creation, globe, loading, results, tree and demo_end.
- **Returns:** n/a.
- **Side effects:** writes PNG files to the given folder.
- **Errors:** a folder that can't be created is caught.
- **Auth:** none; see Authentication above.

### OP-035 `-ui-gallery`
CLI: `-ui-gallery` (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Boot`)

- **Triggers when:** the game is launched with it.
- **Request / event read:** presence only.
- **Steps:** `GameFlow.Awake` shows `UiGallery` instead of entering the flow.
- **Returns:** n/a. **Side effects:** none. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-036 `-quiet-window`
CLI: `-quiet-window` (`unity/Assets/Scripts/Game/QuietWindow.cs::QuietWindow.Early`)

- **Triggers when:** a Windows player build (`UNITY_STANDALONE_WIN && !UNITY_EDITOR`) is launched with it.
- **Request / event read:** presence only.
- **Steps:** moves the game window off the screen through user32 ([external-integrations.md](external-integrations.md), Win32 window calls).
- **Returns:** n/a. **Side effects:** window position. **Errors:** none caught.
- **Auth:** none; see Authentication above.

### OP-037 `-windowed`
CLI: `-windowed` (`unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ReadFlags`)

- **Triggers when:** the game is launched with it.
- **Request / event read:** presence only.
- **Steps:** sets `ForcedWindowed`: the game stays windowed whatever the saved fullscreen setting is, and the fullscreen toggle key does nothing.
- **Returns:** n/a. **Side effects:** none on disk. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-038 `-graphics <level>`
CLI: `-graphics <level>` (`unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ReadFlags`)

- **Triggers when:** the game is launched with it.
- **Request / event read:** the level after the flag.
- **Steps:** a standalone run sets `Opt.Graphics` at once, unchecked, since tuning isn't loaded yet. A full boot applies it again in `SettingsApply.ForceGraphics`, over the saved preset, for this run only. A name tuning doesn't know logs a warning (`-graphics <v> is not a level`) and is ignored.
- **Returns:** n/a. **Side effects:** not saved unless the player changes the level. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-039 `-audio-log`
CLI: `-audio-log` (`unity/Assets/Scripts/Game/Sfx.cs::Sfx.Logging`)

- **Triggers when:** the game is launched with it.
- **Request / event read:** presence only, read once and cached.
- **Steps:** logs each sound effect and music change.
- **Returns:** n/a. **Side effects:** log lines. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-040 `-rampage-auto`
CLI: `-rampage-auto` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** autoplay: the game drives the kaiju itself. Also on when hosted with `HostAuto`. A standalone run that isn't hosted quits when the run is over if it is auto or has a time-up.
- **Request / event read:** presence only. **Returns:** n/a. **Side effects:** none. **Errors:** none.
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-041 `-rampage-hud`
CLI: `-rampage-hud` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** attaches the HUD in a standalone run, as a hosted run always does. Never in a clip or a scout run.
- **Triggers when:** the game is launched with it. **Request / event read:** presence only. **Returns:** n/a. **Side effects:** none. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-042 `-rampage-audio`
CLI: `-rampage-audio` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** attaches `RampageAudio` in a standalone run, as a hosted run always does. Never in a clip or a scout run.
- **Triggers when:** the game is launched with it. **Request / event read:** presence only. **Returns:** n/a. **Side effects:** none. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-043 `-rampage-clip <dir>`
CLI: `-rampage-clip <dir>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`; also `SettingsApply.ReadFlags`)

- **Steps:** writes one PNG per frame, `f%04d.png`, into the folder for `-rampage-frames` frames after `-rampage-skip`, then quits. Sets `SettingsApply.Filming`.
- **Request / event read:** the folder. **Side effects:** writes PNG files. **Returns:** n/a.
- **Triggers when:** the game is launched with it. **Errors:** none caught.
- **Auth:** none; see Authentication above.

### OP-044 `-rampage-own <id>`
CLI: `-rampage-own <id>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** `RampageGame.Levels` adds one more upgrade, at level 1, to the stage's build.
- **Request / event read:** an upgrade id. **Returns:** n/a. **Side effects:** none on disk. **Errors:** an unknown id is not checked here.
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-045 `-rampage-scout <path>`
CLI: `-rampage-scout <path>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** a dry run: `CaptureScout` writes one JSON line per frame for `-rampage-frames` frames, then quits.
- **Request / event read:** the output path. **Side effects:** writes the file. **Returns:** n/a.
- **Triggers when:** the game is launched with it. **Errors:** none caught.
- **Auth:** none; see Authentication above.

### OP-046 `-rampage-frames <n>`
CLI: `-rampage-frames <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** the number of frames a clip or scout run records. Default 300.
- **Request / event read:** an integer. **Returns:** n/a. **Side effects:** none. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-047 `-rampage-skip <n>`
CLI: `-rampage-skip <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** frames a clip skips before it starts saving. Default 0.
- **Request / event read:** an integer. **Returns:** n/a. **Side effects:** none. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-048 `-rampage-blasts <n>`
CLI: `-rampage-blasts <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** sets off a blast every `n` frames, outside the emergence. Default 0 (off).
- **Request / event read:** an integer. **Returns:** n/a. **Side effects:** none. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-049 `-rampage-leap <n>`
CLI: `-rampage-leap <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** autoplay presses leap every `n` sim steps. Default 0 (off).
- **Request / event read:** an integer. **Returns:** n/a. **Side effects:** none. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-050 `-rampage-stats <path>`
CLI: `-rampage-stats <path>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** every 60 frames, appends a line of frame, sim and mesh timings to the file with `File.AppendAllText`.
- **Request / event read:** the path. **Side effects:** appends to the file. **Returns:** n/a.
- **Triggers when:** the game is launched with it. **Errors:** none caught.
- **Auth:** none; see Authentication above.

### OP-051 `-rampage-seconds <n>`
CLI: `-rampage-seconds <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** quits the player once the run is `n` seconds old. Default 0 (off).
- **Request / event read:** an integer. **Returns:** n/a. **Side effects:** none. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-052 `-rampage-timeup <n>`
CLI: `-rampage-timeup <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** once the run is `n` seconds old and the emergence is over, sets `sim.timeLeft = 0` so the sim ends the run on time. A hosted `-flow-smoke` run uses `HostTimeUp` (6) instead. Default 0 (off).
- **Request / event read:** an integer. **Side effects:** writes the sim's clock from outside. **Returns:** n/a. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-053 `-rampage-derail <n>`
CLI: `-rampage-derail <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** after `n` sim steps, `RampageGame.DerailFirst` calls `sim.rail.Derail` once. Default 0 (off).
- **Request / event read:** an integer. **Side effects:** derails a train in the sim from outside. **Returns:** n/a. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-054 `-rampage-eye <x,y,z,x,y,z>`
CLI: `-rampage-eye <x,y,z,x,y,z>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** fixes the camera: eye, then aim point, in Godot axes. `RampageGame.PlaceCamera` flips z for Unity.
- **Request / event read:** six comma-separated floats, parsed with `float.Parse`. **Returns:** n/a. **Side effects:** none.
- **Errors:** a non-number throws `FormatException` in `Awake`; fewer than six values throws `IndexOutOfRangeException` in `PlaceCamera` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-055 `-rampage-stage <n>`
CLI: `-rampage-stage <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** the growth stage a standalone run loads, with the upgrades that reach it. Default 3.
- **Request / event read:** an integer. **Returns:** n/a. **Side effects:** none. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-056 `-rampage-seed <n>`
CLI: `-rampage-seed <n>` (`unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`)

- **Steps:** the seed for the city layout and the army. Default 0.
- **Request / event read:** an integer. **Returns:** n/a. **Side effects:** none. **Errors:** a non-integer throws `FormatException` (F-018).
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-057 `-rampage-time <id>`
CLI: `-rampage-time <id>` (`unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.SimStage`)

- **Steps:** a standalone run plays this time of day through `Content.SetTime`. Default `dusk`. A hosted run takes the time from its request instead.
- **Request / event read:** a time id. **Returns:** n/a. **Side effects:** none. **Errors:** an unknown id is not checked here.
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-058 `-rampage-weather <id>`
CLI: `-rampage-weather <id>` (`unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.SimStage`)

- **Steps:** a standalone run plays this weather through `Content.SetWeather`. No default.
- **Request / event read:** a weather id. **Returns:** n/a. **Side effects:** none. **Errors:** an unknown id is not checked here.
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-059 `-rampage-heli-deaths`
CLI: `-rampage-heli-deaths` (`unity/Assets/Scripts/Rampage/HeliDeathsCapture.cs::HeliDeathsCapture.From`)

- **Steps:** runs a scripted shot of helicopters dying. `HeliDeathsCapture` sets the sim's `timeLeft`, clears its events, and calls `air.Spawn` and `air.Hit` itself.
- **Request / event read:** presence only. **Side effects:** writes into the sim from outside. **Returns:** n/a. **Errors:** none caught.
- **Triggers when:** the game is launched with it.
- **Auth:** none; see Authentication above.

### OP-060 `-slice-auto`
CLI: `-slice-auto` (`unity/Assets/Scripts/SliceGame.cs::SliceGame.Awake`)

- **Steps:** the slice build (`KaijuSlice.exe`) plays itself.
- **Triggers when:** the slice is launched with it. **Request / event read:** presence only. **Returns:** n/a. **Side effects:** none. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-061 `-slice-shot <png>`
CLI: `-slice-shot <png>` (`unity/Assets/Scripts/SliceGame.cs::SliceGame.Awake`)

- **Steps:** the slice saves a screenshot to the path at `-slice-shot-at` seconds.
- **Triggers when:** the slice is launched with it. **Request / event read:** the path. **Side effects:** writes the PNG. **Returns:** n/a. **Errors:** none caught.
- **Auth:** none; see Authentication above.

### OP-062 `-slice-shot-at <s>`
CLI: `-slice-shot-at <s>` (`unity/Assets/Scripts/SliceGame.cs::SliceGame.Awake`)

- **Steps:** when the slice's screenshot is taken. Default 12 s.
- **Request / event read:** a float, parsed with `float.Parse`. **Returns:** n/a. **Side effects:** none. **Errors:** a non-number throws `FormatException` (F-018).
- **Triggers when:** the slice is launched with it.
- **Auth:** none; see Authentication above.

### OP-063 Unity player arguments
CLI: the Unity player's own arguments (framework)

- **Triggers when:** the player is launched with them.
- **Request / event read:** read by the Unity player, not by the repo's code; not listed here.
- **Steps, returns, side effects, errors:** the engine's, unknown from the repo.
- **Auth:** none; see Authentication above.

### Editor entry points (OP-064 to OP-069)

`SliceBuild`'s four methods run as `Unity -batchmode -projectPath unity -executeMethod SliceBuild.<Method>`; `Build` is also on the editor's `Slice/Build` menu. `SliceShot`'s two methods return a string, and `Still` takes a path, so they are meant for a caller that can pass arguments and read the result; the repo has none, and how they are invoked is unknown.

### OP-064 `SliceBuild.Ping`
CLI: `-executeMethod SliceBuild.Ping` (`unity/Assets/Editor/SliceBuild.cs::SliceBuild.Ping`)

- **Steps:** logs `slice: editor alive`.
- **Triggers when:** run by hand to check the editor starts. **Request / event read:** none. **Returns:** nothing. **Side effects:** a log line. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-065 `SliceBuild.Build`
CLI: `-executeMethod SliceBuild.Build`, menu `Slice/Build` (`unity/Assets/Editor/SliceBuild.cs::SliceBuild.Build`)

- **Triggers when:** run by hand or from the menu.
- **Request / event read:** none.
- **Steps:** sets up rendering, the player settings and the slice scene, then builds `Build/KaijuSlice.exe`.
- **Returns:** nothing.
- **Side effects:** writes the scene, the project settings and the build.
- **Errors:** on a failed build or an exception it calls `EditorApplication.Exit(1)`, which closes the editor even when it was opened by hand.
- **Auth:** none; see Authentication above.

### OP-066 `SliceBuild.Setup`
CLI: `-executeMethod SliceBuild.Setup` (`unity/Assets/Editor/SliceBuild.cs::SliceBuild.Setup`)

- **Steps:** the same setup as OP-065, with no build.
- **Triggers when:** run by hand. **Request / event read:** none. **Returns:** nothing. **Side effects:** writes the scene and the project settings. **Errors:** none caught.
- **Auth:** none; see Authentication above.

### OP-067 `SliceBuild.BuildRampage`
CLI: `-executeMethod SliceBuild.BuildRampage [-kaijuVersion <v>]` (`unity/Assets/Editor/SliceBuild.cs::SliceBuild.BuildRampage`)

- **Triggers when:** `tools/unity/build_release.py::build` runs a release build.
- **Request / event read:** `-kaijuVersion <v>` (`VERSION_ARG`); without it, the repo's `version.txt`; without that, `unversioned`.
- **Steps:** copies `data/**/*.json` and `strings.csv`, writes the version, copies the model kinds (`.kvox`, `.parts.json`) and the asset kinds into `StreamingAssets/res`, copies the fonts, makes `Assets/Game.unity` holding `GameFlow`, sets the build scenes and builds `Build/KaijuRampage.exe`.
- **Returns:** nothing.
- **Side effects:** writes `StreamingAssets/res`, `Assets/Game.unity`, the build settings (F-013) and the build ([file-tree.md](file-tree.md)).
- **Errors:** calls `EditorApplication.Exit(1)` on failure only in batch mode.
- **Auth:** none; see Authentication above.

### OP-068 `SliceShot.ShaderErrors`
CLI: editor static method (`unity/Assets/Editor/SliceShot.cs::SliceShot.ShaderErrors`)

- **Steps:** loads the slice shaders `Shaders/SliceLit`, `Shaders/Agx` and `Shaders/Flame` from Resources and reports, per shader, its message and pass counts and up to 12 messages; a shader that doesn't load reads `not found`.
- **Returns:** a string. **Triggers when:** no caller in the repo. **Request / event read:** none. **Side effects:** none. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-069 `SliceShot.Still`
CLI: editor static method (`unity/Assets/Editor/SliceShot.cs::SliceShot.Still`)

- **Steps:** renders the first camera it finds into a 1920x1080 target and writes a PNG to the path, creating the folder. The comment says play mode only.
- **Request / event read:** a path. **Returns:** a string; `no camera` when there is none. **Side effects:** writes the PNG. **Triggers when:** no caller in the repo. **Errors:** none caught.
- **Auth:** none; see Authentication above.

### Godot reference (OP-070 to OP-081)

The GDExtension `kaiju_carve` registers seven classes (`native/src/register_types.cpp`). GDScript checks `ClassDB.class_exists` before it calls `ClassDB.instantiate`, so a missing library takes the GDScript path. The Unity DLL ports `KaijuCarve`, `KaijuMesher` and `KaijuSettle`'s work (OP-001 to OP-024) and `KaijuWater.step` (OP-025).

### OP-070 Godot `KaijuBuckets`
RPC: `add`, `add_people`, `begin`, `commit`, `get_buffer`, `get_counts`, `set_poses`, `setup` (`native/src/kaiju_buckets.cpp::KaijuBuckets::_bind_methods`)

- **Triggers when:** `scenes/multimesh_buckets.gd` and `scenes/street_draw.gd` batch instances into multimesh buffers.
- **Request / event read, steps, returns:** per the bound methods; the Unity port has no counterpart in the DLL.
- **Side effects:** fills the caller's buffers. **Errors:** none raised to GDScript.
- **Auth:** none; see Authentication above.

### OP-071 Godot `KaijuBuilding`
RPC: `bake` (`native/src/kaiju_building.cpp::KaijuBuilding::_bind_methods`)

- **Triggers when:** `scenes/building_native.gd` bakes a building.
- **Steps, returns:** per `bake`. **Request / event read, side effects, errors:** none beyond the arguments and the return value.
- **Auth:** none; see Authentication above.

### OP-072 Godot `KaijuCarve`
RPC: `carve_sphere`, `get_grid`, `ground_flood`, `region_boxes`, `set_grid` (`native/src/kaiju_carve.cpp::KaijuCarve::_bind_methods`)

- **Triggers when:** `scenes/carve_collider.gd` carves and floods a body's grid.
- **Steps:** the source of OP-002 and OP-006.
- **Request / event read, returns, side effects, errors:** per the bound methods; the object holds its grid between calls.
- **Auth:** none; see Authentication above.

### OP-073 Godot `KaijuMesher`
RPC: `setup`, `set_finish`, `mesh_region`, `pack_surface` (`native/src/kaiju_mesher.cpp::KaijuMesher::_bind_methods`)

- **Triggers when:** `scenes/cell_mesher.gd` meshes a region.
- **Steps:** the source of OP-009 to OP-012.
- **Request / event read, returns, side effects, errors:** per the bound methods.
- **Auth:** none; see Authentication above.

### OP-074 Godot `KaijuSettle`
RPC: `beam_at`, `cells`, `chunk_counts`, `floors`, `gather`, `islands`, `label`, `land`, `part_info`, `take`, `wear` (`native/src/kaiju_settle.cpp::KaijuSettle::_bind_methods`)

- **Triggers when:** `sim/voxel_support.gd` creates it; the sim calls it the same way the generated C# does (OP-003, OP-004, OP-015 to OP-024).
- **Steps:** the source of the Unity sim's native passes. `take` has no native Unity counterpart; Unity's `KaijuSettle` runs it in C#.
- **Request / event read, returns, side effects, errors:** per the bound methods.
- **Auth:** none; see Authentication above.

### OP-075 Godot `KaijuWalk`
RPC: `set_frame`, `set_nodes`, `step` (`native/src/kaiju_walk.cpp::KaijuWalk::_bind_methods`)

- **Triggers when:** `scenes/street_walk.gd` moves the street's people.
- **Request / event read, steps, returns, side effects, errors:** per the bound methods; the Unity port has no counterpart in the DLL.
- **Auth:** none; see Authentication above.

### OP-076 Godot `KaijuWater`
RPC: `step` (`native/src/kaiju_water.cpp::KaijuWater::_bind_methods`)

- **Triggers when:** `sim/water_sim.gd` steps the water.
- **Steps:** the source of OP-025.
- **Request / event read, returns, side effects, errors:** per `step`.
- **Auth:** none; see Authentication above.

### OP-077 Godot `--fx-pool-report`
CLI: `--fx-pool-report`, after `--` (`scenes/fx_pool.gd::_exit_tree`)

- **Triggers when:** the effects pool leaves the tree in a run launched with it.
- **Steps:** prints the pool's `report()`, which the bench uses to size `render_opt.fx_pool.slots`.
- **Request / event read:** presence in `OS.get_cmdline_user_args()`. **Returns:** n/a. **Side effects:** console output. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-078 Godot `--kaiju-rigid`
CLI: `--kaiju-rigid`, after `--` (`scenes/voxel_skin.gd::show_rigid_voxels`)

- **Triggers when:** the script loads, in a run launched with it.
- **Steps:** a debug view: draws rigged kaiju the old way, as rigid voxels per bone.
- **Request / event read:** presence in `OS.get_cmdline_user_args()`, read once into a static var. **Returns:** n/a. **Side effects:** none. **Errors:** none.
- **Auth:** none; see Authentication above.

### OP-079 Godot `EventBus.run_started`
EVENT: signal `run_started(species_id: String)` (`autoload/event_bus.gd::run_started`)

- **Triggers when:** `scenes/rampage.gd::_ready` emits it with the species id.
- **Request / event read:** nothing reads it: no script, scene or test connects to it (F-017).
- **Steps, returns, side effects, errors:** none.
- **Auth:** none; see Authentication above.

### OP-080 Godot `EventBus.run_ended`
EVENT: signal `run_ended(result: Dictionary)` (`autoload/event_bus.gd::run_ended`)

- **Triggers when:** `scenes/rampage_hud.gd::run_over` emits it with `result()`.
- **Request / event read:** no listener (F-017).
- **Steps, returns, side effects, errors:** none.
- **Auth:** none; see Authentication above.

### OP-081 Godot `EventBus.upgrade_bought`
EVENT: signal `upgrade_bought(id: String)` (`autoload/event_bus.gd::upgrade_bought`)

- **Triggers when:** `scenes/upgrade_screen.gd::_on_node_pressed` emits it with the upgrade id.
- **Request / event read:** no listener (F-017).
- **Steps, returns, side effects, errors:** none.
- **Auth:** none; see Authentication above.

### Game flow (OP-082 to OP-096)

These are the player's actions on screen, plus two jobs, that read or write a save slot or the first-load mark. The Unity handler comes first; the Godot handler it ports from is named on the same row. Every write goes through `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.SaveGame`, which stamps `version` and writes the slot's JSON through `UserDir.WriteText`. A failed write logs a warning and the game goes on. The fields are in [data-model.md](data-model.md).

### OP-082 Title CONTINUE GAME
UI: CONTINUE GAME on slot n (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ContinueSlot`; Godot `scenes/main.gd::_continue_slot`)

- **Triggers when:** the title offers CONTINUE GAME only for a slot whose file is taken and continues (`unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.PlateOff`, using `unity/Assets/Scripts/Sim/Game/Demo.cs::Kaiju.Sim.Demo.Continues`).
- **Steps:** sets `SaveFile.Slot`, loads it (`LoadGame`, migrated), then `GameFlow.Continue`, which draws a city seed when the save has none and opens the globe.
- **Side effects:** writes the slot only when it had no `seed`. **Errors:** `ContinueSlot` does not re-check the gate; a save that can't be read loads as an empty dict.
- **Auth:** none; see Authentication above.

### OP-083 Title NEW KAIJU
UI: NEW KAIJU on slot n; on a taken slot the title first asks "Start over in slot n?" and YES, START OVER goes on (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.NewGame`; Godot `scenes/main.gd::_new_game`)

- **Steps:** sets `SaveFile.Slot`, loads the slot's save (it may be empty) and opens Kaiju Creation with it, so the lab can read `titans_unlocked`.
- **Side effects:** none; nothing is written until OP-085. Back in the lab returns to the title with the old save untouched.
- **Auth:** none; see Authentication above.

### OP-084 Title DELETE
UI: DELETE, then YES, DELETE on slot n (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.DeleteSlot`; Godot `scenes/main.gd::_delete_slot`)

- **Steps:** `SaveFile.DeleteSave(n)` removes the slot's file; the title refreshes its slot list.
- **Side effects:** the file is gone; there is no backup or undo. **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-085 Creation INJECT SPECIAL K
UI: INJECT SPECIAL K on a chosen titan (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnSpeciesChosen`; Godot `scenes/main.gd::_on_species_chosen`)

- **Request / event read:** the species id of a titan the rack lets the player pick (`unity/Assets/Scripts/GameLogic/CreationRack.cs::Kaiju.Game.CreationRack`).
- **Steps:** builds `SaveFile.NewSave(species, FreshSeed())`, copies `titans_unlocked` from the slot's old save (`unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.CarryUnlocks`), sets `demo` to whether the build is a demo, writes the slot, then `GameFlow.Continue`.
- **Side effects:** replaces the slot's file. **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-086 Globe LAUNCH on a real city
UI: LAUNCH with a continent picked whose city is real (`unity/Assets/Scripts/Game/Screens/Globe.cs::Globe.Show` calls `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.StartRampage`; Godot `scenes/globe_missions.gd::_start_city`)

- **Steps:** if the save owes the lab card, OP-088 runs first. Otherwise `RunStart.Prepare` builds the run request (writing `last_time` and `last_weather`), the slot is written, `RunStart.Intro` notes `intro_size`, and the loading screen starts the rampage scene.
- **Side effects:** writes the slot. **Errors:** a scene with no request falls back to the title with a warning (`GameFlow.StartScene`).
- **Auth:** none; see Authentication above.

### OP-087 Globe stand-in mission
UI: LAUNCH on a continent with no real city, then WIN (or one of its bonuses) or LOSE (`unity/Assets/Scripts/Game/Screens/GlobeMissionResult.cs::MissionResult.Show`, then `GameFlow.ShowGlobe`'s return callback; Godot `scenes/globe_missions.gd::_won` / `_lost`, then `scenes/main.gd::_on_globe_returned`)

- **Steps:** WIN calls `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.Win`, which runs `Campaign.Conquer` (the continent, the bonus kept, the threat, and any titans that unlock). The capital offers no bonus and WIN conquers it at once. LOSE (`GlobeMissions.Lose`) changes nothing. Either way the save is written and the tree opens.
- **Side effects:** writes the slot. **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-088 Lab card
UI: the specimen card shown before a rampage when the last one died (`unity/Assets/Scripts/Game/Screens/CreationLabCard.cs::LabCard.Show`, from `GameFlow.StartRampage`; Godot `scenes/specimen_card.gd::done`, from `scenes/main.gd::_start_rampage` and `scenes/globe_missions.gd::_after_card`)

- **Steps:** `SaveFile.TakeLabCard` clears `lab_card` and the slot is written before the card shows; reading the card calls `StartRampage` again, which now goes straight on.
- **Side effects:** writes the slot. **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-089 Pause END RAMPAGE
UI: END RAMPAGE, then YES, END IT (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnPause`; Godot `scenes/rampage_hud.gd::_end_now`)

- **Steps:** unpauses and calls `game.Sim.End("ended")` (OP-028). The run then finishes through OP-090 with reason `ended`, which counts as a death.
- **Side effects:** none directly. **Auth:** none; see Authentication above.

### OP-090 Rampage finished
EVENT: `RampageGame.Finished`, raised when the HUD's end beat is done (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnFinished`; Godot `scenes/main.gd::_on_rampage_finished`, `scenes/globe_missions.gd::_city_over`)

- **Request / event read:** the run's result dict.
- **Steps:** `SaveFile.Bank`: a death (`defeated`, `time`, `ended`) adds 1 to `specimen` and sets `lab_card`; an Endless run stops there; any other run adds its biomass to `rubble`, 1 to `runs`, keeps `city_seconds` and merges `best`, and a demo build adds to `totals`. The slot is written and the results show. A real city's run then owes OP-091; any other run goes on to the tree.
- **Side effects:** writes the slot. **Errors:** none raised.
- **Auth:** none; see Authentication above.

### OP-091 City result after a rampage
UI: BACK on the results, then WIN (or a bonus) or LOSE (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnFinished`, its `MissionResult.Show` callback; Godot `scenes/globe_missions.gd::_back_to_globe`, then `_won` / `_lost`)

- **Steps:** as OP-087: the player decides the city's outcome; no rule in the code decides it. The save is written and the tree opens.
- **Side effects:** writes the slot. **Auth:** none; see Authentication above.

### OP-092 Tree node bought
UI: a node pressed on the tree that the tree lets the player buy (`unity/Assets/Scripts/Game/Screens/TreeScreen.cs::TreeScreen.Bought`, from `TreeScreen.Press`; Godot `scenes/main.gd::_on_bought`)

- **Steps:** `TreeText.Bank` writes `rubble` and `levels`; the slot is written. When the demo is on and the buy leaves every node owned for the first time (`TreeText.DemoOver`), `demo_done` is set, the slot is written again, and the demo end screen follows (after the evolution reveal when the node grows the kaiju).
- **Side effects:** writes the slot once or twice. **Errors:** a buy the tree refuses plays a deny sound and writes nothing.
- **Auth:** none; see Authentication above.

### OP-093 Tree ENDLESS MODE
UI: ENDLESS MODE, shown only when the save's `demo_done` is true (`unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTree`; Godot `scenes/main.gd::_show_tree`)

- **Steps:** `StartRampage(null, true)`: an Endless rampage with no continent, as OP-086 otherwise.
- **Side effects:** writes the slot (OP-086's writes). **Auth:** none; see Authentication above.

### OP-094 Demo end
UI: TRY ENDLESS MODE or KEEP PLAYING on the demo end screen (`unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs::DemoEndScreen.Show`, from `GameFlow.Enter`; Godot `scenes/main.gd::_show_demo_end`)

- **Steps:** TRY ENDLESS MODE starts an Endless rampage as OP-093; KEEP PLAYING returns to the tree. LEAVE FEEDBACK opens the feedback link and writes no save.
- **Side effects:** as OP-093, or none. **Auth:** none; see Authentication above.

### OP-095 Legacy save adoption
JOB: runs inside every `SaveFile.HasSave` (`unity/Assets/Scripts/GameLogic/SaveFile.Legacy.cs::Kaiju.Game.SaveFile.AdoptLegacy`; Godot `autoload/save_file.gd::adopt_legacy`)

- **Steps:** when `save.json` (the save from before slots) exists, a slot is empty and the file migrates, the file is renamed to `save.json.pre_slots` and its data written to the first empty slot. A failed slot write renames it back.
- **Side effects:** writes a slot and renames the legacy file, once. **Errors:** none raised; an unreadable legacy file or full slots leave it where it is.
- **Auth:** none; see Authentication above.

### OP-096 First-load mark
JOB: when the loading screen hides (`unity/Assets/Scripts/Game/Screens/Loading.cs::Loading.HideWhenDrawn`; Godot has none)

- **Steps:** `unity/Assets/Scripts/GameLogic/FirstLoad.cs::Kaiju.Game.FirstLoad.Done` writes `Application.version` (the project's `bundleVersion`, 1.0 in every build, F-028) to `first_load_done` unless it already holds it. The loading screen shows its first-load note while the file holds another version, so in practice once per PC.
- **Side effects:** writes one file for the installation, not for a slot. **Errors:** none raised.
- **Auth:** none; see Authentication above.

## Gotchas for implementers

1. **The views' native calls have no fallback.** The sim probes the DLL and falls back to C#; `Native` (views) doesn't. Without `kaiju_core.dll`, the first view call (for example in `CityDraw`) throws `DllNotFoundException`.
2. **Two-call results are per thread.** `kc_mesh_region`/`kc_mesh_copy`, `kc_wear`/`kc_wear_copy` and `kc_cells`/`kc_cells_copy` must run on the same thread with nothing in between that reuses the buffers. A mesh job that moves threads between the two calls copies the wrong data.
3. **The caller sizes every buffer.** The C side trusts the lengths it is given. A wrong size is memory corruption in the player, not an exception.
4. **`kc_carve_sphere` can return more than it wrote.** The count is the full number removed; only `cap` indices are written.
5. **Struct changes go on both sides.** `KcVertex`, `KcTip` and `KcParticle` are packed to 1 byte in C++ and C#; adding a field to one side only breaks the layout without an error.
6. **The presentation writes into the sim in a few places.** At load, `RampageLoad.cs` sets `abilityType`, `armyUnits.taskforce.carried`, `endless` and `emerge.Start`, as Godot's `scenes/rampage.gd` does. Capture and test flags also write: `-rampage-timeup` sets `timeLeft`, `-rampage-derail` calls `rail.Derail`, `-rampage-heli-deaths` spawns and hits helicopters. Everything else reads.
7. **`Dispose` does nothing in C#.** `SimTeardown` is a no-op in the port; the garbage collector frees the sim. `RampageGame` doesn't call it.
8. **A bad numeric flag throws.** `ArgInt` and the `float.Parse` calls have no fallback for a non-number (F-018).
9. **`SliceBuild.Build` exits the editor on failure** even when run from the menu; `BuildRampage` exits only in batch mode.

## Accuracy audit

2026-12-03, against `19565db2` on `intake/2026-12-03`; the game-flow rows (OP-082 to OP-096) against `7a0b7204`.

- **C ABI:** `grep -c '^KC_API'` on both C++ files gives 13 + 12 = 25, matching OP-001 to OP-025. Each C signature was compared with its `DllImport` in both `Native.cs` files, including the struct packing. Every call site was found with `git grep -n -o "Native\.kc_[a-z_]*" -- unity/Assets tools/unity` and its enclosing method read. The PE export dump of the local DLL also lists 25 names; that DLL is git-ignored and not proven to be built from HEAD, so the count of record is the grep.
- **Sim lifecycle:** the constructor, `Step`, `End`, `Result` and `Dispose` bodies were read in `RampageSim.cs`; their callers were found with `git grep -n "new S.RampageSim\|sim.Step(\|\.Sim.End(\|\.Result()\|sim?.Dispose\|towerSim?.Dispose"`. `SimTeardown` was read in `Gd.cs`.
- **Events:** the 88 types were extracted from both the generated C# and `sim/*.gd` and compared (identical sets). The catalogue's last column comes from a grep of `unity/Assets/Scripts` outside `Sim/`, and says so.
- **Flags:** `git grep -n -o '"-[a-z][a-z-]*"' -- unity/Assets/Scripts`, each hit read in its method; the count is 31 plus the framework row. Defaults and parse calls were read in `RampageGame.Awake`, `RampageGame.Arg`, `RampageGame.ArgInt`, `unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.SimStage` and `SliceGame.Awake`. With no flag registry, the count is hand-built (Open question 2).
- **Editor:** `grep -n "public static [a-z]* [A-Z][A-Za-z]*(" unity/Assets/Editor/*.cs` gives 6; `SliceShot`'s two methods have no caller (`git grep -n "SliceShot\."`).
- **Godot:** `grep -c "ClassDB::bind_method" native/src/*.cpp` totals 33 on the 7 classes in `register_types.cpp`; callers found by grepping `scenes/`, `sim/` for each class name. EventBus listeners: `git grep -n "EventBus\|run_started\|run_ended\|upgrade_bought"` shows emits only (F-017).
- **Game flow (added 2026-12-03 against `7a0b7204`, no code change since `19565db2`):** every `SaveGame(`, `DeleteSave(` and `FirstLoad.Done` call site under `unity/Assets/Scripts` was read in its method and followed to its button or event; each Godot handler was read in `scenes/main.gd`, `scenes/globe_missions.gd`, `scenes/rampage_hud.gd` and `autoload/save_file.gd`, and its signal found in `scenes/title_screen.gd`, `scenes/kaiju_creation.gd`, `scenes/stub_mission.gd`, `scenes/specimen_card.gd`, `scenes/upgrade_screen.gd` and `scenes/demo_end.gd`. Button labels were read from the screens and `unity/Assets/Scripts/GameLogic/DemoCard.cs`. Nothing was run in a player.
- **Corrected elsewhere:** [external-integrations.md](external-integrations.md) said a missing `kaiju_core.dll` never throws; the views' calls do (Gotcha 1 above). That doc was corrected in this item.
- **Not checked:** `tools/capture/` (capture-gate hook), the Unity player's own arguments (OP-063), and any run of a built player. No network call was made.
- **Human-voice pass:** by hand.
- **Findings raised:** F-017, F-018.
