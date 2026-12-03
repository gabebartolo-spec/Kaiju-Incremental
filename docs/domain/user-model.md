---
command: intake:document-user-model
verified: 7a0b7204
sources:
  - unity/Assets/Scripts/Game/GameFlow.cs
  - unity/Assets/Scripts/Game/Screens/TitleScreen.cs
  - unity/Assets/Scripts/Game/Screens/TreeScreen.cs
  - unity/Assets/Scripts/GameLogic/SaveFile*.cs
  - unity/Assets/Scripts/GameLogic/TitleMenu.cs
  - unity/Assets/Scripts/GameLogic/CreationRack.cs
  - unity/Assets/Scripts/GameLogic/TreeText.cs
  - unity/Assets/Scripts/GameLogic/GlobeMissions.cs
  - unity/Assets/Scripts/GameLogic/FirstLoad.cs
  - unity/Assets/Scripts/Sim/Game/Demo.cs
  - unity/Assets/Scripts/Sim/Game/Campaign.cs
  - unity/Assets/Scripts/Sim/Game/UpgradeTree.cs
  - data/tuning.json
  - scenes/main.gd
  - scenes/globe_missions.gd
  - autoload/save_file.gd
related: [architecture/data-model.md, architecture/api-reference.md, intake-existing-docs.md, domain/features.md, domain/glossary.md, security/security.md, security/authorization.md, flows/user-flow.md, system-description.md]
---
# Player Model

Kaiju Incremental is offline and single-player. Its one actor is the local player, and the record that actor owns is a save slot: slot n of tuning `save.slots` (3), with no account and no authentication. This doc covers how a slot is represented, what identifies it, the states it moves through and what moves it. The Unity port comes first; each Godot handler it ports from is named alongside.

**Sources of truth:** `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile` (the slot file, `NewSave`, `Migrate`, `Bank`, `SlotInfo`), `unity/Assets/Scripts/Sim/Game/Demo.cs::Kaiju.Sim.Demo.Continues` (the gate), `unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.PlateOff` (where the gate is enforced), `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow` (every flow transition) and `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.DeleteSave` (deletion). Godot: `autoload/save_file.gd`, `scenes/main.gd`, `sim/demo.gd`.

> The slot file's fields, migration and folders: [data-model.md](../architecture/data-model.md). The operation ids (OP-082 to OP-096) and the flag contract: [api-reference.md](../architecture/api-reference.md). Owner docs, including the design's Growth and Demo lines: [intake-existing-docs.md](../intake-existing-docs.md).

## Representations

Everything runs in one local process, so no split below is enforced by a server; each is a projection the code builds for one screen or step.

| Representation | Type / shape | Where used | Carries | Omits |
|---|---|---|---|---|
| Slot file | JSON object, `save_slot_{n}.json` under `UserDir.Root` (`SaveFile.SlotPath`) | written by `SaveFile.SaveGame`, read by `SaveFile.LoadGame` | every key `SaveFile.NewSave` writes, plus keys added later (`titans_unlocked`, `last_time`, `last_weather`, `intro_size`); field list in [data-model.md](../architecture/data-model.md) | the slot number (it is in the file name only) |
| Save in play | `GDict` in `GameFlow.Save` (Godot `scenes/main.gd` `_save`) | every flow step from CONTINUE or INJECT on; written back with `SaveFile.SaveGame` | the whole file after `Migrate` | nothing |
| Slot plate | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SlotInfo` from `SaveFile.Info` (Godot `scenes/main.gd::_slots`) | the title's slot list | `Taken`, `Readable`, `Continues`, specimen name, species, `Runs`, `Rubble`, a summary line | the tree, campaign, records and demo fields |
| Tree view | `Kaiju.Sim.UpgradeTree` from `TreeText.TreeOf` (Godot `scenes/main.gd::_build_tree`) | the tree screen, the run's stats | `levels`, `species`, `bonuses` | everything else |
| Mission outcome | `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.MissionOutcome` | the WIN / LOSE screen | a save copy, its threat and `demo_done`, the continent, the bonus kept | n/a |
| Run request | `unity/Assets/Scripts/GameLogic/RunRequest.cs::Kaiju.Game.RunRequest` from `RunStart.Prepare` | one rampage | species, levels, bonuses, continent, tier, seed, run index, time, weather, slot, endless | the rest of the save |
| Installation | `settings.json` (Godot `settings.cfg`) and `first_load_done` (Unity only) | settings screens, the loading screen | settings; the build version last loaded | any slot; neither gates a save. See [data-model.md](../architecture/data-model.md) |

## Identity

The stable key is the slot number n, 1 to tuning `save.slots`. The title assigns it when the player picks a plate (`TitleScreen` calls `GameFlow.ContinueSlot(n)`, `NewGame(n)` or `DeleteSlot(n)`), and `SaveFile.Slot` holds it for the rest of the session. With every slot empty, NEW KAIJU goes straight to slot 1 (`TitleMenu.AllEmpty`). The number lives only in the file name `save_slot_{n}.json`; nothing inside the file names its slot, and no other record joins on it. `RunRequest.slot` carries it into a run.

There is no authentication: the slot belongs to whoever runs the game under that OS user, in `Application.persistentDataPath` (`GameFlow.Boot`). The save is plain JSON with no signature or checksum. Editing it by hand changes only that player's own progress: the game is single-player and offline, and nothing else reads the file.

The specimen name ("SPECIMEN K-04", `SaveFile.SpecimenName`), the species and the summary line are presentation. They change as the kaiju dies or the slot starts over and are never used as a key.

## Lifecycle state machine

```mermaid
stateDiagram-v2
  state "Not in this version" as NotInThisVersion
  [*] --> Empty
  [*] --> Legacy
  Legacy --> Active: adopted on a slot check (OP-095)
  Empty --> Active: NEW KAIJU, INJECT (OP-083, OP-085)
  Active --> Active: start over (OP-083, OP-085)
  Unreadable --> Active: start over (OP-083, OP-085)
  NotInThisVersion --> Active: start over (OP-083, OP-085)
  Active --> Empty: DELETE (OP-084)
  Unreadable --> Empty: DELETE (OP-084)
  NotInThisVersion --> Empty: DELETE (OP-084)
  Active --> Unreadable: file damaged or from a newer build (off-game)
  Unreadable --> Active: opened by a build that reads it (off-game)
  Active --> NotInThisVersion: demo save opened in a full build (off-game)
  NotInThisVersion --> Active: opened in a build that allows it (off-game)
  state Active {
    [*] --> Baby
    Baby --> Adolescent: EVOLVE Behemoth bought (OP-092)
    Adolescent --> Adult: EVOLVE Colossus bought (OP-092)
    --
    [*] --> NoCardOwed
    NoCardOwed --> LabCardOwed: run ends in a death (OP-090)
    LabCardOwed --> NoCardOwed: lab card shown (OP-088)
    --
    [*] --> DemoRunning
    DemoRunning --> DemoDone: last tree node bought, demo build (OP-092)
  }
```

Inside Active the three regions are independent. Starting over puts all three back to their first state.

### States

| State | Runtime condition | What it grants | Where defined |
|---|---|---|---|
| Empty | no file for slot n (`SaveFile.HasSave(n)` false) | NEW KAIJU on the plate; the plate reads EMPTY | `SaveFile.HasSave`, `TitleMenu.PlateText` |
| Legacy | `save.json` from before slots exists (an installation state, not a slot) | nothing directly; the next slot check adopts it | `unity/Assets/Scripts/GameLogic/SaveFile.Legacy.cs::Kaiju.Game.SaveFile.AdoptLegacy` |
| Active | file present, `LoadGame` non-empty, and `Demo.Continues(save)` | CONTINUE GAME, the globe, rampages, the tree | `SaveFile.Info`, `Kaiju.Sim.Demo.Continues` |
| Unreadable (blocking) | file present but `LoadGame` returns `{}`: bad JSON, or `version` above 6 or below 1 (`SaveFile.Migrate`) | NEW KAIJU (start over) and DELETE only; the plate reads UNREADABLE | `SlotInfo.Readable`, `TitleMenu.PlateText` |
| Not in this version (blocking) | readable, but `Demo.Continues` is false: the species isn't in `data/species.json`, or isn't in tuning `demo.species` in a demo build, or `demo` is true in a full build | NEW KAIJU (start over) and DELETE only; the plate reads NOT IN THIS VERSION | `Kaiju.Sim.Demo.Continues`, `TitleMenu.LOCKED` |
| Active: Baby / Adolescent / Adult | `UpgradeTree.Stage()` = 1 + levels of `stage`-kind nodes: 1, 2 (`evolve1` "EVOLVE: Behemoth") or 3 (`evolve2` "EVOLVE: Colossus") | the city size of each run (`size` stat); the growth stages of the `docs/DESIGN.md` Growth line and D-135 | `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::Kaiju.Sim.UpgradeTree.Stage`, `data/upgrades.json` |
| Active: Lab card owed | `lab_card` true | the next rampage shows the specimen card first | `SaveFile.NoteEnd`, `SaveFile.TakeLabCard` |
| Active: Demo done | `demo_done` true | ENDLESS MODE on the tree; set only in a demo build | `TreeText.DemoOver`, `GameFlow.ShowTree` |

Campaign progress (`conquered`, `bonuses`, `threat`, `titans_unlocked`) is also slot data. It decides which continents are open (`Campaign.States`) and which titans the creation rack shows, not what the slot itself may do, so it is listed as transitions below rather than as states.

### Transitions

All in-game routes are reached by the local player; "player" in the table means the person at the keyboard or pad, holding nothing (there is no credential to hold).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| Empty | Active | NEW KAIJU, then INJECT SPECIAL K on a titan | OP-083, OP-085 | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnSpeciesChosen` (`SaveFile.NewSave`, `Campaign.CarryUnlocks`, sets `demo`, `SaveFile.SaveGame`); Godot `scenes/main.gd::_on_species_chosen` |
| Active | Active (new kaiju) | NEW KAIJU on a taken slot, YES, START OVER, then INJECT | OP-083, OP-085 | player, after the title's confirm (`TitleMenu.NeedsConfirm`) | `GameFlow.OnSpeciesChosen`: a fresh save that keeps only `titans_unlocked` (D-466) |
| Unreadable | Active | as above | OP-083, OP-085 | player, after the confirm | `GameFlow.OnSpeciesChosen`; `LoadGame` gave `{}`, so nothing carries over |
| Not in this version | Active | as above | OP-083, OP-085 | player, after the confirm | `GameFlow.OnSpeciesChosen`; the old save's `titans_unlocked` carries over ([Open question 4](../intake-findings.md#open-questions)) |
| Active, Unreadable, Not in this version | Empty | DELETE, then YES, DELETE | OP-084 | player, after the title's confirm | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.DeleteSlot` (`SaveFile.DeleteSave`); Godot `scenes/main.gd::_delete_slot` |
| Legacy | Active (or Not in this version, by the same gate) | any `SaveFile.HasSave` call (the title builds its plates) | none (JOB, OP-095) | the game itself | `unity/Assets/Scripts/GameLogic/SaveFile.Legacy.cs::Kaiju.Game.SaveFile.AdoptLegacy`; Godot `autoload/save_file.gd::adopt_legacy` |
| Active | Unreadable | the file is damaged, or a newer build wrote a higher `version` | none (off-game) | anything outside the game that writes the file | `SaveFile.Migrate` refuses the version; `Json.ParseDict` fails on bad JSON |
| Unreadable | Active | the file is opened by a build whose `SaveFile.Version` covers it, or restored | none (off-game) | the player, by running that build | `SaveFile.Migrate` |
| Active | Not in this version | a demo save (`demo` true) opened in a full build, or the species left out of the data or `demo.species` | none (off-game) | the build the player runs | `Kaiju.Sim.Demo.Continues` |
| Not in this version | Active | opened in a build that allows it | none (off-game) | the build the player runs | `Kaiju.Sim.Demo.Continues` |
| Active (no seed) | Active | CONTINUE on a save with no `seed` key | OP-082 | player | `GameFlow.Continue` draws one and writes the slot |
| Baby | Adolescent | EVOLVE: Behemoth bought on the tree | OP-092 | player, with the biomass and the ring open (`UpgradeTree.CanBuy`) | `unity/Assets/Scripts/Game/Screens/TreeScreen.cs::TreeScreen.Bought` (`TreeText.Bank` writes `levels`, `rubble`); Godot `scenes/main.gd::_on_bought` |
| Adolescent | Adult | EVOLVE: Colossus bought | OP-092 | as above | as above |
| Active (old version) | Active | a save of version 1 to 5 is loaded | none (migration) | the game itself, on every `LoadGame` | `SaveFile.Migrate`: fills missing keys; below v3 `RefundCutNodes` drops cut nodes from `levels` and refunds them to `rubble`. Written back at the next `SaveGame` |
| No card owed | Lab card owed | a run ends with reason `defeated`, `time` or `ended` (Endless included) | OP-090, reached from OP-086, OP-093, OP-094; OP-089 ends a run as `ended` | player (by playing), or the sim | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.NoteEnd` inside `SaveFile.Bank` (`lab_card` true, `specimen` + 1); Godot `scenes/main.gd::_on_rampage_finished`, `scenes/globe_missions.gd::_city_over` |
| Lab card owed | No card owed | the next rampage starts | OP-088, reached from OP-086, OP-093, OP-094 | player | `SaveFile.TakeLabCard` in `GameFlow.StartRampage` (written before the card shows); Godot `scenes/main.gd::_start_rampage`, `scenes/globe_missions.gd::_start_city` |
| Demo running | Demo done | a tree buy leaves every node owned, in a demo build, for the first time | OP-092 | player | `TreeScreen.Bought` with `TreeText.DemoOver` (`Kaiju.Sim.Demo.Complete`); Godot `scenes/main.gd::_on_bought`. No conquest sets it (F-019) |
| Demo done | Demo running | start over | OP-083, OP-085 | player | `SaveFile.NewSave` writes `demo_done` false |
| Active | Active (campaign) | WIN (or a bonus) on a stand-in continent, or after a real city's run | OP-087, OP-091 | player; the player picks the outcome, no rule decides it | `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.Win` (`Kaiju.Sim.Campaign.Conquer`: `conquered`, `bonuses`, `threat`, then `titans_unlocked` by tuning `creation.titans` `unlock_conquests`); Godot `scenes/globe_missions.gd::_won` |

Writers searched per state field (Unity, under `unity/Assets/Scripts`; Godot mirrors each in the handler named): slot file 11 write sites (9 `SaveGame` calls in `GameFlow` and `TreeScreen`, `AdoptLegacy`, and `GameFlow.SmokeBuy` in the `-flow-smoke` folder) and 2 delete sites (`DeleteSlot`, `SaveFile.Wipe` for tests); `version` 3 (`SaveGame`, `NewSave`, `Migrate`); `species` 1 (`NewSave`); the `-flow-smoke` run also plants a file with both (`GameFlow.Paths.cs`); `demo` 3 (`NewSave`, `OnSpeciesChosen`, `Migrate`); `demo_done` 3 (`NewSave`, `TreeScreen.Bought`, `Migrate`); `lab_card` 3 (`NewSave`, `NoteEnd`, `TakeLabCard`); `specimen` 3 (`NewSave`, `NoteEnd`, `Migrate`); `levels` 3 (`NewSave`, `TreeText.Bank`, `RefundCutNodes`); `conquered` 2 (`SaveFile.Campaign` via `NewSave` or `Migrate`, `Campaign.Conquer`); `titans_unlocked` 2 (`Campaign._UnlockTitans`, `Campaign.CarryUnlocks`). Every write site maps to a row above; `SmokeBuy` and `Wipe` can't be reached by a player and have no row. Every transition names who may make it, so no INV-6 break was found.

## Blocking states

### Unreadable
- **Operations still allowed:** OP-083 then OP-085 (start over), after the title's confirm `TitleMenu.NeedsConfirm`; OP-084 (delete), after its confirm. OP-082 is refused by `TitleMenu.PlateOff` on the title only; `GameFlow.ContinueSlot` doesn't check (Gotcha 1). `SaveFile.LatestSlot` skips the slot, so the title's CONTINUE GAME never picks it.
- **Ways out:** start over (OP-083, OP-085) and delete (OP-084), both by the player; off-game, a build that reads the file's version. Intent: `tests/run_slots_tests.gd::_check_unreadable_slots` asserts that replacing an unreadable slot asks first and that the file is kept untouched until then; `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.UnreadableKept` checks the same in the `-flow-smoke` run.
- **Credentials that survive entry:** none exist; the game has no session, token or key. Nothing from the file carries into a new kaiju, because `LoadGame` returned `{}`.

### Not in this version
- **Operations still allowed:** as Unreadable: start over (OP-083, OP-085) and delete (OP-084), each after a confirm; CONTINUE refused by `TitleMenu.PlateOff` and skipped by `SaveFile.LatestSlot`.
- **Ways out:** start over and delete, by the player; off-game, a build where `Demo.Continues` is true for it. Intent: the comment on `GameFlow.OnSpeciesChosen` ("a demo save never continues in the full game (D-145)").
- **Credentials that survive entry:** none exist. Slot data that survives a start over: `titans_unlocked` (`Campaign.CarryUnlocks`, D-466), including from a demo save; D-145 says demo saves don't carry over ([Open question 4](../intake-findings.md#open-questions)).

## Completeness and validation rules

The readiness gate is `Kaiju.Sim.Demo.Continues(save)`: the save is non-empty, its species is in `data/species.json` and, in a demo build, in tuning `demo.species`; and the build is a demo or the save's `demo` isn't true. At HEAD tuning has `demo.enabled: true` and `demo.species: ["reptilian"]`, so a full-game croc save continues in this build, and any other species doesn't.

- **Enforced:** on the title, by `TitleMenu.PlateOff` (CONTINUE GAME plates) and `SaveFile.LatestSlot` (what CONTINUE GAME resumes). Godot: `scenes/main.gd::_continues`.
- **Not enforced:** `GameFlow.ContinueSlot`, `GameFlow.Continue`, `GameFlow.StartRampage` and the tree don't re-check it.
- **On write:** there is no validation. `SaveFile.SaveGame` stamps `version` and writes whatever the dict holds. INJECT is the only gate on creating a save: the creation rack lets the player pick only a titan that is unlocked, has a species, is allowed by `Demo.Allows` and exists (`CreationRack.Titans`, `Selectable`). The tree refuses a buy it can't afford or whose ring isn't open (`UpgradeTree.CanBuy`).

Endless needs `demo_done`, and only a demo build sets it (`Demo.Complete` checks `Demo.Enabled`). With `demo.enabled` false the tree never offers ENDLESS MODE and Endless can't be reached. Whether that is meant is unruled ([Open question 3](../intake-findings.md#open-questions)).

## Account lifecycle

- **Creation:** NEW KAIJU (OP-083) picks the slot and opens the lab with the slot's old save, if any; nothing is written until INJECT SPECIAL K (OP-085) writes the fresh save. Back in the lab leaves the slot as it was.
- **Verification:** none.
- **Suspension and reactivation:** none in the game. The two blocking states come from the file or the build, not from a player action.
- **Deletion:** DELETE (OP-084) removes `save_slot_{n}.json` only (`SaveFile.DeleteSave` calls `UserDir.Delete`). The legacy backup `save.json.pre_slots`, the settings file, `first_load_done` and any feedback reports (which note a run's species and growth step) stay. Starting over replaces the file instead, keeping `titans_unlocked`. Slot files are written only under `UserDir.Root`.

## Gotchas for implementers

1. **The gate lives on the title only.** `GameFlow.ContinueSlot` trusts the plate it came from. Called on an unreadable slot, `LoadGame` gives `{}`, and `GameFlow.Continue` would add a `seed` and write a file holding only `seed` and `version` over the unreadable one. No player route reaches this today; keep the check on any new entry point.
2. **A second actor, the developer, is deferred.** Launch flags drive the game without the title ([flag contract](../architecture/api-reference.md#command-line-flags-op-032-to-op-063)). `-flow-smoke` plays on a throwaway folder; a `-rampage-*` run never calls `GameFlow.Boot`, leaves `UserDir.Root` empty and writes no slot ([data-model.md](../architecture/data-model.md), Gotcha 7). This doc covers the player only.
3. **`demo` is written once, at INJECT.** It records the build that made the save. The same croc save continues in both builds unless it was made in the demo, which then stops it in a full build.
4. **The demo ends on the tree, not the globe** (F-019). `demo_done` comes only from `TreeScreen.Bought`; the `docs/DESIGN.md` Demo line and D-425 describe a different trigger.
5. **Missing keys read their defaults, and migration happens in memory.** A loaded old save is upgraded by `Migrate`, but the file keeps its old shape until the next `SaveGame`. See [data-model.md](../architecture/data-model.md), Gotchas 4 and 5.
6. **A failed write is only a warning.** `SaveFile.SaveGame` returns false and logs; no flow step checks the return, so the game carries on with the save in memory.
7. **Godot and Unity share the shape, not the files.** The same handlers exist in both, but a Godot player's slots don't reach the Unity build ([data-model.md](../architecture/data-model.md), Gotcha 1).
8. **The unsigned file is the player's own.** Editing it changes only that player's progress; there is nothing to protect between players in a single-player, offline game.

## Accuracy audit

2026-12-03, against `7a0b7204` on `intake/2026-12-03`.

- **Representations:** `SaveFile.NewSave`, `SlotInfo`, `SaveFile.Info`, `RunRequest`, `MissionOutcome` and `TreeText.TreeOf` were read for the fields each carries; the installation files were checked against [data-model.md](../architecture/data-model.md).
- **Identity:** `SaveFile.SlotPath`, `SaveFile.Slot`, `GameFlow.ShowTitle`, `GameFlow.Boot` and `TitleMenu.AllEmpty` read; `git grep -n '"slot"' -- unity/Assets/Scripts autoload scenes sim` finds the key only in Godot's plate dicts (`scenes/main.gd::_slots`, `scenes/slot_list.gd`), never in a save.
- **States and gates:** `SaveFile.HasSave`, `LoadGame`, `Migrate`, `Kaiju.Sim.Demo.Continues`, `Allows`, `Complete`, `TitleMenu.PlateText`, `PlateOff`, `NeedsConfirm`, `UpgradeTree.Stage` read; tuning `demo`, `save`, `creation` and `data/upgrades.json` `evolve1`, `evolve2` read with Python.
- **Writer search:** `git grep -n '\["<key>"\] =\|{ "<key>",' -- unity/Assets/Scripts` for each state field, plus `git grep -n "SaveGame(\|DeleteSave(\|FirstLoad.Done"` and the `save[key]` writes in `Campaign.cs`; each hit read in its method and mapped to a row. Godot handlers read in `scenes/main.gd`, `scenes/globe_missions.gd`, `autoload/save_file.gd`.
- **Routes:** every OP id cited exists in [api-reference.md](../architecture/api-reference.md); the game-flow rows OP-082 to OP-096 were added to it for this doc.
- **Blocking states:** the ways out and intent evidence read in `tests/run_slots_tests.gd::_check_unreadable_slots`, `GameFlow.UnreadableKept` and the `GameFlow.OnSpeciesChosen` comment. No credential type exists to survive.
- **Deletion:** `SaveFile.DeleteSave` and `UserDir.Delete` read; nothing else is removed.
- **Not checked:** a run of a built player or of the Godot game; no network call was made.
- **Human-voice pass:** by hand.
- **Findings raised:** F-019. Open questions 3 and 4 added.
