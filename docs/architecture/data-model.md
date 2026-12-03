---
command: intake:document-data-model
verified: ce8c0398
sources:
  - unity/Assets/Scripts/GameLogic/SaveFile*.cs
  - unity/Assets/Scripts/GameLogic/UserDir.cs
  - unity/Assets/Scripts/GameLogic/PlayerSettings.cs
  - unity/Assets/Scripts/GameLogic/KeyBinds.cs
  - unity/Assets/Scripts/GameLogic/FirstLoad.cs
  - unity/Assets/Scripts/GameLogic/RunStart.cs
  - unity/Assets/Scripts/GameLogic/RunRequest.cs
  - unity/Assets/Scripts/GameLogic/GlobeMissions.cs
  - unity/Assets/Scripts/GameLogic/TreeText.cs
  - unity/Assets/Scripts/Sim/Game/Campaign.cs
  - unity/Assets/Scripts/Sim/Game/Content.cs
  - unity/Assets/Scripts/Sim/Game/Demo.cs
  - unity/Assets/Scripts/Sim/Game/RunTally.cs
  - unity/Assets/Scripts/Sim/Verify/SimLog.cs
  - unity/Assets/Scripts/Game/GameFlow.cs
  - autoload/save_file.gd
  - autoload/player_settings.gd
  - data/*.json
  - data/schemas/*.schema.json
  - tools/lint/data_schemas.py
  - tools/unity/slicebake/Program.cs
related: [architecture/file-tree.md, intake-existing-docs.md, architecture/external-integrations.md, architecture/api-reference.md, domain/user-model.md, domain/features.md, domain/glossary.md, security/security.md, security/authorization.md, operations/configuration.md, system-description.md]
---
# Data Model

Kaiju Incremental has no database. It keeps everything in local files: JSON save slots and a settings file in the player's folder, read-only content and balance JSON in `data/`, and baked or golden files that only the build and the tests read. This doc maps those files for the Unity port. The Godot game is the reference it ports from, and the places where the two engines differ are called out.

**Sources of truth:**
- Save slots: `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile` (ported from `autoload/save_file.gd`). Writes go through `unity/Assets/Scripts/GameLogic/UserDir.cs::Kaiju.Game.UserDir`.
- Settings: `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::Kaiju.Game.PlayerSettings` and `unity/Assets/Scripts/GameLogic/KeyBinds.cs::Kaiju.Game.KeyBinds` (ported from `autoload/player_settings.gd` and `autoload/key_binds.gd`).
- Content: `data/schemas/*.schema.json` and `tools/lint/data_schemas.py`. The rules for keys, types and `--update` are in [data/schemas/README.md](../../data/schemas/README.md), which this doc doesn't repeat. The loader is `unity/Assets/Scripts/Sim/Game/Content.cs::Kaiju.Sim.Content`, generated from `sim/content.gd`.
- Where each folder lives and how the build copies `data/` into `StreamingAssets/res/`: [file-tree.md](file-tree.md).

## Entity relationship diagram

```mermaid
erDiagram
  SAVE_SLOT {
    int version "6"
    string species FK
    int seed
    int rubble "biomass bank"
    dict levels "upgrade id -> level"
    int runs
    int specimen
    bool lab_card
    bool demo
    bool demo_done
    list conquered "continent ids"
    dict bonuses "continent id -> bonus id"
    float threat "0..100"
    list titans_unlocked "titan ids"
    list noise_log "always empty (F-014)"
  }
  LEGACY_SAVE {
    int version "1..6"
  }
  SETTINGS {
    section audio
    section display
    section ui
    section access
    section bindings
  }
  SPECIES {
    string id PK
    float cost_mult
  }
  UPGRADE {
    string id PK
    int max_level
    list cost
    list requires FK
    string species FK
  }
  CONTINENT {
    string id PK
    int stage FK
    float threat
    bool capital
    bool real_city
  }
  BONUS {
    string id PK
    dict scale "kaiju stat -> fraction"
  }
  TITAN {
    string id PK
    string species FK
    int unlock_conquests
  }
  GROWTH_STAGE {
    int index PK
  }
  RUN_REQUEST {
    string species
    int tier
    int seed
    int runIndex
    string continent
  }
  RUN_RESULT {
    string reason
    int rubble
    float city_seconds
  }

  LEGACY_SAVE |o--o| SAVE_SLOT : "adopted into first empty slot"
  SAVE_SLOT }o--|| SPECIES : "species"
  SAVE_SLOT }o--o{ UPGRADE : "levels keys"
  SAVE_SLOT }o--o{ CONTINENT : "conquered"
  SAVE_SLOT }o--o{ BONUS : "bonuses values"
  SAVE_SLOT }o--o{ TITAN : "titans_unlocked"
  UPGRADE }o--o{ UPGRADE : "requires"
  UPGRADE }o--o| SPECIES : "species"
  CONTINENT ||--o{ BONUS : "offers 3 (capital 0)"
  CONTINENT }o--|| GROWTH_STAGE : "stage"
  TITAN }o--o| SPECIES : "species"
  SAVE_SLOT ||--o{ RUN_REQUEST : "RunStart.Prepare"
  RUN_REQUEST ||--|| RUN_RESULT : "one rampage"
  RUN_RESULT }o--|| SAVE_SLOT : "SaveFile.Bank"
```

`TITAN` and `GROWTH_STAGE` are rows inside `data/tuning.json` (`creation.titans`, `growth.stages`), not files of their own. `RUN_REQUEST` and `RUN_RESULT` are in memory only; they are shown because they are where the save is read and written.

## Where the files live

| Store | Unity | Godot (reference) |
|---|---|---|
| Player folder | `UserDir.Root`, set by `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Boot` to `Application.persistentDataPath` (company "Kaiju Incremental", product "Kaiju Unity Slice" in `unity/ProjectSettings/ProjectSettings.asset`). `-flow-smoke` points it at a scratch folder (`GameFlow.SmokeBoot`) | `user://`, which `project.godot` sets to `Godot/app_userdata/Kaiju Incremental` (`config/custom_user_dir_name`) |
| Save slots | `save_slot_{n}.json` (`SaveFile.SlotPath`) | `user://save_slot_%d.json` (`save_file.gd` `SLOT_PATH`) |
| Settings | `settings.json` (`PlayerSettings.FILE`), JSON | `user://settings.cfg` (`player_settings.gd` `PATH`), a Godot `ConfigFile` |
| Write method | `UserDir.WriteText`: written in full to `<name>.tmp`, flushed, then swapped in with `File.Replace` or `File.Move`. A failed write deletes the temp file and leaves the old file in place | `FileAccess.open(..., WRITE)` then `store_string`, straight into the file (`autoload/save_file.gd::save_game`) |
| Content | `StreamingAssets/res/data/` in a build, the repo's `data/` in the editor (`GameFlow.DataRoot`) | `res://data/` |

## Entities: persisted player data

### Save slot (`save_slot_{n}.json`, n = 1 to tuning `save.slots`)

One file per slot. Three slots today (`data/tuning.json` `save.slots`, read by `SaveFile.SlotCount`). The slot number is the file name; the file holds no id of its own. A save is a JSON object written with tab indents by `SaveFile.SaveGame`, which stamps `version` = `SaveFile.Version` (6) on every write. `SaveFile.LoadGame` returns `{}` when the file is missing, unreadable, not an object, or has a `version` outside 1..6 (`SaveFile.Migrate` refuses it and warns); otherwise it migrates the save to v6 in memory. The file on disk is never rewritten by a load.

Writers, all in the game itself (there is no network and no other account):
- `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnSpeciesChosen` (new kaiju), `::GameFlow.Continue`, `::GameFlow.ShowGlobe`, `::GameFlow.StartRampage`, `::GameFlow.OnFinished`
- `unity/Assets/Scripts/Game/Screens/TreeScreen.cs::TreeScreen.Bought` (an upgrade bought)
- `GameFlow.DeleteSlot` deletes the file (`SaveFile.DeleteSave`).

Access: one local player, so authorization does not apply ([intake-existing-docs.md](../intake-existing-docs.md), Coverage gaps). The player can edit the file by hand; nothing signs or checksums it.

| Field | Type | Constraint | Flags | Notes |
|---|---|---|---|---|
| `version` | int | 1..6 on load, else the save is refused; always 6 on write | state | `SaveFile.SaveGame`, `SaveFile.Migrate` |
| `species` | string | Not validated on load. An unknown id resolves to the first playable species wherever it is looked up (`Content.SpeciesDef`) | | Set once by `SaveFile.NewSave`. `Demo.Continues` returns false when `Demo.Allows` rejects it |
| `seed` | int | 32-bit, from `SaveFile.FreshSeed` (a GUID's first 4 bytes) or `SaveFile.PinnedSeed` | state | `NewSave`; `GameFlow.Continue` adds one to a save that has none. The slot's own city seed |
| `rubble` | int | No range check on load | money | The biomass bank. Added by `SaveFile.Bank` (`result.rubble`, not in Endless), set to what is left after a buy by `unity/Assets/Scripts/GameLogic/TreeText.cs::TreeText.Bank`, raised by `SaveFile.RefundCutNodes` when migrating a pre-v3 save |
| `levels` | object: upgrade id -> int | When a tree is built from it (`UpgradeTree` constructor), unknown ids are dropped and each level is clamped to 0..`max_level`. The save's dict keeps them until the next buy rewrites it | privilege | `TreeText.Bank` writes `tree.levels`. A level only rises through `UpgradeTree.Buy`, which needs `CanBuy` (unlocked, not maxed, cost <= rubble) |
| `runs` | int | | money | +1 per banked rampage, not in Endless (`SaveFile.Bank`). It is the run index the city seeds use (`RunStart.Prepare`) |
| `best` | object: stat -> number | Keys from `SaveFile.BestKeys`; each value is the higher of the old and the new (`SaveFile.MergeBest`) | money | `SaveFile.Bank`. Reset to the first rampage's result while `runs` is 0. `best_combo` is a key nothing feeds (F-007) |
| `city_seconds` | float | | state | The Taskforce's clock: `SaveFile.Bank` sets it to the result's `city_seconds` (not added). Added as 0.0 by `Migrate` when missing |
| `demo` | bool | | privilege, state | `GameFlow.OnSpeciesChosen` sets it to `Demo.Enabled()`. A full build won't continue a save with `demo: true` (`Demo.Continues`) |
| `demo_done` | bool | | privilege, state | Set once by `TreeScreen.Bought` when `TreeText.DemoOver` (every node owned). True unlocks Endless (`GameFlow` reads it before the plain rampage) |
| `totals` | object | Keys `biomass`, `buildings`, `eaten`, `fled`, `military`, `seconds` (`Demo.Add`) | money | Added by `SaveFile.Bank` only while `Demo.Enabled()`. Read by the thanks card (`DemoCard`) |
| `specimen` | int | Starts at 1 | state | +1 by `SaveFile.NoteEnd` on every death (`reason` in `SaveFile.Deaths`: `defeated`, `time`, `ended`), Endless included |
| `lab_card` | bool | | state | Set by `NoteEnd`, cleared by `SaveFile.TakeLabCard` when `GameFlow.StartRampage` shows the card |
| `conquered` | list of continent ids | No duplicates: `Campaign.Conquer` changes nothing for a continent already in it | state | Appended by `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.Conquer`, through `GlobeMissions.Win`. Not validated against `continents.json` on load |
| `bonuses` | object: continent id -> bonus id | One entry per conquered continent | privilege | Written with `conquered` by `Campaign.Conquer`. Read into the run's stats (`RunStart.Prepare`, `UpgradeTree`) |
| `threat` | float | 0 to `Campaign.THREAT_CAP` (99), then `THREAT_FULL` (100) once every non-capital continent is conquered | state | `Campaign.Conquer`; derived from `conquered` and each continent's `threat` |
| `noise_log` | list | Always empty | | Created by `SaveFile.Campaign`; nothing writes to it (F-014) |
| `titans_unlocked` | list of titan ids | Name from tuning `creation.save_key`. No duplicates | privilege | Not in `NewSave`. Appended by `Campaign._UnlockTitans` on a conquest; kept across a New Kaiju in the same slot by `Campaign.CarryUnlocks`. Read by `CreationRack` |
| `last_time` | string | A time-of-day id | state | `RunStart.Prepare`: the last pick, so the next one differs |
| `last_weather` | string | A weather id | state | `RunStart.Prepare` |
| `intro_size` | int | The size tier of the last run's intro | state | `RunStart.Intro`. Written after the save in `StartRampage`, so it reaches disk with the run's result |

Migration (`SaveFile.Migrate`, the same steps as `autoload/save_file.gd::migrate`):

| From | Change |
|---|---|
| v1 | `best_destruction` becomes `best.destruction` |
| v1, v2 | `RefundCutNodes`: each upgrade listed in tuning `save.refunds` is removed from `levels` and its refund x level is added to `rubble` |
| any | `city_seconds` = 0.0 when missing |
| v1 to v3 | `demo`, `demo_done`, `totals` added when missing |
| v1 to v4 | `specimen` added (default 1) |
| v1 to v5 | `conquered`, `bonuses`, `threat`, `noise_log` added, empty, when missing |

### Legacy save (`save.json`, backup `save.json.pre_slots`)

The single save from before slots (`SaveFile.LegacyPath`, `SaveFile.LegacyBackup`). `unity/Assets/Scripts/GameLogic/SaveFile.Legacy.cs::Kaiju.Game.SaveFile.AdoptLegacy` runs on every `HasSave`:
- It does nothing when no slot is empty or the file can't be read and migrated.
- Otherwise it renames the file to the backup (deleting a stale backup first), then writes the migrated save into the first empty slot. A failed write renames the backup back.
- The backup is kept, never deleted, except by `SaveFile.Wipe`.

Same fields as a save slot, at version 1 to 6.

### Settings (`settings.json`; Godot `settings.cfg`)

Written whole by `PlayerSettings.Save` after every change (each `Set*`, `Next*`, `Toggle*` and `MarkControlsSeen`). Read by `PlayerSettings.LoadSaved`, which `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.Boot` calls once the tuning and `UserDir.Root` are ready. A missing or broken file means every default; a missing key keeps its default. No field is flagged: the settings change only the player's own presentation.

| Field | Type | Constraint on load | Default | Notes |
|---|---|---|---|---|
| `audio.volume` | float | Clamped to 0..1 | 0.8 | |
| `audio.sfx_volume` | float | Negative -> -1, else clamped 0..1 | -1 | -1 means tuning `sfx.default_volume` |
| `display.camera_motion` | float | As `sfx_volume` | -1 | -1 means tuning `camera_shake.default_motion` |
| `display.fullscreen` | bool | | true in a build, false in the editor (`SettingsApply.Boot` passes `!Application.isEditor`) | |
| `display.ui_scale` | float | One of `PlayerSettings.UI_SCALES` (1.0, 1.15, 1.25); anything else becomes 1.0 | 1.0 | |
| `display.version` | int | | 2 (`DISPLAY_VERSION`) | Below 2, the saved `fps_cap` is ignored |
| `display.fps_cap` | int | One of tuning `display.fps_caps`, else -1 | -1 | -1 means the default for this screen (`PlayerSettings.Cap`) |
| `display.graphics` | string | Renamed through tuning `display.graphics_renamed`, then must be a key of tuning `display.graphics`, else "" | "" | "" means `graphics_default` for this screen (F-010) |
| `display.time_of_day` | string | `TimeOfDay.Clean`: unknown ids become "" (Random) | "" | |
| `display.weather` | string | `Weather.Clean` | "" | |
| `ui.controls_seen` | bool | | false | `PlayerSettings.MarkControlsSeen` |
| `ui.language` | string | Not checked on load; `SettingsLanguage.Code` ignores a code not in `PlayerSettings.LANGUAGES` | "" | "" means the system language when the game has it, else English |
| `access.hold_toggle`, `access.reduce_flashing` | bool | | false | |
| `access.rumble`, `access.gore` | bool | | true | |
| `bindings` | object: action -> {`keys` / `pad` -> [input names]} | `KeyBinds.Read` skips an unknown action, a slot other than `keys` or `pad`, a non-string input, an input that slot can't hold, and repeats | {} | Only changed slots are written (`KeyBinds.Write`). Unity stores KeyCode names and `PAD_BUTTONS` names; Godot's `key_binds.gd` stores its own, so the two files don't share bindings |

### First-load marker (`first_load_done`, Unity only)

A text file holding the string passed to `FirstLoad.Done` when a load finishes (`unity/Assets/Scripts/GameLogic/FirstLoad.cs::Kaiju.Game.FirstLoad`). While it is missing or holds another string, the loading screen shows the first-load note. The game passes `Application.version`, which is `bundleVersion` 1.0 in every build, so the file holds "1.0" and the note shows only until the first finished load on that PC (F-028).

### Feedback reports (`<tuning feedback.folder>/<stamp>[_n]/`)

`unity/Assets/Scripts/GameLogic/FeedbackReport.cs::Kaiju.Game.FeedbackReport.Write` makes one folder per report under `UserDir` (`reports/` today), holding `report.txt` and `screenshot.png`. Nothing is sent over the network. What the report contains belongs to the analytics doc. Godot writes the same folder (`scenes/feedback_report.gd`).

### Godot only: `user://facade_cache`

`scenes/facade_bake.gd` keeps its baked facade atlas there. Unity has no facade bake and no such folder.

## Entities: content (`data/`, read-only)

Every file here is loaded by `Content` and validated by `tools/lint/data_schemas.py` in CI and in `tools/prepush.sh` (see the [schemas README](../../data/schemas/README.md)). The game never writes these files. The tables give each entity's id and the fields other entities point at. Every other key is in its schema.

| Entity | File and path | Id | Fields others refer to | Checked by `data_schemas.py` beyond the schema |
|---|---|---|---|---|
| Species | `species.json` `species[]` | `id` (string) | `cost_mult` (upgrade price multiplier), `stats`, `ability`, `playable` | Ids unique |
| Upgrade | `upgrades.json` `upgrades[]` | `id` (string) | `max_level`, `cost[]` (one price per level), `requires[]` (upgrade ids), `species` (string in the schema), `ring`, `kind` | Ids unique; every `requires` resolves; `species`, `species_desc` and `species_effects` name known species |
| Continent | `continents.json` `continents[]` | `id` (string) | `stage` (index into tuning `growth.stages`), `threat` (Threat % a conquest adds), `bonuses[]`, `capital`, `real_city` | Ids unique; stage in range; 3 bonuses each, 0 for the capital; exactly one capital, last in the list |
| Conquest bonus | `continents.json` `continents[].bonuses[]` | `id` (string) | `scale` (kaiju stat -> fraction added) | Ids unique across continents; each scaled stat is a key of tuning `kaiju` |
| Titan | `tuning.json` `creation.titans[]` | `id` (string) | `species` ("" = nothing to play yet), `unlocked`, `unlock_conquests` | Schema only |
| Material | `materials.json` `materials[]` | `id` (int) | `strength`, `debris`, `fixture`, `finish` | Ids unique |
| Look, time, weather | `looks.json` `looks[]`, `times`, `weather` | `id` / the key | `default` (a look id), `times.order`, `times.play`, `weather.order` | Ids unique; `default` exists; every `times.order` entry has an entry; `times.play` is within `times.order` |
| Landmark | `landmarks.json` `landmarks` | object key | `w`, `d`, `h`, `kvox`, `chunks` | Schema only |
| Building pool, district | `city_buildings.json` `pool`, `districts` | object key (`F01`...) | `district`, `kvox`, `chunks`, `storeys` | Schema only |
| Sport | `sports.json` `sports[]` | `id` (string) | `shape`, `kits` | Ids unique |
| Motion gate | `motion_gate.json` | none (one object) | | Schema only |
| Tuning | `tuning.json`, 68 sections | section name | The sections persisted data relies on: `save` (`slots`, `refunds`), `demo`, `creation` (`save_key`, `titans`), `display`, `feedback`, `growth.stages`, `kaiju` | Schema only |
| Text table | `i18n/strings.csv` | `keys` column | one column per language (`en`, `es`, `fr`, `it`, `de`, `ru`, `zh_CN`) | No schema; loaded by `Tr.Load` |

## Unity-only inputs (file level)

| File | What it is | Written by | Read by |
|---|---|---|---|
| `unity/Assets/StreamingAssets/tuning.json`, `fire.json` | Slice-only numbers. Tracked, with no schema | By hand | `unity/Assets/Scripts/SliceData.cs::SliceData.LoadTuning`, `unity/Assets/Scripts/Fires.cs` |
| `StreamingAssets/slice/buildings.bin` | One baked city block: "KSB1", the count, then each building | `tools/unity/slicebake/Program.cs::Program.Main` or `tools/unity/export_slice.gd` | `unity/Assets/Scripts/SliceData.cs::SliceData` (throws on a bad header) |
| `StreamingAssets/slice/slice.json` | The block's grids, look and palettes, and the camera's tuning | the same | `SliceData.LoadJson` |
| `StreamingAssets/slice/digests.json` | Digests of the baked block | the same | `tools/unity/check_core.py` |
| `StreamingAssets/slice/croc_<stage>.rig.json`, `.vskin`, `.kclip` | The croc's rig, skin and clips per growth stage | `tools/unity/slicebake/CrocBake.cs::CrocBake.ExportStages` (with `--croc=`) | `unity/Assets/Scripts/Croc.cs` |
| `StreamingAssets/slice/far_beast.rig.json`, `far_beast.vskin` | The far rampage's beast | `tools/unity/slicebake/BeastBake.cs::CrocBake.ExportBeast` | `unity/Assets/Scripts/Rampage/FarBeast.cs::FarBeast` |

The whole `slice/` folder is git-ignored and built on demand ([file-tree.md](file-tree.md), Gotchas).

## Run state that is saved or replayed

`unity/Assets/Scripts/GameLogic/RunRequest.cs::Kaiju.Game.RunRequest` is what a rampage starts from. `RunStart.Prepare` builds it from the save: `species` (resolved), `levels`, `bonuses`, `continent`, `tier`, `seed`, `runIndex` (= `runs`), `citySeconds`, `time`, `weather`, `slot`, `endless`, `stats`. It is never written to disk.

The rampage's result is a dict from `unity/Assets/Scripts/Sim/Game/RunTally.cs::Kaiju.Sim.RunTally.Result`:
- From the sim: `rubble`, `destruction`, `buildings`, `seconds`, `tanks`, `helis`, `rooftops`, `agents`, `mechs`, `city_seconds`, `toppled`, `tallest_topple`, `landmarks`, `reason`.
- From the street view: `civilians` and `fled`, merged in by `RampageGame`.

`SaveFile.Bank` stores only parts of it: `rubble`, `city_seconds`, the `BestKeys`, the demo `totals`, and `reason` through `NoteEnd`.

### Golden files (`unity/SimTests/golden/`)

Godot's own outputs, which the C# sim must reproduce. They are regenerated by `tools/unity/regen_sim.sh`.

| File | Shape | Written by | Read by |
|---|---|---|---|
| `log.json` | `{dt, runs[]}`. Each run: `tier`, `seed`, `ability`, `species`, `toughness`, `script` (input segments `[from_tick, move_x, move_y, pressed, buttons]`), `digests` (one MD5 per tick), `tally` (event counts). Floats are stored as their bits in hex | `tools/unity/dump_sim_log.gd` | `unity/Assets/Scripts/Sim/Verify/SimLog.cs::Kaiju.Sim.SimLog.Check`, from `unity/SimTests/Program.cs::Program.Main` |
| `rng.json` | `arrays`, `seeds`, `streams`, `strings`, `vectors` | `tools/unity/dump_sim_golden.gd` | `Program.Main` |
| `*.txt` (14 files) | One feature's values as text | `tools/unity/dump_<feature>_golden.gd` | That feature's `*Check.cs` |

## Enumerations

| Set | Values | Defined in | Re-validated |
|---|---|---|---|
| Save version | 1..6 | `SaveFile.Version`, `save_file.gd` `VERSION` | `SaveFile.Migrate` on every load |
| Death reasons | `defeated`, `time`, `ended` | `SaveFile.Deaths` | `NoteEnd`. `city_fallen` is an end that is not a death |
| Continent state | `LOCKED` 0, `AVAILABLE` 1, `CONQUERED` 2 | `Campaign.State` | Derived from `conquered` each time (`Campaign.States`), never stored |
| Best keys | `rubble`, `best_combo`, `destruction`, `toppled`, `tallest_topple`, `landmarks`, `civilians`, `tanks`, `helis`, `agents`, `mechs` | `SaveFile.BestKeys` | `MergeBest` keeps only these |
| UI scale | 1.0, 1.15, 1.25 | `PlayerSettings.UI_SCALES` | `LoadSaved` |
| Frame cap | tuning `display.fps_caps` (60, 120, 0) | `data/tuning.json` | `LoadSaved` |
| Graphics level | `potato`, `low`, `medium`, `high`, `max` | tuning `display.graphics` keys | `LoadSaved` (after `graphics_renamed`: `balanced` -> `medium`) |
| Time of day | "" (Random), `dusk`, `night`, `morning`, `noon` | `looks.json` `times.order` | `TimeOfDay.Clean` |
| Weather | "" (Random), `clear`, `overcast`, `rain`, `fog`, `thunderstorm` | `looks.json` `weather.order` | `Weather.Clean` |
| Language | `en`, `es`, `fr`, `it`, `de`, `ru`, `zh_CN` | `PlayerSettings.LANGUAGES` | `SettingsLanguage.Code` at use, not at load |
| Binding slot | `keys`, `pad` | `KeyBinds.KEYS`, `KeyBinds.PAD` | `KeyBinds.Read` |

## Relationships and integrity rules

- **The save points at content by id, and nothing checks those ids on load.** `species` -> `species.json`, `levels` keys -> `upgrades.json`, `conquered` -> `continents.json`, `bonuses` values -> a continent's bonus ids, `titans_unlocked` -> tuning `creation.titans`. When content drops an id:
  - An unknown species falls back to the first playable one (`Content.SpeciesDef`).
  - An unknown upgrade id is left out of the tree (`UpgradeTree`) and drops out of the file at the next buy.
  - An unknown bonus id finds nothing (`Content.Bonus` returns `{}`).
- **Within `data/`**, `tools/lint/data_schemas.py::cross_checks` and `tools/lint/data_schemas.py::continent_checks` enforce unique ids, `requires` and species references, and the continent rules (see the content table). Those are the only references checked across files. Tuning `save.refunds` names upgrades that are meant to be gone (`evolve3`), so it is not checked.
- **Derived, not canonical:** `threat` is derived from `conquered` and each continent's `threat`. The continent states are recomputed from `conquered` every time. `SlotInfo` (the title's slot list) is built from the file on each call and never stored.
- **Cascades:** deleting a slot removes one file and nothing else. A New Kaiju in a taken slot overwrites the file, keeping only `titans_unlocked` (`Campaign.CarryUnlocks`).
- **Uniqueness:** one save per slot file. `conquered` and `titans_unlocked` never hold repeats, because their writers check first.
- **Which slot CONTINUE opens:** `SaveFile.LatestSlot` picks the slot whose file was written last (file time) among the saves `Demo.Continues` accepts.

## Gotchas for implementers

1. **A Godot player's saves don't reach the Unity build.** The two engines use different folders, and nothing in `unity/` or `tools/unity/` imports `user://` saves or `settings.cfg`. [HANDOFF.md](../HANDOFF.md) lists this under the U5 known gaps: U6 must move or find Godot players' saves.
2. **The engines differ in what they write.** Settings are `settings.json` in Unity and a `ConfigFile` (`settings.cfg`) in Godot, with the same sections and keys. Binding input names differ. Unity writes saves through a temp file; Godot writes in place. `first_load_done` is Unity only, `facade_cache` Godot only. The save slot JSON itself has the same keys and version in both.
3. **Change the save format in both places, plus the checks.** `SaveFile.cs` is hand-ported, not generated, so a new key or version means editing `autoload/save_file.gd` and `SaveFile.cs` together, plus `unity/SimTests/SaveCheck.cs::SaveCheck.Run` and `tests/run_slots_tests.gd`. Bump `Version` and add a `Migrate` step.
4. **Saves are dictionaries, not classes.** Every reader uses `save.Get(key, default)`, so a missing key quietly reads its default. Keys added after v6 (`titans_unlocked`, `last_time`, `last_weather`, `intro_size`) appear only after their writer has run, so read them with a default.
5. **A corrupt or newer file still counts as taken.** `SlotInfo.Taken` is true while `Readable` is false. The title never shows it as empty (`SlotInfo` in `SaveFile.cs`).
6. **`rubble` is biomass.** The key keeps its old name; the player sees "biomass".
7. **Load order:** `UserDir.Root` must be set before any save or settings call. A standalone `-rampage-*` run leaves it "" and skips writing settings (`unity/Assets/Scripts/Game/Hud/Hud.cs`).

## Accuracy audit

2026-12-03, against `ce8c0398` on `intake/2026-12-03`.

- **Save fields:** every key in the table was traced to its writer with `grep` for `save["<key>"]` and `.Get("<key>"` across `unity/Assets/Scripts`, `sim/`, `scenes/` and `autoload/`. `SaveFile.cs`, `SaveFile.Legacy.cs`, `UserDir.cs`, `RunStart.cs`, `TreeText.Bank`, `TreeScreen.Bought`, `Campaign.Conquer`, `Campaign._UnlockTitans`, `Campaign.CarryUnlocks`, `Demo.Continues`, `Demo.Add`, `GlobeMissions.Win` and the `GameFlow` save calls were read. The `NewSave` keys and the migration steps were compared line by line with `autoload/save_file.gd`.
- **Flags:** every save key was re-checked for state, owner, privilege and money roles. No owner field exists, because there are no accounts. No settings field changes progress or unlocks content.
- **Settings:** `PlayerSettings.Save`, `::LoadSaved`, the setters, `KeyBinds.Write`, `::Read` and `SettingsLanguage.Code` were read, and the section keys compared with `autoload/player_settings.gd::save`.
- **Content:** ids and required keys come from `data/schemas/*.schema.json`; the cross-file rules come from `tools/lint/data_schemas.py::cross_checks` and `tools/lint/data_schemas.py::continent_checks`; the enum values come from the data files at this commit.
- **Golden files:** the shapes were read from `log.json` and `rng.json` with Python. Writers and readers come from `tools/unity/dump_*.gd`, `SimLog.Check` and `Program.Main`.
- **Not checked:** the field layout of the baked slice files (file level only, as the director ruled), and the Godot GDScript tests beyond the `noise_log` grep. No hook refused anything in this item.
- **Human-voice pass:** by hand.
- **Findings raised:** F-014. Cited: F-007, F-010.
- **2026-12-03, `intake:document-config`:** "First-load marker" corrected: the file holds `Application.version` (always 1.0), not the build string, so a new build does not reset it (F-028).
