# Design

## Context

Greenfield Unity project at `/home/torsten/DEV/Wave-Race-86`. Motivation and scope: see
`proposal.md`. Behavior contracts: see `specs/*/spec.md`. The implementation is expected to be
driven by a local model (Qwen4 or Glimmer) through `/openspec-apply-change`, one task at a time,
using the Unity CLI. Unity 6000.3.31f1, URP, C#, Linux/AppImage first.

Existing inputs:

- `design/reference-index.md` — catalog of the WR64 manual, 11 manual page scans, course maps,
  buoy icons, art references, recovered music and raw asset packs.
- `design/asset-library/` — LowPoly Water, Fish PolyPack, Low Poly Rock Pack, Simple Beach Models,
  Farland Skies (scripts broken) and the 8 recovered MP3 tracks. This folder is outside `Assets/`;
  nothing else came from the discarded old project.
- `openspec/config.yaml` — language, art, platform and legal constraints.
- `AGENTS.md` — runbook, XDG workaround for the Unity license, guardrails.

## Goals / Non-Goals

**Goals:**

- A clean, compiling Unity 6 URP project with all runtime code under `Assets/WaveRace86/`.
- Deterministic, headless-testable race logic that mirrors the manual's rules and constants.
- A playable Linux MVP: Boot → Menu → Championship race → results → back to menu, packaged as AppImage.
- Low-poly semi-realistic look based on the reference images, with the LowPoly Water asset as the
  water base and jetskis/riders modeled from the reference images.
- Full gamepad navigation and a keyboard fallback from the first playable build.
- The WR64-derived menu look (green plates, lime selection, teal ranking, purple submenu backdrop)
  as an original low-poly interpretation, specified in `design/menu-style.md`.
- A documented platform boundary so Windows and Android/touch are additive.

**Non-Goals:**

- Windows/Android builds and touch controls in this phase.
- Online services, cloud saves, accounts, IAP, ads, networking, multiplayer beyond local 2P VS.
- Exact copies of WR64 artwork, logos, course names, characters or music.
- Emulator/recompilation work, CI servers, or Unity Cloud project linking.
- Rewriting the discarded old project.

## Decisions

### 1. Project creation via Unity CLI bootstrap copy

**Decision:** create a URP 3D project with `unity projects create ... --template 3d --bare --no-cloud`
in a temporary directory, then copy `Assets/`, `Packages/`, `ProjectSettings/` into this repository
(which already holds OpenSpec/design files). Add packages with `unity pipeline install` +
`unity command package add`, never by editing `Packages/manifest.json`.

**Rationale:** `unity projects create` refuses an existing target folder, and hand-editing the
package manifest causes resolution failures. Bootstrapping in `/tmp/opencode/` keeps the repo's
OpenSpec files intact.

**Alternatives:** creating the Unity project first and adding OpenSpec later (rejected: plan was
already commissioned), or manually writing `ProjectVersion.txt`/`manifest.json` (rejected: fragile
and violates the package-management skill).

**Platform boundary:** `--bare` avoids cloud/scaffolding; only Linux-compatible packages are added.
No platform-specific project settings are set in this phase.

### 2. Code layout and assembly boundaries

**Decision:**

```
Assets/WaveRace86/
  Scripts/
    Core/          GameFlow, GameState, SaveService, Constants
    Input/         IInputSource, InputSystemSource, TouchSource (later stub)
    Platform/      IPlatformServices, DesktopPlatformServices, MobilePlatformServices (later stub)
    Watercraft/    JetskiController, RiderDefinition, TuningPreset
    Race/          RaceManager, BuoyPassage, PowerMeter, LapTracker, CourseOutTracker, Scoring
    Courses/       CourseDefinition (ScriptableObject), CourseLibrary, CourseValidator
    AI/            AiRacer, WaypointFollower
    UI/            RaceHUD, MenuController, MenuNav, OptionsMenu, ResultsScreen
    Audio/         AudioManager, MusicZoneController, SfxLibrary
    Stunt/         StuntRun, CheckpointGate, RingGate, TrickDetector
    Art/           ProceduralMeshFactory, Palette
  Art/             Meshes/, Materials/, Shaders/, Textures/, Prefabs/, Water/
  Audio/           Music/, Sfx/
  Scenes/          Boot.unity, Menu.unity, Race.unity
  Resources/       Riders/, Courses/, UI/
  Settings/        InputActions.inputactions, URP settings
  Editor/          SceneBuilder.cs, MeshGenerator.cs, WaveRace86SelfTest.cs, LinuxBuild.cs
```

No `.asmdef` files in phase 1: all runtime scripts compile into `Assembly-CSharp`, which keeps
the local model's iteration simple. Add asmdefs only if a later phase needs them.

**Rationale:** flat namespaces with clear folders are easier for a small local model than
multi-assembly dependency graphs; ScriptableObjects keep course/rider data editable and diffable.

**Alternatives:** one asmdef per domain (rejected: reference friction), single giant `GameManager`
(rejected: untestable).

**Platform boundary:** `IInputSource`, `IPlatformServices` and `SaveService` isolate the only
code that will change for Windows/Android. Nothing under `Race/`, `Courses/`, `AI/` or `Stunt/`
reads `Input`, `Application.platform` or `System.IO` paths directly.

### 3. Race logic as pure C# state + thin MonoBehaviour driver

**Decision:** `RaceManager` owns a `RaceState` class with pure methods
`RegisterBuoyPass(BuoyKind, passedOnSide)`, `RegisterLap()`, `TickCourseOut(bool inside)`,
`ApplyFinishOrder(int[])` and `ComputePoints()`. `RaceManager` (MonoBehaviour) only feeds
trigger events and renders results. `WaveRace86SelfTest.Run` calls the pure state directly in
batch mode.

**Rationale:** the manual's constants (3 laps, 5 misses, power 1–5, 5-count Course Out,
7/4/2/1/0 points, advancement tables) must be verifiable without Play Mode.

**Alternatives:** physics-trigger-only logic (rejected: cannot be headlessly tested), hardcoded
values in UI (rejected: drift).

**Platform boundary:** pure C# has no platform dependency.

### 4. Water: LowPoly Water base + matched CPU sampling

**Decision:** import from `design/asset-library/LowPoly Water/` exactly these files:
`Plane Meshes/Ocean50x50W750H750.asset`, `Shaders/WaterShaded.shader`,
`Materials/LowPolyWaterMaterial.mat`, `Textures/Foam.tga`, `Scripts/LowPolyWater.cs` (as
reference, rewritten into `Assets/WaveRace86/Art/Water/` namespace `WaveRace86`).
`WaveRace86LowPolyWater` does not use the imported 50×50 mesh at runtime: it regenerates
the water surface at startup as 200×200 quads on the same 750 m × 750 m extent
(≈3.75 m facets, ≈40k vertices) and deforms it with the same sine formula below; the
imported asset stays as look and shape reference. Implement `WaterHeight.Sample(x, z, time)`
in `Assets/WaveRace86/Scripts/Watercraft/` using the same formula as
`LowPolyWater.GenerateWaves()`:

```
distance = Vector3.Distance(new Vector3(x,0,z), waveOriginPosition);
d = (distance % waveLength) / waveLength;
y = waveHeight * sin(time * 2π * waveFrequency + 2π * d);
```

Default waveHeight 0.5, waveFrequency 0.5, waveLength 15. Calm/Normal/Wild scale waveHeight
(0.25/0.5/0.9) and frequency (0.35/0.5/0.75). The GPU mesh and CPU sample share those values
via a `WaveSettings` ScriptableObject so physics = optics.

**Coupling contract:** `WaveRace86LowPolyWater` and `WaterHeight.Sample()` MUST
both read the same `WaveSettings` ScriptableObject (waveOriginPosition, amplitude,
frequency, waveLength, wave-zone multipliers). Any change to the wave formula or
settings requires updating both sides and re-running the Task 3.2 self-test with
non-default presets and a non-zero origin; the ≤0.05 m agreement is the gate.

**Why 15 m wavelength and a regenerated mesh:** the imported mesh has 15 m facets
(750 m / 50). With the originally planned 0.75 m wavelength the waves alias completely
(20 facets per wavelength — the surface looks flat), the craft bobs at 24–35 Hz at race
speed (18–26 m/s) and wave normals reach 77–82°, so "physics matches the visible surface"
only holds at vertices, not in between. With waveLength 15 m on ≈3.75 m facets there are
4 facets per wavelength, bobbing is 1.2–1.7 Hz, and tilt stays ≤21° even in Wild
(amplitude 0.9 m): waves are visible, rideable, and CPU and mesh agree between vertices.

**Rationale:** the user explicitly wants the LowPoly Water look; the original asset has no CPU
height query, so the jet ski would otherwise float through waves.

**Alternatives:** Gerstner shader (rejected: heavier, different look), static water plane
(rejected: no wave gameplay), full Gerstner CPU+GPU rewrite (deferred), keep the imported
50×50 mesh at runtime (rejected: 15 m facets alias any playable wavelength — even with
15 m waves the optics stay flat).

**Platform boundary:** `WaterShaded.shader` targets URP-compatible built-in-style lighting;
verify on Linux URP. If it renders pink, use `Universal Render Pipeline/Lit` with the same
faceted mesh and foam texture as fallback — still Linux-only work.

### 5. Jetski and rider models from the reference images

**Decision:** `MeshGenerator.cs` builds faceted jetski hulls and low-poly rider bodies
(head/torso/arms/legs) from primitive-based polygon meshes. Design inputs are the reference images
in `design/references/`: `stunts.jpg` (poses, sunset mood),
`wave-race-64-20261208-soundtrack-stickers.jpg` (rider color blocking, helmet shapes, hull
two-tone schemes) and `n64_waverace_label.jpg`. The 4 hull schemes are white/red, blue/purple,
dark/checkered, red/yellow; the 4 riders use distinct helmet/suit colors and lean/stand poses.
All meshes are generated from scratch; no models from the old project are reused. No
Kawasaki/Nintendo logos, decals or exact artwork.

**Rationale:** user requirement; procedurally generated meshes avoid needing a modeller and keep
the low-poly style consistent.

**Alternatives:** importing third-party character models (rejected: style mismatch, licensing),
placeholder cubes (rejected: contradicts art direction).

**Platform boundary:** meshes/materials are platform-agnostic URP assets.

### 6. Courses as ScriptableObjects + editor validator

**Decision:** one `CourseDefinition.asset` per course under `Assets/WaveRace86/Resources/Courses/`,
with buoy sequence, waypoints, boundary polygon, obstacles, wave preset and environment colors.
Layouts are derived from the Normal/Hard course maps in `design/references/` (see
`design/reference-index.md`), not traced asset copies. `CourseValidator.Run` checks buoy lanes,
obstacle safety radius, closed boundaries and start-gate direction; `CourseDefinition` assets are
generated by `SceneBuilder`/`CourseAuthoring` editor script so the local model can edit data in
code rather than clicking in the Editor.

**Rationale:** data-driven courses make difficulty variants and headless validation possible.

**Alternatives:** hand-authored scenes per course (rejected: untestable, slow for local model),
random procedural courses (rejected: manual specifies fixed circuits).

**Platform boundary:** pure data + standard Unity types.

The local model derives the actual coordinates from `design/course-map-guide.md`
and the joint layout draft `design/course-layouts.md` (Streckenführung, land
polygons, wave origin/wind, BIG/SMALL/RAMP wave zones, Normal/Hard deltas).
Those docs are the interpretation layer between the reference images and the
ScriptableObjects; `CourseValidator.Run` remains the acceptance gate.

### 7. Input: Unity Input System behind `IInputSource`

**Decision:** `Assets/WaveRace86/Settings/WaveRace86Input.inputactions` defines
`Steer` (Vector2), `Trick` (Button), `Pause` (Button), `Navigate` (Vector2), `Submit`,
`Cancel`, `NextTab`, `PrevTab`. `InputSystemSource` binds gamepad (left stick/D-pad, A, B,
Start, LB/RB) and keyboard (arrows/WASD, Space, Escape, Enter). `AndroidTouchSource` is a
documented stub file only, not compiled-in behavior. `MenuNav` uses the same abstraction.

**Rationale:** controller support is a phase-1 requirement; an interface makes touch additive.

**Alternatives:** legacy `Input` (rejected: no gamepad action map), direct `Gamepad.current`
(rejected: no fallback, no abstraction).

**Platform boundary:** only `Input/` and `Platform/` change in later phases.

### 8. Audio: recovered MP3s optional, procedural fallback required

**Decision:** copy the 8 MP3s from `design/asset-library/music/` into
`Assets/WaveRace86/Audio/Music/` only if licensing is acceptable; `AudioManager` must work with
either `AudioClip` assignments or procedural tone/loop generators. Music zones crossfade by
distance/lap; `option.mp3` for options, `victory.mp3` for results. SFX (engine, splash, buoy,
trick, crash, UI) are procedural so no extra assets are needed.

**Rationale:** user wants the music back, but it is fan-extracted material; a fallback keeps the
game shippable regardless.

**Platform boundary:** `AudioSource` works on all targets.

### 9. Build and AppImage packaging

**Decision:** `Assets/WaveRace86/Editor/LinuxBuild.cs` exposes `BuildLinux()` calling
`BuildPipeline.BuildPlayer` for `StandaloneLinux64` to
`Builds/WaveRace86/WaveRace86.x86_64`. `tools/build-appimage.sh` assembles
`Builds/AppDir/usr/bin/` (player + `_Data`), `AppRun`, `WaveRace86.desktop`, icon PNG and runs
`appimagetool` to produce `Builds/WaveRace86-x86_64.AppImage`. `tools/smoke-test-appimage.sh`
launches it with a timeout and greps the log for a title-screen readiness marker and no
exceptions. Version string and integer code live in `Assets/WaveRace86/Scripts/Core/Constants.cs`
and `ProjectSettings/ProjectSettings.asset`.

**Rationale:** AppImage is the user's stated Linux deliverable; scripts are reproducible by the
local model.

**Alternatives:** flat tarball (rejected: user asked AppImage), Unity Cloud Build (rejected: no
cloud), snap/flatpak (rejected: heavier).

**Platform boundary:** all packaging lives in `tools/` and `Editor/LinuxBuild.cs`; no gameplay
code knows about AppImage.

### 10. Menu visual system

**Decision:** implement the menus with Unity uGUI (`UnityEngine.UI.Text`, no
TextMeshPro dependency) from a `MenuTheme` ScriptableObject and procedurally
generated 9-slice sprites:

```
Assets/WaveRace86/UI/            MenuController.cs, MenuNav.cs, MenuTheme.cs,
                                 CircuitRankingScreen.cs, WatercraftSelectScreen.cs
Assets/WaveRace86/Editor/        MenuSpriteFactory.cs (gradient plates, slider bars,
                                 thumbnails frames, 9-slice borders)
Assets/WaveRace86/Art/UI/        generated sprites, MenuTheme.asset
```

`Menu.unity` renders a live 3D water/jet ski scene; the UI canvas is Screen Space
Overlay on top. The exact screens, palette and layout are in
`design/menu-style.md`; the behavior contract is `specs/menu-visual-design/spec.md`.
Fonts are built-in (Liberation Sans / Unity default bold), all text uppercase,
English; no imported fonts, logos or traced artwork.

**Rationale:** the three reference screenshots define a strong, consistent look,
and generating the plates procedurally keeps the low-poly art pipeline (decision 5)
and the legal constraint intact. uGUI avoids adding a package.

**Alternatives:** UI Toolkit/UIDocument (rejected: different styling pipeline for
the local model), imported UI packs (rejected: style/licensing mismatch).

**Platform boundary:** uGUI and the generated sprites work on desktop and later
Android; touch adds an input source only, no UI rework.

### 11. Course orientation variants

**Decision:** one `CourseDefinition.asset` per course (no per-difficulty assets).
`CourseVariant` enum = `Standard | Mirrored | Reversed | MirroredReversed`;
`CourseDefinition.ApplyOrientation(CourseVariant)` returns a transformed runtime
copy: mirror = negate X on waypoints, buoys, boundary polygon, land polygons,
obstacles, ramp/ring zones and wave origin/wind; reverse = reverse waypoint and
buoy order, flip gate direction, swap Red/Yellow buoy kinds (so "red = pass
right" still holds), then mirror first when combined. `CourseLibrary.Get(id,
variant)` caches the four variants. `OptionsMenu` exposes an orientation
selector; `SaveService` keys records by `(courseId, variant)`; Expert/Reverse
uses `Reversed` for all 8 courses. `CourseDefinition` also carries `DifficultyVariant` (Normal/Hard),
each with its own waypoints, buoy sequence, obstacles and AI speed modifier;
orientation applies on top, so `CourseValidator.Run` validates 4 orientations
× 2 difficulties × 8 courses = 64 checks plus the open Dolphin Park area.

**Rationale:** the user wants reversed Expert courses and additionally mirrored,
reversed and mirrored+reversed variants. Deriving them from one asset avoids 4×
asset duplication and keeps the specs' constants single-sourced.

**Alternatives:** separate assets per variant (rejected: drift), separate
circuits per orientation (rejected: the user asked for both orientations as
options, not new circuits).

**Platform boundary:** pure data transformation in `Courses/`, no platform APIs.

## Risks / Trade-offs

- [LowPolyWater shader is built-in-pipeline style and may render pink under URP] → verify with a
  headless material/shader check; fall back to URP/Lit with the same faceted mesh and foam texture.
- [Farland Skies scripts break compilation if imported] → only import selected textures/materials;
  see `design/reference-index.md`; run a compile check after each import.
- [Fan-extracted music and WR64-derived designs carry legal risk] → keep references in
  `design/`, ship only original low-poly shapes/colors; procedural audio fallback; no logos/names.
- [Pure-C# race state plus MonoBehaviour driver adds a thin layer] → worth it for headless
  self-tests; keep the driver under 200 lines.
- [AppImage tooling (`appimagetool`) may not be installed] → `tools/build-appimage.sh` must check
  and print a clear install command; smoke test is skipped with an explicit warning, not silently.
- [Local model may regress earlier tasks] → each task ends with a headless self-test commit/check;
  `tasks.md` keeps tasks small and ordered.
- [Split-screen 2P VS needs two cameras and gamepad pair handling] → implement as an additive
  mode after the single-player loop is green; no shared-code rewrites.

## Migration Plan

1. Bootstrap Unity project files into the existing repo (no existing `Assets/` to overwrite).
2. Add packages through the Pipeline commands; verify `Packages/manifest.json` read-only.
3. Build code/data in the order of `tasks.md`; after each group run `WaveRace86SelfTest.Run`.
4. Generate `.meta` files via Unity, commit them with their assets.
5. Build Linux player, package AppImage, run smoke test, commit the final state.
6. Rollback is a `git revert`/`git reset` to the last green task commit; bootstrap is the restore
   point (no destructive commands on user data).
7. Later phases add `AndroidTouchSource`, `MobilePlatformServices`, Windows and Android build
   scripts without touching `Race/`, `Courses/`, `AI/` or `Stunt/`.

## Open Questions

- Exact per-course geometry (buoy coordinates, boundary polygons) can be authored from the map
  images during the course tasks; the specs fix the rules and count, not the coordinates.
- Exact hull polygon counts and rider limb proportions can be tuned during the art tasks; the
  specs fix the count, color schemes and low-poly style, not the triangulation.
