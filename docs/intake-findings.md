# Intake Findings

Issues found while running intake on 2026-12-03, at intake/2026-12-03 170d3d23. Found by reading code to
document and test it, not by a dedicated audit, so the list is a starting backlog. Findings are suspected
until triaged.

**Status values:** `open` (default), `ticketed: <ref>`, `accepted-risk`, `fixed`, `invalid`.

## Summary

| ID | Finding | Severity | Area | Status | Surfaced by |
|----|---------|----------|------|--------|-------------|
| F-001 | `unity/README.md` says the approved croc export is on PR #579, which closed unmerged; CI bakes the croc from main | Low | docs | ticketed: #659 | intake:existing-docs |
| F-002 | `tests/README.md` Suites table has no row for the `globe_mission` suite | Low | docs | ticketed: #660 | intake:existing-docs |
| F-003 | `docs/HANDOFF.md` says CI compiles only `GameLogic/` and `Sim/`; SimTests also compiles 37 `Rampage/` files | Low | docs | ticketed: #661 | intake:existing-docs |
| F-004 | `docs/VFX_STYLE.md` names deleted files and calls built effects "NOT BUILT" or "unmerged" | Low | docs | ticketed: #662 | intake:existing-docs |
| F-005 | `docs/release/checklist.md` says the release version comes from project.godot; the Unity release reads `version.txt` | Low | docs | ticketed: #663 | intake:existing-docs |
| F-006 | `docs/DESIGN.md` says the city falls at 85% destroyed; the sim ends the run at 100% of in-arena chunks | Low | docs | ticketed: #664 | intake:existing-docs |
| F-007 | `docs/DESIGN.md` describes a combo window and cap; no combo system exists, and results show a dash | Low | docs | ticketed: #665 | intake:existing-docs |
| F-008 | `docs/DESIGN.md` gives Death Blast costs 2,540 / 8,128 / 17,780; the croc pays 120 / 4,633 / 9,560 | Low | docs | ticketed: #666 | intake:existing-docs |
| F-009 | `docs/DESIGN.md` says a rampage lasts 60 s; with no timer nodes the croc's lasts 40 s | Low | docs | ticketed: #667 | intake:existing-docs |
| F-010 | `docs/DESIGN.md` says the default graphics preset is Medium; below 2160 px tall the default is High | Low | docs | ticketed: #668 | intake:existing-docs |
| F-011 | C# comments name Godot sources that don't exist at those paths: `army_view.gd`, `sim/game/dash.gd`, `sim/game/momentum.gd` | Low | code comments | fixed (bda89562) | intake:document-codebase |
| F-012 | `RampageLoad.cs` comment says the rampage's slice comes from `data/slice.json`; it is read from `StreamingAssets/slice/slice.json` | Low | code comments | ticketed: #669 | intake:document-file-tree |
| F-013 | The committed Unity build settings list `Assets/Slice.unity`; the game build rewrites them to the git-ignored `Assets/Game.unity` | Low | build config | ticketed: #670 | intake:document-file-tree |
| F-014 | The save's `noise_log` is said to get one entry per mission; nothing in either engine ever writes to it | Low | data model | ticketed: #671 | intake:document-data-model |
| F-015 | `com.unity.pipeline` 0.10.0-exp.1 is declared in the Unity manifest; no assembly, script or editor file references it | Low | build config | ticketed: #672 | intake:document-integrations |
| F-016 | The Unity player setting `submitAnalytics` is 1 while every Unity cloud service is off; whether a built player contacts Unity is unconfirmed | Low | build config | fixed (D-486) | intake:document-integrations |
| F-017 | The Godot `EventBus` emits three signals (`run_started`, `run_ended`, `upgrade_bought`) that nothing connects to | Low | code | accepted-risk | intake:document-api |
| F-018 | A non-numeric value for a numeric `-rampage-*` or `-slice-shot-at` flag throws `FormatException` instead of falling back to the default | Low | code | ticketed: #674 | intake:document-api |
| F-019 | `docs/DESIGN.md` (D-425) ends the demo at the second conquest with no Colossus; the code ends it when every tree node is owned, Colossus included (D-156), and no conquest ends it | Low | docs | ticketed: #675 | intake:document-user-model |
| F-020 | The pause menu's END RAMPAGE confirm says "you keep your biomass"; an Endless run banks nothing | Low | ui text | ticketed: #676 | intake:document-features |
| F-021 | The Gorge node (`r_gorge`, "What you eat heals you.") grants `eat_heal`, which no code in either engine reads | Low | data / sim | ticketed: #677 | intake:document-glossary |
| F-022 | `SpeciesPowers.cs` and `sim/species_powers.gd` headers call the ultimate "Atomic Beam"; the game names it Thunder Beam | Low | code comments | ticketed: #678 | intake:document-glossary |
| F-023 | The Signature Power, Recharge and Reach nodes (and Thunderhead) say they improve "your signature attack"; for the croc their `ability_*` stats drive the breath, not the Tail Lash signature | Low | ui text | ticketed: #679 | intake:document-glossary |
| F-024 | The Unity release ships whatever git-ignored `kaiju_core.dll` is on the build PC; the release script neither builds it from `unity/native/` nor checks it | Low | build config | ticketed: #680 | intake:document-security |
| F-025 | Hard rule 5 and the licensing register say nothing enters `tools/` unless CLEARED; the register lint never looks at `tools/` | Low | licensing | ticketed: #681 | intake:document-security |
| F-026 | CI downloads the Godot editor and export templates with no checksum and builds the Godot release zip with them; third-party actions are pinned by tag, not commit; CI's pip installs are not exact-pinned and there is no lockfile | Low | CI supply chain | ticketed: #682 | intake:document-security |
| F-027 | The `-graphics` flag's comment says the forced level is never saved unless the player changes it; quitting saves it to the settings file | Low | settings | ticketed: #683 | intake:document-authorization |
| F-028 | The first-load note is keyed on `Application.version`, which is the committed `bundleVersion` 1.0 for every build, so a new build never brings the note back | Low | build config | ticketed: #684 | intake:document-config |
| F-029 | `unity/Assets/StreamingAssets/tuning.json` (84 keys) is read by the shipped game but sits outside `data/` with no schema; six C# field defaults disagree with it and `settle_per_tick` is never read | Low | build config | ticketed: #685 | intake:document-config |
| F-030 | No script or workflow runs the Unity player or its view code: CI runs only SimTests, `-flow-smoke` is never run, and the type check is local | Low | testing | ticketed: #686 | intake:testing-setup |
| F-031 | `SaveCheck` and `FarBeastCheck` used fixed temp folders, so two SimTests runs at once could delete each other's files, and `FarBeastCheck` left its folder behind | Low | testing | fixed (eabcfbb7) | intake:testing-setup |
| F-032 | The save and settings JSON parser has no nesting limit; a deeply nested file in the user folder crashes the game at the title | Low | code | ticketed: #687 | intake:testing-owasp |

## Open questions

| # | Command | Question | Draft decision |
|---|---------|----------|----------------|
| 1 | intake:document-integrations | Does a built Unity player (`KaijuRampage.exe`) contact Unity at startup because of `submitAnalytics: 1` (F-016)? The director to confirm on a built exe. | Ruled 2026-12-03 (D-486): the game must not contact Unity; `submitAnalytics` switched off, F-016 fixed |
| 2 | intake:document-api | The game has no flag registry: each command-line flag is read where it is used, so the flag inventory in [architecture/api-reference.md](architecture/api-reference.md) was built by grepping for flag strings, not from a listing. Does a registry need to exist? | Ruled 2026-12-03 (D-486): no registry; flags stay read where used |
| 3 | intake:document-user-model | With tuning `demo.enabled` false (a full build), nothing sets `demo_done` (`Demo.Complete` is false), so the tree never shows ENDLESS MODE and Endless can't be reached. Is Endless meant to exist outside the demo? | Unruled; recorded, no change. [domain/user-model.md](domain/user-model.md) states the behaviour |
| 4 | intake:document-user-model | Starting over on a slot copies its old save's `titans_unlocked` into the new one (`Campaign.CarryUnlocks`, D-466), even when the old save is a demo save the full build won't continue. D-145 says demo saves don't carry over to the full game. Which rule wins for titan unlocks? | Ruled 2026-12-03 (D-486): D-145 wins; a full build carries no unlocks from a demo save (`Campaign.carry_unlocks`) |
| 5 | intake:document-authorization | Closing the game during a rampage (`GameFlow.WantsToQuit` calls `Quit.Now`, which saves only settings) banks nothing from that run, because `SaveFile.Bank` runs only in `GameFlow.OnFinished`; Godot does the same (`scenes/main.gd::_notification`). INV-8 says a normal rampage banks what it earned however it ends, and its evidence (D-259) speaks of defeat. Does quitting count as an end? | Ruled 2026-12-03 (D-486): quitting is an end; the window close banks the run as it stands (`GameFlow.BankUnfinished`) |
| 6 | intake:testing-authorization | The access ratchet (`unity/SimTests/AuthorizationRatchetCheck.cs`) finds surfaces by scanning source text: SaveGame/DeleteSave/FirstLoad.Done calls by enclosing method, "-flag" strings, KC_API exports, editor methods and Godot registrations, because the game has no route or flag registry (Open question 2). A surface reached another way (a helper wrapping SaveGame, a flag name built at run time) would slip past it. Is a source scan enough, or should a registry exist for the ratchet to read? | Ruled 2026-12-03 (D-486): the source scan is enough; no registry |
| 7 | intake:testing-authorization | An Endless start writes `last_time` and `last_weather` (`RunStart.Prepare`) and `intro_size` (`RunStart.Intro`), and `SaveFile.Bank` keeps them, so the next normal run reads them: its weather avoids the Endless run's, and its intro is the short cut when the sizes match. Does INV-11 ("Endless never changes normal-mode numbers") cover these fields? | Unruled; characterization row "OQ Endless start fields read by the next normal run" in `unity/SimTests/AuthorizationMatrixCheck.cs` pins today's behaviour, with no expected-fail twin |

## Findings

### F-001 unity/README.md points at a closed PR for the croc export
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #659 (owner, close-out 2026-12-03)
- **Location:** `.github/workflows/unity.yml::jobs.sim-csharp`
- **What:** `unity/README.md` step 2 says "The approved croc's export is on PR #579 until it merges." PR #579 was closed without merging on 2026-11-13 (`gh pr view 579`). The `sim-csharp` job bakes the slice with `bash tools/unity/bake_slice.sh assets/kaiju/reptilian_adult`, and those croc files (`.kvox`, `.rig.json`, `.vskin`, `.kclip`) are tracked on main.
- **Impact:** Someone building the Unity slice from a fresh clone goes looking for a PR that will never merge, instead of using the croc files already in `assets/kaiju/`.
- **Recommendation:** The owner rewrites step 2 to name where the approved croc export lives now. `docs/HANDOFF.md` item 8 already asks this.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** none: a claim in an owner doc, no test can express it; evidence: `gh pr view 579 --json state,mergedAt,closedAt`

### F-002 tests/README.md suite table is missing globe_mission
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #660 (owner, close-out 2026-12-03)
- **Location:** `tests/run_globe_mission_tests.gd`
- **What:** `tests/README.md` says suites are found by filename and "a new suite needs only its file and a row below". The repo has 93 `tests/run_*_tests.gd` suites, and the Suites table has 92 rows: `globe_mission` (added in #581) has none. CI still runs it: `tools/plan_ci_shards.sh` gives a suite with no timing `DEFAULT_SECS`.
- **Impact:** A reader of the table doesn't learn that the suite exists or what it covers.
- **Recommendation:** The owner adds a `globe_mission` row to the Suites table.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** none: a claim in an owner doc, no test can express it; evidence: compare `ls tests/run_*_tests.gd` with the `| \`<suite>\`` rows of `tests/README.md`

### F-003 docs/HANDOFF.md understates what CI compiles
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #661 (owner, close-out 2026-12-03)
- **Location:** `unity/SimTests/SimTests.csproj`
- **What:** `docs/HANDOFF.md` open item 1 says "CI compiles only `GameLogic/` and `Sim/` (the `sim-csharp` job)." Besides `Sim/**` and `GameLogic/**`, `SimTests.csproj` compiles 37 files under `unity/Assets/Scripts/Rampage/` (for example `RooftopAim.cs`, `WindowLights.cs`, `Boats.cs`). The point the item makes still holds: `Game/Ui/CreationGenomeView.cs` is in no CI compile.
- **Impact:** Someone reading the handoff may think a `Rampage/` change gets no CI compile check, when some of those files do.
- **Recommendation:** The owner rewords the line to say CI compiles `Sim/`, `GameLogic/` and the `Rampage/` files `SimTests.csproj` lists.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** none: a claim in an owner doc, no test can express it; evidence: the `Compile Include` items of `unity/SimTests/SimTests.csproj`

### F-004 docs/VFX_STYLE.md is stale against scenes/
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #662 (owner, close-out 2026-12-03)
- **Location:** `scenes/bolt_view.gd::BoltView`
- **What:** Three sections of the look sheet contradict the Godot scenes on main:
  - §6 is headed "Electric / thunder: NOT BUILT" and says the breath is "`beam.gdshader` cylinder + `breath_curtain.gdshader` flame wall". Main has `scenes/bolt.gdshader`, `scenes/bolt_view.gd::BoltView` and `scenes/thunder_beam.gd::ThunderBeam`, and neither named shader exists.
  - §7's heading names `claw_slash.gd` as an owner file. It was deleted in 956583b7 (#576, D-459: the tail replaces the claws).
  - §10 is headed "Post effects (D-142, claude/post-fx, unmerged)". `scenes/post_fx.gd::PostFx` is on main.
- **Impact:** An agent following the sheet for the Unity port looks for files that are gone and may rebuild effects that already exist.
- **Recommendation:** The owner (the VFX lead under the sheet's own rule) updates §6, §7, §10 and the "Two looks today" table to name today's files.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** none: a claim in an owner doc, no test can express it; evidence: `ls scenes/bolt.gdshader scenes/beam.gdshader scenes/breath_curtain.gdshader scenes/claw_slash.gd scenes/post_fx.gd`

### F-005 docs/release/checklist.md names the wrong version source
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #663 (owner, close-out 2026-12-03)
- **Location:** `tools/unity/build_release.py::project_version`
- **What:** The checklist's Build gate says "`config/version` in project.godot bumped; ... the Unity build carries it to res/version.txt (tools/unity/build_release.py checks they match)." `project_version` reads the first line of the root `version.txt`. `tools/unity/build_release.py::stage` then checks the build's `res/version.txt` against that value, not against project.godot. `tools/lint/tests/test_godot_mirror.py` keeps the two files equal while Godot is on main.
- **Impact:** A release manager who bumps only project.godot fails the mirror test, and the Unity build keeps the old version.
- **Recommendation:** The owner changes the line to bump `version.txt` (and project.godot while Godot is on main).
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** none: a claim in an owner doc, no test can express it; evidence: read `tools/unity/build_release.py::project_version` and `tools/unity/build_release.py::stage`

### F-006 DESIGN.md's 85% city fall is not in the sim
- **Severity:** Low (docs). Row: Low, drift (the design doc and the code disagree, and which is meant is the owner's call); no adjustment
- **Status:** ticketed: #664 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Sim/Game/Endless.cs::Endless.OverReason` (ported from `sim/endless.gd::over_reason`)
- **What:** `docs/DESIGN.md` says "the city "falls" at 85% destroyed, a win beat (D-259)". `OverReason` returns `city_fallen` only when `chunksDestroyed >= chunksTotal`, where `chunksTotal` is every in-arena building chunk (`sim/rampage_sim.gd` setup). The fall comes at 100%. No 85% threshold exists in `data/` or `sim/`.
- **Impact:** The win beat is harder to reach than the design says. Docs written from DESIGN.md would state the wrong rule.
- **Recommendation:** The owner decides which is right: add the 85% threshold to tuning and the sim, or correct DESIGN.md.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.CityFall` (characterization: 90% and all-but-one chunk don't end the run, 100% gives city_fallen); no intended test, the owner decides which side holds

### F-007 DESIGN.md describes a combo system that does not exist
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #665 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Sim/Game/RunTally.cs::RunTally.Result` (ported from `sim/run_tally.gd::result`)
- **What:** `docs/DESIGN.md` says "**Combo (D-259, D-263):** small and quick: any kill or building break keeps a ~3 s window going, cap about x2, a pop on the biomass figure", and results show "best combo". `RunTally.Result`'s comment says `best_combo` "is absent until the combo lands, and the screen shows a dash". `scenes/results_screen.gd` shows a dash for it "until the combo system feeds it". No combo key exists in `data/tuning.json`.
- **Impact:** DESIGN.md is meant to describe what the game is today, so a reader would expect a combo multiplier on biomass that the game never applies.
- **Recommendation:** The owner marks the combo as not built in DESIGN.md, or schedules it.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.Combo` (characterization: no best_combo in RunTally.Result, no combo in data/tuning.json); no intended test, the owner decides which side holds

### F-008 DESIGN.md's Death Blast costs differ from the data
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #666 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::UpgradeTree.Cost` (ported from `sim/upgrade_tree.gd::cost`), costs in `data/upgrades.json` `death_blast1` to `death_blast3`
- **What:** `docs/DESIGN.md` says "Death Blast nodes: Overload, Meltdown, Supernova at 2,540 / 8,128 / 17,780 biomass". The node names hold. `data/upgrades.json` gives costs 106, 4100 and 8460. `Cost` multiplies them by the species' `cost_mult` (1.13 for `reptilian` in `data/species.json`) and rounds, so the croc pays 120, 4,633 and 9,560.
- **Impact:** Balance discussion that starts from DESIGN.md starts from the wrong prices.
- **Recommendation:** The owner updates DESIGN.md to the data, or the data to DESIGN.md, after deciding which holds (D-363 holds balance until the game is "beautiful and working").
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.TreeData` (characterization: the croc pays 120 / 4,633 / 9,560); no intended test, the owner decides which side holds

### F-009 DESIGN.md's 60 s rampage is 40 s in the data
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #667 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::UpgradeTree.RunStats` (ported from `sim/upgrade_tree.gd::run_stats`), base in `data/tuning.json` `kaiju.run_seconds`
- **What:** `docs/DESIGN.md` says "a rampage of 60 s, up to 3 min with timer nodes (D-259)". `RunStats` starts from tuning `kaiju` (`run_seconds: 40`), puts the species' own stats over it (`reptilian` sets no `run_seconds`), then adds upgrades. With no timer nodes bought, the croc's rampage is 40 s. The 3-minute cap was not checked.
- **Impact:** First rampages are a third shorter than the design states.
- **Recommendation:** The owner decides which is right and corrects the other.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.TreeData` (characterization: run_seconds 40 with an empty croc tree); no intended test, the owner decides which side holds

### F-010 DESIGN.md's default graphics preset is Medium only on 4K screens
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #668 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::PlayerSettings.GraphicsLevel` (ported from `autoload/player_settings.gd::graphics_level`)
- **What:** `docs/DESIGN.md` says "presets Potato / Low / Medium / High / Max; the default Medium holds 60 fps at 1080p". The five presets hold. `GraphicsLevel` uses tuning `display.graphics_default` when the player has picked nothing: `large` ("medium") on a screen at least `min_height` (2160) px tall, else `small` ("high"). On a 1080p screen the default is High.
- **Impact:** The 1080p baseline (D-339) is judged on Medium while 1080p players start on High.
- **Recommendation:** The owner decides which is right and corrects the other.
- **Surfaced in:** [intake-existing-docs.md](intake-existing-docs.md)
- **Tests:** `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.Graphics` (characterization: high at 1080 px, medium at 2160 px); no intended test, the owner decides which side holds

### F-011 C# comments cite Godot sources that don't exist at those paths
- **Severity:** Low (code comments). Row: Low, drift; no adjustment
- **Status:** fixed (bda89562) (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Game/Audio/RampageAudio.cs::RampageAudio` (header) and `::RampageAudio.Tank`, `unity/Assets/Scripts/Rampage/LeapFrames.cs::LeapFrames`, `unity/Assets/Scripts/Rampage/LeapView.cs`, `unity/Assets/Scripts/Rampage/SlamView.cs`
- **What:** `RampageAudio.cs` named `army_view.gd` as the source of its tank cue, in the file header and above `Tank`. No file of that name exists or was ever committed (`git log --all -- '*army_view.gd'` is empty). The cue's real source is `scenes/tank_fx.gd::fire_shell`: `tank_fire` at the muzzle, then after `army.shell_flight` either `deflect` (armour) or `shell_hit`. `LeapFrames.cs` and `LeapView.cs` named `sim/game/dash.gd` and `SlamView.cs` named `sim/game/momentum.gd`; the files are `sim/dash.gd` and `sim/momentum.gd`. Their generated C# twins are `unity/Assets/Scripts/Sim/Game/Dash.cs` and `Momentum.cs`.
- **Impact:** A reader porting or checking these files against Godot opens a file that isn't there. No behavior is affected.
- **Recommendation:** Done in place, with the same line count. A lint that resolves every `*.gd` path named in a C# comment would catch the next one.
- **Surfaced in:** the comments themselves (`grep -rn F-011 unity/`)
- **Tests:** none: comment text, nothing to run; fix evidence: `git show bda89562`; evidence: `git grep -n "F-011" -- unity` and `git ls-files sim/dash.gd sim/momentum.gd scenes/tank_fx.gd`

### F-012 RampageLoad.cs names a data/slice.json that doesn't exist
- **Severity:** Low (code comments). Row: Low, drift; no adjustment
- **Status:** ticketed: #669 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Rampage/RampageLoad.cs::RampageGame`, `unity/Assets/Scripts/SliceData.cs::SliceData.LoadJson`
- **What:** The comment above the `slice, look` fields of `RampageGame` (in `RampageLoad.cs`) reads "data/slice.json and its look section". The repo has no `data/slice.json` (`git ls-files data`). The field is filled by `SliceData.LoadJson("slice.json")`, which reads `slice.json` under `SliceData.Dir`, that is `unity/Assets/StreamingAssets/slice/`. That folder is git-ignored and written by `tools/unity/export_slice.gd` or `tools/unity/bake_slice.sh`.
- **Impact:** A reader looking for the rampage's look data opens `data/` and finds nothing. No behavior is affected.
- **Recommendation:** Reword the comment to "StreamingAssets/slice/slice.json (SliceData.LoadJson)". Not applied: the director asked for it to be recorded only.
- **Surfaced in:** [architecture/file-tree.md](architecture/file-tree.md)
- **Tests:** none: comment text, nothing to run; evidence: `git grep -n "data/slice.json" -- unity` and `git ls-files data`

### F-013 Unity build settings in git name the slice scene, the game build rewrites them
- **Severity:** Low (build config). Row: Low, drift, inconsistency; no adjustment
- **Status:** ticketed: #670 (owner, close-out 2026-12-03)
- **Location:** `unity/ProjectSettings/EditorBuildSettings.asset` (key `m_Scenes`), `unity/Assets/Editor/SliceBuild.cs::SliceBuild.BuildRampage`
- **What:** The committed `EditorBuildSettings.asset` lists one scene, `Assets/Slice.unity` (written by `SliceBuild.SetupScene` for the U0 to U3 slice). `SliceBuild.BuildRampage`, the build of the game `tools/unity/build_release.py` ships, sets `EditorBuildSettings.scenes` to `Assets/Game.unity` and saves the assets, which rewrites that tracked file. `unity/.gitignore` ignores `Assets/Game.unity`, so after a game build the tracked setting names a scene git doesn't hold, and before one it names the old slice scene.
- **Impact:** Every game build leaves a modified tracked file in the working tree. A commit that picks it up records a build scene a fresh clone doesn't have. The player build itself passes its scene list to `BuildPipeline.BuildPlayer` directly, so the shipped exe is not affected.
- **Recommendation:** Either commit the setting the game build writes, or have `BuildRampage` restore the previous scene list after building. Not applied: the director asked for it to be recorded only.
- **Surfaced in:** [architecture/file-tree.md](architecture/file-tree.md)
- **Tests:** none: an editor setting, no test runs the Unity editor; evidence: `git show HEAD:unity/ProjectSettings/EditorBuildSettings.asset` and `git grep -n "EditorBuildSettings.scenes" -- unity/Assets/Editor`

### F-014 The save's noise_log is never written
- **Severity:** Low (data model). Row: Low, dead code, drift; no adjustment
- **Status:** ticketed: #671 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Campaign` (ported from `autoload/save_file.gd::campaign`)
- **What:** Every new save, and every save migrated to v6, gets an empty `noise_log` list. The comment on `SaveFile.Campaign` calls it "the noise log, one entry per mission", and the Godot comment on `campaign` adds "(the overworld writes its entries)". No code in `unity/`, `sim/`, `scenes/` or `autoload/` appends to it. The only readers are the save round-trip tests (`unity/SimTests/SaveCheck.cs::SaveCheck.Run`, `tests/run_slots_tests.gd`), which load a hand-written fixture (`git grep -n noise_log`). `sim/campaign.gd` says Threat and noise "land here later".
- **Impact:** Every slot file carries a field that never changes. A reader of the comments expects a per-mission log that doesn't exist.
- **Recommendation:** The owner either builds the writer when the noise rules land, or drops the key and the comment until then. Not applied: the director asked for it to be recorded only.
- **Surfaced in:** [architecture/data-model.md](architecture/data-model.md)
- **Tests:** characterization `unity/SimTests/IntakeFeatureCampaignCheck.cs::IntakeFeatureCampaignCheck.NoiseLog` (a won mission leaves `noise_log` empty); intended-behavior expected-fail in the same method (a won mission adds one entry)

### F-015 com.unity.pipeline is declared but unused
- **Severity:** Low (build config). Row: Low, dead code, drift; no adjustment
- **Status:** ticketed: #672 (owner, close-out 2026-12-03)
- **Location:** `unity/Packages/manifest.json` (key `dependencies`, entry `com.unity.pipeline`), `unity/Packages/packages-lock.json`
- **What:** The manifest declares `com.unity.pipeline` 0.10.0-exp.1, an experimental package added in 35578f0e. The lock shows it pulls in `com.unity.test-framework`, `com.unity.nuget.mono-cecil` and `com.unity.nuget.newtonsoft-json`. No assembly definition, script or editor file in the repo references it; only the manifest and the lock name it. `docs/LICENSING_REGISTER.md` clears it as "Pipeline".
- **Impact:** Every package resolve fetches an experimental package and its dependencies that the project doesn't use. A reader of the manifest can't tell what it is for.
- **Recommendation:** The owner confirms whether anything needs it and, if not, removes it from the manifest and the register row. Not applied: the director asked for it to be recorded only.
- **Surfaced in:** [architecture/external-integrations.md](architecture/external-integrations.md)
- **Tests:** none: a package declaration, nothing to run; evidence: `git grep -n "com.unity.pipeline"`

### F-016 Unity player setting submitAnalytics is on; whether a build contacts Unity is unconfirmed
- **Severity:** Low (build config). Row: Low, applicability unconfirmed; no adjustment
- **Status:** fixed: `submitAnalytics: 0` in `unity/ProjectSettings/ProjectSettings.asset` (director 2026-12-03, D-486; issue #673)
- **Location:** `unity/ProjectSettings/ProjectSettings.asset` (key `submitAnalytics`), `unity/ProjectSettings/UnityConnectSettings.asset`
- **What:** `ProjectSettings.asset` sets `submitAnalytics: 1`. Every service in `UnityConnectSettings.asset` is off (Connect, Analytics, Ads, Purchasing, cloud crash reporting, performance reporting) and `cloudProjectId` is empty. The setting is likely the Player Settings "Hardware Statistics" option, which a Unity Personal licence may not be able to switch off. The repo can't show whether a built player sends anything to Unity at startup. No code in `unity/Assets` makes a network request.
- **Impact:** If the engine does send hardware statistics, the shipped game makes a network call at startup that nothing in the project's code or docs mentions. Unconfirmed.
- **Recommendation:** The director checks a built exe's traffic at startup (Open question 1). If it calls out, either switch the option off where the licence allows or note it in the release docs. Not applied: the director asked for it to be recorded only.
- **Surfaced in:** [architecture/external-integrations.md](architecture/external-integrations.md)
- **Tests:** none: a player setting, nothing to run; evidence: `grep -n submitAnalytics unity/ProjectSettings/ProjectSettings.asset`

### F-017 Godot EventBus signals have no listeners
- **Severity:** Low (code). Row: Low, dead code; no adjustment
- **Status:** accepted-risk: dead signals in the Godot reference, which takes bug fixes only (D-470, D-472); no player effect (owner, close-out 2026-12-03)
- **Location:** `autoload/event_bus.gd` (signals `run_started`, `run_ended`, `upgrade_bought`)
- **What:** The autoload's header says it holds cross-screen signals for presentation and flow. Three scripts emit them: `scenes/rampage.gd::_ready` (`run_started`), `scenes/rampage_hud.gd::run_over` (`run_ended`) and `scenes/upgrade_screen.gd::_on_node_pressed` (`upgrade_bought`). No script, scene or test connects to any of them. Each signal carries `@warning_ignore("unused_signal")`. The Unity port has no counterpart.
- **Impact:** None at run time: every emit goes nowhere. A reader expects a listener somewhere and finds none.
- **Recommendation:** The owner either drops the signals and their emits from the Godot reference or leaves them as is, since Godot now takes only bug fixes (D-470, D-472). Not applied: the director asked for it to be recorded only.
- **Surfaced in:** [architecture/api-reference.md](architecture/api-reference.md)
- **Tests:** none: there is no listener whose behaviour a test could pin; evidence: `git grep -n "EventBus\|run_started\|run_ended\|upgrade_bought" -- '*.gd' '*.tscn' '*.cs'`

### F-018 A non-numeric numeric flag value throws instead of using the default
- **Severity:** Low (code). Row: Low, an error answered without harm; no adjustment
- **Status:** ticketed: #674 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.ArgInt`
- **What:** `RampageGame.ArgInt` parses the value after a numeric `-rampage-*` flag with `int.Parse` and no try/catch, so `-rampage-frames abc` throws `FormatException` in `RampageGame.Awake`. A missing value falls back to the default; a bad one does not. `RampageGame.Awake` parses `-rampage-eye` with `float.Parse` the same way, and `RampageGame.PlaceCamera` indexes six values, so a list of fewer than six throws `IndexOutOfRangeException`. `SliceGame.Awake` parses `-slice-shot-at` with `float.Parse` and no try/catch.
- **Impact:** Only someone launching the exe by hand with a mistyped capture or debug flag hits it: `RampageGame.Awake` stops before it loads the city (an `-rampage-eye` list that is too short throws later, when the camera is placed), and Unity logs the exception. No save or player data is touched.
- **Recommendation:** The owner parses with `int.TryParse` / `float.TryParse`, logs a warning and keeps the default. Not applied: the director asked for it to be recorded only.
- **Surfaced in:** [architecture/api-reference.md](architecture/api-reference.md)
- **Tests:** `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.Flags` (characterization: a source scan shows ArgInt uses int.Parse with no TryParse or catch, -rampage-eye and -slice-shot-at use float.Parse, and int.Parse("abc") throws FormatException); intended behaviour BLOCKED: it needs a Unity player run with a bad flag (F-030)

### F-019 DESIGN.md's demo end is not the code's demo end
- **Severity:** Low (docs). Row: Low, drift; no adjustment
- **Status:** ticketed: #675 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/GameLogic/TreeText.cs::Kaiju.Game.TreeText.DemoOver`, `unity/Assets/Scripts/Sim/Game/Demo.cs::Kaiju.Sim.Demo.Complete` (generated from `sim/demo.gd::complete`), `unity/Assets/Scripts/GameLogic/GlobeMissions.cs::Kaiju.Game.GlobeMissions` (no `demo_done` write), Godot `scenes/main.gd::_on_bought`; `data/tuning.json` `demo`, `data/upgrades.json` `evolve2`
- **What:** The `docs/DESIGN.md` "Demo" line (D-050, D-145, D-156, D-425) says the demo is Ostia Minor, then one pick of Carthago or Thule, with no Colossus, and that the second conquest ends the demo, shows the thanks screen and unlocks Endless. D-425 (`docs/archive/decisions_2026-10.md`) rules the same. The code follows D-156 instead: `demo_done` is set only by a tree buy that leaves every node owned (`TreeText.DemoOver`, `Demo.Complete`), and that tree includes `evolve2` "EVOLVE: Colossus", which has no species filter. No conquest writes `demo_done`; the comment on `GlobeMissions` says so. The tuning `demo` note also cites D-156 for the trigger.
- **Impact:** A demo player who conquers the two continents D-425 names doesn't get the thanks screen or Endless; they have to own every node, Colossus included, which D-425 leaves out of the demo.
- **Recommendation:** Record only, as the director ruled on 2026-12-03; no code change. The owner decides which is right and corrects the other.
- **Surfaced in:** [domain/user-model.md](domain/user-model.md)
- **Tests:** characterization `unity/SimTests/IntakeFeatureCampaignCheck.cs::IntakeFeatureCampaignCheck.DemoNotEndedByConquest` (all 7 continents won sets no `demo_done`; `Demo.Complete` is false on an empty tree); no intended-behavior test until the owner rules which demo end holds

### F-020 The END RAMPAGE confirm promises biomass an Endless run never banks
- **Severity:** Low (ui text). Row: Low, wrong behavior that stores nothing; no adjustment
- **Status:** ticketed: #676 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Game/Screens/PauseMenu.cs::PauseMenu.Confirm`, `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Bank`, `data/tuning.json` `pause.end_line`; Godot `scenes/end_confirm.gd`, `scenes/main.gd::_on_rampage_finished`
- **What:** The pause menu's "ARE YOU SURE?" card shows tuning `pause.end_line`, "The rampage ends now and you keep your biomass.", on every rampage. `PauseMenu.Confirm` (and Godot's `end_confirm.gd`) reads no Endless flag. In an Endless run, `SaveFile.Bank` records the lab card and specimen and then returns without adding rubble, runs or bests; its comment says "Endless banks nothing", as does `scenes/main.gd`. The card's promise holds in normal mode only.
- **Impact:** A player who ends an Endless run on that card's word expects biomass that never reaches the tree. Nothing is lost that Endless would have banked; the text is wrong, the save is not.
- **Recommendation:** Record only, as the director ruled on 2026-12-03; no code change. If the owner changes it later, the confirm can show a separate Endless line.
- **Surfaced in:** [domain/features.md](domain/features.md)
- **Tests:** characterization `unity/SimTests/IntakeFeatureRunCheck.cs::IntakeFeatureRunCheck.EndlessBanking` (an Endless bank adds no biomass while `pause.end_line` says "keep your biomass"); intended-behavior expected-fail in the same method, through the tuning pause rows (`PauseMenu.Confirm` itself is not reachable from SimTests)

### F-021 The Gorge node grants a stat nothing reads
- **Severity:** Low (data / sim). Row: Low, inconsistency; no adjustment
- **Status:** ticketed: #677 (owner, close-out 2026-12-03)
- **Location:** `data/upgrades.json` `r_gorge` (effect `eat_heal`), `data/tuning.json` `stat_text.eat_heal`, `unity/Assets/Scripts/Sim/Game/UpgradeTree.cs::UpgradeTree.RunStats`
- **What:** The reptilian tree sells Gorge (`r_gorge`, ring 2, kind `verb`, one level for 2,544 biomass, after EVOLVE: Behemoth) with the description "What you eat heals you." Its only effect is the stat `eat_heal`. `UpgradeTree.RunStats` copies it into the run's stats, and tuning `stat_text.eat_heal` hides it from the node panel. No code in `unity/`, `sim/`, `scenes/` or `autoload/` reads `eat_heal`, so buying the node changes nothing in a rampage. The demo ends only when every node is owned (`TreeText.DemoOver`), so a demo player has to buy it.
- **Impact:** A player pays 2,544 biomass for healing that never happens, in their own save only.
- **Recommendation:** The owner either builds eating heals (a sim reader of `eat_heal`) or drops or relabels the node. Not applied: intake records only.
- **Surfaced in:** [domain/glossary.md](domain/glossary.md)
- **Tests:** characterization `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.StatReaders` (of 29 granted stats, only `eat_heal` has no reader in `unity/Assets/Scripts`); intended-behavior expected-fail in the same method

### F-022 Code comments call the Thunder Beam "Atomic Beam"
- **Severity:** Low (code comments). Row: Low, drift; no adjustment
- **Status:** ticketed: #678 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::SpeciesPowers` (header), `sim/species_powers.gd` (header)
- **What:** Both headers list the reptilian's powers as "the tail lash ..., the automatic tail sweep ..., Atomic Beam". The game's name for that power is Thunder Beam: tuning `names.beam` fills the `{beam}` in the node name "ULTIMATE: {beam}" (`data/upgrades.json` `r_beam`), and the sim, view and strike notes call it the Thunder Beam. "Atomic Beam" appears nowhere else in code or data.
- **Impact:** A reader searching for the beam by its comment name finds nothing. No behavior is affected.
- **Recommendation:** Rename the comment in `sim/species_powers.gd` and regenerate the C# (the C# file is generated by `tools/unity/gd2cs.py`, so it is not edited by hand). Not applied: intake changes comments only when it documents the file.
- **Surfaced in:** [domain/glossary.md](domain/glossary.md)
- **Tests:** none: comment text, nothing to run; evidence: `git grep -n "Atomic Beam" -- unity sim`

### F-023 Signature nodes improve the croc's breath, not its signature
- **Severity:** Low (ui text). Row: Low, inconsistency; no adjustment
- **Status:** ticketed: #679 (owner, close-out 2026-12-03)
- **Location:** `data/upgrades.json` `sig_power`, `sig_recharge`, `sig_reach`, `r_a_breath`; `unity/Assets/Scripts/Sim/Game/SignatureStrike.cs::SignatureStrike.StepButtons`, `::SignatureStrike.Fire`; `unity/Assets/Scripts/Sim/Game/SpeciesPowers.cs::SpeciesPowers.LashDamage`, `::SpeciesPowers.Lash`; `unity/Assets/Scripts/Sim/Game/Strikes.cs::Strikes.Breath`
- **What:** The nodes Signature Power (`ability_damage`), Signature Recharge (`ability_cooldown`), Signature Reach (`ability_range`) and Thunderhead (`ability_damage`) describe themselves as "Your signature attack hits harder", "Use your signature attack more often", "Your signature attack covers more ground" and "Your signature attack hits much harder", and tuning `stat_text` labels those stats "Signature attack ...". The croc's signature is the Tail Lash (`data/species.json` `ability.type` `lash`). For a lash species, `SignatureStrike.Fire` winds the lash, whose damage is `powers.lash_damage` + `tail_damage` + a share of `sweep_damage` (`LashDamage`), whose reach is `tail_reach`, and whose cooldown is the fixed `powers.lash_cooldown` (`StepButtons`). The `ability_*` stats instead feed the breath on its own button: `Strikes.Breath` uses `ability_damage` and `AbilityReach()` (`ability_range`), and `StepButtons` sets the breath's cooldown from `ability_cooldown`.
- **Impact:** A player who buys these nodes expecting a stronger or faster Tail Lash gets a stronger, longer or faster breath instead. Nothing is lost; the text names the wrong attack.
- **Recommendation:** The owner either rewords the four nodes and the `stat_text` lines to name the breath for the croc (for example with `species_desc`), or points the stats at the lash. Not applied: intake records only.
- **Surfaced in:** [domain/glossary.md](domain/glossary.md)
- **Tests:** characterization `unity/SimTests/IntakeFeatureRunCheck.cs::IntakeFeatureRunCheck.SignatureNodes` (`sig_power` at 5 raises `ability_damage`, the Tail Lash's damage is unchanged); intended-behavior expected-fail in the same method

### F-024 The Unity release ships an unchecked local kaiju_core.dll
- **Severity:** Low (build config). Row: Low, a hardening gap with no exploit path shown; no adjustment
- **Status:** ticketed: #680 (owner, close-out 2026-12-03)
- **Location:** `tools/unity/build_release.py::build`, `tools/unity/build_release.py::stage`; `unity/.gitignore` (entry `Assets/Plugins/x86_64/kaiju_core.dll`)
- **What:** `kaiju_core.dll` is git-ignored and built by hand with `unity/native/build.bat` (`unity/README.md` step 1). `tools/unity/build_release.py::build` runs the licence lint, `git lfs pull`, the slice bake and the Unity batch build. It never runs `build.bat` or `tools/unity/check_core.py`, and `stage` checks the exe, `UnityPlayer.dll`, the bundled data, `version.txt` and the slice files, but not the DLL. Whatever DLL sits in `unity/Assets/Plugins/x86_64/` on the build PC goes into the zip, whichever source it was built from. CI's `check_core.py` (`unity.yml` `sim-csharp`) checks the DLL CI builds itself, never the one that ships.
- **Impact:** A stale or locally modified DLL can ship in a release without any check failing. Its destruction and sim results could then differ from the C# and Godot paths the tests cover. No tampering path from outside the build PC is shown.
- **Recommendation:** Have `tools/unity/build_release.py::build` run `unity/native/build.bat` and `tools/unity/check_core.py` before the Unity build, or record the DLL's hash next to the `unity/native/` tree id it was built from and check it in `stage`. Not applied: intake records only.
- **Surfaced in:** [security/security.md](security/security.md)
- **Tests:** none: a release-script step, nothing to run without Unity; evidence: `git grep -n "build.bat\|check_core\|kaiju_core" -- tools/unity/build_release.py` (no hits)

### F-025 The licence register lint does not cover tools/
- **Severity:** Low (licensing). Row: Low, inconsistency; no adjustment
- **Status:** ticketed: #681 (owner, close-out 2026-12-03)
- **Location:** `tools/lint/licence_register.py` (constant `ROOTS`), `docs/LICENSING_REGISTER.md` (first line and "Enforced:" line), `CLAUDE.md` hard rule 5
- **What:** Hard rule 5 in `CLAUDE.md` and the register's first line say "Nothing enters `assets/` or `tools/` unless it is listed here as CLEARED." The lint's `ROOTS` is `assets`, `unity/Assets` and `unity/native`, and its file list comes from `git ls-files` over those roots only, so nothing under `tools/` is ever checked. The register's own "Enforced:" line names the same three roots. `tools/` holds tracked files that are not the project's scripts, for example `tools/cascadeur/ado_neck/ado_wfix_ns1.npz` and the Cascadeur run logs under `tools/cascadeur/ado_rise/`, and no register row names them.
- **Impact:** A third-party or trial-licensed file can enter `tools/` with no register row while the rule says it can't. Nothing under `tools/` ships in either build today, so no release is affected.
- **Recommendation:** The owner either adds `tools` to `ROOTS` (with rows for what is there now) or narrows rule 5 and the register's first line to the trees the lint checks. Not applied: intake records only.
- **Surfaced in:** [security/security.md](security/security.md)
- **Tests:** none: a lint's scope, nothing to run; evidence: `git grep -n "^ROOTS" -- tools/lint/licence_register.py` and `git ls-files tools/cascadeur`

### F-026 CI's Godot downloads are not integrity-checked
- **Severity:** Low (CI supply chain). Row: Low, a hardening gap with no exploit path shown; no adjustment
- **Status:** ticketed: #682 (owner, close-out 2026-12-03)
- **Location:** `.github/actions/setup-godot/action.yml` (step "Download Godot"), `.github/workflows/build.yml` and `.github/workflows/release.yml` (the Godot and export-template download steps), the `pip install` lines in `.github/actions/native-build/action.yml`, `build.yml`, `release.yml`, `lint.yml`, `tests.yml` and `unity.yml`
- **What:** The Godot 4.7.2 editor (Linux and Windows) and the Windows export templates are fetched with `curl` from GitHub releases (Linux falls back to `downloads.godotengine.org`) and unpacked with no checksum, then cached by version. `release.yml` exports the Godot itch zip with them. Only gitleaks is hash-checked (`lint.yml` `GITLEAKS_SHA256`). Every third-party action (`actions/checkout@v4`, `setup-python@v5`, `cache@v4`, `upload-artifact@v4` and the rest) is pinned by tag, not by commit SHA. No CI pip install is exact-pinned and the repo has no Python lockfile: scons is unpinned (`native-build/action.yml`, `build.yml`, `release.yml`), `gdtoolkit==4.*` takes any 4.x (`lint.yml`, `unity.yml`), and `jsonschema`, `fonttools` and `numpy` take version ranges (`lint.yml`, `tests.yml`).
- **Impact:** A swapped download or retagged action would run in CI and, for Godot, build the Godot release zip, with no check failing. No such path is shown, and the Unity build, which comes first, is made on a PC, not in CI.
- **Recommendation:** Check the Godot zip and templates against published SHA-512 sums, the way gitleaks is checked, and pin third-party actions to commit SHAs. Not applied: intake records only.
- **Surfaced in:** [security/security.md](security/security.md), [architecture/external-integrations.md](architecture/external-integrations.md) (Gotcha 5)
- **Tests:** `tools/lint/tests/test_owasp_ci.py::SupplyChain` pins today's state (`test_F026_third_party_actions_pinned_by_tag_current`, `test_F026_godot_download_has_no_checksum_current`, `test_F026_pip_installs_not_exact_pinned_and_no_lockfile_current`) and holds the intended state as strict expected-fails (`test_F026_third_party_actions_pinned_by_commit_sha_intended`, `test_F026_godot_download_checked_against_a_pinned_hash_intended`, `test_F026_every_pip_install_exact_pinned_intended`)

### F-027 The `-graphics` comment says the forced level is never saved; quitting saves it
- **Severity:** Low (settings). Row: Low, drift; the comment contradicts the code and the only effect is the player's own graphics setting after a developer flag; no adjustment
- **Status:** ticketed: #683 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ForceGraphics`
- **What:** `SettingsApply.ForceGraphics` sets `Opt.Graphics` to the `-graphics <level>` value, and its comment says the level is "never saved unless the player changes the level". On quit, `unity/Assets/Scripts/Game/SettingsApply.cs::Quit.Now` calls `Opt.Save()` whenever settings were booted, and `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::Kaiju.Game.PlayerSettings.Save` writes `graphics` from `Graphics`. So a run that isn't standalone, launched with `-graphics`, saves the forced level to `settings.json` when it quits.
- **Impact:** Someone who launches the game once with `-graphics` keeps that preset in later runs without choosing it. Only the person launching the exe sets the flag; no save slot is touched.
- **Recommendation:** Either keep the forced level out of what `PlayerSettings.Save` writes (save the stored level, not the forced one), or correct the comment. Not applied: intake records only.
- **Surfaced in:** [security/authorization.md](security/authorization.md) (Accuracy audit, second pass)
- **Tests:** characterization `unity/SimTests/AuthorizationMatrixCheck.cs::AuthorizationMatrixCheck.ForcedGraphicsIsSaved`: `PlayerSettings.Save` writes whatever `Graphics` holds, so a forced level replaces the stored one. No intended-behavior test (the fix direction is unruled). The flag-and-quit path itself still needs a Unity player run (F-030)

### F-028 The first-load note never returns after a new build
- **Severity:** Low (build config). Row: Low, wrong behavior that stores nothing harmful; the only effect is a loading-screen note not shown; no adjustment
- **Status:** ticketed: #684 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Game/Screens/Loading.cs::Loading.Show`, `unity/Assets/Scripts/Game/Screens/Loading.cs::Loading.HideWhenDrawn`, `unity/Assets/Scripts/GameLogic/FirstLoad.cs::Kaiju.Game.FirstLoad`, `bundleVersion` in `unity/ProjectSettings/ProjectSettings.asset`
- **What:** `Loading.Show` shows the note while `FirstLoad.Pending(Application.version)` is true, and `Loading.HideWhenDrawn` calls `FirstLoad.Done(Application.version)`. Unity's `Application.version` is the player setting `bundleVersion`, committed as `1.0`. `unity/Assets/Editor/SliceBuild.cs::SliceBuild.SetupPlayer` never sets it, and the release version (`version.txt`, passed as `-kaijuVersion`) goes only into `res/version.txt`. So every build marks and checks `1.0`. `FirstLoad.cs`'s comment, `unity/SimTests/LoadingCheck.cs::LoadingCheck.FirstLoads` ("a new build shows the note again", tested with `1.1`) and features.md all say the note comes back after a new build. In the shipped player it shows once per PC and never again.
- **Impact:** A player who installs a new build gets the slow first load (the comment measures about 29 s cold against 15 s warm) with no note saying nothing is frozen. Nothing else reads `first_load_done`.
- **Recommendation:** Key the mark on the release version (`FeedbackReport.BuildVersion`, which reads `res/version.txt`), or have `SliceBuild` set `PlayerSettings.bundleVersion` from `-kaijuVersion`. Not applied: intake records only.
- **Surfaced in:** [operations/configuration.md](operations/configuration.md), [domain/features.md](domain/features.md), [architecture/data-model.md](architecture/data-model.md)
- **Tests:** characterization `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.FirstLoadKey` (source scan: `Loading` keys the mark on `Application.version`, `bundleVersion` is committed as 1.0, `SliceBuild.cs` never sets it); intended-behavior expected-fail in the same method (a new build's key differs from the last)

### F-029 The rampage's Unity-only tuning file has no schema, and its C# defaults disagree with it
- **Severity:** Low (build config). Row: Low, drift and inconsistency; the file is what the player reads, so no wrong value reaches the game today; no adjustment
- **Status:** ticketed: #685 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/SliceData.cs::SliceData.LoadTuning`, `unity/Assets/Scripts/SliceData.cs::Tuning`, `unity/Assets/StreamingAssets/tuning.json`
- **What:** `SliceData.LoadTuning` reads `StreamingAssets/tuning.json` (84 keys) with `JsonUtility.FromJson<Tuning>`. The shipped game calls it from `RampageLoad`, `TitleCityView`, `CreationLabView`, `CreationGenomeView` and `RevealStageView`. The file is outside `data/`, so `tools/lint/data_schemas.py` never checks it, though hard rule 4 in `CLAUDE.md` says content and balance live in `data/`, schema-validated. A key missing from the file silently takes the C# field initializer, and six initializers disagree with the file: `debris_keep_every` 2 vs 8, `debris_burst` 7 vs 1.5, `debris_up` 5 vs 1.5, `debris_scatter` 4 vs 1, `debris_size` 0.11 vs 0.25, `debris_tint_mix` 0.55 vs 0.3. The field `settle_per_tick` (default 2) is not in the file and nothing reads it.
- **Impact:** A typo or a deleted key in the file isn't caught by any lint and falls back to a different number than the file intended. Players see only the file's values today.
- **Recommendation:** Move the file under `data/` with a schema, or add it to the schema lint, and make the initializers match the file (or drop them). Remove `settle_per_tick` if it stays unread. Not applied: intake records only.
- **Surfaced in:** [operations/configuration.md](operations/configuration.md)
- **Tests:** characterization `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.RampageTuning` (84 keys; six defaults disagree with the file: `debris_burst`, `debris_keep_every`, `debris_scatter`, `debris_size`, `debris_tint_mix`, `debris_up`; `settle_per_tick` is missing from the file and read nowhere); intended-behavior expected-fail in the same method

### F-030 No automated run covers the Unity player or its view code
- **Severity:** Low (testing). Row: Low, a hardening gap with no harm shown; no adjustment
- **Status:** ticketed: #686 (owner, close-out 2026-12-03)
- **Location:** `.github/workflows/unity.yml`, `unity/Assets/Scripts/Game/GameFlow.Paths.cs::GameFlow.SmokeBoot`, `tools/unity/typecheck.sh`
- **What:** The `unity.yml` job `sim-csharp` builds and runs only `unity/SimTests`, which compiles `Sim/`, `GameLogic/` and the 37 `Rampage/` files the project names. The rest of the Unity code (`Game/`, the screens, the other `Rampage/` files) is compiled only by `tools/unity/typecheck.sh` on a PC with a Unity install, through the local push gate. The player's own end-to-end check, `-flow-smoke` (OP-032), which plays the whole loop with its own checks, is started by no script or workflow. The project has no Unity Test Framework package. On this machine the type check and the player are blocked (no `unity/Library`, no build, and the smoke opens a window).
- **Impact:** A regression in the screens, the boot or the view code passes CI. It shows only when someone opens the editor or plays a build.
- **Recommendation:** Run `-flow-smoke` on a built player in a scheduled or main-only job (or on the PC through `bash C:/kt/gpu_slot.sh`), and add the type check where an editor is installed. Not applied: intake records only.
- **Surfaced in:** [operations/configuration.md](operations/configuration.md) (the Scripts row for `tools/intake/test.sh`)
- **Tests:** none: a missing CI run, nothing to execute here; evidence: `bash tools/intake/test.sh e2e` reports `BLOCKED unity_flow_smoke`, and `grep -rln -- "-flow-smoke" --include=*.sh --include=*.py --include=*.yml .` finds no runner

### F-031 Two SimTests checks shared fixed temp folders
- **Severity:** Low (testing). Row: Low, inconsistency in test code, nothing stored by the game; no adjustment
- **Status:** fixed (eabcfbb7)
- **Location:** `unity/SimTests/SaveCheck.cs::SaveCheck.Run`, `unity/SimTests/FarBeastCheck.cs::FarBeastCheck.Run`
- **What:** Every other check made a per-run folder (`Guid.NewGuid`) under the temp folder and deleted it in `finally`. `SaveCheck` used `%TEMP%\kaiju_save_check` and deleted it at the start, so a second SimTests run at the same time (parallel worktrees on one PC) could delete the first one's save files mid-check. `FarBeastCheck` used `%TEMP%\kaiju_far_beast_check` and never removed it; the folder was still in `%TEMP%` when this item started.
- **Impact:** A flaky SimTests failure when two runs overlap, and a leftover folder per machine. The game itself is not affected.
- **Recommendation:** Per-run folders deleted in `finally`, as the other checks do. Applied in test code on the director's ruling of 2026-12-03.
- **Surfaced in:** [architecture/file-tree.md](architecture/file-tree.md) (SimTests)
- **Tests:** `unity/SimTests/SaveCheck.cs::SaveCheck.Run` and `unity/SimTests/FarBeastCheck.cs::FarBeastCheck.Run`, now on per-run folders; evidence: `SIM_NATIVE=on` and `SIM_NATIVE=off` `dotnet run --project unity/SimTests -c Release` ("save: 127 checks, 0 failed", "far beast: ok (9 checks)", exit 0), and afterwards no `kaiju_save_check_*` or `kaiju_far_beast_check_*` folder in `%TEMP%`

### F-032 The save and settings JSON parser has no nesting limit; a deeply nested file crashes the game
- **Severity:** Low (code). Row: Low, a crash from a file the player places, no data lost; no adjustment
- **Status:** ticketed: #687 (owner, close-out 2026-12-03)
- **Location:** `unity/Assets/Scripts/Sim/Runtime/Gd.cs::Kaiju.Sim.JSON.ParseString`, called through `unity/Assets/Scripts/GameLogic/Json.cs::Kaiju.Game.Json.Parse` by `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Slots` and `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::Kaiju.Game.PlayerSettings.ReadFile`
- **What:** The gd2cs runtime's JSON parser recurses once per nested array or object with no depth limit. A save or settings file nested a few thousand levels deep overflows the stack while the title screen reads the slots, and .NET ends the process on a stack overflow; no try/catch can stop it. Ordinary saves nest a handful of levels and parse fine. Reproduction: restricted file.
- **Impact:** The game closes at startup until the player removes the file. Only someone with write access to the player's own user folder can place it, nothing is lost or leaked, and the other slots are untouched on disk.
- **Recommendation:** Add a nesting limit to the gd2cs JSON runtime (or the generator that emits it) that fails the parse, so the slot shows as unreadable like any other malformed save. The director rated it Low on 2026-12-03 and placed the fix in the generator/runtime, not now. Not applied: intake records only.
- **Surfaced in:** intake:testing-owasp
- **Tests:** none: an in-process stack overflow ends the test process, so SimTests cannot hold it; `unity/SimTests/OwaspCheck.cs::OwaspCheck.A05SaveParser` pins that a 500-deep file parses; evidence: a scratch console probe outside the repo against the built parser (restricted file)

## Test coverage

| ID | Characterization test | Intended-behavior test |
|----|-----------------------|------------------------|
| F-006 | `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.CityFall` | none: characterization only, no DESIGN.md twin (director ruling 2026-12-03) |
| F-007 | `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.Combo` | none: characterization only, no DESIGN.md twin (director ruling 2026-12-03) |
| F-008 | `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.TreeData` | none: characterization only, no DESIGN.md twin (director ruling 2026-12-03) |
| F-009 | `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.TreeData` | none: characterization only, no DESIGN.md twin (director ruling 2026-12-03) |
| F-010 | `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.Graphics` | none: characterization only, no DESIGN.md twin (director ruling 2026-12-03) |
| F-014 | `unity/SimTests/IntakeFeatureCampaignCheck.cs::IntakeFeatureCampaignCheck.NoiseLog` | `unity/SimTests/IntakeFeatureCampaignCheck.cs::IntakeFeatureCampaignCheck.NoiseLog` (expected-fail) |
| F-018 | `unity/SimTests/IntakeFlowFindingsCheck.cs::IntakeFlowFindingsCheck.Flags` (source scan) | BLOCKED: `IntakeFlowFindingsCheck.Flags` blocked row, needs a Unity player run with a bad flag (F-030) |
| F-019 | `unity/SimTests/IntakeFeatureCampaignCheck.cs::IntakeFeatureCampaignCheck.DemoNotEndedByConquest` | none: the owner has not ruled which demo end holds |
| F-020 | `unity/SimTests/IntakeFeatureRunCheck.cs::IntakeFeatureRunCheck.EndlessBanking` | `unity/SimTests/IntakeFeatureRunCheck.cs::IntakeFeatureRunCheck.EndlessBanking` (expected-fail), through the tuning pause rows |
| F-021 | `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.StatReaders` | `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.StatReaders` (expected-fail) |
| F-023 | `unity/SimTests/IntakeFeatureRunCheck.cs::IntakeFeatureRunCheck.SignatureNodes` | `unity/SimTests/IntakeFeatureRunCheck.cs::IntakeFeatureRunCheck.SignatureNodes` (expected-fail) |
| F-026 | `tools/lint/tests/test_owasp_ci.py::SupplyChain.test_F026_third_party_actions_pinned_by_tag_current`, `tools/lint/tests/test_owasp_ci.py::SupplyChain.test_F026_godot_download_has_no_checksum_current`, `tools/lint/tests/test_owasp_ci.py::SupplyChain.test_F026_pip_installs_not_exact_pinned_and_no_lockfile_current` | `tools/lint/tests/test_owasp_ci.py::SupplyChain.test_F026_third_party_actions_pinned_by_commit_sha_intended`, `tools/lint/tests/test_owasp_ci.py::SupplyChain.test_F026_godot_download_checked_against_a_pinned_hash_intended`, `tools/lint/tests/test_owasp_ci.py::SupplyChain.test_F026_every_pip_install_exact_pinned_intended` (strict expected-fail) |
| F-027 | `unity/SimTests/AuthorizationMatrixCheck.cs::AuthorizationMatrixCheck.ForcedGraphicsIsSaved` | none: characterization only, no intended twin (scope ruling 2026-12-03) |
| F-028 | `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.FirstLoadKey` | `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.FirstLoadKey` (expected-fail) |
| F-029 | `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.RampageTuning` | `unity/SimTests/IntakeFeatureParityCheck.cs::IntakeFeatureParityCheck.RampageTuning` (expected-fail) |
| F-031 | `unity/SimTests/SaveCheck.cs::SaveCheck.Run`, `unity/SimTests/FarBeastCheck.cs::FarBeastCheck.Run` (per-run folders) | none: fixed in test code |
| F-032 | none: an in-process stack overflow ends the test process; `unity/SimTests/OwaspCheck.cs::OwaspCheck.A05SaveParser` pins the safe depth | none |
