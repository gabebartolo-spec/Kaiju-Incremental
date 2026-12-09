# Unity port: handoff

Cap: 160 lines. Where the Godot to Unity port stands on 2026-12-09, written so that a fresh Claude, on another account
with only this repo, can carry on. Read it with `CLAUDE.md`, the "Unity port" section of `docs/ROADMAP.md`,
`docs/U6_SWITCH.md` and `unity/README.md`. Replace this file's contents when you hand the work on again.

## Where the port stands (main at da4e609)
- **U0 to U3: done.** The slice runs on HDRP. Unity's flames won (D-473). The sim is plain C#, bit for bit with Godot
  (`tools/unity/gd2cs.py`; after any `sim/` or `data/` change, run `bash tools/unity/regen_sim.sh`). Settle and water
  run on the plain DLL in `unity/native/`.
- **U4 (the rampage on screen): open, and only look polish is left (D-476).** The numbered list ran from item 3 to
  item 18 and is all merged (#623 to #640). Item 16, night lighting that follows the time, was skipped on purpose:
  players only get dusk (D-359), so it shows only in captures. Look polish (voxel AO, crease pass, soft smoke) waits
  for the director.
- **U5 (game flow): open.** Unity plays the whole loop with saves:
  - title (3 slots), settings, the creation lab, globe, loading, rampage (HUD, pause, photo mode, report), results,
    mission stub, tree, then demo end;
  - the old `save.json` is adopted into a slot (#643);
  - a rampage loads in about 12 s (#641), behind Godot's 7-stage meter and first-load note (#650, #651).

  Merged on 2026-11-26/27:
  - title smoke noise exactly as Godot's (#652, `Sim/GodotNoise.cs`, checked in `SimTests/NoiseCheck.cs`);
  - lab liquids and injector (#653);
  - lab pour stills (#654);
  - the genome helix and lightning in the dish (#655: `GameLogic/CreationGenome.cs`, `Game/Ui/CreationGenomeView.cs`).
- **U6 (parity and switch): open.** The CI part is done (#615). The plan is `docs/U6_SWITCH.md`. The director's
  playtest of both engines waits until U4 and U5 are done (D-485).

## Open items, in order
Done on 2026-12-08/09: the lab genome build check and the takeover fixes (#693, D-488), and #575, the croc's charge
(its baked frames were appended to main's clip file, because the charge's `.blend` is gone).
1. **Title screen against Godot: what is left.** Fixed on 2026-12-09:
   - far facades had no lit windows left of the world's centre (HLSL `fmod` keeps the sign where GLSL `mod` does
     not: `FacadeMod` in `Facade.hlsl`);
   - the bay streaks were half as wide as Godot's (Godot never sets the shader's `cell`, so it is 1.7);
   - `-flow-still` now takes the title on calm water, as `capture_title.gd --rest` does. A still taken mid-footstep
     shears the streaks into noise, which is what the older "streaks missing" readings saw.
   - See-through UI mixes as Godot's canvas does (D-489, `Game/Ui/UiSheet.cs`): the whole UI is drawn onto its own
     sheet in display (sRGB) units and laid over the frame there. The exit plate reads 98,98,100 against Godot's
     96,96,99 (it was 108,107,109). Every screen's dim layers and shadows are darker for it.

   Checked and equal at rest: the sky smog and the colossus glow (the older "2x too bright" reading did not
   reproduce). Left:
   - the bay streaks are whiter and their band bluer than Godot's, and Godot's thin orange line under them is
     missing;
   - on the low blocks left of the colossus, which windows are lit differs from Godot's and they are brighter
     (peak 120,99,75 against 94,78,59); right of centre the patterns agree.
2. **Croc colours and ground shading** against Godot: compared on 2026-12-09 and moved to the polish list (item 6)
   by the director ("All to polish list").
3. **The rest of the U5 screen-by-screen stills** (one per engine per screen). The lab's agar burn at the overload
   is ported (2026-12-09, `CreationDish.Agar`, as `creation_lab.gd` `_burn_agar`); both engines take an overload
   still at 95% of the takeover (`creation_overload` / `04b_overload`).
4. **U5 known gaps that are not bugs.**
   - Godot streams buildings (`building_stream.gd`). Unity bakes every site up front, and a faithful port was sized
     at about 800 lines, so it is deferred.
   - Unity saves to `Application.persistentDataPath`, not Godot's `user://`, and carries nothing over (D-490).
   - The far blur (DOF) ships at 0 (D-360).
5. **After the port: the look pass.** Apply dream-loop (https://github.com/achimala/dream-loop) to the game. The
   director has Gemini and Tripo for image generation. Any generated asset still goes through
   `docs/LICENSING_REGISTER.md` before it enters `assets/`. There is no runtime AI (hard rule 1).
6. **Polish list** (the director: port first, polish after).
   - The lab's injector is paler than Godot's: HDRP lamps fade 1/d², Godot's 1/d, and the key lamp is matched at the
     bench, so nearer things get more light. The director ruled "Leave it for polish" (2026-12-08). Routes: light
     layers with the injector's own key-lamp copy, or Godot's fade computed in `SliceLit`.
   - Below render scale 1.0 HDRP runs the STP upscaler, and `SliceLit` has no motion-vector pass, so moving things
     ghost (the lab now runs at full size, #693; the rampage still ghosts).
   - The FSR1 path has never run and is broken with the `AgxTonemap` custom pass.
   - Croc and ground against Godot (adult on the beach at dusk, median patch colours Godot / Unity): sand in sun
     147,140,107 / 135,130,97 and uneven in Unity; sand in the croc's shadow 67,72,58 / 79,84,67 (Unity's shadow is
     weaker); sky 102,103,97 / 125,126,114; road and sea agree. The croc shows separate pale-edged grey-olive cubes
     in Godot (`scenes/voxel_skin.gdshader`) and reads smooth, yellow-olive with orange belly stripes in Unity
     (cubes plus the fill mesh, `SliceSurface.hlsl`); its legs are darker than the body in Unity, lighter in Godot.
     The cause is not found yet.
   - The evolution tree's layout differs from Godot's (stills of 2026-12-09): the MENU and RAMPAGE buttons and the
     detail panel are several times larger and the tree is squeezed into the left third. The director: "Polish
     list".
   - The settings graphics preview (#701) draws its concrete blocks darker than Godot's (same corner, fire and road
     glow). The director: "Polish list" (2026-12-09). The cause is not found yet.
   - First rampage and loading against Godot (stills of 2026-12-09, #702): 2 s after the load Godot's croc is still
     rising from the sea (its HUD comes up at 3.3 s) while Unity's HUD is already up; the loading screen's
     background differs (it changes every load). The director: "Polish list".
7. Stale doc line: `unity/README.md` says the approved croc's export is on PR #579 "until it merges". #579 was
   closed without merging, so ask the director where the approved croc export lives before you rely on that line.

## How the work runs
- **The cloud session has no dotnet, Unity or Godot.** Write the code there and let CI check it:
  - `sim-csharp` runs `unity/SimTests` against Godot's logs (GameLogic and Sim only);
  - `project-lints`, `licence-register` and `doc-caps` run the lints;
  - the engine suites run on main only.
- **Before you push, run the lints you can:**
  - `bash tools/lint/check_cs.sh`, which covers:
    - complexity: methods ≤40 lines, cyclomatic complexity ≤12, new files ≤400 lines, baselined items may not grow
      (shrink the baseline with `--shrink` after a move);
    - magic numbers: `Sim/` is excluded and consts are exempt (`--update` shrinks the baseline);
    - `.meta` files: `fileFormatVersion: 2`, then `guid: <hex>`, with no trailing newline;
  - `python tools/lint/licence_register.py`;
  - `python tools/run_touched.py`.
- **For exactness ports, reuse the Godot copies, and cite the `.gd` file you port in the header:**
  - Godot's RNG: `Seeds.Make` (`Randf`, `RandfRange`);
  - `GodotSort.Sort`, the same order as Godot's sort;
  - `Vector2` in float32, with `FromAngle`;
  - `Gd.Roundi` (rounds half away from zero), `Floori`, `Clampf`, `Signf` and `TAU`.

  When no runtime is available, check against a C++ reference built with g++ from Godot's own sources (that is how
  `NoiseCheck.cs` got its golden values).
- **The PC (Windows, `C:/kt/`; worktrees in `../Kaiju-Incremental-wt/<topic>`).** Reach it with a Remote Control
  session only when the director has allowed PC use in his own words.
  - Windowed runs go through `bash C:/kt/gpu_slot.sh <command>`.
  - The player build is `SliceBuild.BuildRampage` (batch mode) to `unity/Build/KaijuRampage.exe`. The release zip is
    `tools/unity/build_release.py` (it never uploads).
  - `-flow-smoke` plays the whole loop (`-flow-continue` adds the second process). `-flow-still <dir>` writes a
    1080p PNG per screen. The rampage flags are `-rampage-*` (time, seed, stage and so on: see `GameFlow.cs`).
    `-quiet-window` keeps the window off the screen.
  - Shots live in `C:/kt/shots/<topic>/`.
- **Keep PC use light (the director's rules):**
  - one build or run at a time, and nothing left running in the background;
  - after each PR, delete its temporary builds and stills;
  - stop if C: drops under 30 GB;
  - delete only obsolete Kaiju dev files;
  - don't touch the casc bridge.

  He stopped PC use twice on 2026-11-26 over heavy use. It is paused now: wait until he asks again.
- **Gotchas.**
  - Unity stills taken before #645 (2026-11-26) are too bright: sRGB was encoded twice, so darks lift and reds turn
    salmon. Retake those before comparing numbers. His own window screenshots are true.
  - Binary `.kclip` files can't be merged. Any two PRs that rebake the same clip file conflict, so rebake one on top
    of the other.
  - `docs/STATUS.md` is generated by `python tools/status.py` and needs `gh` for the PR lists. In a session without
    `gh`, a shim that feeds it the same JSON from the GitHub API works (done in #656).

## Working with the director (Baggins)
- **Blocked on him:** any approval, permission prompt, choice or PC access. Post a decision card, never just a
  sentence. After he acts, check that the work actually started (for example the Remote Control status) and say so.
  A card once sat unapproved for 2 hours after "ok go", and he was rightly angry.
- **Act fast and directly** on urgent asks; don't relay through slow hops. Don't check in for progress.
- **Merge your own PRs when CI is green** (he said "keep working, stop checking in" on 2026-11-26). One PR per
  change, using the template's headings, with the evidence in the body.
- **Reuse existing captures and stills** before shooting new footage. Don't ask him to describe a visual bug you can
  see in a capture yourself. Never guess at a visual: show it and ask.
- **Don't react with the eyes emoji** on his messages. He is in Australia/Sydney.
