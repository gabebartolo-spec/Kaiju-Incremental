---
command: intake:document-security
verified: 4d2bf1e4
sources:
  - unity/Assets/Scripts/GameLogic/UserDir.cs
  - unity/Assets/Scripts/GameLogic/SaveFile*.cs
  - unity/Assets/Scripts/GameLogic/PlayerSettings.cs
  - unity/Assets/Scripts/GameLogic/KeyBinds.cs
  - unity/Assets/Scripts/GameLogic/SettingsLanguage.cs
  - unity/Assets/Scripts/GameLogic/FeedbackReport.cs
  - unity/Assets/Scripts/GameLogic/Json.cs
  - unity/Assets/Scripts/Game/GameFlow.cs
  - unity/Assets/Scripts/Game/SettingsApply.cs
  - unity/Assets/Scripts/Game/Screens/FeedbackPanel.cs
  - unity/Assets/Scripts/Game/Screens/FeedbackKeys.cs
  - unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs
  - unity/Assets/Scripts/Game/XInput.cs
  - unity/Assets/Scripts/Game/QuietWindow.cs
  - unity/Assets/Scripts/Native.cs
  - unity/Assets/Scripts/Sim/Runtime/Native.cs
  - unity/Assets/Scripts/Rampage/RampageGame.cs
  - unity/Assets/Scripts/SliceGame.cs
  - unity/native/*.cpp
  - unity/native/build.bat
  - tools/unity/build_release.py
  - tools/unity/check_core.py
  - tools/lint/licence_register.py
  - tools/build_release.py
  - .github/workflows/*.yml
  - .github/actions/*/action.yml
  - .gitleaks.toml
  - autoload/player_settings.gd
  - autoload/key_binds.gd
  - scenes/facade_bake.gd
related: [architecture/external-integrations.md, architecture/data-model.md, architecture/api-reference.md, domain/user-model.md, domain/features.md, security/authorization.md, operations/configuration.md, system-description.md]
---
# Security Mechanisms

Kaiju Incremental is one local process: the Unity player (`KaijuRampage.exe`) or, as the reference, the Godot game. It has no server, no account and no network code ([external-integrations.md](../architecture/external-integrations.md), Runtime check). The one principal is whoever launches the exe under the current Windows user. The only boundary the game sits behind is that user account's file permissions on `Application.persistentDataPath`, which `GameFlow.Boot` sets as the player folder. Every check inside the process is therefore input hardening or crash containment, never access control: nothing in the game is authoritative against the person running it. The controls that do guard a boundary are in CI, between GitHub's runners and whoever opens a pull request.

This doc covers the mechanisms. The principal, the save gates as preconditions and the access matrix over every operation are in [authorization.md](./authorization.md).

**Sources of truth (read these if this doc and the code disagree):**
- `unity/Assets/Scripts/GameLogic/UserDir.cs::Kaiju.Game.UserDir`: every read and write in the player folder.
- `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile` and `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::Kaiju.Game.PlayerSettings.LoadSaved`: how saved files are read back.
- `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative` and `unity/Assets/Scripts/Native.cs::Native`: the native DLL boundary.
- `.github/workflows/*.yml`, `.github/actions/*/action.yml`, `.gitleaks.toml`: CI permissions, downloads and the secret scan.
- `tools/lint/licence_register.py` and `tools/unity/build_release.py::build`: the licence gate and the release build.

> Related: the player and its save slot, including the blocking states and the title's save gate, are in [user-model.md](../domain/user-model.md). The files' fields and folders are in [data-model.md](../architecture/data-model.md). The command-line flags are in [api-reference.md](../architecture/api-reference.md). Outside services, downloads and credentials are in [external-integrations.md](../architecture/external-integrations.md). The game rules the save drives are in [features.md](../domain/features.md).

## Defense layers at a glance

| Layer | Where | Authoritative? | Enforced |
|---|---|---|---|
| Atomic file write | `unity/Assets/Scripts/GameLogic/UserDir.cs::Kaiju.Game.UserDir.WriteText` | n/a: crash safety | every save and settings write |
| Non-throwing JSON read | `unity/Assets/Scripts/GameLogic/Json.cs::Kaiju.Game.Json.Parse`, `::Kaiju.Game.Json.ParseDict` | n/a: crash containment | every save load |
| Save version gate and title plates | `unity/Assets/Scripts/GameLogic/SaveFile.cs::Kaiju.Game.SaveFile.Migrate`, `unity/Assets/Scripts/GameLogic/TitleMenu.cs::Kaiju.Game.TitleMenu.PlateOff` | UX-only, on the title ([user-model.md](../domain/user-model.md)) | on load; on the title |
| Settings clamps and allow-lists | `unity/Assets/Scripts/GameLogic/PlayerSettings.cs::Kaiju.Game.PlayerSettings.LoadSaved`, `unity/Assets/Scripts/GameLogic/KeyBinds.cs::Kaiju.Game.KeyBinds.Read`; Godot `autoload/player_settings.gd::load_saved`, `autoload/key_binds.gd::read` | n/a: input hardening | once at boot |
| Godot facade cache read | `scenes/facade_bake.gd::_read_cache` | n/a: input hardening | when a city's facades load |
| Feedback report, local only | `unity/Assets/Scripts/GameLogic/FeedbackReport.cs::Kaiju.Game.FeedbackReport.Write` | n/a | when the player sends a report |
| Shell hand-offs | `unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs::DemoEndScreen.Opener`, `unity/Assets/Scripts/Game/Screens/FeedbackKeys.cs::FeedbackKeys.OpenFolder` | n/a | on a button press |
| Native DLL probe | `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative.Available`; none for `Native` | n/a: fallback | first sim call |
| Native output caps | `unity/native/kaiju_core.cpp::kc_carve_sphere`, `::kc_islands`, `::kc_topple`, `::kc_debris` | n/a: memory safety on output | every call |
| Command-line flags | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake`, `unity/Assets/Scripts/Game/SettingsApply.cs::SettingsApply.ReadFlags`, `unity/Assets/Scripts/Game/GameFlow.cs::GameFlow.Boot`, `unity/Assets/Scripts/SliceGame.cs::SliceGame.Awake` | none: any launcher may set them | at start |
| CI token scope | `permissions:` in each `.github/workflows/*.yml` | yes, enforced by GitHub | every workflow run |
| Secret scan | `.github/workflows/lint.yml` job `gitleaks`, `.gitleaks.toml` | yes, a required check on a PR | every pull request |
| Licence register lint | `tools/lint/licence_register.py`, `.github/workflows/lint.yml` job `licence-register`, `tools/unity/build_release.py::build` | yes for its three roots (F-025) | every pull request; the Unity release |
| Upload gate | `tools/build_release.py::push` | yes, the script stops without both credentials | manual Godot release only |

## Authentication and verification gates

Not present. The game has no accounts, sign-in, verification or session ([user-model.md](../domain/user-model.md), Identity). The save slot belongs to whoever runs the game under that Windows user. The director has ruled that the unsigned save is the player's own: editing it changes only that player's progress.

## Tokens

The system issues no token of any kind.

| Token | Issued by | Expiry | Single use | Bound to user | Bound to purpose | Voided by | Finding |
|---|---|---|---|---|---|---|---|
| none | n/a: the game has no accounts, sessions, links or codes, and no tool in the repo mints one | n/a | n/a | n/a | n/a | n/a: there is no password, blocking state of an account, logout or role | none |

The credentials the project is given (GitHub's `github.token` in CI, `BUTLER_API_KEY`, the Unity licence) are listed under Secrets.

## Input and field validation

Everything below reads files in the player folder or the install folder. Both are writable by the person running the game, so these checks keep the game from crashing on a bad file; they don't stop anyone from changing their own data.

**Save slots.** `SaveFile.LoadGame` reads with `UserDir.ReadText` (an empty string when the file is missing or locked) and parses with `Json.ParseDict`. `Json.Parse` catches `FormatException`, `IndexOutOfRangeException` and `ArgumentException` and returns nil, so a file that isn't a JSON object loads as `{}`. `SaveFile.Migrate` refuses a `version` above 6 or below 1, which also gives `{}`, and the title shows the slot as UNREADABLE. Field values aren't checked on load or on write: `SaveFile.SaveGame` stamps `version` and writes whatever the dictionary holds. Typed reads go through `Num.F` and `Num.I` (`unity/Assets/Scripts/Sim/Game/Num.cs::Kaiju.Sim.Num.F`), which turn a string, bool or anything else into a number instead of throwing. The save gate and where it is enforced are in [user-model.md](../domain/user-model.md), Completeness and validation rules.

**Settings (`settings.json`).** `PlayerSettings.LoadSaved` reads through `PlayerSettings.ReadFile`, which catches every exception and treats a broken file as a first start. Each section must be a dictionary (`PlayerSettings.Part`), and each value is cut back to what the game allows:

| Setting | Rule |
|---|---|
| `volume` | clamped to 0..1 |
| `sfx_volume`, `camera_motion` | negative means the tuning default (-1), else clamped to 0..1 |
| `ui_scale` | must match one of `UI_SCALES` within 1e-6, else the first |
| `fps_cap` | kept only when `display.version` is current and the value is in `Caps()`, else -1 |
| `graphics` | renamed through tuning `display.graphics_renamed`, kept only when in `Levels()`, else "" (the default) |
| `time_of_day`, `weather` | `TimeOfDay.Clean`, `Weather.Clean`: unknown values become Random |
| booleans | true only when the stored value is `true` (`rumble`, `gore`: on unless the stored value is `false`) |
| `language` | stored as given; `SettingsLanguage.Code` uses it only when it is one of the shipped codes |
| `bindings` | `KeyBinds.Read`: unknown actions, slots other than keys or pad, and inputs `KeyBinds.Valid` rejects are skipped; duplicates are dropped |

Godot's `autoload/player_settings.gd::load_saved` applies the same rules to `settings.cfg`, read with `ConfigFile.load`. Whether Godot 4.7.2's `ConfigFile` parser can build objects from a crafted `settings.cfg` is unknown.

**Godot facade cache.** `scenes/facade_bake.gd::_read_cache` reads `user://facade_cache/<key>.bin` with `FileAccess.get_var()`, whose object decoding is off by default. It drops anything other than a four-item array that starts with `FORMAT`.

**Data and slice files.** Content is read from `StreamingAssets/res/data` (`GameFlow.DataRoot`). The JSON schemas under `data/` run in CI lint only; nothing validates content at run time. When `res/data` is missing, `GameFlow.DataRoot` and `RampageGame.DataRoot` fall back to the folder two levels above `KaijuRampage_Data`. `tools/unity/build_release.py::stage` refuses to package a build without `res/data`.

**Native core.** The `kc_*` functions write at most `cap` (or `out_cap`, `size_cap`) items into their output buffers (`kc_carve_sphere`, `kc_islands`, `kc_topple`; `kc_debris` takes `min(n, cap)`). The grid sizes `w`, `h`, `d` and the input arrays come from the managed caller and the baked slice files, and the C++ side can't check them against the buffers' real lengths.

**Feedback text.** The report's text box is capped at tuning `feedback.max_chars` (4000) characters (`FeedbackPanel.TextBox` sets `characterLimit`). The text goes into `report.txt` as typed.

**Command-line flags.** Flags are read where they are used, with no registry, by design (D-486, [Open question 2](../intake-findings.md#open-questions)) and no gating to development builds: no `Debug.isDebugBuild` or `DEVELOPMENT_BUILD` check exists under `unity/Assets/Scripts`, so the shipped player honours every flag. `-rampage-clip`, `-rampage-stats` and `-rampage-scout` take a path and write there. A bad numeric value throws (F-018). The full list is in [api-reference.md](../architecture/api-reference.md).

## Rate limiting and quota

Not present. The game has no requests to limit.

## Content moderation

Not present. The only free text is the feedback report, which is written to the player's own disk and never sent ([data-model.md](../architecture/data-model.md), Feedback reports).

## Secrets and attestation

Credentials, by name only:

| Credential | Supplied by | Used in |
|---|---|---|
| `GH_TOKEN` | set from `github.token`, GitHub's per-run token | `.github/workflows/tests.yml` step "Pick the suites" (`tools/ci_select_suites.py`) |
| `BUTLER_API_KEY` | the developer's environment; butler reads it itself | `tools/build_release.py::push` |
| Unity licence | the build PC's Unity install | `tools/unity/build_release.py::build` |
| `gh` login | the developer's `gh auth login` | the `gh` scripts in [external-integrations.md](../architecture/external-integrations.md) |

No workflow references `secrets.`. Every workflow sets `permissions: contents: read`; `tests.yml` adds `pull-requests: read` and `actions: read`. No workflow runs on `pull_request_target` or `workflow_run`. Dispatch inputs reach shell steps through `env:` (`capture.yml`, `pacing.yml`), and `pacing.yml` checks `species` and `runs` against fixed values before use.

The secret scan is gitleaks 8.30.1, downloaded and checked against `GITLEAKS_SHA256`, run over the PR's commit range (`--log-opts="$BASE..$HEAD"`) with the default rules plus two of the project's own in `.gitleaks.toml`: `kaiju-test-secret`, a planted marker that proves the scan fires, and `kaiju-generic-sk-key`, a high-entropy `sk-` key. It scans pull requests only, not pushes to main or the full history.

The Godot editor and export templates are downloaded in CI with no checksum, and third-party actions are pinned by tag (F-026).

Attestation, anti-tamper and code signing: not present. The repo shows no signing step for `KaijuRampage.exe` or `kaiju_core.dll`, and no integrity check on the save, the settings or the install folder.

**Native DLL supply.** The managed code loads `kaiju_core` by bare name (`Native.L`, `KaijuNative.Dll`). The DLL is git-ignored and built on a PC by `unity/native/build.bat`. CI builds its own copy and checks it with `tools/unity/check_core.py` (`unity.yml` `sim-csharp`). The release build packages whatever DLL is on the build PC (F-024). Which folders the Unity player searches for it is engine behaviour, unknown from the repo.

**Licence gate.** `tools/lint/licence_register.py` fails a PR when a file under `assets/`, `unity/Assets/` or `unity/native/` matches no CLEARED or DEV ONLY row of [LICENSING_REGISTER.md](../LICENSING_REGISTER.md); with `--release` it also fails on DEV ONLY and pending files, and `tools/unity/build_release.py::build` runs it that way before every Unity release. `tools/` is outside its roots (F-025).

**Upload gate.** `tools/build_release.py::push` runs only with `--push`, `butler` on `PATH` and `BUTLER_API_KEY` set, and stops otherwise. The Unity release script has no upload step.

## Abuse controls

Not present. There are no other players to report, block or mute.

## Deny-by-default

Inside the game, not present: any flag, save value or settings value is accepted as far as the rules above allow, and nothing is reserved for a privileged path. Two closed lists exist:

- **CI token scope.** Each workflow declares its `permissions:`, so the token gets only what is listed.
- **Licence register.** A file under the three roots with no CLEARED or DEV ONLY row fails the lint; anything not listed is refused.

## Gotchas for implementers

1. **No in-game check is a security boundary.** The player can edit every file the game reads. Treat the save, settings and data checks as crash containment, and don't add a feature that trusts them to protect anything.
2. **A bad save never throws; a bad flag does.** `Json.Parse` and `PlayerSettings.ReadFile` swallow parse errors, while `RampageGame.ArgInt` and the `float.Parse` calls don't (F-018).
3. **The release player honours every developer flag.** That includes the flags that write files to a path the launcher names. A new flag ships the moment it is added.
4. **The save gate is UX-only.** `TitleMenu.PlateOff` refuses CONTINUE on the title; `GameFlow.ContinueSlot` doesn't re-check ([user-model.md](../domain/user-model.md), Gotcha 1).
5. **The views' native calls have no fallback.** `KaijuNative.Available` lets the sim fall back to C#, but `Native` throws `DllNotFoundException` on its first call when the DLL is missing ([external-integrations.md](../architecture/external-integrations.md), Gotcha 6).
6. **The native core trusts its sizes.** Output buffers are capped; grid sizes aren't checked against input buffers. Keep the managed side and the slice bake in agreement.
7. **The shipped DLL isn't checked.** Build it with `unity/native/build.bat` and run `tools/unity/check_core.py` before a release; the script won't (F-024).
8. **The secret scan covers pull requests only.** A push straight to main isn't scanned. `CLAUDE.md` says main requires checks, so changes arrive by PR, but the branch protection itself isn't visible in the repo.
9. **The licence lint doesn't see `tools/`** (F-025).

## Considered and not raised

- **Hand-edited saves or settings, including a crafted file that crashes the game.** The director ruled that the unsigned save is the player's own ([user-model.md](../domain/user-model.md), Gotcha 8). A crash from your own file harms only yourself.
- **Path-writing flags and developer flags in the release player.** Only the person launching the exe can set them, so no boundary is crossed.
- **DLL search-order planting.** Placing a DLL where the player loads it needs write access to the game folder, which already allows replacing the exe.
- **Godot `ConfigFile` object parsing.** Unknown for 4.7.2, and `settings.cfg` is the player's own file.
- **The data-root fallback.** `tools/unity/build_release.py::stage` checks that `res/data` ships, so a release build never falls back.

## Accuracy audit

2026-12-03, against `4d2bf1e4` on `intake/2026-12-03`.

- **Topology and network:** taken from [external-integrations.md](../architecture/external-integrations.md), Runtime check, and not re-derived. `GameFlow.Boot` read for the player folder and `GameFlow.DataRoot`, `RampageGame.DataRoot` for the data root.
- **Files:** `UserDir` read in full; `Json.Parse`, `Json.ParseDict`, `SaveFile.SaveGame`, `LoadGame`, `Migrate` read; `PlayerSettings.LoadSaved`, `ReadFile`, `Part`, `UnitOrDefault`, `ScaleAt`, `KeyBinds.Read`, `SettingsLanguage.Code` and `Num.F` read in full; Godot `autoload/player_settings.gd::load_saved`, `autoload/key_binds.gd::read`, `scenes/facade_bake.gd::_read_cache` read.
- **Feedback:** `FeedbackReport.Write`, `FreeFolder`, `FeedbackPanel.TextBox`, tuning `feedback.max_chars` (4000) and `demo.feedback_url` read; `FeedbackKeys.OpenFolder` and `DemoEndScreen.Opener` checked.
- **Native:** every `DllImport` in `Native.cs`, `Sim/Runtime/Native.cs`, `XInput.cs`, `QuietWindow.cs` listed; `KaijuNative.Probe` read; the `cap` checks in `kaiju_core.cpp` grepped and read; `unity/.gitignore` and `git ls-files unity/Assets/Plugins` confirm the DLL is untracked.
- **Flags:** `git grep` for `GetCommandLineArgs`, `isDebugBuild` and `DEVELOPMENT_BUILD` under `unity/Assets/Scripts`; the path flags read in `RampageGame.Awake`.
- **CI:** each workflow's `on:` and `permissions:` read; every `secrets.`, `github.token`, `${{ inputs.` and `curl` hit read; the gitleaks job and `.gitleaks.toml` read.
- **Release and licence:** `tools/unity/build_release.py::build` and `::stage`, `tools/lint/licence_register.py` (`ROOTS`, the file listing), `tools/build_release.py::push` read; `git ls-files tools` inventoried.
- **Tokens:** searched for anything that mints a token, link or code in `unity/Assets/Scripts`, `autoload/`, `scenes/`, `sim/` and `tools/`; none found.
- **Not checked:** `tools/capture/` (capture-gate hook; `capture.yml` was read for its trigger, permissions and `env:` only); GitHub branch protection and repository settings; a built player, including where Unity resolves `kaiju_core` and whether Godot's `ConfigFile` builds objects. No network call was made.
- **Human-voice pass:** by hand.
- **Findings raised:** F-024, F-025, F-026.
- **2026-12-03, `intake:document-authorization`:** the intro said the companion authorization doc had not been written; it now links to [authorization.md](./authorization.md). No other claim changed.
