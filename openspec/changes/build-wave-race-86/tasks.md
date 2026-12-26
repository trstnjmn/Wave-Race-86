# Tasks

Implementation is done with `/openspec-apply-change` by Qwen4 or Glimmer, one task at a time.
Every Unity CLI command below is run from `/home/torsten/DEV/Wave-Race-86` with the XDG prefix
from `AGENTS.md` when `unity license status` reports no license. Verify each task before the next.

Before each tracked task, during an autonomous run, do one bounded
"Wave Race 64 <topic>" research pass as specified in `design/autonomous-run.md`
and log it in `design/research-log.md`; pure tooling/build/git tasks may skip it.
Research is design reference only and never changes these specs.

## 1. Unity bootstrap and foundation

- [x] 1.1 Bootstrap the Unity project: run `unity projects create Wave-Race-86-Bootstrap --output-dir /tmp/opencode/unity --template 3d --bare --no-cloud --non-interactive --format json`, then copy its `Assets/`, `Packages/`, `ProjectSettings/` into the repo root (do not overwrite OpenSpec/design files); verify `ProjectSettings/ProjectVersion.txt` contains 6000.3.31f1 and `unity run . --timeout 300 -- -nographics -logFile /tmp/opencode/wr86-bootstrap.log` exits 0 with no compile errors.
- [x] 1.2 Add packages: run `unity pipeline install --project-path .`, `unity open .`, `unity status --until-ready --project-path .`, then `unity command package add --project-path .` for `com.unity.inputsystem`, `com.unity.cinemachine`, `com.unity.test-framework` (skip any already present); verify by reading `Packages/manifest.json` (do not edit it) and `unity run . --timeout 300 -- -nographics -logFile /tmp/opencode/wr86-packages.log` compiles cleanly.
- [x] 1.3 Create `Assets/WaveRace86/` folder tree from `design.md`, `Assets/WaveRace86/Scripts/Core/Constants.cs` (version string, version code, lap count 3, max power 5, miss limit 5, course-out count 5, cruise speed 18, max speed 26, points table), and `Assets/WaveRace86/Editor/WaveRace86SelfTest.cs` with a `Run()` that logs 0 failures; verify `unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-selftest.log` exits 0.
- [x] 1.4 Create `Assets/WaveRace86/Scripts/Core/GameFlow.cs` (Boot/Menu/Race names, LoadRace, LoadMenu) and `Assets/WaveRace86/Scripts/Platform/IPlatformServices.cs` + `DesktopPlatformServices.cs`; verify `unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run` still passes and no platform API appears outside `Platform/`.
- [x] 1.5 Create `Assets/WaveRace86/Settings/WaveRace86Input.inputactions`, `Scripts/Input/IInputSource.cs`, `InputSystemSource.cs` (gamepad + keyboard bindings) and `UI/MenuNav.cs`; verify the action map asset opens without errors in `unity run . --timeout 300 -- -nographics -logFile /tmp/opencode/wr86-input.log` and `WaveRace86SelfTest.Run` passes.

## 2. Pure race rules and headless tests

- [x] 2.1 Implement `Scripts/Race/RaceState.cs` with `RegisterBuoyPass`, `RegisterLap`, `TickCourseOut`, `ApplyFinishOrder` and power/miss/lap fields per `race-rules/spec.md`; extend `WaveRace86SelfTest.Run` with cases for correct/wrong red/yellow passes, MAX power at 5, 5th miss DQ, lap count and course-out return/fail; verify `unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run` reports 0 failures.
- [x] 2.2 Implement `Scripts/Race/Scoring.cs` with 7/4/2/1/0 points and the Normal (1,2,4,8,12,16), Hard (2,4,6,10,14,21,28) and Expert (2,4,8,12,16,23,30,37) advancement tables plus tie-break; add self-test cases and verify `WaveRace86SelfTest.Run` passes.
- [x] 2.3 Implement `Scripts/Race/BuoyPassage.cs`, `LapTracker.cs`, `CourseOutTracker.cs` as thin trigger adapters calling `RaceState`; add a self-test that feeds synthetic events through them and verify `WaveRace86SelfTest.Run` passes.
- [x] 2.4 Implement `Scripts/Race/RaceManager.cs` (MonoBehaviour driver, start grid from previous finish order, countdown, finish/RETIRE result); verify `unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run` passes and a compile log has no errors.

## 3. LowPoly Water and watercraft control

- [x] 3.1 Import only `Ocean50x50W750H750.asset`, `WaterShaded.shader`, `LowPolyWaterMaterial.mat`, `Foam.tga` from `design/asset-library/LowPoly Water/` into `Assets/WaveRace86/Art/Water/` (the Ocean asset is look/shape reference only), write `WaveRace86LowPolyWater.cs` that regenerates the water mesh at runtime as 200×200 quads on the 750 m × 750 m extent (≈3.75 m facets, ≈40k vertices) and deforms it with the same sine-wave formula (namespace `WaveRace86`), plus `WaveSettings` ScriptableObject; verify `unity run . --timeout 300 -- -nographics -logFile /tmp/opencode/wr86-water.log` has no shader/compile errors (fallback to URP/Lit with the same mesh if the shader is pink).
- [x] 3.2 Implement `Scripts/Watercraft/WaterHeight.cs` matching `WaveRace86LowPolyWater.cs` exactly (waveHeight 0.5, waveFrequency 0.5, waveLength 15, time/distance sine formula) and make BOTH read the same `WaveSettings` asset (waveOriginPosition, amplitude/frequency/waveLength, zone multipliers); add a self-test asserting CPU height equals the mesh vertex height within 0.05 m for **defaults, Calm/Normal/Wild presets and a non-zero waveOriginPosition**, and verify `WaveRace86SelfTest.Run` passes.
- [x] 3.3 Implement `Scripts/Watercraft/JetskiController.cs` with auto-acceleration to 18 m/s, max yaw 90°/s, power-based top speed up to 26 m/s, wave pitch/roll coupling and airborne/landing transitions; add self-tests for speed, yaw and wave coupling, verify `WaveRace86SelfTest.Run` passes.
- [x] 3.4 Implement `Scripts/Watercraft/RiderDefinition.cs` (4 riders, 1–5 ratings for Handling/Grip/Collision Stability/Max Speed/Acceleration) and `TuningPreset.cs` (Light↔Heavy, Dash↔Top End, Loose↔Tight, NORMAL/CUSTOM) with persistence via `SaveServiceStub` that is swapped for the real one in group 6; verify `WaveRace86SelfTest.Run` passes and rating effects are asserted.

## 4. Courses, wave conditions and AI

- [x] 4.1 Implement `Scripts/Courses/CourseDefinition.cs` (buoys, waypoints, boundary polygon, land polygons, start gate, obstacles, wave preset + wave zones, best lap), `CourseLibrary.cs` and `Editor/CourseAuthoring.cs` generating 8 championship lap-course assets with original display names (see design/course-layouts.md) + dolphin-park as an open practice/stunt area (not a lap course) per `design/course-map-guide.md`, `design/course-layouts.md` and the `design/reference-index.md` crosswalk; add `Editor/CourseValidator.cs`; verify `unity run . --timeout 600 -- -nographics -executeMethod CourseValidator.Run -logFile /tmp/opencode/wr86-courses.log` reports all 9 courses valid.
- [x] 4.2 Extend `CourseValidator.Run` with safety-radius, buoy-lane and closed-boundary checks; add self-test cases using generated course assets and verify `WaveRace86SelfTest.Run` passes.
- [x] 4.3 Implement `Scripts/Courses/WaveConditions.cs` (Calm 0.25/0.35, Normal 0.5/0.5, Wild 0.9/0.75 amplitude/frequency) and per-course environment settings (sky, fog, light, water tint, prop set); verify `CourseValidator.Run` and `WaveRace86SelfTest.Run` pass.
- [x] 4.4 Implement `Scripts/AI/AiRacer.cs` + `WaypointFollower.cs` (3 bots, correct buoy sides, Normal/Hard/Expert target speeds, collision stability, ≤2 m/s rubberband never above 26 m/s); add self-tests and verify `WaveRace86SelfTest.Run` passes.

- [x] 4.5 Implement `CourseVariant` (Standard, Mirrored, Reversed, MirroredReversed) and `CourseDefinition.ApplyOrientation()` with X-mirroring, waypoint/buoy order reversal, gate-direction flip and Red/Yellow buoy-kind swap; verify `unity run . --timeout 600 -- -nographics -executeMethod WaveRace86SelfTest.Run` passes with added orientation self-tests.
- [x] 4.6 Implement `DifficultyVariant` (Normal/Hard) on `CourseDefinition` with its own waypoints, buoy sequence, obstacles and AI speed modifier, so Hard differs in all three ways; add self-tests comparing Normal vs Hard for one course and verify `WaveRace86SelfTest.Run` passes.
- [x] 4.7 Extend `CourseValidator.Run` to validate 4 orientations × 2 difficulties × 8 courses (64 checks) plus the open Dolphin Park area (ONLY after 4.5 and 4.6 exist); add orientation cases to `design/course-layouts.md` and verify `unity run . --timeout 600 -- -nographics -executeMethod CourseValidator.Run -logFile /tmp/opencode/wr86-courses.log` reports all variants valid.

## 5. Jetskis, riders and low-poly art from the reference images

- [x] 5.1 Implement `Editor/MeshGenerator.cs` that builds 4 faceted jetski hulls (white/red, blue/purple, dark/checkered, red/yellow) and 4 rider bodies (distinct helmets/suit colors/poses) derived from `design/references/stunts.jpg`, `wave-race-64-20261208-soundtrack-stickers.jpg` and `n64_waverace_label.jpg`; verify `unity run . --timeout 600 -- -nographics -executeMethod MeshGenerator.Build -logFile /tmp/opencode/wr86-meshes.log` writes all 8 `.asset` meshes under `Assets/WaveRace86/Art/Meshes/` and compiles cleanly.
- [x] 5.2 Extend `MeshGenerator.Build` with red "R" buoys, yellow "L" buoys, pink perimeter buoys, checkered Start/Finish gate with arrow, islands, ramps and obstacles following `boje links.png` / `boje_rechts.png` semantics; verify `MeshGenerator.Build` and `CourseValidator.Run` pass.
- [x] 5.3 Selectively copy individual `.fbx`/`.dae`/`.png`/`.mat` files from `design/asset-library/` (rocks, fish, beach props, sky textures) into `Assets/WaveRace86/Art/`, never whole packs or `.cs` files; verify `unity run . --timeout 300 -- -nographics -logFile /tmp/opencode/wr86-imports.log` has no compile errors (Farland Skies scripts must stay out).
- [ ] 5.4 Write `design/art-bible.md` documenting the low-poly palette, the derived jetski/rider shapes and which reference image inspired each; verify the file exists and `git status --short` shows it beside the `.meta` files generated by Unity.

## 6. Shell, HUD, modes, audio and persistence

- [ ] 6.1 Implement `Editor/SceneBuilder.cs` producing `Boot.unity`, `Menu.unity`, `Race.unity` and `UI/MenuController.cs` with Title → Main Menu → Mode Setup → Race, full gamepad navigation (D-pad/stick, A, B, LB/RB) and pause menu per `design/menu-style.md`; verify `unity run . --timeout 600 -- -nographics -executeMethod SceneBuilder.BuildAll -logFile /tmp/opencode/wr86-scenes.log` succeeds and `EditorBuildSettings.asset` lists the 3 scenes.
- [ ] 6.2 Implement `Scripts/UI/RaceHUD.cs` with elapsed/lap/best-lap/rank/lap number/speed/order/miss X marks/opponent indicator/5-segment power meter (MAX POWER), red Course Out guide arrow and Start/Finish time difference; add self-tests for formatting and verify `WaveRace86SelfTest.Run` passes.
- [ ] 6.3 Implement `Scripts/Audio/AudioManager.cs`, `MusicZoneController.cs`, `SfxLibrary.cs` (procedural engine, splash, buoy, trick, crash, UI + crossfade), copy the 8 MP3s from `design/asset-library/music/` into `Assets/WaveRace86/Audio/Music/` and keep the procedural fallback; add a self-test for the fallback and verify `WaveRace86SelfTest.Run` passes and the compile log has no audio errors.
- [ ] 6.4 Implement `Scripts/Core/SaveService.cs` (JSON in `persistentDataPath`), `UI/OptionsMenu.cs` (name change, records, wave conditions, Stereo/Mono/Headphones, BGM on/off, erase records, save/load), `Race/ChampionshipCircuit.cs`, `Race/TimeTrial.cs`, `Race/TwoPlayerVs.cs` (split screen, handicap, alternate colors); swap `SaveServiceStub` from 3.4; add persistence/round-trip self-tests and verify `WaveRace86SelfTest.Run` passes.
- [ ] 6.5 Implement `Scripts/Stunt/StuntRun.cs`, `CheckpointGate.cs`, `RingGate.cs`, `TrickDetector.cs` (Flip, Barrel Roll, Handstand, Backwards, Standing, Somersault) with Time/Ring/Stunt scoring, repeat penalty and ramp speed gate; add self-tests for 6.5 s → 325 points, 5 rings → 750, repeat penalty and ramp speed; verify `WaveRace86SelfTest.Run` passes.

- [ ] 6.6 Implement `UI/MenuTheme.cs` (ScriptableObject palette from `design/menu-style.md`), `Editor/MenuSpriteFactory.cs` (procedural 9-slice gradient plates, slider bars, tile frames) and UI prefabs under `Assets/WaveRace86/UI/`; verify `unity run . --timeout 600 -- -nographics -executeMethod MenuSpriteFactory.Build -logFile /tmp/opencode/wr86-menu-sprites.log` generates the sprites and compiles cleanly.
- [ ] 6.7 Implement the main menu, Watercraft Select and Circuit Ranking screens per `specs/menu-visual-design/spec.md` and `design/menu-style.md` (live 3D background, lime selection, A/B hints, NORMAL/CUSTOM tabs, 3 tuning sliders, rider preview, 4 ranking rows); verify `unity run . --timeout 600 -- -nographics -executeMethod SceneBuilder.BuildAll` succeeds and `WaveRace86SelfTest.Run` passes.
- [ ] 6.8 Keep `design/menu-style.md` in sync with the implemented screens (palette, controller hints, screen layouts); verify the file is updated and `git status --short` shows it alongside generated `.meta` files.

- [ ] 6.9 Add the course orientation selector (4 variants) to `UI/OptionsMenu.cs`, make Expert/Reverse use `Reversed`, and key `SaveService` records by `(courseId, variant)`; add self-tests for separate records and verify `WaveRace86SelfTest.Run` passes.

## 7. Linux build, AppImage and final verification

- [ ] 7.1 Implement `Editor/LinuxBuild.cs` with `BuildLinux()` and run `unity build . --target StandaloneLinux64 -o Builds/WaveRace86/WaveRace86.x86_64 --timeout 1800`; verify the player and `_Data` folder exist and `Logs/build-*.log` contains no errors.
- [ ] 7.2 Write `tools/build-appimage.sh` (AppDir with AppRun, `WaveRace86.desktop`, icon, `appimagetool` check on `PATH` / `/tmp/opencode/appimagetool` with the README install command on failure) and `tools/smoke-test-appimage.sh` (launch with timeout, grep log for title-screen readiness marker and no exceptions); verify `Builds/WaveRace86-x86_64.AppImage` is executable and `tools/smoke-test-appimage.sh` exits 0 (or prints an explicit tool-missing warning).
- [ ] 7.3 Run the full verification sweep: `unity run . --timeout 600 -- -nographics -executeMethod WaveRace86SelfTest.Run`, `openspec validate build-wave-race-86 --strict`, `git status --short` (no `Library/`, `Temp/`, `Logs/`, `Builds/`), and update `README.md` with the build/AppImage commands; verify all commands exit 0 and the README commands run as written.
- [ ] 7.4 Commit the final state with `git add -A && git commit -m "Wave Race 86: Linux MVP"` including all `.meta` files; verify `git status --short` is clean and `git log -1 --oneline` shows the commit.

## Workflow follow-up

- Review the change and archive it with `/openspec-archive-change` (or `openspec archive build-wave-race-86`) after the user accepts the MVP.
- Later phases add `AndroidTouchSource`, `MobilePlatformServices`, Windows and Android build scripts without editing `Race/`, `Courses/`, `AI/` or `Stunt/`.
