# Assumptions Log

Filled by the autonomous `/overnight` run whenever the AI resolves an ambiguity
itself instead of asking the user. Format per entry:

```
## YYYY-MM-DD HH:MM — <short question>
- **Decision:** <what was chosen>
- **Source:** <file / spec requirement that decided it>
- **Task:** <tasks.md task id>
```

## 2026-12-26 12:50 — Editor version for the bootstrap project
- **Decision:** Run the task's exact `unity projects create` command without `--editor-version`;
  the only Editor installed on disk is 6000.3.31f1 (`~/Unity/Hub/Editor/`), so create resolves to it
  and `ProjectSettings/ProjectVersion.txt` must contain 6000.3.31f1 (task acceptance check).
  If create resolves to a different version, retry with `--editor-version 6000.3.31f1` as the
  documented fix.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.1; AGENTS.md Unity CLI runbook
  (Unity 6000.3.31f1 installed).
- **Task:** 1.1

## 2026-12-26 12:50 — What to copy from the bootstrap project
- **Decision:** Copy only `Assets/`, `Packages/`, `ProjectSettings/` from
  `/tmp/opencode/unity/Wave-Race-86-Bootstrap` into the repo root. The repo has none of these
  directories yet, so no OpenSpec/design file can be overwritten; nothing else from the bootstrap
  project (e.g. `.git`, IDE files) is copied.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.1; design.md Decisions §1.
- **Task:** 1.1

## 2026-12-26 13:25 — Cinemachine version selection
- **Decision:** added `com.unity.cinemachine` without a pinned version
  (`unity command package add --name com.unity.cinemachine`), letting the
  registry pick the latest compatible release (resolved to 3.1.8 for Unity
  6000.3.31f1). `com.unity.inputsystem` (1.20.2) and `com.unity.test-framework`
  (1.6.0) were already present from the task 1.1 bootstrap and were skipped.
  `com.unity.pipeline` 1.2.0 was added by `unity pipeline install` as the task
  specifies; manifest was never hand-edited.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.2; design.md
  Decisions §1.
- **Task:** 1.2

## 2026-12-26 13:25 — unity-pipeline skill folders from pipeline install
- **Decision:** `unity pipeline install` created `.github/skills/unity-pipeline/`
  and `.opencode/skills/unity-pipeline/` (agent skill docs shipped with the
  Pipeline package). They are a direct result of the task's mandated command,
  not hand-authored, so they are committed with task 1.2 to keep the tree clean.
- **Source:** observed filesystem change after `unity pipeline install --project-path .`.
- **Task:** 1.2

## 2026-12-26 — Task 1.3 constant values and version
- **Question:** Which exact values go into Constants.cs, and which version string/code?
- **Decision:** VersionString "0.1.0" / VersionCode 1, matching the existing
  `ProjectSettings/ProjectSettings.asset` bundleVersion 0.1.0 (design.md Decision §9 says
  the version lives in both Constants.cs and ProjectSettings). Gameplay constants taken
  verbatim from task 1.3 and race-rules/spec.md: LapCount 3, MaxPower 5, MissLimit 5,
  CourseOutCount 5, CruiseSpeed 18 m/s, MaxSpeed 26 m/s, points table 7/4/2/1/0.
  Advancement tables stay out of Constants.cs (they belong to Scoring.cs, task 2.2).
- **Source:** openspec/changes/build-wave-race-86/tasks.md 1.3; specs/race-rules/spec.md;
  ProjectSettings/ProjectSettings.asset (bundleVersion); WR64 manual research pass
  (see design/research-log.md entry 1.3).
- **Task:** 1.3

## 2026-12-26 — Start-position conflict (noted, not applied)
- **Question:** WR64 manual says the player starts LAST in race 1; race-rules/spec.md says
  the player starts from pole in the first race.
- **Decision:** the spec is binding (research never overrides a spec); no code written for
  start positions in task 1.3. Flagged here so task 2.4 (RaceManager start grid) follows
  the spec, not the manual.
- **Source:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf;
  openspec/changes/build-wave-race-86/specs/race-rules/spec.md ("Laps and start position").
- **Task:** 1.3 (note for 2.4)

## 2026-12-26 14:10 — Members of IPlatformServices / DesktopPlatformServices
- **Decision:** task 1.4 names the files but not the interface members. IPlatformServices gets a
  minimal, documented member set that covers exactly the platform boundary from design.md Decision 2
  ("IInputSource, IPlatformServices and SaveService isolate the only code that will change for
  Windows/Android"): `PlatformName` (diagnostics/save naming), `SaveDataDirectory` (SaveService,
  task 6.4, MUST replace direct `Application.persistentDataPath` use), `Vibrate(seconds)` (Android
  phase haptics; no-op on desktop because gamepad rumble lives in the Input System source),
  `SetFullscreen(bool)` (display mode) and `QuitApplication()` (clean app quit; the pause menu's
  "Quit The Game" returns to the Menu scene per game-shell-and-flow spec, not app quit).
  DesktopPlatformServices is a plain class (headless-constructible for the self-test) and is the
  only place outside nothing else — all Unity platform APIs (`Application.platform`,
  `Application.persistentDataPath`, `Screen.fullScreenMode`, `Application.Quit`) stay inside
  `Scripts/Platform/`, satisfying the task acceptance "no platform API appears outside Platform/".
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.4; design.md Decisions §2;
  specs/build-and-release/spec.md "Platform boundary".
- **Task:** 1.4

## 2026-12-26 14:10 — GameFlow shape and scene names
- **Decision:** `GameFlow` is a static class in `Scripts/Core/` (design.md Decision 2 folder list)
  exposing the three scene-name constants `BootSceneName = "Boot"`, `MenuSceneName = "Menu"`,
  `RaceSceneName = "Race"` (matching `Scenes/Boot.unity|Menu.unity|Race.unity` from design.md and
  the build-and-release spec's "Boot, Menu and Race scenes") plus `LoadRace()`/`LoadMenu()` via
  `SceneManager.LoadScene`. No `LoadBoot()`: the player starts in the Boot scene (AppImage entry)
  and the task only lists LoadRace/LoadMenu; the BootSceneName constant serves SceneBuilder
  (task 6.1) and EditorBuildSettings. Constants are the single source of truth so scene names
  cannot drift between GameFlow, SceneBuilder and build settings.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.4; design.md Decisions §2;
  specs/game-shell-and-flow/spec.md "Scene flow and state cleanup"; specs/build-and-release/spec.md.
- **Task:** 1.4

## 2026-12-26 14:10 — WR64 quit returns to title screen, our spec returns to Menu
- **Decision:** WR64's pause-menu "Quit The Game" returns to the title screen (manual, Time
  Trials section); game-shell-and-flow/spec.md requires the Menu scene to load and the in-progress
  championship circuit to be abandoned. The spec is binding: GameFlow.LoadMenu() loads the Menu
  scene and race/circuit state is discarded with the unloaded Race scene (RaceManager/
  ChampionshipCircuit, tasks 2.4/6.4). Noted now so task 6.1/6.4 does not "restore" WR64 title
  behaviour.
- **Source:** design/research-log.md entry 1.4 (finding 2); specs/game-shell-and-flow/spec.md
  "Scene flow and state cleanup".
- **Task:** 1.4 (applies to 6.1/6.4)

## 2026-12-26 15:30 — No Throttle action despite spec wording "throttle"
- **Decision:** design.md Decision 7 lists exactly the actions Steer, Trick, Pause,
  Navigate, Submit, Cancel, NextTab, PrevTab — no Throttle. watercraft-control/spec.md
  "Input action abstraction" mentions throttle, but "Automatic acceleration" in the same
  spec forbids a held throttle button, so no throttle action is created; A maps to Trick
  (racing) and Submit (menus) per WR64 menu usage (research-log 1.5).
- **Source:** design.md Decision 7; specs/watercraft-control/spec.md "Automatic acceleration".
- **Task:** 1.5

## 2026-12-26 15:30 — Escape bound to both Pause and Cancel; tabs gamepad-only
- **Decision:** design §7 keyboard list (arrows/WASD, Space, Escape, Enter) has no
  dedicated cancel or tab key, so Escape is bound to Pause and Cancel (context decides:
  race HUD reads Pause, menus read Cancel), and NextTab/PrevTab are bound to gamepad
  RB/LB only. Later UI tasks may extend keyboard tab bindings without changing the asset
  schema.
- **Source:** design.md Decision 7; specs/game-shell-and-flow/spec.md "Full gamepad menu
  navigation" (gamepad-only requirement).
- **Task:** 1.5

## 2026-12-26 14:07 — Wave constants: waveLength 15 m + regenerated fine water mesh
- **Question:** The imported Ocean50x50W750H750 has 50x50 quads on 750 m (15 m facets).
  With the originally planned waveLength 0.75 m the waves alias completely (optics flat),
  the jetski bobs at 24-35 Hz at race speed and wave normals reach 77-82°, so "physics
  matches the visible surface" only holds at vertices. How to fix before group 3?
- **Decision:** Option B (user choice on the risk-review decision card): waveLength 15 m,
  and `WaveRace86LowPolyWater` regenerates the water mesh at runtime as 200x200 quads on
  the same 750 m x 750 m extent (~3.75 m facets, ~40k vertices), deformed with the same
  sine formula. Result: 4 facets per wavelength, bobbing 1.2-1.7 Hz at 18-26 m/s, tilt
  <=21° even in Wild. The imported asset stays as look/shape reference. The spec is
  unchanged (it pins no wave constants). Updated: design.md Decisions §4, tasks.md 3.1/3.2,
  and the workflow G3 gateFocus. NOTE: the running workflow instance loaded the script
  before this change and its G3 gateFocus is frozen at the old constants — restart the run
  after group 2 with groups '3,4,5,6,7' (merge G1+G2 into main and switch to main first,
  per the preflight branch check) so the G3 gate reviews the new constants.
- **Source:** user choice on the risk-review decision card (2026-12-26); design.md
  Decisions §4; specs/courses-and-water/spec.md "Low-poly water surface".
- **Task:** 3.1, 3.2 (applies to the G3 gate)

## 2026-12-26 14:19 — Buoy side rule: spec scenario "Wrong yellow pass" vs manual
- **Question:** `specs/race-rules/spec.md` requires "Red buoys SHALL be passed on the right
  and yellow buoys on the left". Scenario "Correct red pass" (buoy on craft's left =
  correct) matches the manual, but scenario "Wrong yellow pass" (buoy on craft's right =
  Miss) describes the manual's CORRECT yellow side. The two scenarios cannot both hold
  under a red≠yellow rule. Which side rule does `RaceState.RegisterBuoyPass` implement?
- **Decision:** The manual rule wins (spec Purpose: rules are "derived from the reference
  manual"): the craft passes to the RIGHT of a red buoy (buoy on craft's left) and to the
  LEFT of a yellow buoy (buoy on craft's right). So `BuoySide.Left` is correct for Red and
  `BuoySide.Right` for Yellow; scenario "Wrong yellow pass" is treated as a typo for
  "buoy on its LEFT side". Self-tests cover all four kind×side combinations, so the manual
  rule and scenario "Correct red pass" are both exercised; scenario "Wrong yellow pass" as
  written is intentionally not asserted.
- **Source:** `design/references/manual/page-05.jpg` ("Route Buoy": "pass to the right of
  a red buoy, and left of a yellow buoy"); https://en.wikipedia.org/wiki/Wave_Race_64;
  https://nexwavegames.eu/en/blogs/wave-race-64-n64-golven-boeien-sunset-bay;
  `openspec/changes/build-wave-race-86/specs/race-rules/spec.md` (scenarios).
- **Task:** 2.1 (also relevant to 2.3 BuoyPassage adapter and 4.x AI buoy sides)

## 2026-12-26 14:26 — Scoring: tie-break for riders outside the final race order; table lengths
- **Question:** The race-rules spec decides a points tie "by whoever crossed the
  Start/Finish gate first in the final race" but does not cover tied riders that are
  not in the final race's finish order (retired/DQ racers score 0 and can tie). The
  spec also gives Hard/Expert tables with 7/8 values without an explicit round range.
- **Decision:** Table length = circuit length per difficulty (Normal 6, Hard 7,
  Expert 8 rounds), confirmed by `design/reference-index.md` §1 and
  `specs/courses-and-water/spec.md` "Difficulty circuits" (Normal 6, Hard 7, Expert 8
  courses). `Scoring.ResolveTie` ranks tied racers by their index in the final race's
  finish order (index 0 = crossed the gate first); racers missing from the order
  (retired/DNF) lose to any racer in it; if all tied racers are outside the order, the
  first of the input list wins (deterministic); empty input returns -1 (no winner).
  `ShouldAdvance` = totalPoints >= threshold for the round just completed; true after
  the final round = circuit cleared and the next difficulty unlocks (game-modes spec).
  Race points stay single-sourced in `Constants.PointsTable` and are forwarded by
  `Scoring.PointsForFinish` (Constants.cs header: "Advancement tables live in
  Scoring.cs (task 2.2), not here").
- **Source:** `openspec/changes/build-wave-race-86/specs/race-rules/spec.md`
  (circuit advancement and tie-break; points needed to advance);
  `design/reference-index.md` §1; `specs/courses-and-water/spec.md`;
  `specs/game-modes/spec.md`; https://nintendo64.pl/wp-content/uploads/Wave-Race-64-USA.pdf
- **Task:** 2.2 (also relevant to 2.4 RaceManager and the group-6 championship/results screens)

## 2026-12-26 14:33 — Trigger adapters (task 2.3): gate-start semantics, Course Out tick rate, buoy-side detection, Watercraft tag
- **Question:** Three adapter details are not fixed by the specs: (1) Does the first
  Start/Finish gate crossing complete a lap or start lap 1 (the grid sits behind the
  gate)? (2) At what rate does the Course Out counter count? (3) How does `BuoyPassage`
  decide which side of the craft the buoy was on, and how do the trigger adapters
  recognise a watercraft collider?
- **Decision:**
  1. `LapTracker.ReportGateCrossed`: the FIRST crossing raises `RaceStarted` and
     registers no lap (lap 1 begins — RaceManager/task 2.4 uses the event to start the
     countdown/lap display); every later crossing calls `RaceState.RegisterLap`, so a
     3-lap race finishes on the fourth crossing. This matches the manual (gate = lap
     boundary, race ends by passing it; grid behind it) and keeps `RaceState` semantics
     ("completed laps") intact.
  2. `CourseOutTracker` counts one tick per `CountIntervalSeconds` = 1 s while outside
     (first count immediate on leaving, timer reset on returning); the WR64 counter is
     time-based (FAQ "Infinite Course Out Time" code) and the spec/manual give no rate,
     so 1 Hz → ≈5 s to retire is an assumption, not a spec value. `Update` drives it via
     `Tick(Time.deltaTime)`; the self-test drives `Tick` with synthetic deltas.
  3. `BuoyPassage.SideOfCraft` projects (buoy − craft) onto the craft's right vector
     `Cross(up, forward)`: negative = `BuoySide.Left`, non-negative = `BuoySide.Right`;
     a buoy dead ahead (zero lateral offset) deterministically counts as Right. This is
     a thin approximation of WR64's pass zones until the real buoy colliders exist
     (tasks 4.1/5.x); `RegisterBuoyPass` still owns the correct/wrong-side rule
     (assumptions-log 2.1).
  4. Trigger adapters recognise watercraft via the Unity tag `Watercraft`: added to
     `ProjectSettings/TagManager.asset` and exposed as `Constants.WatercraftTag` so the
     jetski prefab (task 3.3), AI racers (4.4) and course boundary (4.1) can share it.
- **Source:** `design/research-log.md` entry 2.3 (US manual PDF: Course Out, Start/Finish
  gate, grid/start position; GameFAQs Pyro_Vesten FAQ: time-based Course Out counter;
  obsoletegamer.com: perimeter/counter description);
  `openspec/changes/build-wave-race-86/specs/race-rules/spec.md`;
  `openspec/changes/build-wave-race-86/design.md` Decision 3.
- **Task:** 2.3 (also relevant to 2.4 RaceManager, 3.3 JetskiController tag, 4.1 course boundary)

## 2026-12-26 14:40 — Task 2.4: first-race grid, countdown duration and race-end semantics
- **Question:** (1) The manual says "In the first race, the player always starts last"
  while the spec says the player starts from pole — which wins? (2) How long is the
  start countdown? (3) When does the race end if other racers have not finished yet,
  and how are they ordered for the next grid?
- **Decision:**
  1. The spec wins: `RaceManager.SetupRace` puts the player on pole in the first race
     (no previous finish order) and uses the previous finish order afterwards
     (specs/race-rules "Laps and start position": "the starting grid SHALL follow the
     previous race's finishing order, with the player starting from pole in the first
     race"). The WR64 manual's "player starts last" is a design-reference fact only
     (research-log 2.4); a later change may revisit it, but specs are binding.
  2. Countdown duration is not specified anywhere, so `CountdownSeconds` defaults to
     3 s ("3, 2, 1, GO" per research-log 2.4) and is an inspector-settable field;
     `CountdownChanged(seconds)` fires for 3, 2, 1 and `CountdownFinished` fires at
     GO. This is an assumption, not a spec value.
  3. The race ends for the driver as soon as the PLAYER's `RaceState.Outcome` leaves
     `Racing` (Finished → finish result; Retired by 5th miss or Course Out → RETIRE
     result, 0 points). The final order is built in three groups, each in grid order
     (deterministic): finishers by completion, then riders still racing, then retired
     riders — so a retired rider never scores ahead of riders still on the course
     (their `Outcome` stays non-Finished, `ComputePoints()` still awards 0). Real AI
     progress tracking is task 4.4; this keeps the 2.4 driver headless and testable.
     Because every racer is always listed in the finish order, the next race's grid
     always contains the full roster (retired/DNF riders simply start further back).
- **Source:** `openspec/changes/build-wave-race-86/specs/race-rules/spec.md`
  ("Laps and start position", "Miss penalty and disqualification", "Course Out
  counter"); `design.md` Decision 3; `design/research-log.md` entry 2.4 (manual
  start-position/rocket-start text, Davenport guide + playthrough "3 2 1 go").
- **Task:** 2.4 (race-end ordering also relevant to 4.4 AiRacer and 6.1 SceneBuilder)

## 2026-12-26 14:53 — Task 3.1 water import: GUID-preserving copy, WaveSettings placement, mesh topology
- **Decision:**
  1. The four imported files (`Ocean50x50W750H750.asset`, `WaterShaded.shader`,
     `LowPolyWaterMaterial.mat`, `Foam.tga`) are copied into `Assets/WaveRace86/Art/Water/`
     **together with their original `.meta` files from the asset library, unmodified**.
     Reason: `LowPolyWaterMaterial.mat` references `WaterShaded.shader` by GUID
     `16516895e8a79bf49a6562c3c3b84cbf` and its `_ShoreTex` by Foam.tga's GUID
     `5fbcffe9c2077f04186883cb39275fcc`. If Unity assigned fresh GUIDs on import, the
     material would reference a missing shader/texture (pink water). Copying existing
     generated `.meta` files preserves those links; this is not hand-editing metas
     (the guardrail forbids editing them, and Unity adopts the copied GUIDs as-is).
     The material's remaining texture GUIDs point to files outside the four-file scope and
     fall back to Unity defaults; missing references are import warnings, not errors.
  2. `WaveSettings.cs` lives next to `WaveRace86LowPolyWater.cs` in
     `Assets/WaveRace86/Art/Water/` (namespace `WaveRace86`). design.md Decision 4 places
     the rewritten water scripts there and design.md §2's folder list has no separate home
     for water ScriptableObjects; task 3.2's `WaterHeight` (Scripts/Watercraft/) references
     it across folders — fine while everything compiles into Assembly-CSharp (no asmdefs,
     design.md §2).
  3. The regenerated water mesh is an **indexed** 201×201-vertex quad grid
     (40,401 vertices ≈ the task's "≈40k vertices"), not the original asset's de-indexed
     triangle soup (which would be 240,000 vertices for 200×200 quads). The faceted/low-poly
     look comes from the coarse 3.75 m grid; normals are recalculated each frame exactly as
     the original `LowPolyWater.GenerateWaves()` does. The task's vertex budget is binding
     over the original's de-indexing trick.
  4. `WaveSettings` defaults are the design.md Decision 4 values: waveHeight 0.5 m,
     waveFrequency 0.5 Hz, waveLength 15 m, waveOriginPosition (0,0,0). The original asset
     script's `waveLength = 0.75` is explicitly superseded (design.md §4 alias analysis).
     Calm/Normal/Wild multipliers and wave-zone multipliers are NOT added in 3.1 — they
     belong to tasks 3.2/4.3 (`WaveConditions`); keeping 3.1 minimal avoids speculative fields.
  5. `WaveRace86LowPolyWater` only builds/deforms the mesh and reads `WaveSettings`; it does
     not assign the imported material or create scene objects — scene/prefab wiring lands with
     the later SceneBuilder tasks. The "pink shader → URP/Lit fallback" clause cannot be
     judged headlessly (`-nographics`); task 3.1's gate is the clean import/compile log, and
     the fallback stays available for the first on-screen check.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 3.1; `design.md` Decisions
  §2 and §4; `design/asset-library/LowPoly Water/Materials/LowPolyWaterMaterial.mat` +
  `.meta` GUID cross-references (verified by grep); `design/research-log.md` entry 3.1.
- **Task:** 3.1 (placement/topology also relevant to 3.2 WaterHeight and 6.1 SceneBuilder)

## 2026-12-26 21:40 — How the 3.2 self-test expresses Calm/Normal/Wild presets and zone multipliers
- **Decision:** Task 3.1 deliberately deferred the Calm/Normal/Wild driver
  (`WaveConditions.cs`, task 4.3) and the wave-zone multipliers (task 4.1) out of
  `WaveSettings`. The 3.2 self-test therefore expresses the presets as detached
  `WaveSettings` instances carrying the design.md §4 scaled values (Calm 0.25/0.35,
  Normal 0.5/0.5, Wild 0.9/0.75 amplitude/frequency) and asserts the ≤0.05 m
  CPU-vs-mesh agreement for each, plus a non-zero `waveOriginPosition`.
  `WaterHeight.Sample` has an explicit-`WaveSettings` overload so tasks 4.1/4.3 can
  plug zone/preset logic in without breaking the coupling contract; no preset or
  multiplier fields are added to `WaveSettings` now (avoids speculative fields,
  same reasoning as the 3.1 entry).
- **Source:** `design.md` Decisions §4 (Calm/Normal/Wild scaling 0.25/0.5/0.9 and
  0.35/0.5/0.75); `openspec/changes/build-wave-race-86/tasks.md` tasks 3.2, 4.1, 4.3;
  `design/assumptions-log.md` 3.1 entry 4.
- **Task:** 3.2

## 2026-12-26 21:40 — How the headless self-test deforms the water mesh without Play Mode
- **Decision:** Unity batch mode (`-nographics -executeMethod`) never runs
  `Awake`/`Update`, so `WaveRace86LowPolyWater`'s two lifecycle methods cannot build
  and deform the grid for the test. `BuildGridMesh()` became public (with the grid
  description restored in its doc) and `GenerateWaves()` gained a `float time`
  parameter and became public; `Update` now calls `GenerateWaves(Time.time)`.
  Runtime behaviour is unchanged (Awake/Update drive the same code); the task 3.1
  behaviour and constants are untouched.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 3.2 ("CPU height
  equals the mesh vertex height"); `design/autonomous-run.md` (headless self-test
  after each task).
- **Task:** 3.2 (touch of 3.1 code is test-entry-point only)

## 2026-12-26 21:40 — WaterHeight.Sample signature and shared-settings mechanism
- **Decision:** The spec pins `WaterHeight.Sample(x, z, time)` (three arguments), so
  that exact signature reads a static `WaterHeight.Settings` property with the same
  fallback as the mesh component (unassigned → `WaveSettings.CreateDefault()` with
  the design.md 0.5/0.5/15/origin-0 defaults). An additional four-argument overload
  `Sample(x, z, time, settings)` reads an explicit asset (used by the self-test and
  reserved for task 4.1 wave zones). The formula mirrors `GenerateWaves` operation
  for operation (flatten to y=0, distance from origin, `% waveLength / waveLength`,
  `sin(time·2π·freq + 2π·d)`) so CPU and mesh agree bit-for-bit, well inside the
  0.05 m gate.
- **Source:** `specs/courses-and-water/spec.md` "Low-poly water surface" scenario;
  `design.md` Decisions §4 coupling contract; `Assets/WaveRace86/Art/Water/WaveRace86LowPolyWater.cs`.
- **Task:** 3.2

## 2026-12-26 15:14 — Batch-mode MeshFilter returns a frozen mesh snapshot; self-test reads the component's mesh directly
- **Decision:** During task 3.2 verification the self-test compared
  `WaterHeight.Sample` against `meshFilter.mesh.vertices` and saw values frozen
  at the state present at first access. Instance-ID diagnostics proved the cause:
  in `-nographics` batch mode, after `meshFilter.mesh = mesh`, the MeshFilter's
  mesh getter returns a DIFFERENT Mesh instance — a snapshot clone of the assigned
  mesh taken at first getter access, never updated afterwards (the component's own
  `mesh` field kept the fresh deformation; `meshFilter.mesh` did not). Play mode
  is unaffected (the renderer uses the assigned mesh internally; the getter quirk
  only affects script reads in batch mode). The self-test therefore reads the
  authoritative deformed vertices via the new public entry point
  `WaveRace86LowPolyWater.GetWaterMesh()` instead of `meshFilter.mesh`; the
  runtime path (`meshFilter.mesh = mesh` in `BuildGridMesh`) is unchanged.
- **Source:** task 3.2 verification runs (`/tmp/opencode/wr86-3-2.log`,
  `[DIAG-BUILD] compID=-602 newMeshID=-604 filterID=-600 filterMeshID=-606`);
  `specs/courses-and-water/spec.md` "Low-poly water surface" (0.05 m gate).
- **Task:** 3.2

## 2026-12-26 23:05 — JetskiController: kinematic movement + public Tick(dt) entry point
- **Decision:** JetskiController moves the transform kinematically (no Rigidbody, no
  physics dependency) and exposes every transition through a public `Tick(float dt)`
  that `Update` feeds in play mode. Unity batch mode (`-nographics -executeMethod`)
  never runs Update, so the task 3.3 self-tests (speed, yaw, wave coupling,
  airborne/landing) drive `Tick(dt)` directly — the same pattern as RaceManager
  (task 2.4, entry above). Race trigger adapters (2.3) live on their own colliders,
  so the kinematic craft does not block buoy/lap/course-out detection.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 3.3;
  `design/autonomous-run.md` (headless self-test after each task); task 2.4 entry.
- **Task:** 3.3

## 2026-12-26 23:05 — Top-speed curve between cruise (18) and MAX POWER (26)
- **Decision:** The spec pins the endpoints only (18 m/s cruise at power 0, 26 m/s at
  MAX power 5). JetskiController interpolates linearly: `TopSpeedForPower(p) =
  Lerp(18, 26, clamp01(p/5))`, i.e. 18/19.6/21.2/22.8/24.4/26 for levels 0–5.
  Acceleration is 10 m/s² so the craft reaches 18 m/s in 1.8 s — inside the spec's
  "within 2 seconds" window — with no throttle input (spec "Automatic acceleration";
  the no-Throttle-action decision is already logged in the 1.5 entry above).
- **Source:** `specs/watercraft-control/spec.md` "Automatic acceleration";
  `Scripts/Core/Constants.cs` (CruiseSpeed 18, MaxSpeed 26, MaxPower 5).
- **Task:** 3.3

## 2026-12-26 23:05 — Yaw scaling with rider Handling/Grip before RiderDefinition exists
- **Decision:** The spec requires yaw "MUST scale with the selected rider's Handling
  and Grip ratings", but RiderDefinition arrives with task 3.4. JetskiController
  carries `HandlingRating`/`GripRating` int fields (1–5, default 3) and scales the
  yaw rate by `(Handling + Grip) / 6`, clamped to [0.2, 1], with a hard cap of the
  spec's 90°/s. At the default 3/3 a full-lock turn yields exactly 90°/s — the spec
  scenario "Full lock turn ... no more than 90 degrees" holds with equality — and
  lower ratings turn visibly slower. Task 3.4 will feed the real rider ratings in.
- **Source:** `specs/watercraft-control/spec.md` "Steering and grip";
  `openspec/changes/build-wave-race-86/tasks.md` tasks 3.3/3.4.
- **Task:** 3.3

## 2026-12-26 23:05 — Lateral drift model for the Grip rating
- **Decision:** The spec scenario only requires that a full-lock turn "drifts
  laterally according to the Grip rating". Model: drift speed =
  `-steer.x * MaxDriftSpeed(4 m/s) * (1 - Grip/5)`, applied along the craft's right
  axis — negative (outward/left of a right turn) like a real watercraft's slide,
  zero at Tight grip (5), strongest at loose grip. Exposed as `CurrentDriftSpeed`
  for the self-test; the tuning axis Loose↔Tight (task 3.4) may scale it further.
- **Source:** `specs/watercraft-control/spec.md` "Steering and grip" scenario;
  research-log 3.3 (WR64 manual: grip = water resistance, loose = more slip).
- **Task:** 3.3

## 2026-12-26 23:05 — Airborne/landing transition details
- **Decision:** The spec scenario launches the craft when a wave crest is "at least
  1.5 m above its current height". Implementation: while grounded the craft rides
  `WaterHeight.Sample` exactly (y snapped to the surface); each tick it samples the
  surface `LaunchLookAhead` (3 m, tunable field) metres ahead — if that is ≥1.5 m
  above the ride height, the craft becomes airborne with 6 m/s upward velocity while
  keeping its horizontal speed ("keeps its velocity"), flies ballistically
  (g = 9.81 m/s²) and lands when its y drops to the surface, firing the
  `LandingSplash` event — the hook for the splash effect/sound that task 6.3 adds.
  With the default 0.5 m waves the maximum crest-above-rise is 1.0 m, so only big
  waves/ramps/wave zones (task 4.1) launch — matching the spec threshold. WR64
  research (research-log 3.3) confirms waves catapulting the craft into the air.
- **Source:** `specs/watercraft-control/spec.md` "Water surface coupling" scenario;
  `design/research-log.md` 3.3 entry; `design.md` Decision 4 (coupling contract).
- **Task:** 3.3

## 2026-12-26 15:36 — Rider roster: names and rating spread
- **Decision:** The spec fixes "4 selectable riders" with five 1–5 ratings but no names or
  values. Original names (not Wave Race 64 characters, per the menu-visual-design spec):
  Kai (id 1, all-rounder 3/3/3/3/3), Mira (id 2, cornerer: Handling 5, Grip 4,
  CollisionStability 2, MaxSpeed 2, Acceleration 3), Rex (id 3, speed brawler: Handling 1,
  Grip 2, CollisionStability 5, MaxSpeed 5, Acceleration 3), Sunny (id 4, grip technician:
  Handling 4, Grip 5, CollisionStability 3, MaxSpeed 3, Acceleration 2). Order in each
  tuple: Handling/Grip/CollisionStability/MaxSpeed/Acceleration. The spread covers
  Handling 1–5 so the spec scenario "Compare riders" (Handling 5 vs Handling 1) is
  literally satisfiable. RiderId doubles as the watercraft id for tuning persistence
  (1:1 rider↔watercraft pairing per the Watercraft Select layout).
- **Source:** `specs/watercraft-control/spec.md` "Rider statistics"; research-log 3.4
  (manual: 4 riders, five 1–5 star axes, balanced archetypes); design.md Decision 5
  (hull schemes white/red, blue/purple, dark/checkered, red/yellow pair with ids 1–4).
- **Task:** 3.4

## 2026-12-26 15:36 — Rider/tuning speed model under the 26 m/s MAX-power cap
- **Decision:** The race-rules spec says each power level "MUST increase top speed up to
  a maximum of 26 m/s at MAX", so no rider or tuning setting may push top speed above
  Constants.MaxSpeed (26). Model: the rider's MaxSpeed rating scales the whole
  cruise→max band by `1 + (rating - 3) * 0.04` (0.92 / 1.00 / 1.08 for ratings 1 / 3 / 5),
  the max endpoint is hard-capped at 26, and tuning factors scale the max endpoint only
  (capped) while the Engine axis scales acceleration. The neutral rating 3 reproduces the
  spec anchors exactly: 18 m/s cruise, 26 m/s at MAX, linear in between — so the task 3.3
  self-tests and the "Automatic acceleration" scenario hold for the default rider.
- **Source:** `specs/race-rules/spec.md` "Engine power" (26 m/s at MAX);
  `specs/watercraft-control/spec.md` "Automatic acceleration" (18 m/s base cruise);
  research-log 3.4 (WR64: Top End = higher max, Dash = quick starts).
- **Task:** 3.4

## 2026-12-26 15:36 — Tuning effect multipliers and the yaw cap
- **Decision:** Each axis is a 0..1 value (0 = Light/Dash/Loose end, 1 = Heavy/Tight/Top
  End end); NORMAL = all axes 0.5. Pure effect factors, all exactly 1.0 at NORMAL:
  YawFactor = Lerp(1.2, 0.8, Handling) (Light turns sharper), AccelerationFactor =
  Lerp(1.2, 0.8, Engine) (Dash accelerates quicker), TopSpeedFactor =
  Lerp(0.85, 1.15, Engine) * Lerp(1.03, 0.97, Grip) (Top End/Loose raise the cap-bound
  top speed, Dash/Tight lower it), DriftFactor = Lerp(1.3, 0.7, Grip) (Loose slips more).
  Yaw stays hard-capped at 90°/s (JetskiController.MaxYawRateDegPerSec) regardless of
  tuning — the "Steering and grip" spec makes 90°/s a maximum. Following the official
  manual, Handling affects yaw only; the FAQ's "Light handling lowers top speed" detail is
  not modelled.
- **Source:** `specs/watercraft-control/spec.md` "Steering and grip" and "Watercraft
  tuning"; research-log 3.4 (manual Watercraft Setting descriptions).
- **Task:** 3.4

## 2026-12-26 15:36 — CollisionStability is data-only in group 3
- **Decision:** The five ratings MUST "affect control behavior", but Collision Stability
  governs collision reactions, and no collision-reaction code exists yet in group 3 (the
  AI collision model arrives with task 4.4 and the player collision reaction with group 6;
  ai-opponents spec: "AI opponents SHALL use the same Collision Stability rating").
  RiderDefinition carries the rating and JetskiController exposes it via ApplyRider for
  those tasks to consume; the 3.4 self-test asserts it is carried and clamped, not a
  physical effect. The four control ratings (Handling, Grip, MaxSpeed, Acceleration) are
  fully wired into JetskiController behaviour now.
- **Source:** `specs/watercraft-control/spec.md` "Rider statistics";
  `specs/ai-opponents/spec.md` "Collision stability"; tasks.md 4.4/6.x.
- **Task:** 3.4

## 2026-12-26 15:36 — SaveServiceStub semantics and the persistence seam
- **Decision:** Task 3.4 needs persistence "via SaveServiceStub that is swapped for the
  real one in group 6" (task 6.4 implements Scripts/Core/SaveService.cs, JSON in
  persistentDataPath). Seam: a minimal `ISaveService` (Load/Save/Delete/ContainsKey on
  string keys) in Scripts/Core/SaveServiceStub.cs, with SaveServiceStub as an in-memory
  implementation. TuningStore (TuningPreset.cs) takes an ISaveService, keys custom tuning
  per watercraft (`tuning/watercraft-<id>`), and falls back to NORMAL on missing/corrupt
  data. The self-test simulates a session restart by building a new TuningStore over the
  same stub instance; real cross-session persistence arrives with the 6.4 SaveService.
  CUSTOM values serialize as `CUSTOM|<h>|<e>|<g>` (invariant, 3 decimals), NORMAL as
  `NORMAL`.
- **Source:** tasks.md 3.4 and 6.4; `specs/watercraft-control/spec.md` "Watercraft
  tuning" scenario "Save custom tuning"; design.md Decision 2 (SaveService in Core/).
- **Task:** 3.4

## 2026-12-26 15:36 — RiderDefinition as ScriptableObject with a code roster
- **Decision:** design.md Decision 2 keeps rider data as ScriptableObjects ("editable and
  diffable"), so RiderDefinition is a ScriptableObject. No .asset files are authored in
  group 3; the four default riders are created in code via `ScriptableObject.CreateInstance`
  (headless-safe in batch mode) and serve as the testable source of truth until the art
  tasks (5.1) and the Watercraft Select screen (6.7) author assets under
  `Assets/WaveRace86/Resources/Riders/`. Ratings are clamped to 1–5 on apply.
- **Source:** design.md Decisions 2 and 5; tasks.md 3.4/5.1/6.7.
- **Task:** 3.4

## 2026-12-26 15:36 — Clarification: exact implemented speed formula (task 3.4)
- **Decision:** Implementing the earlier 3.4 entries literally ("tuning factors
  scale the max endpoint only") would make Top End/Loose gains vanish entirely,
  because the power band's max endpoint is already the 26 m/s cap. Implemented
  formula instead: `CurrentTargetSpeedAt(power) = Min(26, TopSpeedForPower(power)
  * riderBand * tuning.TopSpeedFactor)` with `riderBand = 1 + (MaxSpeedRating-3)
  * 0.04`. This scales the whole 18→26 band uniformly (so the neutral rider/NORMAL
  tuning reproduces TopSpeedForPower exactly at every power level, keeping the
  task 3.3 anchors), hard-caps at 26 m/s at every level (race-rules/AI specs), and
  lets Top End/Loose gains show at power < 5 ("below the cap"). Dash lowers the
  whole band including the 18 m/s cruise target — consistent with the manual's
  engine trade-off (Dash = quick starts, lower top speed); the "Automatic
  acceleration" 18 m/s requirement holds for the default rider/NORMAL tuning.
- **Source:** `specs/race-rules/spec.md` "Engine power"; research-log 3.4
  (manual Watercraft Setting); implementation in Scripts/Watercraft/JetskiController.cs.
- **Task:** 3.4

## 2026-12-26 18:40 — Task 4.1 course-data authoring decisions
- **Decision:** Nine decisions for generating the CourseDefinition assets:
  1. Coordinates are derived from `design/course-layouts.md` (the agreed interpretation layer);
     the map images are design references, not blueprints, and `CourseValidator.Run` is the
     acceptance gate (`design/course-map-guide.md` conversion procedure).
  2. Task 4.1 authors ONE dataset per course (the Normal baseline). `CourseVariant` orientations
     (task 4.5), `DifficultyVariant` Normal/Hard (task 4.6) and the 64-variant validator sweep
     (task 4.7) layer on top of these assets; 4.1 validates the 9 base assets.
  3. Course extents stay within ±300 m of the origin so every course fits the 750 m × 750 m water
     extent (design.md Decision 4) with room for the wave origin on the open-water side.
  4. Buoy counts are even (8–12) so strict Red/Yellow alternation also holds across the loop seam;
     buoys are sampled along the center-line with alternating ±12 m lateral offsets (WR64 slalom),
     skipping positions within 22 m of a waypoint, inside the boundary margin, inside land polygons
     or closer than 12 m to an already-placed buoy.
  5. Obstacle safety radius is 6 m from any buoy or center-line waypoint (courses-and-water spec
     "Obstacle placement validation"); obstacles also stay inside the boundary and outside land.
  6. Wave-zone amplitude scales: BIG 1.5, SMALL 0.4, RAMP 1.5 (course-layouts.md common model).
     Wave origins/winds follow the confirmed per-course table in course-layouts.md (settled
     decision 3).
  7. `dolphin-park`: no buoys, no waypoints, no start gate, `isLapCourse = false`; an outer
     boundary polygon contains the open area; land = crescent island + small SW tree island;
     stunt checkpoints/rings are added by the later Stunt Mode tasks (not in the 4.1 field list).
  8. `CourseLibrary` carries the authoritative circuit composition (Normal 6 / Hard 7 / Expert 8,
     course-layouts.md "Circuit composition") and the confirmed display names; Expert uses the
     Reversed orientation at runtime (task 4.5), not a separate asset.
  9. Start-gate direction must agree with the first waypoint leg within 20°; gate arrows come from
     course-layouts.md (coral-bay west/CCW, amber-bay west, harbor-blue east/CW, neon-city west,
     fortress-reef east/CW, mirror-lake west/CCW, palm-atoll west/CCW, frost-coast north).
- **Source:** `design/course-layouts.md` (layout + settled decisions), `design/course-map-guide.md`
  (conversion procedure), `design/reference-index.md` §6 (image crosswalk), research-log 4.1.
- **Task:** 4.1

### Addendum — obstacle clearance rules (2026-12-26, appended while writing CourseValidator)

- The buoy sampler (`CourseAuthoring.SampleBuoys`) skips candidate positions closer than **8 m to
  any obstacle**, on top of the ≥6 m spec safety radius, so generated buoys always clear obstacles.
- Authoring guideline for hand-placed obstacles: **≥20 m from the center-line** and **≥10 m from
  boundary edges**, so obstacles read as scenery off the racing line.
- **Relaxation:** at the two narrow-channel difficulty points — mirror-lake's east-channel rock
  grid and frost-coast's ice-block channel — the center-line rule is relaxed to **≥10 m** because
  the channel is only ~30–40 m wide and the obstacles *are* the difficulty (spec: "higher
  difficulties MUST increase ... obstacle count"; the 4.6 Hard variants will add more, not move
  these). The validator still enforces the binding **6 m safety radius** from every buoy and
  waypoint (spec "Obstacle placement validation"), and the 8 m sampler filter keeps buoys clear.
- **Source:** `specs/courses-and-water/spec.md` "Boundary buoys and obstacles",
  `design/course-layouts.md` §3 (mirror-lake black square grid) and §7 (frost-coast narrow
  passages).
- **Task:** 4.1

## 2026-12-26 — Task 4.2 buoy-lane and closed-boundary check geometry
- **Decision:** The specs name the "buoy passage lanes" and "closed boundaries" checks but give no
  numbers, so task 4.2 fixes a defensible geometry, calibrated against the generated assets:
  1. **Buoy passage lane:** each route buoy marks a lane = the corridor along the center-line at the
     buoy's position. Concretely: take the buoy's closest point on its nearest center-line leg,
     extend ±`BuoyLaneExtent` (20 m) along that leg, and treat the resulting 40 m segment as the lane
     axis with half-width `BuoyLaneHalfWidth` (5 m, a 10 m-wide lane ≈ three jetski widths). An
     obstacle overlaps the lane when `distance(obstacle center, lane axis) < obstacle.Radius + 5 m`.
     Rationale: buoys are sampled ±12 m off the center-line (CourseAuthoring.LANE_OFFSET), so the
     lane hugs the racing line the rider weaves through at the buoy; a straight buoy→buoy segment
     was rejected because alternating sides make it cut across the course interior (false positives
     on harbor-blue).
  2. **Calibration:** with those constants every generated obstacle clears every lane by ≥15 m
     (worst: mirror-lake east-channel rocks), and the narrow-channel relaxation (obstacles ≥10 m from
     the center-line, 4.1 addendum) stays safe because a radius-3 obstacle only trips the lane at
     <8 m from the axis. Hand-placed obstacles that block a weaving corridor are now rejected.
  3. **Closed boundary:** the boundary polygon must be a simple closed loop — ≥3 points, no
     zero-length edges, no crossing between non-adjacent edges, and |signed area| ≥ 1 m² so it
     encloses a real water region (the Course Out perimeter). Applied to all 9 courses including
     dolphin-park. No turn-angle check: amber-bay legitimately has a collinear (0°) boundary vertex.
  4. The 6 m obstacle safety radius (4.1) is unchanged and stays the binding point-radius rule; its
     loop is extracted into `CourseValidator.CheckObstacleSafetyRadius` so the self-test can exercise
     it on broken fixtures. Self-test cases load the generated assets via CourseLibrary and assert
     both acceptance (all 9 courses pass) and rejection (obstacle-in-lane, bowtie boundary,
     zero-length edge, obstacle inside the safety radius all throw).
- **Source:** `specs/courses-and-water/spec.md` "Boundary buoys and obstacles", design.md Decision 6,
  research-log 4.2 (manual Course Out / Route Buoy), calibration script `/tmp/opencode/lane_check2.py`.
- **Task:** 4.2

## 2026-12-26 19:30 — Task 4.3 wave-condition values and prop-set identity
- **Decision:**
  1. **Amplitude/frequency are absolute values, not multipliers.** Calm 0.25 m/0.35 Hz, Normal
     0.5 m/0.5 Hz, Wild 0.9 m/0.75 Hz replace the shared `WaveSettings.WaveHeight`/`WaveFrequency`
     (waveLength and origin stay). Rationale: design.md Decision 4 says "tilt stays ≤21° even in
     Wild (amplitude 0.9 m)" and the `WaveSettings` tooltips name 0.25/0.9 as the Calm/Wild amplitudes
     in metres; Normal 0.5/0.5 equals the design default, so "scaling" = the condition's value is the
     base the per-course wave zones (BIG/SMALL/RAMP `AmplitudeScale`) then multiply locally.
  2. **Ranked-record rule lives on WaveConditions:** only `WaveCondition.Normal` (the default)
     produces ranked times; Calm/Wild runs are flagged non-ranked (`IsRanked == false`), per
     courses-and-water spec "Wave conditions" and the WR64 manual's N/C record tags (research-log 4.3).
  3. **One prop set per course.** `CourseEnvironment.PropSet` is a 10-value enum (`None` sentinel +
     9 course sets: Tropical, SunsetShore, Harbor, CityNeon, Fortress, Lake, PalmAtoll, Frost,
     DolphinPark) so "each course SHALL have its own ... prop set" holds literally for all 9 assets
     including dolphin-park; the group-5 art tasks may share meshes between sets.
  4. **Validator enforcement:** CourseValidator rejects (a) an unassigned (`None`) prop set and
     (b) two courses sharing the same full environment identity (sky, fog, light, water tint,
     prop set) — the "8 courses are visually distinguishable" requirement made checkable.
- **Source:** `specs/courses-and-water/spec.md` "Wave conditions" + "Environment identity";
  design.md Decision 4; design/course-layouts.md "Common model" (global WaveConditions scale on top
  of zones); research-log 4.3.
- **Task:** 4.3

## 2026-12-26 23:55 — Task 4.4: AI difficulty speeds, rubberband shape, mistake model and progress tracking
- **Decision:**
  1. **Difficulty target speeds** are not specified anywhere (specs only fix the ordering
     Normal < Hard < Expert and the 26 m/s ceiling), so `AiRacer` uses Normal 20 m/s,
     Hard 23 m/s, Expert 26 m/s (= `Constants.MaxSpeed`). Manual/research-log 4.4 only says
     "opponent speed increases with difficulty". All three stay ≤ 26 m/s before rubberbanding.
  2. **Rubberband shape**: specs/ai-opponents "Fair rubberbanding" fixes the bounds (bonus ≤ +2 m/s,
     player gap > 100 m, result never > 26 m/s, no teleporting) but not the curve. Chosen: 0 bonus
     up to a 100 m gap, linear ramp to the full +2 m/s at 200 m, final target hard-clamped to
     `Constants.MaxSpeed`. Catch-up only ever changes the *target speed*; position always advances
     at ≤ Speed·dt, so teleporting is impossible by construction.
  3. **Steering mistakes**: spec says Expert uses "the fewest steering mistakes" without defining
     them. Model: each bot has a seeded `System.Random`; per tick it may start a short "wander"
     (lateral offset of the aim point, ≤ 2.5 m, lasting 0.6 s) with probability
     rate·dt, rates Normal 0.4/s, Hard 0.12/s, Expert 0.02/s (Expert fewest, strictly ordered).
     The wander magnitude stays below the 4 m buoy-pass clearance, so a mistake can never flip the
     pass side — AI mistakes cost line/time, they never self-disqualify the bot (a wrong-side pass
     would be a Miss per race-rules; that stays a player-side rule).
  4. **AI progress tracking** (assumptions-log 2.4 note): `AiRacer` owns a `RaceState` (or adopts
     an injected one) and feeds it from `WaypointFollower` events — correct-side buoy passes raise
     power via `RegisterBuoyPass`, gate wraps register laps via `RegisterLap`. Wiring the AI states
     into `RaceManager`'s finish order/grid stays a task 6.x concern: `SetupRace` already accepts
     any roster and orders every id deterministically, so 4.4 adds no driver code.
  5. **AI speed is difficulty-driven, not power-driven**: the manual ties power to speed for the
     player, but the specs tie AI speed to difficulty + rubberband only. `AiRacer` still tracks
     power in its `RaceState` (correct passes raise it, spec scenario "AI passes a buoy correctly
     → power level increases"), but the driven speed comes from the difficulty table.
  6. **Movement model**: kinematic on the map plane (X east, Z north) like a thin cousin of
     `JetskiController` — same 90°/s yaw cap and 10 m/s² acceleration so the bots feel like the
     player craft; y is left untouched (water-surface coupling arrives with the scene tasks).
     Buoy-pass clearance is 4 m (CourseValidator lane half-width is 5 m); the follower aims at the
     pass point (red → right of buoy, yellow → left) whenever the next buoy is within 45 m ahead.
  7. **Namespace**: `Scripts/AI/` uses `namespace WaveRace86` (like Courses/ and Watercraft/);
     it consumes the global `RaceState`/`BuoyKind`/`RaceDifficulty` types.
- **Source:** `specs/ai-opponents/spec.md` (all five requirements); `specs/race-rules/spec.md`
  (buoy sides, power); design.md Decisions 2/3; research-log 4.4; assumptions-log 2.4/3.4.
- **Task:** 4.4

## 2026-12-26 17:48 — Task 4.5: orientation transformation details (gate anchoring, gate-direction flip, record reset)
- **Decision:**
  1. **Reversed keeps the start gate anchored.** "Reverse waypoint order" is implemented as
     reversing the closed-loop traversal order with the gate as anchor: `newW[i] = W[(n − i) mod n]`
     (i.e. [W0, W(n−1), …, W1]). Rationale: the gate is the physical Start/Finish structure and
     CourseValidator requires `StartGatePosition == Waypoints[0]` plus a gate direction within 20°
     of the first leg. A literal `List.Reverse()` would move the gate to W(n−1) and break both
     invariants; the user's "courses in reverse" (research-log 4.5) means same start, opposite
     direction.
  2. **"Flip the start-gate direction" = recompute along the new first leg**
     `(W(n−1) − W0).normalized` — the arrow now points the other way around the loop (the signed
     area / circulation of the waypoint loop flips sign). A literal `−direction` would generally not
     align with the new first leg and would fail the validator's 20° gate/leg check.
  3. **Red/Yellow swap with order reversal**: reversed buoys = `B(n−1−j)` with kinds swapped. For an
     even, Red-first alternating sequence (validator-enforced) this yields another Red-first
     alternating sequence, and it keeps "red = pass right" physically consistent when the loop is
     run backwards (the inside of the loop swaps sides relative to travel direction — research-log
     4.5, manual Route Buoy rule).
  4. **`BestLapSeconds` resets to 0 on transformed copies.** One asset backs all 4 variants, so a
     copied best lap would be the wrong variant's record; ranked records are keyed by
     `(courseId, variant)` in SaveService (tasks 6.4/6.9). Validator only requires ≥ 0.
  5. **`ApplyOrientation(Standard)` returns a deep copy** (uniform "caller owns the result"
     contract); `CourseLibrary.Get(id, Standard)` returns the shared asset itself (no transform
     needed). The source asset is never modified by any variant.
  6. **MirroredReversed = mirror first, then reverse** — design.md Decision 11 ("then mirror first
     when combined") and course-layouts.md ("apply mirroring first, then reversing") agree.
  7. **Open area (dolphin-park)**: reversing is a no-op on the empty waypoint/buoy lists and leaves
     the (unused) gate as authored; mirroring still flips boundary/land/zones/wave origin/wind.
  8. **Wave origin/wind**: mirrored → both X components negated (spec "Mirroring MUST flip … wave
     origin/wind"; magnitude stays ~1 so the normalized-wind check holds); reversed → unchanged
     ("wave origin/wind stay as authored", course-layouts.md).
- **Source:** `specs/courses-and-water/spec.md` "Course orientation variants"; design.md Decision
  11; design/course-layouts.md "Course orientation variants (user decision)"; CourseValidator
  invariants (4.1/4.2); research-log 4.5.
- **Task:** 4.5

## 4.6 — DifficultyVariant data shape and Hard-line derivation
- **Timestamp:** 2026-12-26
- **Question:** Where does Hard-variant data live (separate asset vs. fields on the single
  course asset), and how is the Hard racing line derived?
- **Decision:** Hard data lives as extra fields on the same `CourseDefinition.asset`
  (`HardWaypoints`, `HardBuoys`, `HardObstacles`, `NormalAiSpeedModifier`,
  `HardAiSpeedModifier`), applied via `ApplyDifficulty(DifficultyVariant)` returning a deep
  copy — consistent with design.md Decision 11 ("one CourseDefinition.asset per course,
  no per-difficulty assets") and with `ApplyOrientation`. The Hard line is the Normal line
  with every non-gate waypoint shifted 7 m perpendicular to its outgoing leg (alternating
  side), buoys re-sampled on that line, obstacles = Normal set + one extra cluster, and
  `HardAiSpeedModifier = 1.1` (> Normal 1.0, spec "higher AI target speed"; AiRacer's
  26 m/s clamp still caps the result). dolphin-park (open area) carries no Hard variant.
- **Source:** openspec/changes/build-wave-race-86/specs/courses-and-water/spec.md
  "Difficulty layout variants"; design/course-layouts.md Decision 1; design.md Decision 11.
- **Task:** 4.6

## 4.7 — Task text mismatch: prompt vs tasks.md
- **Timestamp:** 2026-12-26
- **Question:** The workflow prompt described task 4.7 as "Implement DifficultyVariant
  (Normal/Hard) … plus tests", but that wording matches task 4.6, which is already
  implemented and committed (736b5e1). Which text is authoritative?
- **Decision:** Implement the binding `tasks.md` line 4.7: "Extend `CourseValidator.Run`
  to validate 4 orientations × 2 difficulties × 8 courses (64 checks) plus the open
  Dolphin Park area …; add orientation cases to `design/course-layouts.md` and verify
  `unity run … -executeMethod CourseValidator.Run` reports all variants valid."
  `DifficultyVariant` already exists (`CourseDefinition.ApplyDifficulty`,
  `CourseLibrary.Get(id, difficulty)`, task 4.6), so no re-implementation.
- **Source:** openspec/changes/build-wave-race-86/tasks.md line 4.7; design.md
  Decision 11 ("orientation applies on top, so `CourseValidator.Run` validates 4
  orientations × 2 difficulties × 8 courses = 64 checks plus the open Dolphin Park
  area"); specs/courses-and-water/spec.md "Validator covers both" scenario.
- **Task:** 4.7

## Gate fix (g4) — LandPolygons serialization + hard land rule in the validator
- **Timestamp:** 2026-12-26
- **Question:** The g4 gate review found all 9 course assets ship with zero land
  polygons: Unity 6000.3.31f1 silently drops `List<List<Vector2>>` fields during YAML
  serialization, so `CourseDefinition.LandPolygons` never persisted and the validator /
  self-test land rules iterated empty lists. The suggested fix wraps each polygon in a
  `[Serializable] LandPolygon` class (probe-verified shape) and regenerates the assets.
  Should the validator also hard-fail a course that carries no land polygons?
- **Decision:** Yes. `LandPolygons` is now `List<LandPolygon>` (`Points` per polygon);
  `CourseValidator` rejects any course — lap or open area — with zero land polygons or a
  land polygon of < 3 points, so a future serialization loss fails the gate loudly
  instead of silently validating boundary-only water. The self-test additionally asserts
  on the assets as loaded from disk: all 9 carry land polygons (total ≥ 20) and
  dolphin-park carries ≥ 2 (spec "Open practice and stunt area": islands and piers).
  The regenerated asset diff is purely additive (LandPolygons block only — 230
  insertions, 0 deletions): waypoints/buoys/obstacles are byte-identical because the
  authoring sampler already avoided the in-memory land polygons. Per-course polygon
  counts match the AddLand calls: coral-bay 2, amber-bay 2, mirror-lake 4,
  fortress-reef 4, harbor-blue 4, neon-city 4, frost-coast 4, palm-atoll 5,
  dolphin-park 3 (32 total).
- **Source:** g4 gate finding 1 and its probe evidence (nested-key=False,
  flat-key=True, wrapped-key=True on Unity 6000.3.31f1); design/course-layouts.md
  per-course "Land:" lines; specs/courses-and-water/spec.md "Open practice and stunt
  area" (islands) and "Course orientation variants" (mirroring MUST flip land).
- **Task:** 4.1–4.7 gate fix

## 2026-12-26 19:20 — Soundtrack-sticker reference image missing on disk
- **Question:** Task 5.1 and design/reference-index.md name
  `design/references/wave-race-64-20261208-soundtrack-stickers.jpg`, but no file with that
  name exists in design/references/. Which images carry the rider color-blocking reference?
- **Decision:** `design/references/stunts.jpg` IS the soundtrack sticker sheet (the
  PCCG-00425 "Wave Race 64 Original Soundtrack" cover with eight rider/jetski stickers),
  so it fills the sticker role; `n64_waverace_label.jpg` fills the label role. The four
  hull schemes and four rider color/pose designs are derived from those two images only
  (plus the four sticker-adjacent pose ideas: standing, leaning, crouching, trick).
  No blocker: both required roles are covered by files that exist.
- **Source:** file listing of design/references/ (no *sticker* file); stunts.jpg cover
  text "ウエーブレース64 オリジナルサウンドトラック ©1996,1997 Nintendo / PONY CANYON PCCG-00425";
  design/reference-index.md §3.
- **Task:** 5.1

## 2026-12-26 19:20 — Rider mesh colors and poses per rider id
- **Question:** RiderDefinition names the four riders (Kai/Mira/Rex/Sunny) and pairs them
  with hull schemes in comments, but the art spec only demands "distinct helmet shapes,
  suit colors and standing/leaning poses". Which concrete colors/poses per rider?
- **Decision:** Pair by hull scheme and read colors from the stunts.jpg stickers:
  Kai (id 1, white/red hull) = green helmet + orange suit, upright stance (label rider);
  Mira (id 2, blue/purple hull) = teal helmet + purple suit, forward lean (sticker 1/6);
  Rex (id 3, dark/checkered hull) = white/checkered full-face helmet + green suit,
  crouch (stickers 3/7); Sunny (id 4, red/yellow hull) = yellow helmet + red suit with
  yellow trim, standing pose (sticker 2/8). Hull two-tone: body color + deck/accent
  color; dark/checkered uses black/white side checker instead of a second tone.
  Meshes bake the colors as vertex colors (no separate materials in 5.1; the material
  pass and art-bible are tasks 5.3/5.4).
- **Source:** specs/art-assets/spec.md "Reference-image-based jetskis and riders";
  design.md Decision §5; design/references/stunts.jpg stickers; RiderDefinition.cs roster.
- **Task:** 5.1

## 2026-12-26 — Buoy letters/arrows without textures
- **Question:** The art pipeline bakes color as vertex colors (materials come in
  task 5.3/5.4); how should the "R"/"L" letters, arrows and checkered gate be
  expressed on the meshes?
- **Decision:** Build the letters as block letters from small black boxes on the
  buoy head front face, the pass-direction arrows as flat cream (L) / red (R)
  arrow fins on the buoy tail, and the gate checker as alternating white/black
  box segments on the pillars. No textures are generated; the vertex-color
  pipeline stays intact and the 5.3 material pass can add UVs later if needed.
  Obstacle mesh names follow the `ObstacleKind` enum one-to-one
  (Rock/Mine/IceBlock/Crate) so the future scene builder can map kind → mesh
  without a lookup table. Island is a single faceted sand-topped mound
  (`Island_Mound`); the ramp is a kick wedge (`Ramp_Jump`).
- **Source:** specs/art-assets/spec.md "Buoy and gate markers" and "Procedural
  mesh generation"; design/references/boje links.png, boje_rechts.png;
  MeshGenerator.cs 5.1 vertex-color builder.
- **Task:** 5.2

## 2026-12-26 — Task 5.3: duplicate beach material names

- **Question:** `Simple Beach Models` has several same-named materials in
  different prop folders (e.g. `Red.mat` in Ball/Lifebuoy/Starfish,
  `Green_2.mat` in three folders) with different contents; flattening them
  into one folder would lose materials to name collisions.
- **Decision:** mirror the source layout — FBXs flat in
  `Assets/WaveRace86/Art/BeachProps/`, materials in per-prop subfolders
  `BeachProps/Materials/<PropName>/`. Each `.mat` keeps its original `.meta`
  (GUID) so texture/shader references stay intact; same for rock colorsheets,
  the fish atlas and Farland Skies sky textures. Only `.fbx`/`.dae`/`.png`/
  `.mat` files copied — no `.cs`, no prefabs, no controllers, no whole packs
  (Farland Skies scripts stay out).
- **Source:** task 5.3; specs/art-assets/spec.md "Selective library import";
  design/reference-index.md Farland Skies warning.
- **Task:** 5.3

## 2026-12-26 — Task 5.4: art-bible scope and .meta acceptance wording

- **Question:** Task 5.4 asks for `design/art-bible.md` plus "verify the file
  exists and `git status --short` shows it beside the `.meta` files generated by
  Unity". (a) Should the art bible introduce a `Palette` ScriptableObject (the
  design.md decision-2 code layout lists `Scripts/Art/... Palette`)? (b) Does
  the acceptance check require re-running `MeshGenerator.Build` so Unity
  regenerates `.meta` files next to the new doc?
- **Decision:** (a) No — task 5.4 is documentation-only; the palette is already
  single-sourced as `Color32` constants in `Editor/MeshGenerator.cs` (tasks
  5.1/5.2, committed). The art bible documents those constants and points at
  `design/menu-style.md` for the UI palette; creating a Palette ScriptableObject
  would be scope creep and would fork the palette source. (b) No — `art-bible.md`
  lives in `design/`, outside `Assets/`, so Unity generates no `.meta` for it;
  the mesh `.meta` files were already generated and committed with tasks 5.1/5.2.
  Re-running `MeshGenerator.Build` now would delete/recreate the 18 mesh assets
  with fresh GUIDs (churn, no references yet to preserve but no benefit). The
  acceptance check is satisfied by: file exists, `git status --short` shows it,
  and every mesh under `Art/Meshes/` has its Unity-generated `.meta` beside it.
- **Source:** tasks.md 5.4; design.md Decision §2 (code layout) and §5;
  MeshGenerator.cs `WriteMesh` (DeleteAsset+CreateAsset GUID behavior);
  research log task 5.4 (WR64 rider outfit/scheme pairing confirms 5.1 design).
- **Task:** 5.4

## 2026-12-26 — Task 6.1: MenuController location, scene roles and pause wiring

- **Question:** Task 6.1 must add `Editor/SceneBuilder.cs` + `UI/MenuController.cs`
  implementing Title → Main Menu → Mode Setup → Race and the pause menu, but
  several spec pieces belong to later tasks (6.4 Options/SaveService/mode
  classes, 6.6/6.7 MenuTheme/MenuSpriteFactory/visual screens, tabs). Where
  does MenuController live, how do the three scenes carry the flow, and how do
  the pause entries act on the race without touching later-task code?
- **Decision:**
  1. `MenuController.cs` goes in `Assets/WaveRace86/Scripts/UI/` (where the
     existing `MenuNav.cs` lives), not the `Assets/WaveRace86/UI/` path written
     in design.md §10 — that folder is created by task 6.6/6.7 for the visual
     screens/prefabs; keeping runtime scripts with their current sibling avoids
     splitting the UI code across two roots mid-change.
  2. One `MenuController` class serves all three scenes via a serialized
     `MenuRole`: `Title` (Boot.unity — the spec's "boot to a title screen";
     GameFlow calls Boot the title-screen scene), `MainMenu` (Menu.unity —
     Main Menu → Mode Setup wizard → Race), `RacePause` (Race.unity — Start
     opens the four-entry pause menu). Mode Setup is a linear wizard
     (difficulty → watercraft → course) because the full Watercraft Select /
     Circuit Ranking screens with tabs and sliders are task 6.7; B steps back
     one level restoring the previous focus (spec "Navigate backwards").
  3. LB/RB tab events are wired but inert in 6.1 — the only tabbed screen
     (NORMAL/CUSTOM tuning, menu-style.md Screen 2) arrives with 6.7.
  4. Selections travel through a static `RaceSelection` carrier
     (mode, difficulty, riderId, courseId) set before `GameFlow.LoadRace()`;
     the Race scene's MenuController applies the rider to the JetskiController
     and calls `RaceManager.SetupRace` with the 4-rider roster (player + the
     three default rider ids; AI objects arrive with course instantiation).
  5. Pause freezes the race by disabling RaceManager, CourseOutTracker and
     JetskiController (all self-driven via Update); Continue re-enables them —
     state and transform are untouched, so the race resumes from the same
     position. RETIRE retires the player through the existing public
     CourseOutTracker API (ReportOutside + 5 × Tick at CountInterval →
     RaceState.TickCourseOut retires at CourseOutCount), so no new public
     method is added to the task-2.1 pure rules code; QUIT THE GAME loads the
     Menu scene (Race scene state is abandoned per the spec, matching
     GameFlow.LoadMenu).
  6. Water settings: SceneBuilder authors `Art/Water/WaveSettings.asset` with
     the design.md defaults and assigns it to the rendered water; the CPU
     sampler falls back to identical defaults, so mesh and physics agree
     (task 3.2 contract). Course-driven wave presets wire up with course
     instantiation; tuning persistence wires up with task 6.4's SaveService.
  7. The OPTIONS main-menu entry stays inert in 6.1 (the six-entry options
     screen is task 6.4); the wizard's 2P VS runs as a single-view race until
     task 6.4's TwoPlayerVs split screen.
- **Source:** tasks.md 6.1; specs/game-shell-and-flow/spec.md; design.md §2
  (code layout) and §10 (menu visual system); design/menu-style.md;
  research-log 6.1 (WR64 pause entries confirmed).
- **Task:** 6.1

## 2026-12-26 — Task 6.2: HUD formatting details not fixed by the specs
- **Decision:**
  1. Speed readout: integer **km/h** (`floor(m/s × 3.6)`); the specs and WR64
     research fix no unit (WR64 NA shows MPH, JP/EU KPH), and the internal
     speeds (Constants.CruiseSpeed 18, MaxSpeed 26) are m/s, so km/h keeps the
     numbers in a readable 0–94 band.
  2. Lap/elapsed/best-lap format: `mm:ss.ff` (e.g. `01:23.45`), hours folded
     into minutes; best-lap color (red) is a presentation concern of the
     MonoBehaviour driver, not of the pure formatter.
  3. Start/Finish difference format: `+N.N s` (one decimal, spec scenario
     "+1.3 s"); empty string when the player leads (spec MUST NOT show it).
  4. Guide-arrow visibility follows `RaceState.IsOutside` (the Course Out
     5-count state machine already encodes the 8 m perimeter proximity via
     CourseOutTracker); the arrow direction is the direction to the nearest
     valid course point, computed from the player position and the course
     boundary polyline.
- **Source:** specs/hud-and-feedback/spec.md (HUD elements, MAX POWER, 8 m
  guide arrow, +1.3 s gap); research-log task 6.2 (WR64 manual "Screen
  Display", JP walkthrough layout).
- **Task:** 6.2

## 2026-12-26 — Task 6.3: audio scope, crossfade math and fallback details
- **Decision:**
  1. **MP3 copy:** task 6.3 explicitly directs copying the 8 recovered MP3s
     from `design/asset-library/music/` into `Assets/WaveRace86/Audio/Music/`
     (git-tracked, ~30 MB). specs/art-assets "Audio asset reuse" permits the
     import ("MAY be imported as BGM") and design.md §8 only conditions the
     copy on acceptable licensing; the tracks are fan-extracted (reference-
     index §4), so the **procedural fallback is the shippable guarantee**:
     every track slot whose clip is null/missing resolves to a deterministic
     procedural loop, and the self-test exercises exactly that path.
  2. **Crossfade:** equal-power fade (out = cos, in = sin over t ∈ [0,1]),
     default duration 2.0 s (`AudioManager.CrossfadeDurationSeconds`). The
     spec scenario "no silent gap" holds because cos²+sin² = 1 at every t, so
     at least one channel is always audible; linear fades would dip in
     loudness. Not fixed by any spec, logged here.
  3. **Engine loop mapping** (spec fixes only "pitch and volume follow
     speed"): normalized speed = clamp(m/s ÷ Constants.MaxSpeed); pitch
     0.85 → 2.1, volume 0.35 → 0.95, both linear. WR64 research (review-log
     6.3) confirms a speed-following revving engine; exact curves are ours.
  4. **Headphones output mode:** Unity's `AudioSettings.speakerMode` has no
     native Headphones mode, so 6.3 maps Stereo → `AudioSpeakerMode.Stereo`,
     Mono → `AudioSpeakerMode.Mono`, Headphones → `AudioSpeakerMode.Stereo` as a
     placeholder; the binaural/EQ character of WR64's Headphones mode belongs
     with task 6.4's Options screen (the option surface itself is 6.4).
  5. **Scene wiring:** `SceneBuilder` adds an `AudioManager` GameObject to
     Boot/Menu/Race and a `MusicZoneController` to Race (the SceneBuilder
     comment "audio arrives with task 6.3" reserved exactly this) and its
     Verify gate now requires them. The *trigger points* for the title/menu/
     options/victory tracks (MenuController screens, results screen) and the
     per-course music-zone authoring ride with tasks 6.4/6.7 and course
     instantiation; the AudioManager/MusicZoneController APIs they need are
     complete and tested now.
  6. **Track ids:** `title`, `options`, `victory`, `race_sunny_beach`,
     `race_dolphin_park`, `race_twilight_city`, `race_sunset_bay`,
     `race_glacier_coast` — named after the recovered files per the
     reference-index §6 crosswalk; the 5 recovered race tracks cover 9 courses with the
     documented reuse (harbor-blue/palm-atoll → sunny_beach, fortress-reef →
     twilight_city, mirror-lake/dolphin-park → dolphin_park).
  7. **Procedural fallback character:** seeded (FNV-1a of the track id)
     arpeggio/bass/pad loops with every note envelope decaying to silence
     before the loop end (seamless), and an integer-cycle tone stack for the
     engine loop — deterministic across runs/platforms, stylized to match the
     low-poly direction. SFX one-shots (splash/buoy/trick/crash/UI) are
     generated from a seeded noise+tone recipe; no audio assets required.
- **Source:** tasks.md 6.3; specs/hud-and-feedback "Audio system"/"Sound
  options"; specs/art-assets "Audio asset reuse"; design.md §8; design/
  reference-index.md §4/§6; research-log 6.3.
- **Task:** 6.3
