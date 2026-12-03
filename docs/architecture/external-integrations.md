---
command: intake:document-integrations
verified: 01a87772
sources:
  - unity/Packages/manifest.json
  - unity/Packages/packages-lock.json
  - unity/ProjectSettings/ProjectSettings.asset
  - unity/ProjectSettings/UnityConnectSettings.asset
  - unity/Assets/Scripts/Game/Audio/AudioClips.cs
  - unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs
  - unity/Assets/Scripts/Game/Screens/FeedbackKeys.cs
  - unity/Assets/Scripts/Game/XInput.cs
  - unity/Assets/Scripts/Game/QuietWindow.cs
  - unity/Assets/Scripts/Native.cs
  - unity/Assets/Scripts/Sim/Runtime/Native.cs
  - unity/native/build.bat
  - unity/SimTests/SimTests.csproj
  - tools/unity/slicebake/SliceBake.csproj
  - tools/unity/typecheck/Typecheck.csproj
  - tools/unity/build_release.py
  - tools/build_release.py
  - tools/native_dll.sh
  - tools/status.py
  - tools/ci_select_suites.py
  - tools/ci_reuse_*.sh
  - tools/gh/merge_on_green.sh
  - tools/*/bake.sh
  - tools/landmarks/bake_pool.sh
  - tools/sfx/build_sfx.py
  - tools/music/cut_loops.py
  - scenes/demo_end.gd
  - scenes/feedback_panel.gd
  - project.godot
  - native/kaiju_carve.gdextension
  - .gitmodules
  - .gitattributes
  - .github/workflows/*.yml
  - .github/actions/*/action.yml
related: [architecture/file-tree.md, architecture/data-model.md, architecture/api-reference.md, intake-existing-docs.md, domain/features.md, security/security.md, operations/configuration.md, operations/analytics-events.md, system-description.md]
---
# External Integrations

This catalogs every outside service, engine, SDK, platform and tool that Kaiju Incremental depends on, and how each is reached. The Unity port is the system and the Godot game is the reference. The shipped game is an offline, single-player Windows program: neither engine's code sends a network request at run time. Everything that touches a network runs at build time (GitHub Actions, git LFS, package and binary downloads) or on a developer's PC (the `gh` CLI, butler, asset tools).

**Sources of truth (read these if this doc and the code disagree):**
- `unity/Packages/manifest.json` and `unity/Packages/packages-lock.json`: the Unity packages and the registry they come from.
- `unity/ProjectSettings/UnityConnectSettings.asset` and `unity/ProjectSettings/ProjectSettings.asset`: Unity's cloud services and player settings.
- `.github/workflows/*.yml` and `.github/actions/*/action.yml`: what CI downloads and which token it uses.
- `.gitmodules` and `.gitattributes`: the godot-cpp submodule and the LFS rules.
- `tools/build_release.py::push`: the only upload path (itch.io, Godot build, manual).

> Licences for every package, tool and generated asset are in the owner doc [LICENSING_REGISTER.md](../LICENSING_REGISTER.md); this doc doesn't repeat them. Where files live and how the build copies them: [file-tree.md](file-tree.md). What the game writes to the player's folder: [data-model.md](data-model.md). The owner docs on asset sources are listed in [intake-existing-docs.md](../intake-existing-docs.md) (`docs/provenance/`).

## Runtime check

The project's hard rule is no runtime AI. The director also asked whether the shipped game makes any network call. What the code shows:

- **Unity port.** No `HttpClient`, `WebClient`, socket or Unity Gaming Services call exists under `unity/Assets`.
  - `unity/Assets/Scripts/Game/Audio/AudioClips.cs::AudioClips.Load` uses `UnityWebRequestMultimedia.GetAudioClip`, but only on a `file://` URI built from a local path by `AudioClips.PathOf`. It reads `.ogg` files from disk.
  - `Application.OpenURL` is called in two places, and both hand the target to Windows. `DemoEndScreen.Opener` opens the Itch page in the player's browser when they press LEAVE FEEDBACK. `FeedbackKeys.Opener` opens the local report folder as a `file:` URI.
  - In `UnityConnectSettings.asset`, Unity Connect, Analytics, Ads, Purchasing, cloud crash reporting and performance reporting are all off (`m_Enabled: 0`). `cloudProjectId` and `organizationId` are empty.
  - `ProjectSettings.asset` has `submitAnalytics: 1`. This is likely the Player Settings "Hardware Statistics" option, which a Unity Personal licence may not be able to switch off. The repo can't show whether a built player contacts Unity at startup (F-016).
- **Godot reference.** No `HTTPRequest`, `HTTPClient`, socket or `OS.execute` call in `scenes/`, `autoload/` or `sim/`. `scenes/demo_end.gd` and `scenes/feedback_panel.gd` each keep an `opener` that calls `OS.shell_open` for the same two targets.
- **No runtime AI.** Neither engine ships an LLM, a diffusion model or a network model. AI-made assets (Tripo models, ElevenLabs sounds, Suno music) are baked files made by hand outside the repo; nothing in the repo calls those services.

## Topology

```mermaid
flowchart TB
  subgraph Player["Player's Windows PC"]
    Game["Unity player (KaijuRampage.exe)"]
    Core["kaiju_core.dll (ours)"]
    XI["xinput1_4.dll"]
    W32["user32 / kernel32"]
    Files["StreamingAssets/res, user folder"]
    OS["Windows shell: browser, file manager"]
  end
  subgraph Unity["Unity Technologies"]
    Stats["hardware statistics endpoint (unconfirmed, F-016)"]
  end
  Itch["itch.io page"]

  Game -->|"P/Invoke"| Core
  Game -->|"XInput.Read, SetMotors"| XI
  Game -->|"-quiet-window only"| W32
  Game -->|"file:// reads, save writes"| Files
  Game -->|"Application.OpenURL"| OS
  OS -.->|"player opens the link"| Itch
  Game -.->|"submitAnalytics: 1, not shown by the repo"| Stats
```

Solid edges are direct calls from the game. Dotted edges are a hand-off the player starts and an unconfirmed engine call. Build, CI and developer tooling are left out of this diagram; they are listed below.

## Integration summary

| Integration | SDK / package | Side | Configured in | Credentials live in |
|---|---|---|---|---|
| Windows shell (feedback link, report folder) | `Application.OpenURL`; Godot `OS.shell_open` | client, runtime | `DemoEndScreen.Opener`, `FeedbackKeys.Opener`; `data/tuning.json` `demo.feedback_url` | none |
| Windows XInput | `xinput1_4.dll` | client, runtime | `unity/Assets/Scripts/Game/XInput.cs::XInput` | none |
| Win32 window calls | `user32.dll`, `kernel32.dll` | client, runtime, `-quiet-window` only | `unity/Assets/Scripts/Game/QuietWindow.cs::QuietWindow` | none |
| Unity engine and packages | Unity 6000.3.23f1; packages in `manifest.json` | client and build | `unity/Packages/manifest.json`, `unity/ProjectSettings/ProjectVersion.txt` | Unity licence on the build PC, outside the repo |
| Unity cloud services | Unity Connect settings | client, runtime setting | `UnityConnectSettings.asset`, `ProjectSettings.asset` | none; ids empty |
| Godot engine and GDExtension | Godot 4.7.2, Jolt Physics, godot-cpp submodule | client (reference) and build | `project.godot`, `native/kaiju_carve.gdextension`, `.gitmodules` | none |
| kaiju_core native core (ours) | MSVC-built `kaiju_core.dll` | client, runtime | `unity/Assets/Scripts/Native.cs::Native`, `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative`, `unity/native/build.bat` | none |
| GitHub Actions | 8 workflows, 3 composite actions | build/CI | `.github/workflows/*.yml`, `.github/actions/*` | `GH_TOKEN` set from `github.token` |
| Git LFS on GitHub | git-lfs | build/CI and dev | `.gitattributes`, `.github/actions/lfs-files/action.yml` | the checkout's GitHub credentials |
| CI downloads | Godot binaries and templates, gitleaks, pip, dotnet, Python | build/CI | workflows and composite actions | none |
| GitHub API through `gh` | GitHub CLI | build/CI and dev | `tools/ci_select_suites.py`, `tools/ci_reuse_*.sh`, `tools/status.py`, `tools/gh/merge_on_green.sh`, `tools/native_dll.sh`, `tools/unity/retire_godot.py` | `GH_TOKEN` in CI; the developer's `gh` login locally |
| itch.io upload | butler | dev, manual, Godot build only | `tools/build_release.py::push` | env var `BUTLER_API_KEY` |
| Unity editor in batch mode | Unity.exe | dev | `tools/unity/build_release.py::build`, `tools/unity/typecheck.sh` | Unity licence on the PC |
| .NET SDK | dotnet 10 | build/CI and dev | `unity/SimTests/SimTests.csproj`, `tools/unity/slicebake/SliceBake.csproj` | none |
| Blender | Blender 5.2, `bpy` | dev, asset pipeline | `tools/*/bake.sh`, `tools/landmarks/bake_pool.sh`, `tools/blender/*.py` | none |
| Cascadeur | Cascadeur `csc` Python API | dev, asset pipeline | `tools/cascadeur/` | none |
| Off-line asset providers | Tripo, ElevenLabs, Kenney packs, Suno | dev, files only | `tools/sfx/build_sfx.py`, `tools/music/cut_loops.py`, the voxelise scripts | none in the repo |
| Python libraries and SCons | numpy, scipy, Pillow, fontTools, soundfile, imageio-ffmpeg, jsonschema, gdtoolkit, scons | build/CI and dev | `pip install` lines in the workflows; imports in `tools/` | none |

## Runtime integrations

### Windows shell: the feedback link and the report folder

**What it is.** Two buttons leave the game window. LEAVE FEEDBACK on the demo's thanks card opens the public Itch page; OPEN FOLDER on the bug report panel opens the folder the report was written to.

**Where it is initialized / configured.** `unity/Assets/Scripts/Game/Screens/DemoEndScreen.cs::DemoEndScreen.Opener` is `Application.OpenURL`. `unity/Assets/Scripts/Game/Screens/FeedbackKeys.cs::FeedbackKeys.Opener` wraps the folder path as a `file:` URI. The URL is tuning `demo.feedback_url` in `data/tuning.json`, read by `unity/Assets/Scripts/Sim/Game/Demo.cs::Kaiju.Sim.Demo.FeedbackUrl` (generated from `sim/demo.gd::feedback_url`). The Godot screens do the same through `OS.shell_open`.

**Integration points.** `DemoEndScreen.Show` builds the buttons; `FeedbackKeys` calls `Opener(reportPath)`. Both openers are static fields so the smoke run and the tests can swap them and no browser opens.

**Credentials / setup.** None. The game sends nothing: the browser makes the request after the hand-off. The report itself is written to disk only ([data-model.md](data-model.md), Feedback reports).

### Windows XInput

**What it is.** Pad input and rumble, read from `xinput1_4.dll`, because the legacy Input Manager has no rumble and the Input System package isn't installed (per the file's header).

**Where it is initialized / configured.** `unity/Assets/Scripts/Game/XInput.cs::XInput`, constant `DLL`.

**Integration points.** `XInput.Read` (first connected pad of four) and `XInput.SetMotors`.

**Credentials / setup.** None. A missing DLL, missing entry point or bad image is caught; `XInput.Kill` then turns pad support off for the session and logs it once, leaving keyboard and mouse.

### Win32 window calls

**What it is.** The `-quiet-window` flag moves an unattended run's window off the screen and under other windows.

**Where it is initialized / configured.** `unity/Assets/Scripts/Game/QuietWindow.cs::QuietWindow`, compiled only for the Windows player (`UNITY_STANDALONE_WIN && !UNITY_EDITOR`). Nothing happens without the flag.

**Credentials / setup.** None.

### Unity engine, packages and cloud settings

**What it is.** The Unity 6 runtime (`6000.3.23f1` in `unity/ProjectSettings/ProjectVersion.txt`) with HDRP, Shader Graph and VFX Graph 17.3.0, Burst 1.8.30, Collections 2.6.8, Mathematics 1.3.3, uGUI 2.0.0 and the built-in modules for audio, image conversion, UI, IMGUI, JSON, physics, screen capture and web requests (`com.unity.modules.unitywebrequest`, `com.unity.modules.unitywebrequestaudio`, used only by `AudioClips.Load` for local files).

**Where it is initialized / configured.** `unity/Packages/manifest.json`. `unity/Packages/packages-lock.json` resolves the registry packages from `https://packages.unity.com`, which the editor reaches when it resolves packages, not the player.

- `com.unity.pipeline` 0.10.0-exp.1 is declared but no assembly definition, script or editor file references it. It brings in `com.unity.test-framework`, `com.unity.nuget.mono-cecil` and `com.unity.nuget.newtonsoft-json` (F-015).
- Unity Connect services: all off in `UnityConnectSettings.asset`, with no cloud project. `ProjectSettings.asset` sets `submitAnalytics: 1`, `enableCrashReportAPI: 0`, `cloudEnabled: 0` and `m_ShowUnitySplashScreen: 0` (F-016).

**Credentials / setup.** A Unity licence on the PC that opens or builds the project; nothing in the repo. CI never opens Unity ([file-tree.md](file-tree.md), Gotchas).

### Godot engine and the kaiju_carve GDExtension (reference)

**What it is.** Godot 4.7.2 with Jolt Physics (`project.godot` `3d/physics_engine`), plus the project's own GDExtension `kaiju_carve` (`native/kaiju_carve.gdextension`), built with SCons against the `native/godot-cpp` submodule (`.gitmodules`, `https://github.com/godotengine/godot-cpp`).

**Credentials / setup.** None. CI checks out the submodule with `submodules: true`.

### kaiju_core.dll (the project's own native boundary)

**What it is.** Not third-party: the project's destruction and sim core, built from `unity/native/kaiju_core.cpp` and `kaiju_sim.cpp` by `unity/native/build.bat`. Listed here because the managed code reaches it across a native boundary.

**Where it is initialized / configured.** `unity/Assets/Scripts/Native.cs::Native` (the views) and `unity/Assets/Scripts/Sim/Runtime/Native.cs::Kaiju.Sim.KaijuNative` (the sim). `build.bat` finds Visual Studio with `vswhere.exe`, runs `vcvars64.bat` and writes `Assets/Plugins/x86_64/kaiju_core.dll`.

**Behavior and failure mode.** `KaijuNative.Available` probes `kc_sim_version`; a missing DLL or entry point makes it false, and the sim uses its C# path. The views' `Native` has no probe, so without the DLL the first view call (in `CityDraw`, for example) throws `DllNotFoundException`. The entry points are in [api-reference.md](api-reference.md).

## Build-time integrations

### GitHub Actions

**What it is.** CI for both engines: `unity.yml` (`sim-csharp`: gd2cs check, DLL build, SimTests, slice bake, `check_core.py`), `lint.yml`, `tests.yml`, `build.yml`, `release.yml`, `native-cache.yml`, `pacing.yml` and `capture.yml`, on `ubuntu-latest` and `windows-latest` runners. Actions used: `actions/checkout@v4`, `setup-python@v5`, `setup-dotnet@v4`, `cache@v4`, `upload-artifact@v4`, `download-artifact@v4`.

**Credentials / setup.** No repository secret is referenced. The `plan` job in `tests.yml` sets `GH_TOKEN` from `github.token` for `gh api` calls (see GitHub API below). `release.yml` builds the Godot itch zip as an artifact and never uploads it.

### Git LFS

**What it is.** Large binaries (`*.glb`, `*.blend`, `*.wav`, `*.ogg`, `*.ttf`, `*.otf` and the baked voxel data) are LFS objects on GitHub (`.gitattributes`).

**Where it is initialized / configured.** `.github/actions/lfs-files/action.yml` restores `.git/lfs` from the Actions cache keyed on the LFS object ids, runs `git lfs pull` for what is missing and prunes old objects. `tests.yml` `log_smoke` pulls only `assets/sfx/*` and `assets/music/*`.

**Credentials / setup.** The checkout's GitHub credentials. Locally, `git lfs install --local` once per checkout (comment in `.gitattributes`).

### CI downloads

| What | From | Where | Pinning |
|---|---|---|---|
| Godot 4.7.2 editor and Windows export templates | `github.com/godotengine/godot/releases`, falling back to `downloads.godotengine.org` on Linux | `build.yml`, `release.yml`, `capture.yml`, `.github/actions/setup-godot/action.yml` | version `4.7.2`, cached by version; no checksum |
| gitleaks 8.30.1 | `github.com/gitleaks/gitleaks/releases` | `lint.yml` `gitleaks` | SHA-256 checked |
| scons | PyPI | `.github/actions/native-build/action.yml`, `build.yml`, `release.yml` | unpinned |
| jsonschema, fonttools, numpy | PyPI | `lint.yml` `project-lints`, `tests.yml` `preflight` | version ranges |
| gdtoolkit | PyPI | `lint.yml` `gdlint`, `unity.yml` `sim-csharp` | `4.*` |
| .NET SDK 10.0.x, Python 3.11 | GitHub's setup actions | `unity.yml` and others | minor range |

No NuGet package is referenced: the three `.csproj` files have no `PackageReference`. `Typecheck.csproj` references DLLs from a local Unity install and the project's `Library/`.

## Developer tooling

### GitHub API through the gh CLI

**What it is.** Scripts that read or act on GitHub.

**Integration points.**
- `tools/ci_select_suites.py::api` and `tools/ci_reuse_dispatch_run.sh`, `tools/ci_reuse_pr_run.sh`: which suites to run and which earlier green run to reuse, in CI.
- `tools/status.py::gh`: writes `docs/STATUS.md` from open PRs and checks.
- `tools/gh/merge_on_green.sh`: squash-merge once every check is green at a named head.
- `tools/native_dll.sh`: `gh run list` and `gh run download` of main's `native-windows` artifact; prints NOT CHECKED and passes when `gh` is missing or offline.
- `tools/unity/retire_godot.py` (the U6 plan).
- `.claude/settings.json` allows `gh pr`, `gh run`, `gh api` and others for Claude Code sessions, and denies admin merges, deletes and branch-protection changes.

**Credentials / setup.** `GH_TOKEN` in CI; a local `gh auth login` on a PC.

### itch.io through butler (Godot release only)

**What it is.** The only upload in the repo. `tools/build_release.py::push` runs `butler push <folder> <user/game>:windows --userversion <version>`.

**Credentials / setup.** Off by default. It runs only with `--push <user/game>`, with `butler` on `PATH` and `BUTLER_API_KEY` in the environment, which butler reads itself. The script exits with FAIL when either is missing. The file says an upload needs the director's yes. The Unity release, `tools/unity/build_release.py`, has no upload step.

### Unity editor in batch mode

**What it is.** `tools/unity/build_release.py::build` runs `Unity.exe -batchmode -quit -projectPath unity -executeMethod SliceBuild.BuildRampage`. The path comes from the `UNITY` env var, defaulting to the Hub's 6000.3.23f1 install. `tools/unity/typecheck.sh` compiles `unity/Assets/Scripts` against the local Unity DLLs; `tools/lint/push_gate.sh` runs it when a push touches `unity/Assets/`.

**Credentials / setup.** A licensed Unity install on the PC.

### .NET SDK

`unity/SimTests` (net10.0) and `tools/unity/slicebake` (net10.0) run with `dotnet run`, in CI and through `tools/run_touched.py` and `tools/unity/regen_sim.sh` locally. `regen_sim.sh` also needs `godot` on `PATH` and gdtoolkit.

### Blender

Headless Blender 5.2 voxelises and rigs models: `tools/boats/bake.sh`, `tools/street_props/bake.sh` and `tools/landmarks/bake_pool.sh` run `blender -b --python tools/blender/voxelize.py`, with the path from the `BLENDER` env var. `tools/blender/*.py` use `bpy`, `bmesh` and `mathutils`. The GLB sources are kept outside the repo.

### Cascadeur

`tools/cascadeur/ado_neck/` and `tools/cascadeur/ado_rise/` drive Cascadeur through its `csc` Python API. The scripts and data they call live in `C:/Users/DANTE/cascadeur_bridge/`, outside the repo, and were not audited. The register marks Cascadeur output DEV ONLY.

### Off-line asset providers

- **Tripo:** models made in Tripo Studio by hand; tools such as `tools/blender/rig_voxel.py` and `tools/landmarks/bake_pool.sh` read the exported GLBs from disk. No Tripo API call exists in the repo.
- **ElevenLabs and Kenney:** `tools/sfx/build_sfx.py::kenney` reads Kenney CC0 packs from a `--kenney` folder; the ElevenLabs takes are files. Audio goes through `imageio_ffmpeg`'s bundled ffmpeg.
- **Suno:** `tools/music/cut_loops.py` cuts the downloaded takes into loops and copies Suno's tag into each file.

Sources and terms are in `docs/provenance/` and [LICENSING_REGISTER.md](../LICENSING_REGISTER.md).

### Not integrated

Meshy, Mixamo and Steam appear in docs only: no code, tool or CI file references them. No NuGet package is used.

## Gotchas for implementers

1. **`UnityWebRequest` is not a network call here.** `AudioClips.Load` is the only user, on `file://` URIs. A new use with an `http` URL would be the game's first network call.
2. **`submitAnalytics: 1` is unconfirmed.** The repo can't show what a built player sends. Check a built exe before claiming the game never goes online (F-016).
3. **`com.unity.pipeline` is unused but cleared.** Removing it is a manifest change outside intake (F-015).
4. **Both openers are swappable statics.** Smoke runs and tests replace `DemoEndScreen.Opener` and `FeedbackKeys.Opener`; production code must keep calling them, not `Application.OpenURL` directly, or a smoke run opens a browser.
5. **Godot downloads in CI have no checksum.** Only gitleaks is hash-checked.
6. **A missing XInput DLL fails soft; a missing `kaiju_core.dll` doesn't.** No XInput DLL means no pad. No `kaiju_core.dll` sends the sim down its slower C# path, but the views' native calls throw `DllNotFoundException` ([api-reference.md](api-reference.md), Gotchas).
7. **No secret lives in the repo.** The only credentials named are `BUTLER_API_KEY` (developer's environment), `GH_TOKEN` (CI's own token, or a local `gh` login) and the Unity licence on the PC. The gitleaks job scans each PR (`.gitleaks.toml`).

## Accuracy audit

2026-12-03, against `01a87772` on `intake/2026-12-03`.

- **Runtime calls:** grep over `unity/Assets/Scripts` and `unity/Assets/Editor` for `UnityWebRequest`, `HttpClient`, `WebClient`, `System.Net`, `Socket`, `OpenURL`, `Process.Start`, `DllImport` and `http(s)://`; over `scenes/`, `autoload/` and `sim/` for `HTTPRequest`, `HTTPClient`, `WebSocket`, `StreamPeerTCP`, `PacketPeerUDP`, `shell_open`, `OS.execute` and URLs. Every hit was read: `AudioClips.Load`, `DemoEndScreen.Opener`, `FeedbackKeys.Opener`, `XInput`, `QuietWindow`, both `Native.cs`, and the Godot openers.
- **Unity settings:** `manifest.json`, `packages-lock.json`, `UnityConnectSettings.asset` and the cloud and analytics keys of `ProjectSettings.asset` were read. `com.unity.pipeline` was grepped across the repo; only the manifest and lock name it.
- **CI:** each workflow and composite action was read for `uses:`, downloads, `secrets.` and tokens. No `secrets.` reference exists.
- **Tools:** `tools/` was grepped for `urllib`, `requests`, `http.client`, `curl`, `wget`, `butler`, API-key env names, `gh` calls, Blender and Cascadeur launches, and third-party Python imports. No tool makes an HTTP request of its own.
- **Secrets:** a pattern grep for hard-coded keys matched only the rule regexes in `.gitleaks.toml`. No secret value appears in this doc.
- **Corrected at the checkpoint:** tuning `feedback._doc` says the feedback report is never a network call. It speaks for the report only, so it isn't cited as a claim about the whole game.
- **Not checked:** the scripts under `tools/capture/` (capture-gate hook, as in earlier items); `C:/Users/DANTE/cascadeur_bridge/`, which is outside the repo; what a built Unity player does with `submitAnalytics` (needs a built exe, Open question 1). No network call was made.
- **Human-voice pass:** by hand.
- **Findings raised:** F-015, F-016.
- **2026-12-03, against `19565db2` (intake:document-api):** the kaiju_core failure mode and Gotcha 6 said a missing `kaiju_core.dll` never throws. `unity/Assets/Scripts/Native.cs::Native` has no probe or catch, so the views' calls throw `DllNotFoundException`; both passages were corrected.
