---
command: intake:create-onboarding
verified: eb0e36a3
sources: []
related: []
---
# Kaiju Incremental Documentation

Kaiju Incremental is a single-player action game: you play a kaiju, flatten a voxel city in short rampages, eat biomass and spend it on an evolution tree. These docs describe the Unity 6000.3.23f1 HDRP port (`unity/`, `tools/unity/`, `unity/native/`; C# game code, a .NET 10 test runner and a native `kaiju_core.dll`) as the system. The Godot 4.7.2 GDScript game in the rest of the repo is the reference it ports from (D-470, D-472).

## Quickstart

Prerequisites, environment variables and build profiles live in [operations/configuration.md](operations/configuration.md) ("Local dev setup", "Scripts", "Build / deploy profiles"). The lines below are the commands in the order you need them; each one's details are in that doc.

**Prerequisites:** Unity 6000.3.23f1, .NET 10, Python 3.11 or newer, Git LFS, bash and Visual Studio with the C++ tools (see [configuration.md](operations/configuration.md#local-dev-setup)).

**Install and run the Unity port** (from the repo root, in bash):

1. `git lfs pull` fetches the LFS files (the fonts the build copies are among them).
2. `cmd //c 'unity\native\build.bat'` builds `kaiju_core.dll` into `unity/Assets/Plugins/x86_64/` (git-ignored).
3. `bash tools/unity/bake_slice.sh assets/kaiju/reptilian_adult` writes the git-ignored `unity/Assets/StreamingAssets/slice/`, as CI does. `KAIJU_CROC` can name the croc instead.
4. Open `unity/` in the Unity editor and press Play; the editor reads `data/` from the repo.
5. `KAIJU_CROC=assets/kaiju/reptilian_adult python tools/unity/build_release.py` bakes, builds (`SliceBuild.BuildRampage`), stages and zips a player into `dist/`. It never uploads.

**Checks:**

- C# sim and golden replays, as CI's `sim-csharp` job runs them: `SIM_LOG_TEXT=<existing dir> SIM_NATIVE=on dotnet run --project unity/SimTests -c Release`, then `SIM_NATIVE=off dotnet run --project unity/SimTests -c Release --no-build`. `on` fails at once without the DLL from step 2.
- C# lints: `bash tools/lint/check_cs.sh`.
- Data schemas: `python tools/lint/data_schemas.py`.
- Type check: `bash tools/unity/typecheck.sh`. It needs a `unity/Library` the editor has filled once, so it can't run on a fresh clone.
- Before a push: `python tools/run_touched.py` (`--list` shows what it picked) runs the suites nearest the change, SimTests included.

**Godot reference:**

- Play: open the repo folder in Godot 4.7.2 and press F5 ([README.md](../README.md)). On the development PC, windowed Godot runs go through `bash C:/kt/gpu_slot.sh <command>`, a script outside the repo ([CLAUDE.md](../CLAUDE.md), D-376).
- Tests: `GODOT=<godot console exe> tools/run_tests.sh` runs every Godot suite; [tests/README.md](../tests/README.md) lists them.
- Release: `python tools/build_release.py` exports and zips the Godot game. Its `--push` upload needs `BUTLER_API_KEY`; no other command here needs a secret.

## Project structure

The Unity port lives in `unity/` (game code under `unity/Assets/Scripts/`, the dotnet test runner in `unity/SimTests/`, the native core in `unity/native/`) with its tooling in `tools/unity/`. Shared content and balance sit in `data/`, and the Godot game it ports from fills `sim/`, `autoload/`, `scenes/` and `tests/`. [architecture/file-tree.md](architecture/file-tree.md) maps every area and says where new code goes.

## Documentation index

### Architecture

- [File Tree](architecture/file-tree.md): every top-level area, Unity first, with the assemblies, the generated C# sim, placement rules and gotchas.
- [Data Model](architecture/data-model.md): the save slot (v6), settings, content data files, the slice files the port reads and the sim's run results.
- [API Reference](architecture/api-reference.md): the `kaiju_core.dll` C entry points, the sim's lifecycle and event stream, launch flags, editor entry points and game-flow operations (OP-001 to OP-096).
- [External Integrations](architecture/external-integrations.md): runtime, build, CI and tooling dependencies; the game makes no network request.

### Domain

- [Features](domain/features.md): what the Unity port does today, area by area, with its state machines and invariants.
- [Player Model](domain/user-model.md): the one local player, save slots and their states, and every write to a slot.
- [Glossary](domain/glossary.md): game and code terms, with the words that mean more than one thing.

### Security

- [Security Mechanisms](security/security.md): what protects saves, settings, the native DLL, launch flags and the CI pipeline.
- [Authorization and Access Control](security/authorization.md): why there is no authorization layer, and the state checks each operation makes instead.

### Flows

- [User Flows](flows/user-flow.md): the game-flow states and seven journeys from the title screen to the demo end.

### Operations

- [Configuration](operations/configuration.md): data and tuning files, player settings, launch flags, environment variables, build profiles, CI workflows and scripts.
- [Analytics Events](operations/analytics-events.md): the game sends no analytics; what looks like telemetry and why it isn't.

### Intake records

- [Intake Findings](intake-findings.md): every issue intake found (F-001 onward), their severities, and the open questions.
- [Existing Docs](intake-existing-docs.md): the docs the project had before intake, checked against the code.
- [Intake Checklist](intake-checklist.md): the intake run, item by item, with the evidence for each.

### Owner docs

| Doc | Status |
|-----|--------|
| [CLAUDE.md](../CLAUDE.md): working rules for every session | owner-written; open findings F-025 |
| [README.md](../README.md): the Godot game, how to play and test it | owner-written; open findings none |
| [unity/README.md](../unity/README.md): building the Unity slice | owner-written; open findings F-001 |
| [tests/README.md](../tests/README.md): the Godot test suites | owner-written; open findings F-002 |
| [HANDOFF.md](HANDOFF.md): Unity port state, PC workflow and working rules | owner-written; open findings F-003 |
| [U6_SWITCH.md](U6_SWITCH.md): what leaves main when Godot retires | owner-written; open findings none |
| [LICENSING_REGISTER.md](LICENSING_REGISTER.md): third-party assets and their clearance | owner-written; open findings F-025 |
| [data/schemas/README.md](../data/schemas/README.md): the data files and their schemas | owner-written; open findings none |
| [release/checklist.md](release/checklist.md): the release steps | owner-written; open findings F-005 |
| [tools/release/README.md](../tools/release/README.md): the release smoke run | owner-written; open findings none |
| [DESIGN.md](DESIGN.md): the game's design and intent | owner-written; open findings F-006, F-007, F-008, F-009, F-010, F-019 |
| [ROADMAP.md](ROADMAP.md): the roadmap rows | owner-written; open findings none |
| [VFX_STYLE.md](VFX_STYLE.md): the Godot effects style guide | owner-written; open findings F-004 |
| [DECISIONS.md](DECISIONS.md): the rulings log (D-n) | owner-written; open findings none (not audited) |
| [STATUS.md](STATUS.md): the PR board, generated by `python tools/status.py`, never edited by hand | owner-written; open findings none (not audited) |
| [provenance/music.md](provenance/music.md), [provenance/sfx.md](provenance/sfx.md), [provenance/tripo.md](provenance/tripo.md): asset sources | owner-written; open findings none (not audited) |
| [release/itch_page.md](release/itch_page.md), [release/steam-ai-disclosure.md](release/steam-ai-disclosure.md): store copy | owner-written; open findings none (not audited) |
| [tools/cascadeur/ado_neck/README.md](../tools/cascadeur/ado_neck/README.md), [tools/cascadeur/ado_rise/README.md](../tools/cascadeur/ado_rise/README.md), [tools/kaiju_skin/helper_fit/README.md](../tools/kaiju_skin/helper_fit/README.md): art tool notes | owner-written; open findings none |
| Historical folders: [archive/](archive/), [research/](research/), [drafts/](drafts/), [audits/](audits/), [superpowers/plans/](superpowers/plans/), [audio/](audio/) | owner-written; open findings none (not audited) |

## Where to start

1. [CLAUDE.md](../CLAUDE.md) for the project's working rules.
2. [HANDOFF.md](HANDOFF.md) for where the Unity port stands and how the PC is used.
3. The Quickstart above, to build the DLL, bake the slice and run the checks.
4. [architecture/file-tree.md](architecture/file-tree.md) to find your way around.
5. [domain/features.md](domain/features.md) and [flows/user-flow.md](flows/user-flow.md) for what the game does, with [DESIGN.md](DESIGN.md) for what it is meant to do.
6. [operations/configuration.md](operations/configuration.md) for data, tuning, flags and builds.
7. [architecture/api-reference.md](architecture/api-reference.md), then [architecture/data-model.md](architecture/data-model.md).
8. [domain/glossary.md](domain/glossary.md) when a term is unclear.
9. [security/security.md](security/security.md) and [security/authorization.md](security/authorization.md).
10. [intake-findings.md](intake-findings.md) for the known gaps between the docs and the code.

## Accuracy audit

2026-12-03, against `eb0e36a3`.

- **Commands:** each is grounded in a script or in CI; none was run in this item. `build.bat`, the two SimTests runs (with `SIM_LOG_TEXT` and `SIM_NATIVE`) and `bake_slice.sh assets/kaiju/reptilian_adult` match `.github/workflows/unity.yml` (job `sim-csharp`); the two env vars are read in `unity/SimTests/Program.cs::Program.Main`. `git lfs pull` and `KAIJU_CROC` come from `tools/unity/build_release.py::build`, which runs the Unity build through `unity/Assets/Editor/SliceBuild.cs::SliceBuild.BuildRampage`. `check_cs.sh`, `data_schemas.py`, `run_touched.py` and `run_tests.sh` (its `GODOT` variable) were read from their headers. The type check's need for `unity/Library` is in `tools/unity/typecheck/Typecheck.csproj`. `BUTLER_API_KEY` is read only by `tools/build_release.py::push`. `C:/kt/gpu_slot.sh` is outside the repo and unverified.
- **Links:** every linked path was checked with `test -e` at `eb0e36a3`; `system-description.md` and `specs/` don't exist yet and are not linked.
- **Owner docs:** open finding ids come from each finding's Location and What lines in [intake-findings.md](intake-findings.md); tiers follow [intake-existing-docs.md](intake-existing-docs.md).
- **Not restated:** prerequisites, env vars, profiles and CI jobs stay in [configuration.md](operations/configuration.md).
- **Findings raised:** none.
