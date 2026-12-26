# Proposal

## Why

The user wants to build **Wave Race 86**, an original 3D jetski racing game inspired by
Wave Race 64, from scratch in Unity 6 with low-poly semi-realistic visuals and gamepad
support. The previous Unity project was discarded; a fresh OpenSpec-driven project is needed
so a small local model (Qwen4 or Glimmer) can implement the game task by task against
explicit, testable requirements. Linux/AppImage is the first shipping target; Windows and
Android/touch are later phases.

## What Changes

- Create a new Unity 6 (URP, 6000.3.31f1) project skeleton with Input System, Cinemachine,
  Test Framework and a clean `Assets/WaveRace86/` code layout.
- Add a deterministic, headless-testable gameplay core: jet ski control, water surface,
  buoy-based race rules, power/miss/course-out system, AI opponents, scoring and persistence.
- Add the full mode structure from the reference manual: Championship, Time Trials,
  Stunt Mode, 2P VS split screen and Options/records, with controller-navigable menus and HUD.
- Add 8 original course layouts derived from the reference maps, three difficulty circuits
  (6/7/8 courses), wave conditions and low-poly environment art.
- Add an asset pipeline that procedurally builds most meshes/materials and selectively
  imports individual assets from `design/asset-library/` (including the recovered music).
- Add a Linux build + AppImage packaging pipeline and an editor build/self-test entry point.
- **BREAKING**: none; this is a greenfield project.

Out of scope for this change (later phases): Windows build, Android build, touch controls,
online services, multiplayer networking, in-app purchases, ads, cloud saves, exact
Wave Race 64 artwork/names/logos/music, and any emulator/recompilation work.

Verification approach: Unity batchmode headless self-tests (`unity run ... -executeMethod`),
Unity EditMode tests where useful, a `unity build --target StandaloneLinux64` build, and an
AppImage smoke test that launches the packaged game and checks its log for a clean start.

## Capabilities

### New Capabilities

- `game-shell-and-flow`: title, menu hierarchy, mode selection, pause, options and scene flow with full gamepad navigation.
- `watercraft-control`: input abstraction, jet ski steering/acceleration, wave coupling, rider stats and tuning presets.
- `race-rules`: buoy passage, power meter, misses, laps, course-out, start positions, finishing order and championship points.
- `courses-and-water`: course definitions, 8 layouts, difficulty variants, wave conditions, boundary buoys, obstacles and environment settings.
- `ai-opponents`: three computer racers, waypoint following and difficulty scaling.
- `hud-and-feedback`: race HUD, guide arrow, time differences, audio cues and menu feedback.
- `game-modes`: Championship, Time Trials, Stunt Mode, 2P VS and Options/records behavior.
- `stunt-system`: checkpoints, time/ring/stunt scoring and acrobatic moves.
- `art-assets`: low-poly art direction, procedural asset generation and selective import from the raw asset library.
- `menu-visual-design`: the visual language and layout of the main menu, Watercraft Select and Circuit Ranking screens.
- `build-and-release`: Unity project setup, packages, headless verification, Linux build and AppImage packaging.

### Modified Capabilities

- None; `openspec/list --specs` is empty because this is a new project.

## Impact

- New Unity project files under `Assets/`, `Packages/`, `ProjectSettings/` and `tools/`.
- New project-wide conventions in `AGENTS.md`, `openspec/config.yaml` and `design/reference-index.md`.
- New dependencies: `com.unity.inputsystem`, `com.unity.cinemachine`, `com.unity.test-framework`,
  `com.unity.render-pipelines.universal` (URP template), `com.unity.pipeline` (CLI control).
- Build tooling: `appimagetool` (or equivalent) invoked by `tools/` scripts; AppImage output to `Builds/`.
- Reference material in `design/references/` remains read-only; `design/asset-library/` is a raw
  input library and is not compiled or shipped.
