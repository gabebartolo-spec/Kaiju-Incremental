---
command: intake:document-authorization
verified: b6ceb6e4
sources:
  - unity/Assets/Scripts/Game/GameFlow.cs
  - unity/Assets/Scripts/Game/GameFlow.Paths.cs
  - unity/Assets/Scripts/Game/Screens/Globe.cs
  - unity/Assets/Scripts/Game/Screens/TitleScreen.cs
  - unity/Assets/Scripts/Game/Screens/TreeScreen.cs
  - unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs
  - unity/Assets/Scripts/Game/Ui/GlobeHologram.cs
  - unity/Assets/Scripts/GameLogic/TitleMenu.cs
  - unity/Assets/Scripts/GameLogic/CreationRack.cs
  - unity/Assets/Scripts/GameLogic/GlobeMissions.cs
  - unity/Assets/Scripts/GameLogic/TreeText.cs
  - unity/Assets/Scripts/GameLogic/SaveFile*.cs
  - unity/Assets/Scripts/Sim/Game/Demo.cs
  - unity/Assets/Scripts/Sim/Game/Campaign.cs
  - unity/Assets/Scripts/Sim/Game/UpgradeTree.cs
  - scenes/main.gd
related: [architecture/api-reference.md, domain/user-model.md, domain/features.md, security/security.md, architecture/data-model.md, flows/user-flow.md, system-description.md]
---
# Authorization and Access Control

Kaiju Incremental has one principal, the person running the game under the current OS user, and that person may call every operation in the inventory. What varies is the state of the save slot in play: a handful of state checks decide which actions the screens offer.

The authorization model is **none: there is no access-control layer.** The only decisions are state preconditions on the save in play (does it continue in this build, is the ring open, is the continent open, is the demo done). The screens enforce most of them, and two are enforced again inside the handler (`UpgradeTree.Buy`, `Campaign.Conquer`).

> There is no role-based, attribute-based, ownership or ACL access control: no accounts, no roles, no claims, no owner field, no admin tier and no privileged bypass. Every operation runs as the process owner. The director ruled on 2026-12-03 that every in-game check is input hardening or crash containment, not access control ([security.md](./security.md), Gotchas 1 and 4; [user-model.md](../domain/user-model.md), Gotcha 1).

**Sources of truth (read these if this doc and the code disagree):**
- `unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.PlateOff` and `unity/Assets/Scripts/Sim/Game/Demo.cs::Kaiju.Sim.Demo.Continues`: the save gate on the title.
- `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow`: every flow handler, none of which re-checks a gate.
- `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::Kaiju.Sim.UpgradeTree.CanBuy` and `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.Conquer`: the two checks a handler makes itself.

> Related: the [operation inventory](../architecture/api-reference.md#operations), the [blocking states](../domain/user-model.md#blocking-states), the [state machines and project invariants](../domain/features.md), the [security mechanisms](./security.md) and the [data model](../architecture/data-model.md).

## Identity model

The principal is whoever launches the exe under the current OS user. It holds no credential: the game has no session, token, key or sign-in ([security.md](./security.md), Tokens). The subject of every decision is the save slot in play, slot n of tuning `save.slots`, identified only by its file name ([user-model.md](../domain/user-model.md), Identity).

Decisions read these save fields and nothing else: `species`, `demo`, `demo_done`, `levels`, `rubble`, `conquered` and `lab_card`. They also read tuning `demo.enabled` and `demo.species` and the species list in `data/species.json`. No decision reads the slot number, the OS user, a flag or any field of another slot.

## Authorization primitives

None of these asserts who the caller is. Each is a precondition on the save in play.

| Helper / primitive | Definition | Meaning | Enforced at |
|---|---|---|---|
| save continues | `unity/Assets/Scripts/Sim/Game/Demo.cs::Kaiju.Sim.Demo.Continues` | the save is non-empty, its species is allowed (`Demo.Allows`), and the build is a demo or the save's `demo` isn't true | the title only: `TitleMenu.PlateOff` and `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.LatestSlot`; Godot `scenes/main.gd::_continues` |
| confirm before replacing | `unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.NeedsConfirm` | NEW KAIJU on a taken slot asks first; DELETE always asks | the title |
| titan selectable | `unity/Assets/Scripts/GameLogic/CreationRack.cs::Kaiju.Game.CreationRack.Titans` (`Selectable = unlocked && playable`) | the titan is unlocked in the save and allowed by `Demo.Allows` | the rack only; `GameFlow.OnSpeciesChosen` doesn't re-check |
| continent open | `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.Locked`, from `Campaign.States` | the continent isn't LOCKED | the globe's pick only (`unity/Assets/Scripts/Game/Ui/GlobeHologram.cs::GlobeHologram.OpenAt`, `GlobeMissions.Open`); LAUNCH in `unity/Assets/Scripts/Game/Screens/Globe.cs::Globe.Show` and `GameFlow.StartRampage` don't re-check |
| conquered once | `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.Conquer` (`conquered.Has(id)`) | a second conquest of the same continent changes nothing | in the handler |
| can buy | `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::Kaiju.Sim.UpgradeTree.CanBuy` (`IsUnlocked`, which needs `RingOpen`; not `IsMaxed`; cost within `rubble`) | the node's ring is open, its requirements are owned, it isn't maxed and the bank covers it | in the handler: `UpgradeTree.Buy` re-checks `CanBuy` and returns 0 when it fails |
| demo done | `unity/Assets/Scripts/GameLogic/TreeText.cs::Kaiju.Game.TreeText.DemoOver` (sets it), save `demo_done` (read) | Endless is unlocked | the tree's ENDLESS MODE button only (`GameFlow.ShowTree`); `GameFlow.StartRampage(null, true)` doesn't re-check |
| lab card owed | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.TakeLabCard` | the card shows once, and the flag is cleared before it shows | in the handler (`GameFlow.StartRampage`) |

## Principals

The contract's `anonymous`, `authenticated` and `owner` columns collapse into one: with no credentials, the person at the keyboard is at once anonymous and the owner of every slot under their OS user. The developer using command-line flags is the same principal (see Gotchas). An Empty slot isn't a blocking state; its cells are in the row notes.

| Column | Who | Credentials held |
|---|---|---|
| player | the local OS user, with an Active slot in play ([user-model.md](../domain/user-model.md#states)) | none; no credential type exists |
| Unreadable | the same person, on a slot in Unreadable ([user-model.md](../domain/user-model.md#blocking-states)) | none; nothing from the file carries into play |
| Not in this version | the same person, on a slot in Not in this version ([user-model.md](../domain/user-model.md#blocking-states)) | none; the slot's `titans_unlocked` survives a start over ([Open question 4](../intake-findings.md#open-questions)) |

## Access invariants

| Id | Invariant | Source |
|---|---|---|
| INV-1 | Anonymous changes nothing, apart from the operations listed as public | intake default |
| INV-2 | A blocking state allows no operation, no self-service way out of the state, and no credential that outlives entering it | intake default |
| INV-3 | A non-owner neither reads nor changes the object, and every list returns only what the caller may read | intake default |
| INV-4 | No principal raises its own privilege or writes its own role, state or ownership fields | intake default |
| INV-5 | The server refuses whatever the UI hides, and whatever the UI offers changes server state | intake default |
| INV-6 | Every state transition has a named actor allowed to make it; no route reaches a transition its actor list omits | intake default |
| INV-7 | A tree level is bought only when its ring is open, its requirements are owned, it isn't maxed and the bank covers it | [features.md](../domain/features.md#project-invariants) |
| INV-8 | A normal-mode rampage banks what it earned however it ends | [features.md](../domain/features.md#project-invariants) |
| INV-9 | Threat stays at or under 99 until the conquest that opens the capital sets 100 | [features.md](../domain/features.md#project-invariants) |
| INV-10 | A continent is conquered once | [features.md](../domain/features.md#project-invariants) |
| INV-11 | Endless never changes normal-mode numbers and banks nothing but the lab card and specimen | [features.md](../domain/features.md#project-invariants) |
| INV-12 | A slot's seed and run number reproduce its city; time of day and weather don't repeat unless fixed | [features.md](../domain/features.md#project-invariants) |
| INV-13 | The lab card shows once per death | [features.md](../domain/features.md#project-invariants) |

No access-only invariant was found to add.

Deviations with intent evidence:

| Invariant | Operations | Principal | Intent evidence |
|---|---|---|---|
| INV-1 | OP-001 to OP-096 | player | Ruling by the director, 2026-12-03: the actor is the local player, there is no authentication, and the save slot is their record ([user-model.md](../domain/user-model.md), Identity; [security.md](./security.md), Authentication and verification gates) |
| INV-2 | OP-083, OP-085, OP-084 | Unreadable, Not in this version | `tests/run_slots_tests.gd::_check_unreadable_slots` and `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.UnreadableKept` (start over asks first and keeps the file until then); the D-145 comment on `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnSpeciesChosen` |
| INV-4 | OP-001 to OP-096, and any edit of the save outside the game | player | Ruling by the director, 2026-12-03: the unsigned save is the player's own, and hand-editing it (`demo`, `demo_done`, `levels`, `rubble`) changes only their progress ([user-model.md](../domain/user-model.md), Gotcha 8; [security.md](./security.md), Considered and not raised) |
| INV-5 | OP-082 | Unreadable, Not in this version | Ruling by the director, 2026-12-03: the save gates are enforced on the title only, and every in-game check is input hardening ([user-model.md](../domain/user-model.md), Gotcha 1; [security.md](./security.md), Gotchas 1 and 4) |
| INV-5 | OP-085 | player | as above: the rack hides titans that aren't selectable; `GameFlow.OnSpeciesChosen` makes a save from any species id it is given |
| INV-5 | OP-086, OP-087 | player | as above: the globe won't pick a LOCKED continent; LAUNCH and `GameFlow.StartRampage` take whatever is selected |
| INV-5 | OP-093, OP-094 | player | as above: ENDLESS MODE and the demo end screen are shown only with `demo_done`; `GameFlow.StartRampage(null, true)` doesn't check it |

INV-3 has no cell to break: there is no second account, and the separation between OS users is their file permissions on `Application.persistentDataPath`, outside the game ([security.md](./security.md)). INV-6 was rechecked for every row below against the transitions in [user-model.md](../domain/user-model.md#transitions) and [features.md](../domain/features.md#state-machines): each route reaches only transitions whose actor list names its caller.

## Access matrix

Rows: 96 operations from the [inventory](../architecture/api-reference.md#operations) (all of them). Cells: expected outcome, then status. Outcomes are what the code does when the operation is reached; a gate in brackets names the check and where it runs.

| Op | player | Unreadable | Not in this version | Fields written | List scope |
|----|--------|------------|---------------------|----------------|------------|
| OP-001 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-002 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-003 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-004 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-005 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-006 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-007 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-008 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-009 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-010 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-011 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-012 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-013 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-014 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-015 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-016 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-017 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-018 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-019 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-020 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-021 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-022 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-023 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-024 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-025 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-026 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-027 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-028 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-029 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-030 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-031 | allow (process owner) [t] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-032 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | slots in its own folder under `Application.temporaryCachePath` (`GameFlow.SMOKE_DIR`) | n/a |
| OP-033 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | as OP-032, keeping the folder | n/a |
| OP-034 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | PNG stills in the named folder | n/a |
| OP-035 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-036 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-037 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-038 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-039 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-040 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-041 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-042 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-043 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | files in the named folder | n/a |
| OP-044 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-045 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | a file at the named path | n/a |
| OP-046 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-047 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-048 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-049 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-050 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | a file at the named path | n/a |
| OP-051 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-052 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-053 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-054 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-055 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-056 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-057 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-058 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-059 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-060 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-061 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-062 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-063 | allow (process owner) [n: needs a Unity player run with the flag; CI runs no player (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-064 | allow (process owner) [n: needs a Unity editor run; CI runs no editor (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-065 | allow (process owner) [n: needs a Unity editor run; CI runs no editor (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-066 | allow (process owner) [n: needs a Unity editor run; CI runs no editor (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-067 | allow (process owner) [n: needs a Unity editor run; CI runs no editor (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-068 | allow (process owner) [n: needs a Unity editor run; CI runs no editor (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-069 | allow (process owner) [n: needs a Unity editor run; CI runs no editor (F-030)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-070 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-071 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-072 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-073 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-074 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-075 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-076 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-077 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-078 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-079 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-080 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-081 | allow (process owner) [n: Godot reference, not the system under test (director ruling 2026-12-03)] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | none (no slot) | n/a |
| OP-082 | allow (gate: save continues, title) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | deny (title: plate off) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] (2) | deny (title: plate off) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] (2) | `seed`, only when the save had none (`GameFlow.Continue`) | every slot 1..`save.slots` of this OS user (3) |
| OP-083 | allow (gate: confirm when taken) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | allow (after confirm) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | allow (after confirm) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | none | as OP-082 (3) |
| OP-084 | allow (after confirm) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | allow (after confirm) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | allow (after confirm) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | the slot file is removed | as OP-082 (3) |
| OP-085 | allow (gate: titan selectable, rack only) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | allow (start over) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | allow (start over) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | the whole slot (`SaveFile.NewSave`), `titans_unlocked` carried over, `demo` | n/a |
| OP-086 | allow (gate: continent open, globe pick only) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] (6) | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | `lab_card` (OP-088 first), `last_time`, `last_weather`, `intro_size` | n/a |
| OP-087 | allow (gate: continent open, globe pick only; conquered once, handler) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] (6) | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | `conquered`, `bonuses`, `threat`, `titans_unlocked` on WIN; nothing changes on LOSE | n/a |
| OP-088 | allow (gate: lab card owed, handler) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | `lab_card` | n/a |
| OP-089 | allow (during a rampage) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] (7) | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | none directly | n/a |
| OP-090 | allow (raised by the run) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] (7) | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | `specimen`, `lab_card` on a death; `rubble`, `runs`, `city_seconds`, `best`, `totals` outside Endless | n/a |
| OP-091 | allow (after a real city's run) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | as OP-087 | n/a |
| OP-092 | allow (gate: can buy, handler) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | `levels`, `rubble`; `demo_done` once, in a demo build | n/a |
| OP-093 | allow (gate: demo done, tree button only) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | as OP-086 | n/a |
| OP-094 | allow (gate: demo done, screen reached only after it is set) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | n/a (4) [n: n/a, a slot in this state can't be in play] | n/a (4) [n: n/a, a slot in this state can't be in play] | as OP-086, or none | n/a |
| OP-095 | allow (the game itself, on any slot check) [t] | n/a (5) [n: n/a, adoption writes only the first Empty slot] | n/a (5) [n: n/a, adoption writes only the first Empty slot] | a whole slot from `save.json`; renames it `save.json.pre_slots` | n/a |
| OP-096 | allow (the game itself) [n: handler in Game/, not built by SimTests (F-030); row pins the GameLogic gates it calls] | n/a (1) [n: n/a, touches no save slot] | n/a (1) [n: n/a, touches no save slot] | `first_load_done` (installation, not a slot) | n/a |

Row notes:

1. The operation touches no save slot, so a slot's state can't apply. OP-001 to OP-081 run inside the process (native core, sim, events, Godot reference), at launch (flags) or in the editor, as the process owner with no check. The flags that write files (OP-034, OP-043, OP-045, OP-050) write where the launcher names; `-flow-smoke` (OP-032, OP-033) plays in its own folder and never touches the player's slots (`unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBoot`). Any `-rampage-*` flag makes the run standalone (`unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.Standalone`), and `GameFlow.Awake` then hosts the rampage without `GameFlow.Boot`, so it writes no slot ([user-model.md](../domain/user-model.md), Gotcha 2). The player column reads `allow` rather than `n/a` because the person at the keyboard can launch every one of these and nothing checks them.
2. `TitleMenu.PlateOff` refuses CONTINUE GAME on the plate, and `SaveFile.LatestSlot` skips the slot. `GameFlow.ContinueSlot` itself doesn't check; reached on an Unreadable slot, it would write a file holding only `seed` and `version` over it. No player route reaches that ([user-model.md](../domain/user-model.md), Gotcha 1). On an Empty slot the plate is also off.
3. The title's plate list (`SaveFile.Info`, `SlotInfo`) shows every slot of the OS user's folder. NEW KAIJU on an Empty slot asks nothing; with every slot empty it goes straight to slot 1 (`TitleMenu.AllEmpty`). DELETE is offered only on a taken slot and always asks first (`unity/Assets/Scripts/Game/Screens/TitleScreen.cs::TitleScreen.ShowSlots`, `TitleScreen.AskDelete`). OP-083 writes nothing until OP-085.
4. A slot in this state can't be in play: the title won't continue it, and start over (OP-083, OP-085) makes a fresh Active save first.
5. Adoption writes only to the first Empty slot (`unity/Assets/Scripts/GameLogic/SaveFile.Legacy.cs::Kaiju.Game.SaveFile.AdoptLegacy`); it never overwrites a slot in a blocking state.
6. Only LOCKED continents are refused, so a CONQUERED one can be picked and launched again. Its WIN is asked again, and `Campaign.Conquer` then changes nothing (INV-10 holds).
7. A rampage ended by END RAMPAGE banks through OP-090. Closing the game mid-rampage banks nothing, because `GameFlow.WantsToQuit` saves only settings; whether that counts as an end under INV-8 is unruled ([Open question 5](../intake-findings.md#open-questions)).

Protected fields no operation should accept from outside the rules: `demo` is written only by OP-085, `demo_done` only by OP-092, `titans_unlocked` only by OP-085 (carry) and OP-087 or OP-091 (conquest). The writer search behind this is in [user-model.md](../domain/user-model.md#transitions); no other route writes them.

## Channels per protected object

### Save slot (`save_slot_{n}.json`)
| Channel | Operations | Ownership rule holds? |
|---|---|---|
| detail (load into play) | OP-082, OP-083 | yes: one owner per OS user; no other principal exists |
| list (the title's plates) | OP-082, OP-083, OP-084 | yes: every plate is the same owner's |
| write | OP-085, OP-086, OP-087, OP-088, OP-090, OP-091, OP-092, OP-093, OP-094 | yes |
| delete | OP-084 | yes |
| background job | OP-095 | yes |
| developer flags | OP-032, OP-033 | yes: their own folder, never the player's slots |

Indirect leaks: none. Nothing filters, sorts or errors on a field the player can't read; every field is in a plain file the player owns.

### Legacy save (`save.json`)
| Channel | Operations | Ownership rule holds? |
|---|---|---|
| background job (adopt, rename) | OP-095 | yes |

Indirect leaks: none.

### First-load mark (`first_load_done`)
| Channel | Operations | Ownership rule holds? |
|---|---|---|
| background job (write) | OP-096 | yes |

Indirect leaks: none.

## Server-only and internal resources

There is no server. Two slot writers have no player route: `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBuy` (inside a `-flow-smoke` run, on its own folder) and `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Wipe` (tests). Nothing enforces that beyond their call sites. The settings file and feedback reports are the player's own files with no inventory row; their input handling is in [security.md](./security.md). The sim (OP-026 to OP-031) is called only by the presentation, which also writes into it in a few places ([api-reference.md](../architecture/api-reference.md), Gotcha 6).

## Default rule

No default-deny. Every handler a screen, an event or a flag reaches runs, and any flag is honoured in the release player. Nothing is reserved for a privileged path.

## Gotchas for implementers

1. **Gates live in the screens.** Only `UpgradeTree.Buy` and `Campaign.Conquer` re-check inside the handler. A new entry point into `GameFlow.ContinueSlot`, `OnSpeciesChosen` or `StartRampage` must make its own check.
2. **The developer is not a separate principal.** Flags are set by whoever launches the exe, and the release player honours all of them. The flag contract is in [api-reference.md](../architecture/api-reference.md#command-line-flags-op-032-to-op-063).
3. **The slot is decided by `SaveFile.Slot`, set when a plate is picked.** Nothing inside the file names its slot, so a handler trusts whichever slot the title set.
4. **Starting over keeps `titans_unlocked`,** even from a save in Not in this version ([Open question 4](../intake-findings.md#open-questions)).
5. **The one real boundary is in CI, not in the game.** GitHub's runners stand between whoever opens a pull request and the repository: each workflow's `permissions:` scope its token, no workflow runs on `pull_request_target`, and the secret scan gates every PR. Those mechanisms, and their gaps, are documented in [security.md](./security.md) under Secrets and attestation and Deny-by-default, and are not repeated here.

## Accuracy audit

2026-12-03, against `b6ceb6e4` on `intake/2026-12-03`.

- **Model:** grepped `unity/Assets/Scripts` for role, permission, privilege, owner and admin reads; none decides who acts. Each gate was read in its method: `Demo.Continues`, `Demo.Allows`, `Demo.Complete`, `TitleMenu.PlateOff`, `NeedsConfirm`, `AllEmpty`, `TitleScreen.ShowSlots`, `AskDelete`, `SaveFile.LatestSlot`, `CreationRack.Titans`, `GlobeMissions.Locked`, `Open`, `GlobeHologram.OpenAt`, `Globe.Show`, `Campaign.Conquer`, `UpgradeTree.CanBuy`, `RingOpen`, `IsUnlocked`, `Buy`, `TreeScreen.Press`, `TreeScreen.Bought`, `TreeText.DemoOver`, `SaveFile.TakeLabCard`.
- **Handlers:** `GameFlow.ContinueSlot`, `NewGame`, `DeleteSlot`, `OnSpeciesChosen`, `Continue`, `StartRampage`, `OnFinished`, `OnPause`, `ShowTree`, `Enter`, `Boot`, `SmokeBoot`, `FlowStills.Boot` and `SaveFile.AdoptLegacy` read for the checks they make and the fields they write.
- **Rows:** 96 matrix rows against 96 inventory rows; every principal column present in every row.
- **Slot writers:** `git grep -l "SaveGame(\|DeleteSave("` under `unity/Assets/Scripts` lists `GameFlow.cs`, `GameFlow.Paths.cs`, `TreeScreen.cs`, `SaveFile.cs` and `SaveFile.Legacy.cs`; each call maps to a row or to Server-only.
- **INV-6:** each game-flow row checked against the transition tables in user-model.md and features.md; no break.
- **Not checked:** a run of a built player; the Godot handlers beyond `scenes/main.gd::_continues`; `tools/capture/` (capture-gate hook). No network call was made.
- **Second pass:** two blind readers derived every cell from the code at `c41d6f4a` (before the docstring pass): 288 cells compared, 269 agreed, 19 disagreed, 0 corrected. All 19 are the player column for OP-064 to OP-081 and OP-096, which the second reader marked `n/a` because those rows touch no slot. They stay `allow`: the person at the keyboard can run each of them and nothing checks (row note 1). The second reader also said nothing emits the Godot `EventBus` signals (OP-079 to OP-081); `scenes/rampage.gd`, `scenes/rampage_hud.gd` and `scenes/upgrade_screen.gd` do (F-017 stands). The readers reported 14 other defects; each was re-read in the code. Twelve are covered here, by an existing finding or by an Open question, or don't hold in the code. Two hold: the `-graphics` comment that quitting contradicts (F-027, settings, outside this matrix), and quitting mid-rampage under INV-8 ([Open question 5](../intake-findings.md#open-questions), row note 7).
- **Human-voice pass:** by hand.
- **Findings raised:** F-027. Open question 5 added.
- **Tests (2026-12-03, intake:testing-authorization):** every cell has a status, none `[x]`. One named row per cell in `unity/SimTests/AuthorizationMatrixCheck.cs` (fixtures in `unity/SimTests/AuthorizationFixtures.cs`), plus slot-isolation, field and transition rows, and `unity/SimTests/AuthorizationRatchetCheck.cs`, which fails on any slot writer, flag, C export, editor entry point or Godot surface the matrix doesn't name, and on any inventory row without three cells. `[t]` only where the handler itself is built and run: OP-001 to OP-025 (with `SIM_NATIVE=on`; blocked with it off), OP-026 to OP-031 and OP-095. The game-flow handlers are in `Game/`, which SimTests doesn't build (F-030), so OP-082 to OP-094 and OP-096 pin the GameLogic gates and writers each handler calls, in its order. Flags, editor entry points and the Godot reference are one BLOCKED row each. Deny-proof, in a scratch copy: eight guards removed one at a time each turned their rows red, and an unlisted flag and slot writer turned the ratchet red.
