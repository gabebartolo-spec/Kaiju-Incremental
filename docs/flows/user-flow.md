---
command: intake:document-user-flow
verified: 2c9bacb1
sources:
  - unity/Assets/Scripts/Game/GameFlow*.cs
  - unity/Assets/Scripts/Game/Screens/*.cs
  - unity/Assets/Scripts/Game/PhotoMode.cs
  - unity/Assets/Scripts/GameLogic/TitleMenu.cs
  - unity/Assets/Scripts/GameLogic/GlobeMissions.cs
  - unity/Assets/Scripts/Rampage/RampageGame.cs
  - unity/Assets/Scripts/Rampage/RampageLoad.cs
  - scenes/main.gd
  - scenes/globe_missions.gd
related: [architecture/api-reference.md, domain/user-model.md, domain/features.md, security/authorization.md, domain/glossary.md, system-description.md]
---
# User Flows

This maps every way a player moves through Kaiju Incremental's screens, from launch to quitting. The Unity port is the system described here, and the Godot game is the reference it ports. Every step below comes from `GameFlow`'s state machine and the screens' callbacks. Where Godot does something different, the step says so.

**Sources of truth:** `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow` (the states and every move between them), the screens' `Show` methods in `unity/Assets/Scripts/Game/Screens/`, and in Godot `scenes/main.gd` and `scenes/globe_missions.gd`. What each player action writes to the save is in [architecture/api-reference.md](../architecture/api-reference.md) (OP-082 to OP-096). The slot states are in [domain/user-model.md](../domain/user-model.md), the features and invariants INV-7 to INV-13 in [domain/features.md](../domain/features.md), and who can do what in [security/authorization.md](../security/authorization.md). Terms like biomass, specimen and stand-in are in [domain/glossary.md](../domain/glossary.md).

## Routing model

The game has no router, no URLs and no deep links. It is an offline, single-player game, and the only way in is starting the executable. Navigation has four parts:

- **States.** `GameFlow.State` has seven: `Title`, `Creation`, `Globe`, `Rampage`, `Results`, `Tree`, `DemoEnd`. `GameFlow.Now` holds the current one.
- **Screens.** Each state shows one screen, built by a static `Show(...)` that takes the save and callbacks and returns the screen's root. A screen never changes the state itself. It calls back, and `GameFlow` decides.
- **Two kinds of move.** `GameFlow.Enter` destroys the screen on show and builds the next one in the same scene. `GameFlow.Go` is for moves into or out of a rampage: it stores the next state in a static and reloads scene 0, and the new `GameFlow.Awake` enters it. The header of `GameFlow.cs` gives the reason: a rampage is only proven to start from a fresh scene.
- **Overlays.** Several screens sit over a state without changing it: the settings, the loading screen, the lab card, the stand-in mission (`MissionResult`), the pause menu and its photo mode, report panel and end confirm, the HUD's end beat, and the tree's evolution reveal.

`GameFlow.Awake` picks what the process runs (`GameFlow.Boot`):

| Launch | What runs | Source |
|--------|-----------|--------|
| Any `-rampage-*` flag | A standalone `RampageGame` with no flow, no title and no save | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Awake` (`SettingsApply.Standalone`) |
| `-ui-gallery` | The UI kit's gallery, marked as `Title` | `GameFlow.Awake` |
| `-flow-smoke` (and `-flow-continue`) | The whole loop played unattended on a throwaway save folder | `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBoot` |
| No flag | The title | `GameFlow.Awake` enters `next`, which starts as `Title` |

The flags themselves are OP-032 to OP-063 in [architecture/api-reference.md](../architecture/api-reference.md). The rest of this document covers the player's launch, the last row.

```mermaid
flowchart TD
  Exe["KaijuRampage.exe, scene Assets/Game.unity"] --> Awake{"GameFlow.Awake"}
  Awake -->|"-rampage-* flag"| Standalone["RampageGame alone"]
  Awake -->|"-ui-gallery"| Gallery["UiGallery.Show"]
  Awake -->|"no flag, or -flow-smoke"| Title["Title"]
  Title -->|"CONTINUE, slot"| Globe["Globe"]
  Title -->|"NEW KAIJU, slot"| Creation["Creation"]
  Creation -->|"Esc / B at rack or dish"| Title
  Creation -->|"species made"| Globe
  Globe -->|"LAUNCH, real city: Go"| Rampage["Rampage (scene reload)"]
  Globe -->|"LAUNCH, stand-in: WIN / LOSE"| Tree["Tree"]
  Rampage -->|"end beat done"| Results["Results"]
  Results -->|"Go: scene reload"| Tree
  Tree -->|"RAMPAGE"| Globe
  Tree -->|"MENU"| Title
  Tree -->|"ENDLESS MODE: Go"| Rampage
  Tree -->|"buy leaves every node owned"| DemoEnd["DemoEnd"]
  DemoEnd -->|"KEEP PLAYING"| Tree
  DemoEnd -->|"TRY ENDLESS MODE: Go"| Rampage
  Rampage -->|"load failed, then cancel: Go"| Title
```

The guards that can send a flow somewhere else:

| Guard | Where | Effect |
|-------|-------|--------|
| A slot can be continued only when it is taken and `Demo.Continues` accepts it | `unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.PlateOff` | The plate is off in the CONTINUE list |
| A new kaiju on a taken slot asks first | `TitleMenu.NeedsConfirm` | "Start over" question before Creation |
| Every slot empty | `TitleMenu.AllEmpty` | NEW KAIJU goes straight to slot 1 |
| Back works only before the injection | `unity/Assets/Scripts/GameLogic/CreationSteps.cs::Kaiju.Game.CreationSteps.CanBack` | Esc / B does nothing once INJECT is pressed |
| The last rampage ended in death | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.TakeLabCard` | The lab card shows before the next rampage loads |
| A continent's city is real | `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions.StartsCity` | A rampage, or the stand-in mission |
| A second LAUNCH while the loading screen waits | `unity/Assets/Scripts/Game/Screens/Loading.cs::Loading.ShowThen` | Dropped with a warning |
| The rampage scene has no request | `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.StartScene` | Warning, back to the title |
| The rampage failed to load | `GameFlow.Update` | The error stays on screen; cancel goes to the title |
| The run is over, or the kaiju is dying | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Update` | Pause is refused |
| A real city's run, not Endless | `GlobeMissions.AfterRun` | The WIN / LOSE choice follows the results |
| The save's `demo_done` is true | `GameFlow.ShowTree` | The tree shows ENDLESS MODE |
| A buy leaves every node owned | `unity/Assets/Scripts/GameLogic/TreeText.cs::Kaiju.Game.TreeText.DemoOver` | The demo end screen follows the buy |

**Godot differs:** Godot has no scene reload. `scenes/main.gd::_swap` frees the screen on show and adds the next one as a child, and a city's rampage is added beside the globe (`scenes/globe_missions.gd::_start_city`). Godot has no `State` enum either: the flow is the chain of signal handlers in `scenes/main.gd`.

## 1. Launch and the title

The title is where every session starts and where MENU on the tree returns. It ends in Creation, the globe, or the process quitting.

### Arriving
1. The process starts, `GameFlow.Boot` sets the data and save folders, loads the text table and hooks the window's close. `GameFlow.ShowTitle` reads every slot (`SaveFile.Slots`) and the slot CONTINUE resumes (`SaveFile.LatestSlot`, the newest file `Demo.Continues` accepts), then shows `unity/Assets/Scripts/Game/Screens/TitleScreen.cs::TitleScreen.Show` and starts the title's music bed.
2. The main row shows CONTINUE and NEW KAIJU? when some slot can be continued, or NEW KAIJU alone when none can (`TitleScreen.ShowMain`).

### Continue
3. CONTINUE opens the slot list in continue mode (`TitleScreen.ShowSlots`). Plates the guard turns off can't be picked; the pad skips them.
4. Picking a plate calls `GameFlow.ContinueSlot`, which loads the slot and calls `GameFlow.Continue`. That draws a city seed for a save that has none, then enters `Globe` (journey 3). The write is OP-082.

### New kaiju
5. NEW KAIJU with every slot empty calls `GameFlow.NewGame(1)` at once (`TitleScreen.OnNew`). Otherwise it opens the slot list in new mode.
6. A taken plate asks "Start over in slot n?" with KEEP MY KAIJU in focus and YES, START OVER below it (`TitleScreen.OnPlate`, `TitleScreen.Ask`). An empty plate, or YES, calls `GameFlow.NewGame`, which loads the slot's save and enters `Creation` (journey 2). Nothing is written yet (OP-083).

### Delete
7. DELETE beside a taken plate asks with YES, DELETE (`TitleScreen.AskDelete`). YES calls `GameFlow.DeleteSlot`, which deletes the file and calls `TitleScreen.Refresh`, which shows the slot list again in the mode it was in (OP-084).

### Back, settings and quitting
8. Esc or pad B steps back one page: a question returns to the slot list, the slot list to the main row (`TitleScreen.Cancel`). On the main row it does nothing.
9. The gear hides the title's column, corners and news crawl and calls `GameFlow.OpenTitleSettings`, which shows `SettingsScreen.Show` over it. BACK or cancel closes the settings, and the title shows its main row again (`TitleScreen.OpenSettings`).
10. The exit button ("Run for your life!?") and the window's own close both call `Quit.Now`, which saves the settings and quits (`GameFlow.WantsToQuit`). No slot is written.

```mermaid
flowchart TD
  Boot["GameFlow.Boot"] --> Main["Title main row"]
  Main -->|"CONTINUE"| ListC["Slot list, continue mode"]
  Main -->|"NEW KAIJU, all slots empty"| NewGame["GameFlow.NewGame(1)"]
  Main -->|"NEW KAIJU, some slot taken"| ListN["Slot list, new mode"]
  Main -->|"Gear"| Settings["SettingsScreen over the title"]
  Settings -->|"BACK or cancel"| Main
  Main -->|"Exit button or window close"| Quit["Quit.Now"]
  ListC -->|"plate that continues"| ContinueSlot["GameFlow.ContinueSlot"]
  ListC -->|"plate off"| ListC
  ListN -->|"empty plate"| NewGameN["GameFlow.NewGame(n)"]
  ListN -->|"taken plate"| AskStart{"Start over in slot n?"}
  AskStart -->|"YES, START OVER"| NewGameN
  AskStart -->|"KEEP MY KAIJU or cancel"| ListN
  ListC -->|"DELETE"| AskDel{"Delete slot n?"}
  ListN -->|"DELETE"| AskDel
  AskDel -->|"YES, DELETE"| Refresh["GameFlow.DeleteSlot, then TitleScreen.Refresh"]
  AskDel -->|"KEEP MY KAIJU or cancel"| ListC
  Refresh --> ListC
  ListC -->|"BACK or cancel"| Main
  ListN -->|"BACK or cancel"| Main
  ContinueSlot --> Globe["Globe (journey 3)"]
  NewGame --> Creation["Creation (journey 2)"]
  NewGameN --> Creation
```

The delete question returns to the slot list in whichever mode was open; the chart draws the continue-mode edge only.

**Godot differs:** `scenes/main.gd::_show_title` builds the slot list from its own `_slots` and `_summary`; the moves are the same (`continue_pressed`, `new_game_pressed`, `delete_pressed`).

## 2. Kaiju creation

From NEW KAIJU to the globe, or back to the title.

1. `GameFlow.Enter(Creation)` shows `unity/Assets/Scripts/Game/Screens/CreationScreen.cs::CreationScreen.Show`. Its driver (`CreationDriver.Open`) builds the lab, the genome rack and the dish. A genome is off unless the save has unlocked it and the build can play it (`unity/Assets/Scripts/GameLogic/CreationRack.cs::Kaiju.Game.CreationRack`).
2. Picking a genome locks the rack (`CreationDriver.Pick`). When the lab's steps reach the dish, the rack gives way to INJECT SPECIAL K (`CreationDriver.Stepped`).
3. INJECT SPECIAL K hides the overlay (`CreationDriver.Inject`). The injection and the fade to black then play by themselves, and no button responds.
4. When the steps are done, `CreationDriver.Update` hands back the species id once. `GameFlow.OnSpeciesChosen` makes the new save, writes the slot (OP-085) and calls `GameFlow.Continue`, which enters `Globe`.
5. Esc or pad B at the rack or the dish calls back, and `GameFlow` enters `Title` with the slot's old save untouched.

```mermaid
flowchart TD
  Enter["GameFlow.Enter(Creation)"] --> Rack["Genome rack"]
  Rack -->|"pick a genome"| Dish["Dish: INJECT SPECIAL K"]
  Rack -->|"Esc / B"| Title["Title"]
  Dish -->|"Esc / B"| Title
  Dish -->|"INJECT SPECIAL K"| Auto["Injection and black, no input"]
  Auto -->|"steps done"| Chosen["GameFlow.OnSpeciesChosen: slot written"]
  Chosen --> Globe["Globe (journey 3)"]
```

**Godot differs:** none in the moves. `scenes/main.gd::_new_game` connects `created` to `_on_species_chosen` and `back_pressed` to `_show_title`.

## 3. The globe campaign

The globe is the loop's hub. A game reaches it from CONTINUE, from creation, and from RAMPAGE on the tree. It leaves only through a mission.

1. `GameFlow.ShowGlobe` shows `unity/Assets/Scripts/Game/Screens/Globe.cs::Globe.Show` with the save. The continents show their campaign states and the Threat plate shows the save's threat.
2. Picking a continent fills the mission panel and focuses LAUNCH. Cancel lets go of the pick.
3. LAUNCH on a continent whose city is real (`GlobeMissions.StartsCity`) calls `GameFlow.StartRampage(continent, false)`:
   - If the last run died, `SaveFile.TakeLabCard` clears the owed card, the slot is written and `unity/Assets/Scripts/Game/Screens/CreationLabCard.cs::LabCard.Show` replaces the screen on show. It takes no input and calls `StartRampage` again when its time is up, which now goes on (OP-088).
   - Otherwise `RunStart.Prepare` builds the run request into `GameFlow.Pending`, the slot is written (OP-086), and `Loading.ShowThen` shows the loading screen, waits two frames and calls `GameFlow.Go(Rampage)`, which reloads the scene (journey 4).
4. LAUNCH on any other continent turns the globe's input off and shows `unity/Assets/Scripts/Game/Screens/GlobeMissionResult.cs::MissionResult.Show` over the globe with `GlobeMissions.StandIn`. The player picks the outcome:
   - WIN on a continent with bonuses shows one button per bonus, and pressing one wins with it. WIN on the capital wins at once.
   - LOSE ends it lost.

   Either way the globe updates its states and Threat plate, and `GameFlow.ShowGlobe`'s callback writes the save and enters `Tree` (OP-087, journey 6).

```mermaid
flowchart TD
  Show["GameFlow.ShowGlobe"] --> Pick["Globe: pick a continent"]
  Pick -->|"cancel"| Show
  Pick -->|"LAUNCH"| Real{"GlobeMissions.StartsCity?"}
  Real -->|"real city"| Start["GameFlow.StartRampage(continent, false)"]
  Start --> Card{"SaveFile.TakeLabCard?"}
  Card -->|"death owed"| Lab["LabCard, timed, no input"]
  Lab -->|"time up"| Start
  Card -->|"none owed"| Load["Loading.ShowThen"]
  Load -->|"two frames"| Go["GameFlow.Go(Rampage): scene reload"]
  Go --> Rampage["Rampage (journey 4)"]
  Real -->|"stand-in"| Mission["MissionResult over the globe"]
  Mission -->|"WIN, capital"| Saved["Save written"]
  Mission -->|"WIN, then a bonus"| Saved
  Mission -->|"LOSE"| Saved
  Saved --> Tree["Tree (journey 6)"]
```

**Godot differs:** a real city is not started by `scenes/main.gd`. `scenes/globe_missions.gd::_start_city` builds the rampage beside the globe with the continent's own stats (`Campaign.city_stats`), and an owed lab card goes through `_after_card`. Unity sends the continent to `RunStart.Prepare` and plays it in a reloaded scene.

## 4. The rampage

From the reload to the end beat. The run's controls and what happens in the city are in [domain/features.md](../domain/features.md).

### Loading
1. After the reload, `GameFlow.StartScene` reads `GameFlow.Pending`. With no request it logs a warning, hides the loading screen and enters `Title`.
2. Otherwise it creates a `RampageGame` with the request and listens for `Finished` and `PauseRequested`. The rampage builds its stages, moving the loading meter on each (`Loading.Advance`), and hides the loading screen once it has drawn (`unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame.LoadDone`, OP-096).
3. A stage that throws keeps its error (`RampageGame.Try`), and `RampageGame.OnGUI` draws the error text on screen. Cancel then clears the request and calls `GameFlow.Go(Title)` (`GameFlow.Update`).

### Pause
4. Pause (Esc or Start) during play calls `GameFlow.OnPause`, unless the run is over, the kaiju is dying or the run failed to load. The run stops and `unity/Assets/Scripts/Game/Screens/PauseMenu.cs::PauseMenu.Show` opens with RESUME, SETTINGS, PHOTO MODE, the report row and END RAMPAGE.
5. RESUME, pause again, or cancel resumes the run (`PauseKeys.Resume`, then `GameFlow.Resume`). The press that opened the menu can't also close it.
6. SETTINGS hides the card and opens `SettingsScreen` over it. Closing the settings brings the card back (`PauseMenu.SettingsClosed`).
7. PHOTO MODE hides the menu and opens `unity/Assets/Scripts/Game/PhotoMode.cs::PhotoMode.Open` over the frozen world. Esc or B closes it (`PhotoMode.Close`) and the menu comes back with PHOTO MODE in focus.
8. The report row hides the card and opens `FeedbackPanel.Show`. CANCEL, DONE or cancel close it and the card comes back (`FeedbackKeys.Close`).
9. END RAMPAGE asks "Are you sure?" with KEEP PLAYING in focus. KEEP PLAYING or cancel goes back to the menu (`PauseKeys.CloseConfirm`). YES, END IT unpauses and ends the sim's run with reason `ended` (OP-089).

### The end
10. However the run ends (defeat, time, END RAMPAGE, or the city destroyed), `RampageGame.EndRun` reads the result and the HUD plays its end beat (`unity/Assets/Scripts/Game/Hud/Hud.cs::Hud.RunOver`); with no HUD, `Finished` is raised at once. A confirm can cut it short after its minimum time. When it finishes, `Hud.FinishBeat` raises `Finished`, and `GameFlow.OnFinished` takes over (journey 5).

```mermaid
flowchart TD
  Scene["GameFlow.StartScene"] --> Req{"Pending set?"}
  Req -->|"no"| Title["Title"]
  Req -->|"yes"| Build["RampageGame builds stages under Loading"]
  Build -->|"a stage throws"| Err["Error text on screen"]
  Err -->|"cancel: Go(Title)"| Title
  Build -->|"loaded"| Play["Play"]
  Play -->|"pause, run live"| Pause["PauseMenu"]
  Pause -->|"RESUME, pause or cancel"| Play
  Pause -->|"SETTINGS"| Set["SettingsScreen"]
  Set -->|"BACK or cancel"| Pause
  Pause -->|"PHOTO MODE"| Photo["PhotoMode"]
  Photo -->|"Esc / B"| Pause
  Pause -->|"report row"| Report["FeedbackPanel"]
  Report -->|"CANCEL, DONE or cancel"| Pause
  Pause -->|"END RAMPAGE"| Confirm{"Are you sure?"}
  Confirm -->|"KEEP PLAYING or cancel"| Pause
  Confirm -->|"YES, END IT"| End["Sim.End(ended)"]
  Play -->|"defeat, time or city destroyed"| Beat["Hud end beat"]
  End --> Beat
  Beat -->|"beat done"| Finished["GameFlow.OnFinished (journey 5)"]
```

Closing the window mid-run banks the run as it stands (`GameFlow.BankUnfinished`, once per run), then quits through `Quit.Now` (D-486, [Open question 5](../intake-findings.md#open-questions)). Unity only; Godot still banks nothing on a close.

**Godot differs:** Godot's rampage has no load-error branch. `scenes/rampage.gd` has no error or failure handling around its staged build, so what Godot shows when a stage fails is unknown. Godot has no fallback for a rampage with no request either, since `scenes/main.gd::_start_rampage` builds the rampage itself.

## 5. Results and the city's outcome

From the end beat to the tree.

1. `GameFlow.OnFinished` closes any pause menu, banks the run (`SaveFile.Bank`), writes the slot (OP-090) and marks `Results`. It asks `GlobeMissions.AfterRun` whether a city's WIN / LOSE is still owed: it is for a run with a continent that is not Endless.
2. `unity/Assets/Scripts/Game/Screens/ResultsScreen.cs::ResultsScreen.Show` opens over the wrecked city. The button reads BACK when the run was Endless or a city's outcome is owed, and EVOLVE otherwise.
3. The first press while the rows count skips the count. The next calls back (`ResultsCount.Press`).
4. With no outcome owed, `GameFlow.Go(Tree)` reloads the scene into the tree.
5. With an outcome owed, the results go and `MissionResult.Show` opens as its own screen with "The rampage is over" (`GlobeMissions.OVER_LINE`). WIN, a bonus or LOSE works as in journey 3; the player decides the city's outcome. The callback writes the save (OP-091) and calls `GameFlow.Go(Tree)`.

```mermaid
flowchart TD
  Fin["GameFlow.OnFinished: bank, slot written"] --> Res["ResultsScreen over the city"]
  Res -->|"Go while counting"| Res
  Res -->|"Go, count done"| Owed{"GlobeMissions.AfterRun pending?"}
  Owed -->|"no: Endless, or no continent"| Tree["GameFlow.Go(Tree): scene reload"]
  Owed -->|"yes: a real city"| Mission["MissionResult: The rampage is over"]
  Mission -->|"WIN, capital"| Write["Save written"]
  Mission -->|"WIN, then a bonus"| Write
  Mission -->|"LOSE"| Write
  Write --> Tree
```

**Godot differs:** a city's results show over the city and their BACK returns to the globe (`scenes/globe_missions.gd::_back_to_globe`). The WIN / LOSE choice then opens over the globe, and its answer reaches the tree through `scenes/main.gd::_on_globe_returned`. Unity never shows the globe again here: the choice is its own screen in the rampage scene, and the reload goes straight to the tree.

## 6. The evolution tree

Between rampages. It is entered after every mission and from KEEP PLAYING on the demo end.

1. `GameFlow.ShowTree` clears `GameFlow.Pending` and shows `unity/Assets/Scripts/Game/Screens/TreeScreen.cs::TreeScreen.Show`, with ENDLESS MODE only when the save's `demo_done` is true.
2. Pressing a node tries to buy it (`TreeScreen.Press`). A refused buy plays a deny sound and changes nothing. A buy banks and writes the slot (`TreeScreen.Bought`, OP-092).
3. A node that grows the kaiju plays the evolution reveal over the tree (`TreeReveal.Show`). After it, focus returns to the node, or the demo end follows when the buy was the last.
4. A buy that leaves every node owned for the first time sets `demo_done`, writes again and enters `DemoEnd` (journey 7).
5. RAMPAGE enters `Globe` (journey 3). MENU enters `Title` (journey 1). ENDLESS MODE calls `GameFlow.StartRampage(null, true)` (journey 7, OP-093). Cancel does nothing on the tree.

```mermaid
flowchart TD
  Show["GameFlow.ShowTree"] --> Tree["TreeScreen"]
  Tree -->|"node, refused"| Tree
  Tree -->|"node, bought"| Bought["TreeScreen.Bought: slot written"]
  Bought --> Grows{"Evolves?"}
  Grows -->|"yes"| Reveal["TreeReveal"]
  Grows -->|"no"| Last{"Every node owned, first time?"}
  Reveal -->|"done"| Last
  Last -->|"no"| Tree
  Last -->|"yes"| DemoEnd["DemoEnd (journey 7)"]
  Tree -->|"RAMPAGE"| Globe["Globe (journey 3)"]
  Tree -->|"MENU"| Title["Title (journey 1)"]
  Tree -->|"ENDLESS MODE, demo_done only"| Endless["StartRampage(null, true)"]
```

**Godot differs:** the buy's save happens in `scenes/main.gd::_on_bought`, not in the tree screen, and the reveal is `scenes/main.gd::_reveal`. The moves are the same, including START going back to the globe (D-463).

## 7. The demo end and Endless

The demo's thanks card and the Endless rampage it unlocks.

1. `GameFlow.Enter(DemoEnd)` shows `unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs::DemoEndScreen.Show` with TRY ENDLESS MODE in focus, LEAVE FEEDBACK and KEEP PLAYING.
2. LEAVE FEEDBACK opens the feedback link in the browser (`DemoEndScreen.Opener`) and stays on the card.
3. KEEP PLAYING enters `Tree`.
4. TRY ENDLESS MODE, or ENDLESS MODE on the tree, calls `GameFlow.StartRampage(null, true)` (OP-094): the lab card if a death is owed, then the loading screen and the reload as in journey 3.
5. The Endless run plays as journey 4. Its results read BACK, no outcome is owed, and the reload goes to the tree.

```mermaid
flowchart TD
  Enter["GameFlow.Enter(DemoEnd)"] --> Card["DemoEndScreen"]
  Card -->|"LEAVE FEEDBACK"| Url["Feedback link opened"]
  Url --> Card
  Card -->|"KEEP PLAYING"| Tree["Tree (journey 6)"]
  Card -->|"TRY ENDLESS MODE"| Start["StartRampage(null, true)"]
  TreeE["Tree: ENDLESS MODE"] --> Start
  Start --> Lab{"Death owed?"}
  Lab -->|"yes"| LabCard["LabCard"]
  LabCard --> Start
  Lab -->|"no"| Load["Loading, then Go(Rampage)"]
  Load --> Run["Endless rampage (journey 4)"]
  Run --> Results["Results: BACK"]
  Results -->|"Go(Tree)"| Tree
```

In a full build `demo_done` is never set, so Endless can't be reached; that is Open question 3 in [intake-findings.md](../intake-findings.md).

**Godot differs:** `scenes/main.gd::_show_demo_end` is a plain swap, with no `DemoEnd` state. The moves are the same.

## Gotchas for implementers

1. **Into or out of a rampage, use `Go`, never `Enter`.** `GameFlow.Go` reloads the scene whenever the target is `Rampage` or a rampage is live. Anything kept across that move must live in statics (`GameFlow.Save`, `GameFlow.Pending`, `next`), and every screen built before it is gone. The loading screen is the exception: it lives on its own canvas that survives the reload.
2. **The globe has no way back to the title.** Cancel on the globe only lets go of the picked continent, in both engines (`Globe.Show`; `scenes/globe_view.gd::_unhandled_input`). A player there must play a mission, then use MENU on the tree, or close the window.
3. **The pause menu has no quit row.** `PauseMenu.Show` takes an `onQuit` callback, but `GameFlow.OnPause` passes `null` and the menu never calls it, as Godot's menu has no such row either. The only way out of a run is to finish it, END RAMPAGE, or close the window.
4. **`Results` has no screen of its own to enter.** `GameFlow.Enter(State.Results)` falls through to its default branch, logs a warning and enters `Tree`. The results are only ever shown by `GameFlow.OnFinished`, over the rampage that just ended.
5. **A screen can call back before `Show` returns.** `GameFlow.Shown` keeps the returned screen only when the state hasn't moved on, so a screen that finishes at once is not left as the screen on show.
6. **The lab card and the stand-in mission don't change the state.** `GameFlow.Now` stays `Globe`, `Tree` or `DemoEnd` while the lab card is up, and `Globe` during a stand-in. Code that branches on `GameFlow.Now` sees the state behind the overlay.
7. **The smoke run drives the same flow.** `-flow-smoke` presses the real buttons by name (`Continue`, `NewKaiju`, `Slot<n>`, `Launch`, `Go`, `Win`, `Lose`, `Rampage` and others). Renaming a button breaks it.

## Accuracy audit

2026-12-03, against `2c9bacb1` on `intake/2026-12-03`.

- **States and moves:** every `Enter(`, `Go(` and callback in `unity/Assets/Scripts/Game/GameFlow.cs` and `GameFlow.Paths.cs` was read and followed to the screen that calls it. Each screen's `Show` and the button handlers it wires were read in `TitleScreen.cs`, `CreationScreen.cs`, `Globe.cs`, `GlobeMissionResult.cs`, `CreationLabCard.cs`, `Loading.cs`, `PauseMenu.cs`, `PauseKeys.cs`, `ResultsScreen.cs`, `ResultsCount.cs`, `TreeScreen.cs` and `DemoEndScreen.cs`, along with the close paths in `SettingsScreen.cs`, `FeedbackPanel.cs` and `PhotoMode.cs`.
- **Guards:** `TitleMenu.PlateOff`, `NeedsConfirm`, `AllEmpty`, `SaveFile.LatestSlot`, `CreationSteps.CanBack`, `GlobeMissions.StartsCity`, `GlobeMissions.AfterRun`, `TreeText.DemoOver`, and the pause refusal and load-error checks in `RampageGame.Update`, `RampageGame.Try` and `GameFlow.Update` were read in full.
- **End of a run:** `RampageGame.EndRun`, `Hud.RunOver` and `Hud.FinishBeat` were read to confirm that `Finished` is raised when the end beat is done.
- **Godot:** `scenes/main.gd` was read in full. `scenes/globe_missions.gd` was read from `_launch` to `_end`, and `scenes/globe_view.gd::_unhandled_input` was checked for a way back. `grep -n -i "error\|fail" scenes/rampage.gd` found no load-error handling.
- **Diagrams:** each Mermaid block uses quoted labels and plain node ids. They were checked by reading, not rendered.
- **Linked, not restated:** what each action writes (OP-082 to OP-096), the slot states, the invariants and the access matrix stay in their own docs.
- **Not checked:** `tools/capture/` (capture-gate hook) and any run of a built player. Nothing was run.
- **Human-voice pass:** by hand.
- **Findings raised:** none.
