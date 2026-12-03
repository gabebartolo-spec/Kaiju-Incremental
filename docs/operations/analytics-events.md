---
command: intake:document-analytics
verified: d3819ad0
sources:
  - unity/Packages/manifest.json
  - unity/Packages/packages-lock.json
  - unity/ProjectSettings/ProjectSettings.asset
  - unity/ProjectSettings/UnityConnectSettings.asset
  - unity/Assets/Scripts/Game/Sfx.cs
  - unity/Assets/Scripts/Rampage/RampageGame.cs
  - autoload/event_bus.gd
related: [architecture/external-integrations.md, architecture/api-reference.md, operations/configuration.md, system-description.md]
---
# Analytics Events

Kaiju Incremental has no product analytics. Neither the Unity port (the system) nor the Godot game (the reference) has an analytics provider, an emit wrapper, an event definition or an identity call, so this catalog is empty. The rest of this page gives the evidence and says what the nearby event streams and logs are, so nobody takes them for telemetry.

**Sources of truth (read these if this doc and the code disagree):**
- `unity/Packages/manifest.json` and `unity/Packages/packages-lock.json`: no analytics package is installed.
- `unity/ProjectSettings/UnityConnectSettings.asset`: every Unity cloud service is off.
- Emit wrapper, event definition, identify call site: none exist.

> Crash and error telemetry: none. Unity cloud crash reporting is off, and the only setting that may still reach Unity is `submitAnalytics` (F-016, see [external-integrations.md](../architecture/external-integrations.md)). Local logs are listed under "Related in-process events and local logs" below. They are out of scope for this catalog.

## Setup and enablement

None. There is nothing to load, initialise or gate:

- **No SDK.** The Unity manifest and lock name no `com.unity.analytics`, `com.unity.services.*` or third-party analytics or crash package. The full package list is in [external-integrations.md](../architecture/external-integrations.md).
- **Unity services off.** `UnityConnectSettings.asset` has `m_Enabled: 0` for Unity Connect, `UnityAnalyticsSettings`, `InsightsSettings`, `PerformanceReportingSettings`, Ads and Purchasing, and `m_EnableCloudDiagnosticsReporting: 0` for crash reporting. `ProjectSettings.asset` has empty `cloudProjectId` and `organizationId`, `cloudEnabled: 0` and `enableCrashReportAPI: 0`.
- **One open setting.** `ProjectSettings.asset` has `submitAnalytics: 1`. The repo can't show what a built player sends because of it. That is F-016 and [Open question 1](../intake-findings.md#open-questions); [configuration.md](configuration.md) lists the setting.
- **No code.** No script under `unity/Assets`, `autoload/`, `scenes/`, `sim/`, `native/` or `unity/native/` calls an analytics, telemetry or crash-report API. The game's only outbound hand-offs are the two shell openers in [external-integrations.md](../architecture/external-integrations.md).
- **Godot reference.** No analytics code or setting in `project.godot`, `export_presets.cfg` or the scripts.

There is no consent screen, opt-out, sampling or dev-versus-release switch, because there is nothing to switch.

## Event catalog

No analytics events are defined or emitted. The table is left empty on purpose.

| Event | When it fires | Params | Call site(s) |
|---|---|---|---|

0 defined events, 0 emit call sites. There is nothing defined-but-never-fired and nothing fired-but-undefined.

## Identity, properties, and screen/page logging

None. The game has no accounts, user id, device id, session id, user properties or screen-view logging. The player is identified by nothing beyond the local save slot ([data-model.md](../architecture/data-model.md)).

| Wrapper | Purpose | Status |
|---|---|---|

## Related in-process events and local logs

These look like telemetry at first glance. None of them leaves the player's machine.

| Item | What it is | Why it is not analytics | Owner doc |
|---|---|---|---|
| Sim event stream (OP-031) | The events `unity/Assets/Scripts/Sim/Game/RampageSim.cs::Kaiju.Sim.RampageSim.Step` returns each step; `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Fan` passes each one to the views | In-memory presentation feed. Nothing records it or sends it anywhere | [api-reference.md](../architecture/api-reference.md) |
| Godot `EventBus` signals (OP-079 to OP-081) | `autoload/event_bus.gd::run_started`, `autoload/event_bus.gd::run_ended`, `autoload/event_bus.gd::upgrade_bought` | Named like analytics hooks, but they are in-process signals with no listener (F-017) and no sink. The Unity port has no counterpart | [api-reference.md](../architecture/api-reference.md) |
| `-rampage-stats <path>` (OP-050) | `unity/Assets/Scripts/Rampage/RampageGame.cs::RampageGame.Awake` reads the path; frame counters are appended to that local file | Local diagnostics, off unless the flag is passed, written to disk only | [api-reference.md](../architecture/api-reference.md), [configuration.md](configuration.md) |
| `-audio-log` (OP-039) | `unity/Assets/Scripts/Game/Sfx.cs::Sfx.Logging` turns on a `Debug.Log` line per sound and music change | Goes to Unity's local player log (`usePlayerLog: 1`), off unless the flag is passed | [api-reference.md](../architecture/api-reference.md), [configuration.md](configuration.md) |
| Feedback report | `unity/Assets/Scripts/GameLogic/FeedbackReport.cs::Kaiju.Game.FeedbackReport.Write` writes the player's text and a screenshot to a local folder; LEAVE FEEDBACK (`unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs::DemoEndScreen.Opener`) opens the Itch page in the browser | The player chooses to send it, it is written to disk only, and the game sends no request | [external-integrations.md](../architecture/external-integrations.md), [security.md](../security/security.md), [data-model.md](../architecture/data-model.md) |

## Gotchas for implementers

1. **`submitAnalytics: 1` is the one unconfirmed path.** Until a built exe is checked (F-016, Open question 1), don't write "the game never goes online" anywhere.
2. **Don't hang analytics on the sim event stream or `EventBus`.** OP-031 feeds the views every step, and the `EventBus` signals have no listener (F-017). Neither is a ready-made telemetry hook, and hard rule 3 keeps `sim/` free of Node, Scene and UI dependencies.
3. **Adding telemetry changes what the game is.** The game is offline and single-player, so an analytics SDK would be its first network dependency. That is the director's call, recorded in `docs/DECISIONS.md`.
4. **Diagnostic flags work in the shipped player.** `-rampage-stats` and `-audio-log` are not limited to development builds ([security.md](../security/security.md)). They only write local files.

## Accuracy audit

- **Date and commit:** 2026-12-03, `d3819ad0`.
- **Packages:** `manifest.json` and every package name in `packages-lock.json` read; none is an analytics, services or crash package.
- **Settings:** `UnityConnectSettings.asset` read in full; `submitAnalytics`, `enableCrashReportAPI`, `cloudProjectId`, `organizationId`, `cloudEnabled` and `usePlayerLog` read in `ProjectSettings.asset`.
- **Code:** `git grep -i` over `unity/Assets`, `unity/Packages`, `unity/ProjectSettings`, `autoload/`, `scenes/`, `sim/`, `data/`, `native/`, `unity/native/`, `project.godot` and `export_presets.cfg` for analytic, telemetry, `UnityEngine.Analytics`, `Unity.Services`, `AnalyticsService`, `CustomEvent`, `RecordEvent`, firebase, gameanalytics, amplitude, mixpanel, posthog, sentry, crashlytics, `CrashReport`, `PerformanceReporting`. Every hit was read: HDRP analytic-derivative settings and wave "amplitude" values, none telemetry. Network and file-write calls (`UnityWebRequest`, `OpenURL`, `File.Write*`, `File.Append*`, `StreamWriter`, Godot `FileAccess.WRITE`) were grepped; all write locally or hand off to the shell.
- **Related items:** `RampageSim.Step`, `RampageGame.Fan`, `RampageGame.Awake` (`statsPath`), `Sfx.Logging`, `FeedbackReport.Write`, `DemoEndScreen.Opener` and the three `EventBus` signals with their three `emit_signal` sites checked; no `EventBus` equivalent exists under `unity/Assets/Scripts`.
- **Not checked:** what a built Unity player sends at startup (needs a built exe, Open question 1); `tools/capture/` (blocked by a hook).
- **Findings raised:** none. Cited: F-016, F-017.
