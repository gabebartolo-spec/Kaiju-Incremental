---
command: intake:document-features
verified: c361f487
sources:
  - unity/Assets/Scripts/Game/GameFlow*.cs
  - unity/Assets/Scripts/Game/Screens/*.cs
  - unity/Assets/Scripts/Game/Hud/*.cs
  - unity/Assets/Scripts/Game/Audio/*.cs
  - unity/Assets/Scripts/Game/PhotoMode.cs
  - unity/Assets/Scripts/Game/GraphicsView.cs
  - unity/Assets/Scripts/Game/SettingsApply.cs
  - unity/Assets/Scripts/Game/Inputs.cs
  - unity/Assets/Scripts/Game/Sfx.cs
  - unity/Assets/Scripts/Game/FlowStills.cs
  - unity/Assets/Scripts/GameLogic/*.cs
  - unity/Assets/Scripts/Rampage/*.cs
  - unity/Assets/Scripts/Sim/Game/*.cs
  - data/tuning.json
  - data/upgrades.json
  - data/continents.json
  - data/species.json
  - scenes/main.gd
  - scenes/end_confirm.gd
  - sim/campaign.gd
  - sim/death_overload.gd
  - sim/emergence.gd
  - sim/endless.gd
  - sim/explosives.gd
  - sim/fire_spread.gd
  - sim/rail.gd
  - sim/upgrade_tree.gd
  - sim/vip_heli.gd
related: [architecture/file-tree.md, architecture/data-model.md, architecture/external-integrations.md, architecture/api-reference.md, domain/user-model.md, intake-existing-docs.md, domain/glossary.md, security/security.md, security/authorization.md, flows/user-flow.md, operations/configuration.md, system-description.md]
---
# Features

Kaiju Incremental is a single-player, offline incremental game: the player grows a kaiju between rampages through a city. This catalogs only what the code does today. The Unity port (`unity/`, `unity/native/`, `tools/unity/`) is the system described; the Godot game (`scenes/`, `sim/`, `autoload/`) is the reference it ports from, and each Unity file's header names the Godot file it copies. Classes under `unity/Assets/Scripts/Sim/Game/` are generated from `sim/*.gd` by `tools/unity/gd2cs.py`, so the Godot mirror of a sim symbol is the same name in snake case. Where the code differs from `docs/DESIGN.md`, the finding id is cited.

**Sources of truth:** the flow controller `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow`; the sim, `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim`, which decides every outcome while presentation (`Rampage/`, `Game/`) only reads its events; the save rules in `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile`; and the data in `data/` (`tuning.json`, `upgrades.json`, `continents.json`, `species.json`). The save file's shape is in [data-model.md](../architecture/data-model.md), the player's lifecycle in [user-model.md](user-model.md), every entry point (OP ids) in [api-reference.md](../architecture/api-reference.md), the code layout in [file-tree.md](../architecture/file-tree.md) and the outside services in [external-integrations.md](../architecture/external-integrations.md).

## Summary

| Feature | Area | Key files |
|---|---|---|
| Title screen | Title and save slots | `unity/Assets/Scripts/Game/Screens/TitleScreen.cs` |
| Continue a slot | Title and save slots | `unity/Assets/Scripts/Game/GameFlow.cs` |
| New Kaiju on a slot | Title and save slots | `unity/Assets/Scripts/GameLogic/TitleMenu.cs` |
| Delete a slot | Title and save slots | `unity/Assets/Scripts/GameLogic/SaveFile.cs` |
| Title settings and quit | Title and save slots | `unity/Assets/Scripts/Game/GameFlow.cs` |
| Genome rack | Kaiju Creation | `unity/Assets/Scripts/GameLogic/CreationRack.cs` |
| INJECT SPECIAL K | Kaiju Creation | `unity/Assets/Scripts/Game/Screens/CreationScreen.cs` |
| Lab card after a death | Kaiju Creation | `unity/Assets/Scripts/Game/Screens/CreationLabCard.cs` |
| Globe and continent states | Globe campaign | `unity/Assets/Scripts/Game/Screens/Globe.cs` |
| Mission panel and LAUNCH | Globe campaign | `unity/Assets/Scripts/GameLogic/GlobeMissions.cs` |
| Real-city missions | Globe campaign | `unity/Assets/Scripts/Sim/Game/Campaign.cs` |
| Stand-in missions | Globe campaign | `unity/Assets/Scripts/Game/Screens/GlobeMissionResult.cs` |
| Continent bonuses | Globe campaign | `data/continents.json` |
| Threat Level | Globe campaign | `unity/Assets/Scripts/Sim/Game/Campaign.cs` |
| Titan unlocks | Globe campaign | `unity/Assets/Scripts/Sim/Game/Campaign.cs` |
| Walking through the city | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/BodyContact.cs` |
| Stomp | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/RampageStomp.cs` |
| Tail sweep | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/TailSweep.cs` |
| Tail Lash (signature) | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/SignatureStrike.cs` |
| Breath | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/Strikes.cs` |
| Thunder Beam (ultimate) | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs` |
| Leap | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/Dash.cs` |
| Momentum | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/Momentum.cs` |
| Growth and evolution | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/Growth.cs` |
| Rise from the bay | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/Emergence.cs` |
| Death | Kaiju powers and controls | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs` |
| Follow camera | Kaiju powers and controls | `unity/Assets/Scripts/Rampage/FollowCam.cs` |
| Seeded city | City and destruction | `unity/Assets/Scripts/Sim/Game/CityGen.cs` |
| Breakable voxel buildings | City and destruction | `unity/Assets/Scripts/Sim/Game/Carving.cs` |
| Collapse and topple | City and destruction | `unity/Assets/Scripts/Sim/Game/Collapse.cs` |
| Landmarks | City and destruction | `unity/Assets/Scripts/Sim/Game/Landmarks.cs` |
| Explosive barrels | City and destruction | `unity/Assets/Scripts/Sim/Game/Explosives.cs` |
| Fire spread | City and destruction | `unity/Assets/Scripts/Sim/Game/FireSpread.cs` |
| Water | City and destruction | `unity/Assets/Scripts/Sim/Game/WaterSim.cs` |
| Elevated railway | City and destruction | `unity/Assets/Scripts/Sim/Game/Rail.cs` |
| VIP escape helicopter | City and destruction | `unity/Assets/Scripts/Sim/Game/VipHeli.cs` |
| Street life | City and destruction | `unity/Assets/Scripts/Rampage/StreetPeople.cs` |
| Stadium match | City and destruction | `unity/Assets/Scripts/Rampage/StadiumMatch.cs` |
| Boats and wildlife | City and destruction | `unity/Assets/Scripts/Rampage/Boats.cs` |
| Time of day and weather | City and destruction | `unity/Assets/Scripts/Sim/Game/TimeOfDay.cs` |
| Far city | City and destruction | `unity/Assets/Scripts/Rampage/RampageFarCity.cs` |
| Tanks | The army | `unity/Assets/Scripts/Sim/Game/Army.cs` |
| Military helicopters | The army | `unity/Assets/Scripts/Sim/Game/AirWing.cs` |
| Police roadblocks | The army | `unity/Assets/Scripts/Rampage/Police.cs` |
| Taskforce agents | The army | `unity/Assets/Scripts/Sim/Game/Taskforce.cs` |
| Frost and gas | The army | `unity/Assets/Scripts/Sim/Game/TaskforceFrost.cs` |
| Mechs | The army | `unity/Assets/Scripts/Sim/Game/TaskforceMechs.cs` |
| Gunships | The army | `unity/Assets/Scripts/Sim/Game/TaskforceGunships.cs` |
| Final airstrike | The army | `unity/Assets/Scripts/Sim/Game/FinalStrike.cs` |
| Clock and biomass | HUD | `unity/Assets/Scripts/Game/Hud/Hud.cs` |
| Threat bar | HUD | `unity/Assets/Scripts/Game/Hud/HudThreat.cs` |
| Power rings | HUD | `unity/Assets/Scripts/Game/Hud/HudRing.cs` |
| Health vignette | HUD | `unity/Assets/Scripts/Game/Hud/HudVignette.cs` |
| News strip | HUD | `unity/Assets/Scripts/Game/Hud/HudNews.cs` |
| Controls card | HUD | `unity/Assets/Scripts/Game/Hud/HudControlsCard.cs` |
| Breath aim | HUD | `unity/Assets/Scripts/Game/Hud/HudAim.cs` |
| Pad rumble | HUD | `unity/Assets/Scripts/Game/Hud/HudRumble.cs` |
| Pause menu | Pause and tools | `unity/Assets/Scripts/Game/Screens/PauseMenu.cs` |
| END RAMPAGE | Pause and tools | `unity/Assets/Scripts/Game/Screens/PauseMenu.cs` |
| Photo mode | Pause and tools | `unity/Assets/Scripts/Game/PhotoMode.cs` |
| Bug and feedback report | Pause and tools | `unity/Assets/Scripts/Game/Screens/FeedbackPanel.cs` |
| End beat | Results and banking | `unity/Assets/Scripts/Game/Screens/EndBeat.cs` |
| Results screen | Results and banking | `unity/Assets/Scripts/Game/Screens/ResultsScreen.cs` |
| Banking a rampage | Results and banking | `unity/Assets/Scripts/GameLogic/SaveFile.cs` |
| Tree map and buying | Evolution tree | `unity/Assets/Scripts/Game/Screens/TreeScreen.cs` |
| Node panel | Evolution tree | `unity/Assets/Scripts/GameLogic/TreeText.cs` |
| Evolution reveal | Evolution tree | `unity/Assets/Scripts/Game/Screens/TreeReveal.cs` |
| Endless mode | Evolution tree | `unity/Assets/Scripts/Sim/Game/Endless.cs` |
| Demo end | Evolution tree | `unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs` |
| Settings screen | Settings and accessibility | `unity/Assets/Scripts/Game/Screens/SettingsScreen.cs` |
| Display | Settings and accessibility | `unity/Assets/Scripts/GameLogic/OptionsRows.cs` |
| Graphics presets | Settings and accessibility | `unity/Assets/Scripts/Game/GraphicsView.cs` |
| Fixed time of day and weather | Settings and accessibility | `unity/Assets/Scripts/GameLogic/OptionsRows.cs` |
| Controls rebinding | Settings and accessibility | `unity/Assets/Scripts/Game/Screens/OptionsControls.cs` |
| Accessibility | Settings and accessibility | `unity/Assets/Scripts/Game/Screens/OptionsAccess.cs` |
| Language | Settings and accessibility | `unity/Assets/Scripts/GameLogic/SettingsLanguage.cs` |
| Sound host and buses | Audio | `unity/Assets/Scripts/Game/Audio/AudioHost.cs` |
| Rampage sound | Audio | `unity/Assets/Scripts/Game/Audio/RampageAudio.cs` |
| Sound table | Audio | `unity/Assets/Scripts/Game/Sfx.cs` |
| Loading screen | Loading | `unity/Assets/Scripts/Game/Screens/Loading.cs` |
| First-load note | Loading | `unity/Assets/Scripts/GameLogic/FirstLoad.cs` |
| Flow smoke and stills | Developer and capture runs | `unity/Assets/Scripts/Game/FlowStills.cs` |
| Rampage flags | Developer and capture runs | `unity/Assets/Scripts/Rampage/RampageGame.cs` |
| UI gallery | Developer and capture runs | `unity/Assets/Scripts/Game/Ui/UiGallery.cs` |

## Title and save slots

### Title screen
The first screen: the logo over a burning city, CONTINUE and NEW KAIJU, the settings gear and "Run for your life!?".
Continue and New Kaiju open the save slots (tuning `save.slots`, 3) in the same column. The burning city's fires, panes, lamps and smoke come from Godot's seeded streams. The title plays its own sound bed (`Sfx.TitleBed`).
Implemented in `unity/Assets/Scripts/Game/Screens/TitleScreen.cs::TitleScreen` (+ `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTitle`, `unity/Assets/Scripts/GameLogic/TitleCity.cs::Kaiju.Game.TitleCity`, `unity/Assets/Scripts/Game/Ui/TitleCityView.cs::TitleCityView`); Godot `scenes/title_screen.gd`, `scenes/main.gd::_show_title`.

### Continue a slot
Loads the slot and goes to the globe (OP-082). A slot's plate shows its kaiju and progress; an unreadable slot is refused on the title ([user-model.md](user-model.md)).
Implemented in `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ContinueSlot` (+ `GameFlow.Continue`, `unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.PlateText`); Godot `scenes/main.gd::_continue_slot`.

### New Kaiju on a slot
Opens Kaiju Creation for the slot (OP-083). A taken slot asks YES, START OVER first. Nothing is saved until the kaiju is made; the titans the slot already unlocked carry over (D-466), except a demo save's in a full build (D-486).
Implemented in `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.NewGame` (+ `unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.NeedsConfirm`, `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.CarryUnlocks`); Godot `scenes/main.gd::_new_game`.

### Delete a slot
DELETE, then YES, DELETE removes the slot's file and the list redraws (OP-084).
Implemented in `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.DeleteSlot` (+ `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.DeleteSave`); Godot `scenes/main.gd::_delete_slot`.

### Title settings and quit
The gear opens the settings over the title; "Run for your life!?" quits the game.
Implemented in `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OpenTitleSettings` (+ `GameFlow.WantsToQuit`, `unity/Assets/Scripts/Game/Screens/TitleScreen.cs::TitleScreen`).

## Kaiju Creation

### Genome rack
The lab's rack shows the titans the player can pick. Tuning `creation.titans` lists the croc (reptilian, unlocked from the start), the Komodo dragon (unlocks at 1 conquest) and the serpent (2 conquests). A titan shows only when it is unlocked and playable: it needs a species the build allows (`Demo.Allows`; the demo allows `reptilian` only) that exists in `data/species.json`. The Komodo and serpent rows have no species, so they never show; see Gotcha 4.
Implemented in `unity/Assets/Scripts/GameLogic/CreationRack.cs::Kaiju.Game.CreationRack.Shown` (+ `unity/Assets/Scripts/Game/Screens/CreationScreen.cs::CreationScreen`); Godot `scenes/creation_rack.gd`.

### INJECT SPECIAL K
Picking a genome and pressing INJECT SPECIAL K plays the injection, takeover and dive to black by themselves, then makes the save and goes to the globe (OP-085). The save is marked `demo` when the build is the demo, so it never continues in a full build (D-145).
Implemented in `unity/Assets/Scripts/Game/Screens/CreationScreen.cs::CreationScreen` (+ `unity/Assets/Scripts/GameLogic/CreationSteps.cs`, `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnSpeciesChosen`, `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.NewSave`); Godot `scenes/kaiju_creation.gd`, `scenes/main.gd::_on_species_chosen`.

### Lab card after a death
After a rampage that ended in a death (tuning `death.reasons`: defeated, time, ended), the next launch first shows a card naming the specimen lost and the one released, for 2 s with no input (OP-088, D-260). Each death moves the specimen number up by one, Endless runs included.
Implemented in `unity/Assets/Scripts/Game/Screens/CreationLabCard.cs::LabCard` (+ `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.NoteEnd`, `SaveFile.TakeLabCard`, `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.StartRampage`); Godot `scenes/specimen_card.gd`.

## Globe campaign

### Globe and continent states
A hologram globe shows the seven continents of `data/continents.json` as locked, available or conquered, with the Threat Level plate in the corner. Ostia Minor is available alone until it falls; then the two lowest unconquered continents in the fixed order (`Campaign.OFFERED`, D-420); the capital Aurelia once every other continent has fallen (D-422).
Implemented in `unity/Assets/Scripts/Game/Screens/Globe.cs::Globe` (+ `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.States`, `unity/Assets/Scripts/Game/Ui/GlobeHologram.cs::GlobeHologram`); Godot `scenes/globe_view.gd`, `sim/campaign.gd::states`.

### Mission panel and LAUNCH
Picking a continent shows its mission panel down the right margin; LAUNCH starts its mission.
Implemented in `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.PanelLines` (+ `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowGlobe`); Godot `scenes/mission_panel.gd`.

### Real-city missions
LAUNCH on Ostia Minor, Carthago or Thule (data `real_city`, D-454) plays a rampage in that continent's own city at its growth stage: Ostia Minor young, Carthago and Thule adolescent (OP-086). After the results, BACK leads to the WIN or LOSE screen of the stand-in mission (OP-091).
Implemented in `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.RealCity` (+ `Campaign.CityStats`, `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.AfterRun`, `unity/Assets/Scripts/GameLogic/RunStart.cs::Kaiju.Game.RunStart.Prepare`); Godot `scenes/globe_missions.gd`.

### Stand-in missions
Every other continent's LAUNCH opens a plain screen with WIN and LOSE under its name (OP-087). The win rule is the player's press; no rule decides it (see Gotcha 3). LOSE ends it lost and changes nothing.
Implemented in `unity/Assets/Scripts/Game/Screens/GlobeMissionResult.cs::MissionResult` (+ `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.Win`, `GlobeMissions.Lose`); Godot `scenes/stub_mission.gd`.

### Continent bonuses
WIN shows the continent's three bonuses and the player keeps one (D-421), stored under the continent's id; the capital offers none and is won at once. Only Ostia Minor's bonus values are set; the others' are placeholders in the data.
Implemented in `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.Conquer` (+ `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.BonusText`, `data/continents.json`).

### Threat Level
One campaign-wide Threat Level: each conquest adds its continent's share, capped at 99 (`Campaign.THREAT_CAP`), and the conquest that opens the capital sets 100 (`THREAT_FULL`, D-422). The in-mission noise D-422 also describes is not built; `Campaign`'s header says it "lands here later".
Implemented in `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.Conquer` (+ `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.ThreatText`); Godot `sim/campaign.gd::conquer`.

### Titan unlocks
Each conquest count named in `creation.titans.unlock_conquests` adds that titan to the save's `titans_unlocked` list.
Implemented in `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign._UnlockTitans`; Godot `sim/campaign.gd::_unlock_titans`.

## Kaiju powers and controls

Default binds (`unity/Assets/Scripts/GameLogic/KeyBinds.cs::Kaiju.Game.KeyBinds`): move WASD or arrows; signature Space / pad A; breath Q / X; Leap Shift / B; ultimate E / Y; pause Esc or P / Start. The croc is the only playable species (`data/species.json`, `reptilian`).

### Walking through the city
The body is a solid chain of discs that breaks every standing chunk it overlaps as it walks or turns; a building that dwarfs the kaiju is chewed at `bite_dps` instead of broken outright.
Implemented in `unity/Assets/Scripts/Sim/Game/BodyContact.cs::Kaiju.Sim.BodyContact` (+ `unity/Assets/Scripts/Rampage/RampageInput.cs::RampageGame`, `unity/Assets/Scripts/GameLogic/BodyBite.cs::Kaiju.Game.BodyBite` for the torn-off pieces).

### Stomp
Automatic: a blow every `stomp_interval` lands under the foot that comes down. A walking stomp falls on the footfall; a standing one lifts and plants a foot (D-166, D-302).
Implemented in `unity/Assets/Scripts/Sim/Game/RampageStomp.cs::Kaiju.Sim.RampageStomp.Step` (+ `unity/Assets/Scripts/Sim/Game/Strikes.cs::Kaiju.Sim.Strikes.Stomp`).

### Tail sweep
Automatic: every `sweep_interval` the tail swings out to one side, alternating, hitting what stands beside and behind (D-459, which replaced the claw).
Implemented in `unity/Assets/Scripts/Sim/Game/TailSweep.cs::Kaiju.Sim.TailSweep.Step`.

### Tail Lash (signature)
The signature button lashes the tail, on its own cooldown (`powers.lash_cooldown`).
Implemented in `unity/Assets/Scripts/Sim/Game/SignatureStrike.cs::Kaiju.Sim.SignatureStrike.StepButtons` (+ `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers.Lash`).

### Breath
The croc's breath button (D-401) burns a cone ahead. Damage lands a beat after the press, at the strike, from where the kaiju faces then (D-166, D-175); the delay grows with the size tier (tuning `strike`).
Implemented in `unity/Assets/Scripts/Sim/Game/Strikes.cs::Kaiju.Sim.Strikes.Breath` (+ `unity/Assets/Scripts/Sim/Game/BreathCone.cs::Kaiju.Sim.BreathCone.Breathe`, `unity/Assets/Scripts/Rampage/BreathView.cs::BreathView`).

### Thunder Beam (ultimate)
The ultimate button fires the Thunder Beam once the kaiju has `beam_dps` above zero, which only the tree node "ULTIMATE: Thunder Beam" grants. The walk slows from the press; the stream starts at the strike.
Implemented in `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::Kaiju.Sim.SpeciesPowers.Ultimate` (+ `SpeciesPowers.HasUltimate`, `unity/Assets/Scripts/Sim/Game/Strikes.cs::Kaiju.Sim.Strikes.Beam`, `unity/Assets/Scripts/Rampage/ThunderView.cs::ThunderView`).

### Leap
The dash button is the croc's leap (D-259, D-262): a crouch, a high arc to the standing building ahead in reach, and a landing blow with a shockwave.
Implemented in `unity/Assets/Scripts/Sim/Game/Dash.cs::Kaiju.Sim.Dash.Step` (+ `unity/Assets/Scripts/Rampage/LeapView.cs::LeapView`, `unity/Assets/Scripts/Rampage/SlamView.cs::SlamView`).

### Momentum
Walking on open ground builds a run (D-337); at speed the kaiju crashes through smaller buildings and slams into bigger ones. The Momentum node builds it faster.
Implemented in `unity/Assets/Scripts/Sim/Game/Momentum.cs::Kaiju.Sim.Momentum.Build` (+ `Momentum.Crashes`).

### Growth and evolution
Every upgrade level grows the body a little and every evolution a lot. There are three growth stages: baby, adolescent (EVOLVE: Behemoth) and adult (EVOLVE: Colossus). The city grows with each evolution: a larger playable area and harder defences (D-039).
Implemented in `unity/Assets/Scripts/Sim/Game/Growth.cs::Kaiju.Sim.Growth.BodyScale` (+ `Growth.StageStats`, `unity/Assets/Scripts/Sim/Game/CityGrowth.cs::Kaiju.Sim.CityGrowth`, `unity/Assets/Scripts/Rampage/CrocStages.cs`).

### Rise from the bay
Each run opens with the kaiju submerged in the sea bay; it rises and wades ashore while a low shot from the water pulls out to the gameplay camera (D-083). No input moves it until it lands; any press skips the intro shot.
Implemented in `unity/Assets/Scripts/Sim/Game/Emergence.cs::Kaiju.Sim.Emergence` (+ `unity/Assets/Scripts/Rampage/RunIntro.cs::RunIntro`, `unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame`); Godot `sim/emergence.gd`, `scenes/run_intro.gd`.

### Death
A death (killed, time's up, or END RAMPAGE) does not end the run at once: the kaiju staggers, turns to stone and shatters while the world keeps going, and only then does the run end. Time's up first plays the final airstrike.
Implemented in `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload` (+ `unity/Assets/Scripts/Rampage/DeathView.cs::DeathView`, `unity/Assets/Scripts/Rampage/RampageDeath.cs::RampageGame`); Godot `sim/death_overload.gd`, `scenes/death_view.gd`.

### Follow camera
A third-person camera follows from behind, damped across the view; a sphere round the camera cuts away the standing buildings it runs into (D-283, D-326), and hits shake the camera by rotation only.
Implemented in `unity/Assets/Scripts/Rampage/FollowCam.cs::FollowCam` (+ `unity/Assets/Scripts/Rampage/CameraBubble.cs::CameraBubble`, `unity/Assets/Scripts/Rampage/CameraShake.cs::CameraShake`); Godot `scenes/camera_follow.gd`, `scenes/camera_shake.gd`.

## City and destruction

### Seeded city
Each run builds its city from the slot's seed and run number, so a save replays the same sequence (D-263). A real-city mission plays the continent's own city (D-435).
Implemented in `unity/Assets/Scripts/Sim/Game/CityGen.cs::Kaiju.Sim.CityGen.Generate` (+ `unity/Assets/Scripts/Sim/Game/Seeds.cs::Kaiju.Sim.Seeds`, `unity/Assets/Scripts/GameLogic/RunStart.cs::Kaiju.Game.RunStart.Prepare`).

### Breakable voxel buildings
Buildings are voxel chunks that break where they are hit; the native core carves and meshes them (OP-002, OP-011). Broken chunks pay biomass.
Implemented in `unity/Assets/Scripts/Sim/Game/Carving.cs::Kaiju.Sim.Carving` (+ `unity/Assets/Scripts/Sim/Game/Structure.cs::Kaiju.Sim.Structure`, `unity/Assets/Scripts/Rampage/CityDraw.cs::CityDraw`, `unity/native/kaiju_core.cpp`).

### Collapse and topple
A building that loses support drops parts straight down or topples a tower over an edge, smashing the floors, street, buildings and tanks it lands on.
Implemented in `unity/Assets/Scripts/Sim/Game/Collapse.cs::Kaiju.Sim.Collapse.Step` (+ `unity/Assets/Scripts/Rampage/RubbleView.cs::RubbleView`).

### Landmarks
Landmarks stand and break in their own baked shape and pay `rubble_bonus` times the usual biomass. One counts as felled once it loses `results.landmark_felled_share` of its chunks; a fall slows the world briefly (D-259, slow motion only for a landmark).
Implemented in `unity/Assets/Scripts/Sim/Game/Landmarks.cs::Kaiju.Sim.Landmarks` (+ `unity/Assets/Scripts/Sim/Game/RunTally.cs::Kaiju.Sim.RunTally.LandmarksFelled`, `unity/Assets/Scripts/GameLogic/LandmarkSlowmo.cs::Kaiju.Game.LandmarkSlowmo`).

### Explosive barrels
Any damage to a hazard site arms it; after a short fuse it explodes and can set off others.
Implemented in `unity/Assets/Scripts/Sim/Game/Explosives.cs::Kaiju.Sim.Explosives.Damaged` (+ `Explosives._Blow`); Godot `sim/explosives.gd`.

### Fire spread
Once City Ablaze is owned, burning buildings heat their neighbours (by the gap, the wind of Fire Front, and the style's flammability) until they glow, burn, burn out and crumble (D-126).
Implemented in `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread.Step`; Godot `sim/fire_spread.gd`.

### Water
The bay and the river are grids of water columns that splash and ripple when disturbed.
Implemented in `unity/Assets/Scripts/Sim/Game/WaterSim.cs::Kaiju.Sim.WaterSim.Step` (+ `unity/Assets/Scripts/Rampage/WaterView.cs::WaterView`, OP-025).

### Elevated railway
A two-track viaduct with one station; trains run, dwell at the station, stop, and derail when hit or when the track breaks. Survivors crawl out of a wreck and flee.
Implemented in `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail` (+ `unity/Assets/Scripts/Rampage/RailView.cs::RailView`, `unity/Assets/Scripts/Rampage/WreckSurvivors.cs::WreckSurvivors`); Godot `sim/rail.gd`.

### VIP escape helicopter
Once a run, at a seeded moment, the city's leader lifts off a roof and flies a lap away from the kaiju (D-149); the player can bring it down (a hit or a toppling building) or let it escape.
Implemented in `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli` (+ `unity/Assets/Scripts/Rampage/VipView.cs::VipView`); Godot `sim/vip_heli.gd`.

### Street life
Civilians walk the pavements and the beach and run from the kaiju; cars drive the street plan.
Implemented in `unity/Assets/Scripts/Rampage/StreetPeople.cs::StreetPeople` (+ `unity/Assets/Scripts/Rampage/Traffic.cs::Traffic`, `unity/Assets/Scripts/Rampage/TrafficView.cs::TrafficView`). Presentation only; the results count civilians killed and fled from it (`RampageGame.ResultNow`).

### Stadium match
One sport per run is played on the stadium's pitch by two kits of players (D-078).
Implemented in `unity/Assets/Scripts/Rampage/StadiumMatch.cs::StadiumMatch` (+ `unity/Assets/Scripts/Rampage/StadiumView.cs::StadiumView`).

### Boats and wildlife
Boats moor along the piers and sit in the bay (D-404); gulls and pigeons burst away from a roar or a falling tower.
Implemented in `unity/Assets/Scripts/Rampage/Boats.cs::Boats` (+ `unity/Assets/Scripts/Rampage/BoatView.cs::BoatView`, `unity/Assets/Scripts/Rampage/Wildlife.cs::Wildlife`).

### Time of day and weather
Each run picks a time of day (D-145) and a weather (D-155) from seeded streams, never the last run's pick, unless the settings fix one. The demo plays dusk only (D-359).
Implemented in `unity/Assets/Scripts/Sim/Game/TimeOfDay.cs::Kaiju.Sim.TimeOfDay.Pick` (+ `unity/Assets/Scripts/Sim/Game/Weather.cs::Kaiju.Sim.Weather.Pick`, `unity/Assets/Scripts/Rampage/WeatherView.cs::WeatherView`).

### Far city
A skyline across the bay, with a far rampage in it when tuning `skyline_rampage.on` says so, and its lit windows reflected on the water.
Implemented in `unity/Assets/Scripts/Rampage/RampageFarCity.cs::RampageGame` (+ `unity/Assets/Scripts/Rampage/SkylineRampage.cs`).

## The army

The army strengthens with the size tier through the city stages (`CityGrowth`) and the city's threat level (`Army.ThreatScale`).

### Tanks
Tanks arrive faster the more of the city falls, drive in by road in columns, take firing posts with a clear line of fire and shell the kaiju (D-066).
Implemented in `unity/Assets/Scripts/Sim/Game/Army.cs::Kaiju.Sim.Army.Step` (+ `unity/Assets/Scripts/Sim/Game/Convoy.cs::Kaiju.Sim.Convoy`, `unity/Assets/Scripts/Rampage/ArmyView.cs::ArmyView`).

### Military helicopters
Once the kaiju has done enough damage, helicopters arrive and fire from stand-off positions, with the odd strafing pass (D-037, D-183).
Implemented in `unity/Assets/Scripts/Sim/Game/AirWing.cs::Kaiju.Sim.AirWing.Step`.

### Police roadblocks
Every so often two cruisers park across a crossing ahead of the kaiju and officers fire their pistols at it.
Implemented in `unity/Assets/Scripts/Rampage/Police.cs::Police` (+ `unity/Assets/Scripts/Rampage/PoliceView.cs::PoliceView`); Godot `scenes/police.gd`.

### Taskforce agents
Jetpack squads arrive from the map edge, perch on roofs and fire railguns (D-137 to D-145): about 12 alive at most, none in the baby's city (`taskforce.max_by_tier`). The kaiju can swat them.
Implemented in `unity/Assets/Scripts/Sim/Game/Taskforce.cs::Kaiju.Sim.Taskforce.Step` (+ `Taskforce.Swat`). Drawn as placeholder boxes (D-143, `unity/Assets/Scripts/Rampage/ArmyView.cs::ArmyView`).

### Frost and gas
Agents throw frost grenades that slow the legs; in the adult city some throw gas that locks the signature, the ultimate and a running Thunder Beam while the kaiju stands in it (D-145, D-152).
Implemented in `unity/Assets/Scripts/Sim/Game/TaskforceFrost.cs::Kaiju.Sim.TaskforceFrost` (+ `unity/Assets/Scripts/Sim/Game/TaskforceGas.cs::Kaiju.Sim.TaskforceGas`).

### Mechs
In the adult city only, knee-high mechs walk the roads to a standoff and fire laser-bomb volleys marked by target rings.
Implemented in `unity/Assets/Scripts/Sim/Game/TaskforceMechs.cs::Kaiju.Sim.TaskforceMechs`.

### Gunships
In the adult city only, up to two Taskforce gunships fly as the helicopters do and fire a laser cannon.
Implemented in `unity/Assets/Scripts/Sim/Game/TaskforceGunships.cs::Kaiju.Sim.TaskforceGunships`.

### Final airstrike
When the clock runs out, jets fly one low run across the kaiju (headline AIRSTRIKE, D-263), then the death plays.
Implemented in `unity/Assets/Scripts/Sim/Game/FinalStrike.cs::Kaiju.Sim.FinalStrike` (+ `unity/Assets/Scripts/Rampage/AirstrikeView.cs::AirstrikeView`).

## HUD

### Clock and biomass
The run clock on top (seconds left; in Endless, the minutes and seconds survived) and the biomass earned bottom right.
Implemented in `unity/Assets/Scripts/Game/Hud/Hud.cs::Hud` (+ `unity/Assets/Scripts/GameLogic/HudText.cs::Kaiju.Game.HudText`); Godot `scenes/rampage_hud.gd`.

### Threat bar
The city's threat level (1 to 5, fixed for the run, D-437) as five segments under the clock, red from level four.
Implemented in `unity/Assets/Scripts/Game/Hud/HudThreat.cs::HudThreat` (+ `unity/Assets/Scripts/Sim/Game/RunNews.cs::Kaiju.Sim.RunNews`).

### Power rings
Breath, Leap and ultimate icons in charge rings that fill and pop when ready.
Implemented in `unity/Assets/Scripts/Game/Hud/HudRing.cs::HudRing`.

### Health vignette
Red closes in from the edge as health falls, with a flash on each hit and a heartbeat when low.
Implemented in `unity/Assets/Scripts/Game/Hud/HudVignette.cs::HudVignette`.

### News strip
Big moments slide up as headlines and crawl across the bottom, one at a time.
Implemented in `unity/Assets/Scripts/Game/Hud/HudNews.cs::HudNews` (+ `unity/Assets/Scripts/Sim/Game/RunNews.cs::Kaiju.Sim.RunNews.Step`).

### Controls card
A short controls card, keyboard and pad, at the start of the first rampage.
Implemented in `unity/Assets/Scripts/Game/Hud/HudControlsCard.cs::HudControlsCard`.

### Breath aim
While the breath is ready, a faint wedge on the street shows the exact cone the sim will burn.
Implemented in `unity/Assets/Scripts/Game/Hud/HudAim.cs::HudAim` (+ `unity/Assets/Scripts/Sim/Game/BreathCone.cs::Kaiju.Sim.BreathCone`).

### Pad rumble
Footfalls, landed stomps, toppled buildings and the burning breath and beam rumble the pad; Settings > ACCESSIBILITY turns it off.
Implemented in `unity/Assets/Scripts/Game/Hud/HudRumble.cs::HudRumble`.

## Pause and tools

### Pause menu
Pause (Esc, Start) stops the sim and shows RESUME, SETTINGS, PHOTO MODE, the bug and feedback report and END RAMPAGE.
Implemented in `unity/Assets/Scripts/Game/Screens/PauseMenu.cs::PauseMenu.Show` (+ `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnPause`, `GameFlow.Resume`); Godot `scenes/pause_menu.gd`.

### END RAMPAGE
END RAMPAGE asks "ARE YOU SURE?" with KEEP PLAYING and YES, END IT (D-155). YES ends the sim with reason `ended` (OP-089), which plays the death first. The card always says "you keep your biomass", which is false in Endless (F-020).
Implemented in `unity/Assets/Scripts/Game/Screens/PauseMenu.cs::PauseMenu.Confirm` (+ `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnPause`, tuning `pause`); Godot `scenes/end_confirm.gd`.

### Photo mode
From the pause menu: the world holds still with the HUD hidden and the camera moves freely (D-259).
Implemented in `unity/Assets/Scripts/Game/PhotoMode.cs::PhotoMode` (+ `unity/Assets/Scripts/GameLogic/PhotoRules.cs::Kaiju.Game.PhotoRules`); Godot `scenes/photo_mode.gd`.

### Bug and feedback report
A text box with SEND writes a report folder on the player's machine and names where it went, with OPEN FOLDER (D-145). Nothing is sent over the network ([external-integrations.md](../architecture/external-integrations.md)).
Implemented in `unity/Assets/Scripts/Game/Screens/FeedbackPanel.cs::FeedbackPanel` (+ `unity/Assets/Scripts/GameLogic/FeedbackReport.cs::Kaiju.Game.FeedbackReport.Write`); Godot `scenes/feedback_panel.gd`.

## Results and banking

### End beat
When the run is over, the reason slams onto the screen while the city keeps falling at normal speed: BROUGHT DOWN (defeated), AIRSTRIKE (time), THE CITY HAS FALLEN (city fallen) or RAMPAGE ENDED (ended) (OP-090).
Implemented in `unity/Assets/Scripts/Game/Screens/EndBeat.cs::EndBeat` (+ `unity/Assets/Scripts/Game/Screens/EndBeatRun.cs::EndBeatRun`, `unity/Assets/Scripts/GameLogic/ResultsRows.cs::Kaiju.Game.ResultsRows.Headline`).

### Results screen
The rampage report over the wrecked city: the headline, a verdict against the best before it, rows that count up in turn with NEW RECORD stamps, and the news crawl. The way on reads BACK after a real city or in Endless, and EVOLVE for a rampage with no continent, which the player's flow never starts (`RunStart.Prepare`: a plain rampage is Endless only).
Implemented in `unity/Assets/Scripts/Game/Screens/ResultsScreen.cs::ResultsScreen` (+ `unity/Assets/Scripts/Game/Screens/ResultsCount.cs::ResultsCount`, `unity/Assets/Scripts/GameLogic/ResultsRows.cs::Kaiju.Game.ResultsRows`, `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnFinished`); Godot `scenes/results_screen.gd`.

### Banking a rampage
On every ending (death, city fallen, END RAMPAGE or closing the game mid-run, D-486) a normal-mode run adds its biomass, one run, its city seconds and the demo totals, and merges the best record (D-259, "Keep it all" on defeat). An Endless run banks nothing but the lab card and specimen.
Implemented in `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Bank`; Godot `scenes/main.gd::_on_rampage_finished`.

## Evolution tree

### Tree map and buying
Between rampages the evolution tree is a map that zooms and pans, with the banked biomass shown. A node is bought one level at a time when its ring is open, its requirements are owned, it is not maxed and the biomass covers its cost (OP-092). `data/upgrades.json` holds 58 nodes: 43 stat, 13 verb and 2 stage nodes (EVOLVE: Behemoth, EVOLVE: Colossus); 37 are reptilian and 21 shared. RAMPAGE goes back to the globe (D-463).
Implemented in `unity/Assets/Scripts/Game/Screens/TreeScreen.cs::TreeScreen` (+ `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::Kaiju.Sim.UpgradeTree.Buy`, `UpgradeTree.CanBuy`, `unity/Assets/Scripts/GameLogic/TreeText.cs::Kaiju.Game.TreeText.Bank`); Godot `scenes/upgrade_screen.gd`, `scenes/main.gd::_on_bought`.

### Node panel
The side panel shows the selected node's words: what it does, each stat now and after the next level, its level and cost.
Implemented in `unity/Assets/Scripts/GameLogic/TreeText.cs::Kaiju.Game.TreeText.NodeText` (+ `TreeText.StatRows`).

### Evolution reveal
Buying an evolution shows "EVOLVING...", then the new stage's name and how tall the body now stands. The 3D body, its roar and the flash are not ported yet (D-476).
Implemented in `unity/Assets/Scripts/Game/Screens/TreeReveal.cs::TreeReveal`; Godot `scenes/evolution_reveal.gd`, `scenes/main.gd::_reveal`.

### Endless mode
Unlocked when the demo is done (`demo_done`), from the tree's ENDLESS button (OP-093) or the demo end's TRY ENDLESS MODE (OP-094). The city regrows slowly and the military escalates without end; no clock or city fall ends the run, only defeat or END RAMPAGE (D-156). It uses its own tuning rows, never read by normal mode, and banks nothing.
Implemented in `unity/Assets/Scripts/Sim/Game/Endless.cs::Kaiju.Sim.Endless` (+ `Endless.OverReason`, `Endless.Regrow`, `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTree`); Godot `sim/endless.gd`.

### Demo end
A buy that leaves every tree node owned (Colossus included) shows the thanks card: the demo lines, the rampage totals, and LEAVE FEEDBACK (opens the itch page in the browser), TRY ENDLESS MODE and KEEP PLAYING (OP-094). `docs/DESIGN.md` names a different trigger (F-019).
Implemented in `unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs::DemoEndScreen` (+ `unity/Assets/Scripts/GameLogic/TreeText.cs::Kaiju.Game.TreeText.DemoOver`, `unity/Assets/Scripts/GameLogic/DemoCard.cs::Kaiju.Game.DemoCard`); Godot `scenes/demo_end.gd`, `scenes/main.gd::_show_demo_end`.

## Settings and accessibility

Every change goes through `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::Kaiju.Game.PlayerSettings`, which saves, and `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply`, which applies it ([data-model.md](../architecture/data-model.md)).

### Settings screen
Volume, sound effects and camera motion sliders, with the CONTROLS and ACCESSIBILITY pages and a graphics preview beside the card.
Implemented in `unity/Assets/Scripts/Game/Screens/SettingsScreen.cs::SettingsScreen` (+ `unity/Assets/Scripts/Game/Screens/OptionsPage.cs`); Godot `scenes/settings_menu.gd`.

### Display
Fullscreen, UI scale and the frame cap.
Implemented in `unity/Assets/Scripts/GameLogic/OptionsRows.cs::Kaiju.Game.OptionsRows.Fullscreen` (+ `OptionsRows.UiScale`, `OptionsRows.Fps`).

### Graphics presets
Five levels, potato, low, medium, high and max (tuning `display.graphics`), set render scale, anti-aliasing, shadows, SSAO and SSGI on HDRP (D-478). Godot's far blur is not ported (D-360).
Implemented in `unity/Assets/Scripts/Game/GraphicsView.cs::GraphicsView` (+ `unity/Assets/Scripts/GameLogic/GraphicsPreset.cs::Kaiju.Game.GraphicsPreset`).

### Fixed time of day and weather
Random by default; a fixed time or weather can be chosen. The time-of-day row shows only when there is more than one time to play (`TimeOfDay.HasChoice`, D-359).
Implemented in `unity/Assets/Scripts/GameLogic/OptionsRows.cs::Kaiju.Game.OptionsRows.TimeOfDay` (+ `OptionsRows.Weather`, `unity/Assets/Scripts/Sim/Game/TimeOfDay.cs::Kaiju.Sim.TimeOfDay.HasChoice`).

### Controls rebinding
Each action's keyboard-and-mouse and pad binding is a button: press it, then the new input; Esc keeps the old one. RESET restores the defaults.
Implemented in `unity/Assets/Scripts/Game/Screens/OptionsControls.cs::OptionsControls` (+ `unity/Assets/Scripts/GameLogic/KeyBinds.cs::Kaiju.Game.KeyBinds.Bind`, `KeyBinds.Reset`); Godot `scenes/controls_menu.gd`.

### Accessibility
Held moves on hold or toggle, reduce flashing, pad rumble, gore (on by default) and the language (D-259, D-392).
Implemented in `unity/Assets/Scripts/Game/Screens/OptionsAccess.cs::OptionsAccess`; Godot `scenes/access_menu.gd`.

### Language
English, Spanish, French, Italian, German, Russian and Simplified Chinese; a change re-labels the open pages at once.
Implemented in `unity/Assets/Scripts/GameLogic/SettingsLanguage.cs::Kaiju.Game.SettingsLanguage.Codes` (+ `unity/Assets/Scripts/GameLogic/Tr.cs`, `data/i18n/strings.csv`).

## Audio

### Sound host and buses
One object outlives every scene: a pool of voices, the menu's voices, the loops and the buses, with ducking.
Implemented in `unity/Assets/Scripts/Game/Audio/AudioHost.cs::AudioHost` (+ `unity/Assets/Scripts/GameLogic/AudioMix.cs::Kaiju.Game.AudioMix`); Godot `scenes/sfx.gd`, `autoload/audio_buses.gd`.

### Rampage sound
The rampage's sound: the beam, crowd, city, roar and power cues, and every play call of the rampage's views.
Implemented in `unity/Assets/Scripts/Game/Audio/RampageAudio.cs::RampageAudio`.

### Sound table
Sounds by id, with their files, levels, gaps and buses from tuning; every sound played is counted, so a run can prove which it made (`-audio-log`, OP-039).
Implemented in `unity/Assets/Scripts/Game/Sfx.cs::Sfx` (+ `unity/Assets/Scripts/GameLogic/AudioTable.cs`).

## Loading

### Loading screen
While a rampage builds its city: a broadcast backdrop, a random still of a dusk rampage (never the same twice running), the INCOMING header and a meter.
Implemented in `unity/Assets/Scripts/Game/Screens/Loading.cs::Loading` (+ `unity/Assets/Scripts/GameLogic/LoadingCard.cs::Kaiju.Game.LoadingCard.Pick`); Godot `scenes/loading_overlay.gd`.

### First-load note
"First load takes longer" shows on the loading screen until a load finishes once on that PC (OP-096, D-415). The mark is keyed on `Application.version`, which every build leaves at `bundleVersion` 1.0, so a later build does not bring the note back (F-028).
Implemented in `unity/Assets/Scripts/GameLogic/FirstLoad.cs::Kaiju.Game.FirstLoad.Pending` (+ `FirstLoad.Done`).

## Developer and capture runs

These are launch flags, not player features; each is an operation in [api-reference.md](../architecture/api-reference.md#command-line-flags-op-032-to-op-063).

### Flow smoke and stills
`-flow-smoke` walks every screen on a throwaway folder (OP-032); `-flow-still <dir>` saves a 1080p PNG of each flow screen (OP-034).
Implemented in `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow` (+ `unity/Assets/Scripts/Game/FlowStills.cs::FlowStills`).

### Rampage flags
The `-rampage-*` flags (OP-040 to OP-059) run a standalone rampage for captures and checks, without the title or a save.
Implemented in `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame` (+ `unity/Assets/Scripts/Rampage/HeliDeathsCapture.cs::HeliDeathsCapture`).

### UI gallery
`-ui-gallery` shows the UI kit's parts on one screen (OP-035).
Implemented in `unity/Assets/Scripts/Game/Ui/UiGallery.cs`.

## State machines

The writer search covered Unity under `unity/Assets/Scripts` and the Godot mirrors; the method in each row is the only writer of that transition. A save slot's lifecycle is in [user-model.md](user-model.md#lifecycle-state-machine).

### Game flow screen
State field(s): `GameFlow.Now`; states: Title, Creation, Globe, Rampage, Results, Tree, DemoEnd. None is terminal; quitting closes the process.

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| (start) | Title | Process start, or the flow scene waking | none | the engine | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Reset`, `GameFlow.Awake` |
| Title | Creation | NEW KAIJU on a slot | OP-083 | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.NewGame`; Godot `scenes/main.gd::_new_game` |
| Title | Globe | CONTINUE GAME on a slot | OP-082 | player, on a readable slot | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ContinueSlot`, `GameFlow.Continue`; Godot `scenes/main.gd::_continue_slot` |
| Creation | Globe | INJECT SPECIAL K | OP-085 | player, with a selectable titan | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnSpeciesChosen`; Godot `scenes/main.gd::_on_species_chosen` |
| Creation | Title | Back out of Creation | none | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Enter` |
| Globe | Rampage | LAUNCH on a real city | OP-086 | player, on an available continent | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.StartRampage`, `GameFlow.Go`; Godot `scenes/main.gd::_start_rampage` |
| Globe | Tree | A stand-in mission ends (WIN or LOSE) | OP-087 | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowGlobe`; Godot `scenes/main.gd::_on_globe_returned` |
| Rampage | Results | The sim's `run_over`, after the end beat | OP-090 (OP-089 leads here) | the sim | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnFinished`; Godot `scenes/main.gd::_on_rampage_finished` |
| Rampage | Title | No rampage was asked for, or Cancel after a load error | none | the flow; player on an error | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.StartScene`, `GameFlow.Update` |
| Results | Tree | EVOLVE or BACK; after a real city, WIN or LOSE first | OP-091 | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.OnFinished` |
| Tree | Globe | RAMPAGE | none | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTree` |
| Tree | Title | Back to the title | none | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTree` |
| Tree | DemoEnd | A buy that leaves every node owned | OP-092 | player, in a demo save | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTree`; Godot `scenes/main.gd::_show_demo_end` |
| Tree | Rampage | ENDLESS | OP-093 | player, with `demo_done` | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.ShowTree`, `GameFlow.StartRampage` |
| DemoEnd | Rampage | TRY ENDLESS MODE | OP-094 | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Enter`, `GameFlow.StartRampage` |
| DemoEnd | Tree | KEEP PLAYING | OP-094 | player | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Enter` |
| Results | Tree | Results entered with no rampage behind it | none | the flow | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Enter` (default case) |

`GameFlow.Mark` is the only setter of `Now` besides `GameFlow.Reset`; `Enter`, `Awake` (gallery) and `OnFinished` call it.

### Rampage run
State field(s): `RampageSim.over`, `RampageSim.endReason`, `Emergence.active`, `DeathOverload.phase`; states: rising, playing, dying (STRIKE, STAGGER, STONE, SHATTER), over (terminal, reason `city_fallen`, `defeated`, `time` or `ended`).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| (load) | rising | The croc's stage is built | OP-026 | the rampage host | `unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.CrocStage` calls `unity/Assets/Scripts/Sim/Game/Emergence.cs::Kaiju.Sim.Emergence.Start`; Godot `sim/emergence.gd::start` |
| rising | playing | The kaiju lands on the beach | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/Emergence.cs::Kaiju.Sim.Emergence._Land`; Godot `sim/emergence.gd::_land` |
| playing | over (`city_fallen`) | Every chunk destroyed, normal mode | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/Endless.cs::Kaiju.Sim.Endless.OverReason`, `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.End` (not a death reason, so at once) |
| playing | dying: STRIKE | The clock runs out, normal mode | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload.Begin`; Godot `sim/death_overload.gd::begin` |
| playing | dying: STAGGER | Health reaches 0, or END RAMPAGE | OP-027, OP-089 | the sim step; player via the pause menu | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload._Stagger` from `Begin`; Godot `sim/death_overload.gd::_stagger` |
| STRIKE | STAGGER | The airstrike's run is done | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload.Step` |
| STAGGER | STONE | `death.stagger_s` passed | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload.Step`; Godot `sim/death_overload.gd::step` |
| STONE | SHATTER | `death.stone_s` more passed | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload._Shatter`; Godot `sim/death_overload.gd::_shatter` |
| SHATTER | over (`defeated`, `time`, `ended`) | The shards have landed | OP-028 | the sim step | `unity/Assets/Scripts/Sim/Game/DeathOverload.cs::Kaiju.Sim.DeathOverload._StepShatter` calls `RampageSim.End(reason, true)`; Godot `sim/death_overload.gd::_step_shatter` |

The clock (`RampageSim.timeLeft`) is set by `RampageSim` alone in play; two developer harnesses also write it (Gotcha 1). In Endless, `Endless.OverReason` returns only `defeated`.

### Continent
State field(s): the save's `conquered` list (with `threat`, `bonuses`, `titans_unlocked`); states, derived by `Campaign.States`: LOCKED, AVAILABLE, CONQUERED (terminal for that save).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| (new save) | LOCKED or AVAILABLE | A kaiju is made; `conquered` starts empty | OP-085 | player | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.NewSave` |
| (old save) | as saved | A save without the campaign keys is loaded | OP-082 | the load | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Campaign` |
| AVAILABLE | CONQUERED | WIN and a bonus kept (the capital needs no bonus) | OP-087, OP-091 | player, on an available continent | `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.Conquer` via `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.Win`; Godot `sim/campaign.gd::conquer` |
| LOCKED | AVAILABLE | Another continent is conquered (derived, no write) | OP-087, OP-091 | none | `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.States` |

`Conquer` also writes `threat`, `bonuses` and, through `_UnlockTitans`, `titans_unlocked`; `CarryUnlocks` copies `titans_unlocked` into a new save.

### Upgrade node
State field(s): the save's `levels` map; states per node: not owned (0), owned at level n, maxed (terminal).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| level n | level n+1 (or maxed) | A node pressed on the tree | OP-092 | player, when `CanBuy` holds | `unity/Assets/Scripts/Game/Screens/TreeScreen.cs::TreeScreen.Press` calls `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::Kaiju.Sim.UpgradeTree.Buy`, then `unity/Assets/Scripts/GameLogic/TreeText.cs::Kaiju.Game.TreeText.Bank`; Godot `scenes/upgrade_screen.gd`, `scenes/main.gd::_on_bought` |
| any | not owned (all nodes) | A new kaiju is made | OP-085 | player | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.NewSave` |
| owned | removed, refunded | A save before v3 holds a cut node | OP-082 | the load (migration) | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.RefundCutNodes` |

The `-flow-smoke` run buys through the same `TreeScreen.Press` (`GameFlow.SmokeBuy`). `UpgradeTree`'s constructor clamps a saved level to the node's maximum in memory.

### Explosive site
State field(s): `Explosives.Site.state`; states: IDLE, ARMED, BLOWN (terminal).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| IDLE | ARMED | Damage to the site, or a lost chunk caught each step | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/Explosives.cs::Kaiju.Sim.Explosives.Damaged` (from `SimDamage`, `StrayShell`, `Explosives.Step`); Godot `sim/explosives.gd::damaged` |
| ARMED | BLOWN | The fuse runs out | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/Explosives.cs::Kaiju.Sim.Explosives._Blow`; Godot `sim/explosives.gd::_blow` |

### Fire
State field(s): `FireSpread.state[i]` per building; states: INTACT, HEATING, GLOWING, BURNING, BURNT (terminal until Endless regrows it).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| INTACT | HEATING | A burning neighbour heats it | OP-027 | the sim step, City Ablaze owned | `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread._HeatNeighbours`; Godot `sim/fire_spread.gd::_heat_neighbours` |
| HEATING | GLOWING | Its heat meter fills | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread._Heating`; Godot `sim/fire_spread.gd::_heating` |
| HEATING | INTACT | It cools off | OP-027 | the sim step | `FireSpread._Heating` calls `FireSpread._Drop`; Godot `sim/fire_spread.gd::_drop` |
| GLOWING | BURNING | It catches | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread._Burn`; Godot `sim/fire_spread.gd::_burn` |
| BURNING | BURNT | Burnt out or crumbled | OP-027 | the sim step | `FireSpread.Step` and `FireSpread._Crumble` call `FireSpread._Drop`; Godot `sim/fire_spread.gd::_crumble` |
| any | INTACT | Endless regrows the building | OP-093, OP-094 | the sim step, Endless only | `unity/Assets/Scripts/Sim/Game/FireSpread.cs::Kaiju.Sim.FireSpread.ResetBuilding` from `unity/Assets/Scripts/Sim/Game/Endless.cs::Kaiju.Sim.Endless.Regrow`; Godot `sim/fire_spread.gd::reset_building` |

### Train
State field(s): `Rail.Train.state`; states: run, dwell, stopped, wreck (terminal).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| dwell | run | The dwell time is up | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail._Drive`; Godot `sim/rail.gd::_drive` |
| run | dwell or stopped | Arrives at the station (once) or at a stop | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail._Arrive`; Godot `sim/rail.gd::_arrive` |
| any but wreck | wreck | Hit, body contact, a broken track, or its way blocked | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/Rail.cs::Kaiju.Sim.Rail.Derail` from `Rail.Hit`, `Rail._BodyContact`, `Rail.BreakTrack`, `Rail._Drive`; Godot `sim/rail.gd::derail` |
| run | wreck | `-rampage-derail <n>` | OP-053 | developer, capture run only | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.DerailFirst` |

### VIP governor
State field(s): `VipHeli.state`; states: waiting, flying, none (terminal), escaped (terminal), killed (terminal).

| From | To | Trigger | Routes | Who may call | Mechanism |
|------|----|---------|--------|--------------|-----------|
| waiting | flying | Its seeded moment comes and a pad is found | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli._LiftOff`; Godot `sim/vip_heli.gd::_lift_off` |
| waiting | none | No roof can serve as a pad | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli._LiftOff` |
| flying | escaped | It finishes its flight | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli._Fly`; Godot `sim/vip_heli.gd::_fly` |
| flying | killed | A hit, or a falling building sweeps it | OP-027 | the sim step | `unity/Assets/Scripts/Sim/Game/VipHeli.cs::Kaiju.Sim.VipHeli.Down` from `VipHeli.Hit`, `VipHeli._SweptByFalls`; Godot `sim/vip_heli.gd::down` |

## Project invariants

| Id | Invariant | Evidence of intent | Operations that must uphold it | Findings |
|----|-----------|--------------------|-------------------------------|----------|
| INV-7 | A tree level is bought only when the node's ring is open, its requirements are owned, it is not maxed and the bank covers its cost | `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::Kaiju.Sim.UpgradeTree.CanBuy`, `UpgradeTree.RingOpen`, `UpgradeTree.IsUnlocked` (their comments); Godot `sim/upgrade_tree.gd::can_buy` | OP-092 | none |
| INV-8 | A normal-mode rampage banks what it earned however it ends | D-259 ("on defeat 'Keep it all'"); `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.End` comment ("earnings are kept"); `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Bank` | OP-089, OP-090 | none |
| INV-9 | Threat stays at or under 99 until the conquest that opens the capital sets 100 | D-422; `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.THREAT_CAP` comment | OP-087, OP-091 | none |
| INV-10 | A continent is conquered once; conquering it again changes nothing | `unity/Assets/Scripts/Sim/Game/Campaign.cs::Kaiju.Sim.Campaign.Conquer` comment | OP-087, OP-091 | none |
| INV-11 | Endless never changes normal-mode numbers and banks nothing but the lab card and specimen | tuning `demo` note ("never read by normal mode"); `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Bank` comment ("Endless banks nothing"); `scenes/main.gd` | OP-090, OP-093, OP-094 | F-020 (the confirm's text only) |
| INV-12 | A slot's seed and run number reproduce its city; the time of day and weather never repeat the last run's unless the player fixed one | D-263, D-145, D-155; `unity/Assets/Scripts/GameLogic/RunStart.cs::Kaiju.Game.RunStart.Prepare` comment | OP-086, OP-093 | none |
| INV-13 | The lab card shows once per death | D-260; `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.TakeLabCard` comment ("True (once)") | OP-088 | none |

These describe the code's current behaviour. Each was checked against every writer in the state machines above; no path breaks one. F-020 is a text that contradicts INV-11's behaviour, not a break of it.

## Gotchas for implementers

1. **Two harness writes to the run clock.** In play only `RampageSim` sets `timeLeft`. `-rampage-timeup <n>` (OP-052) sets it to 0 in `RampageGame.Update`, and `-rampage-heli-deaths` (OP-059) sets it in `HeliDeathsCapture`. Both are developer capture runs; neither is reachable from the title.
2. **END RAMPAGE is a death.** Tuning `death.reasons` includes `ended`, so YES, END IT plays the stagger, stone and shatter, and the next launch shows the lab card. The pause card's "you keep your biomass" is wrong in Endless (F-020).
3. **The stand-in win rule is a button.** On every continent but the three real cities, WIN or LOSE is the player's choice (`GlobeMissions` header: "Godot's unruled stand-in"). After a real city, the same WIN / LOSE screen follows the results whatever happened in the run.
4. **Unbuilt full-game scope.** `docs/DESIGN.md` designs the Komodo dragon, the serpent, skins (D-221, D-224, D-226), hatchlings (D-358) and the GODBREAKER boss in Aurelia (D-422). None is built: the Komodo and serpent rows in tuning `creation.titans` have no species, so `CreationRack.Shown` hides them even once unlocked; no skin, hatchling or boss code exists, and Aurelia offers only a stand-in WIN.
5. **Port gaps with a recorded intent.** The evolution reveal has no 3D body or roar (D-476); Godot's far blur is not ported (D-360); Taskforce units draw as placeholder boxes (D-143); the street lamps' lights and the far street people's slower step (StreetLod) are not ported yet (`StreetDecor`, `StreetPeople` headers). The Godot game remains the reference for each.
6. **The demo ends on the tree.** The thanks screen and Endless come from owning every node, not from a conquest (F-019; [user-model.md](user-model.md)).
7. **Threat noise is missing.** D-422's in-mission noise is not built, so Threat moves only on a conquest. The HUD's threat bar shows the city's own level (`RunNews`, D-437), not the campaign's Threat.
8. **The sim decides; views follow.** Street people, traffic, police, boats, wildlife and the stadium match are presentation (`Rampage/`), seeded off the run; they never change what the sim counts, except that `RampageGame.ResultNow` adds the civilians killed and fled to the results.

## Accuracy audit

2026-12-03, against `c361f487` on `intake/2026-12-03`.

- **Features:** every summary row maps to one subsection and back (84 features in 14 areas). Each cited class and method was found with `git grep` in its file; behaviour was read from the method and its header comment (each Unity file's header names its Godot source). Data facts (`creation.titans`, `save.slots`, `death.reasons`, `pause`, `demo`, `taskforce`, `display.graphics`, `data/continents.json`, `data/upgrades.json` node counts) were read with Python.
- **Writer search:** for each state field, `git grep -n "<field> = "` under `unity/Assets/Scripts` (`Now`, `over`, `endReason`, `timeLeft`, `phase`, `active`, `state` in `Explosives.cs`, `FireSpread.cs`, `Rail.cs`, `VipHeli.cs`), plus `\["conquered"\]`, `\["threat"\]`, `\["bonuses"\]`, `\["levels"\]`, `titans_unlocked`, `.Buy(`, `.Derail(`, `Down(` and `.End(`. Every hit was read in its method and maps to a row or a Gotcha (the two `timeLeft` harness writes, `DerailFirst`). The Godot mirrors were matched by name in `sim/*.gd` and `scenes/main.gd`.
- **Routes:** every OP id cited exists in [api-reference.md](../architecture/api-reference.md). Tree RAMPAGE, Tree back to the title and Creation's back have no OP row and are marked none.
- **Invariants:** the evidence for INV-7 to INV-13 was read (comments, tuning notes, D-259, D-260, D-263, D-145, D-155, D-422 in `docs/DECISIONS.md` and `docs/archive/`). No breaking path was found.
- **DESIGN drift:** only by existing ids (F-019) and the new F-020; the unbuilt scope in Gotcha 4 is designed but not yet built, not a drift.
- **Not checked:** a run of a built player or of the Godot game; nothing under `tools/capture/` was run or read (a capture-gate hook guards it); `unity/native/` beyond the OP ids already in api-reference.
- **Human-voice pass:** by hand.
- **Findings raised:** F-020.
- **2026-12-03, `intake:document-config`:** "First-load note" corrected: the note shows until the first finished load on a PC, not after each new build, because `Loading.Show` and `Loading.HideWhenDrawn` pass `Application.version`, fixed at 1.0 (F-028).
