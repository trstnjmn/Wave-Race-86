# Course Layouts — first draft (for joint planning)

Concrete first pass at the **Streckenführung** for the 8 championship courses +
1 practice course, derived from `design/references/` with the legend and
conversion procedure in `design/course-map-guide.md`. This is a **planning draft**:
Qwen4 authors the actual `CourseDefinition.asset` coordinates from it and
`CourseValidator.Run` is the acceptance gate.

Conventions: X east, Z north, Y up; waypoints `W0…Wn` in **race order**, `W0` =
Start/Finish gate; gate arrow fixes the direction. Buoy sequence is ordered by
passing; Red = pass right, Yellow = pass left (see `race-rules/spec.md`). Boundary
polygon = pink dotted perimeter inset ~2 m. Every course gets Normal and Hard
variants; Expert uses the Hard layouts with stronger AI/obstacles.

## Common model: land, water and waves

`CourseDefinition` SHALL carry these alongside waypoints/buoys/boundary:

- `landPolygons`: closed 2D polygons for islands, sandbars, piers, docks and ice
  masses. Everything inside is **collidable land**; everything between the
  boundary polygon and the land polygons is **water**. Land edges get shore foam
  from `WaterShaded.shader` (`_ShoreTex`, `_Foam`).
- `waterRegion`: boundary polygon minus land polygons; the jet ski may only be
  here. Props (palms, rocks, docks, ramps) are placed on land polygons or on
  marked ramp zones.
- `WaveSettings` (ScriptableObject): `waveOriginPosition` (x,z), `windDirection`
  (x,z), `waveHeight`, `waveFrequency`, `waveLength`. The CPU sample
  `WaterHeight.Sample()` and the visible `WaveRace86LowPolyWater` mesh SHALL use
  the same formula (see `design.md` decision 4) plus the same zone multipliers.
- `waveZones`: ordered list of `{ polygon-or-circle, amplitudeScale, label }`:
  - **BIG** (≈1.5×): exposed open-water legs, outer perimeter, anywhere facing
    `waveOriginPosition`; these crests are the launch ramps for tricks.
  - **SMALL** (≈0.4×): sheltered inner channels, harbor basins, lakes, fort
    piers, behind islands.
  - **RAMP**: a BIG zone placed at a marked double-arrow sign; used for Stunt
    Mode jumps.
- Global `WaveConditions` scale amplitude/frequency on top of the zones:
  Calm 0.25/0.35, Normal 0.5/0.5, Wild 0.9/0.75. Non-default conditions must
  not produce ranked times (`courses-and-water/spec.md`).
- Convention for wave origin: on the **open-water side** of the map, usually
  opposite the main land mass; wind points from the origin toward the course
  center. Big-wave zones sit on legs facing the origin, small-wave zones in the
  lee of land. Foam appears along land edges and behind the craft (wake).
- Reference inspiration only: the recomp's `assets/water/profiles.json` has
  per-course `wind`, `foam`, `visibility_range` and `detail` values; they are
  not copied into this plan.

## 1. `coral-bay` (hint: Sunny Beach)

- **Shape:** elongated oval, long central sandbar (east-west) with red/yellow/white
  start-grid bars; water channel on both sides; tan shoreline on the north.
- **Gate:** north-center, arrow **west** → counter-clockwise loop.
- **Waypoints:** Gate (N-center) → NW corner → W end → SW corner → south channel
  (weaving between buoy lines) → SE corner → E end → NE corner → Gate. ~600 m.
- **Line evidence:** yellow drawn racing line in
  `design/references/course-maps/suny beach course.png`.
- **Buoys:** ~10 alternating Red/Yellow along north and south channels; arrows
  point west on the top leg, east on the bottom leg.
- **Boundary:** outer rounded-rect polygon; pink dotted line on south/east.
- **Land:** central sandbar + tan north shoreline; palms/rocks on the sandbar.
- **Waves:** origin **south** (open water beyond the pink dotted south perimeter),
  wind toward north. **BIG** on the south channel (exposed), **SMALL** on the
  north channel behind the sandbar; one **RAMP** near the SE corner.
- **Obstacles:** none in Normal; small rock/star cluster in the SE section in Hard
  (visible in `Sunny Beach (Hard).png`).
- **Music:** `02_sunny_beach.mp3`.

## 2. `amber-bay` (hint: Sunset Bay)

- **Shape:** L/triangular green island with a long narrow peninsula pointing
  north-east; ramps (orange/white striped bars) at the south; pink dotted arc west.
- **Gate:** center-west, arrow **west**.
- **Waypoints:** Gate (center-W) → west perimeter → south ramp section → island's
  south tip → east channel along peninsula → north tip → west across north water →
  Gate. ~750 m.
- **Buoys:** ~10-12 alternating; red circular arrow icons + yellow checkered icons.
- **Land:** big green L-island + narrow peninsula; sunset-colored rocks/props.
- **Waves:** origin **west/south-west** (open water on the pink-dotted arc side),
  wind toward north-east. **BIG** on the west and south legs (sunset swell),
  **SMALL** in the lee of the peninsula's east channel; **RAMP** at the two
  striped south ramp bars.
- **Obstacles/Ramps:** star cluster near north-center (Hard), two ramp sections,
  red callout boxes mark difficult passages.
- **Music:** `05_sunset_bay.mp3`.

## 3. `harbor-blue` (hint: Port Blue)

- **Shape:** harbor with long gray central island (east-west), dock/pier rectangles
  on north and south-east, yellow land on east edge; pink dotted perimeter W/N.
- **Gate:** upper-left, arrow **east** → clockwise.
- **Waypoints:** Gate (upper-left) → east along north docks → around island's east
  end → south winding channel (buoy pairs) → west along south → around west end →
  north back to Gate. ~700 m.
- **Buoys:** ~9 (up/down arrow icons north and south of the island, yellow
  checkered icons).
- **Land:** central gray island, dock rectangles/pier lines north and south-east,
  yellow land strip east; harbor props (crates, posts).
- **Waves:** origin **west** (harbor mouth / pink dotted west edge), wind toward
  east. **BIG** at the west mouth and outer north dock leg, **SMALL** inside the
  sheltered south-east basin behind the docks; **RAMP** at the west double-arrow
  signs.
- **Obstacles/Ramps:** collidable dock blocks; yellow double-arrow ramp signs on
  the west side.
- **Music:** `02_sunny_beach.mp3` (reuse).

## 4. `neon-city` (hint: Twilight City)

- **Shape:** city block — central green building with red bars, gray roads forming
  a big loop, green parks north, circular plaza south-west; pink dotted perimeter
  on the right; yellow double-arrow ramp signs left/right.
- **Gate:** right-center, arrow **west**.
- **Waypoints:** Gate (right-center) → west along north road → NW corner → south
  past circular plaza → SW corner → east along south road → SE corner → north back
  to Gate. ~700 m.
- **Buoys:** ~10; black star icons near center-bottom in Hard.
- **Land:** central building block, green parks north, circular plaza, gray road
  quays around the water channels; neon signs as props.
- **Waves:** origin **east** (open water beyond the right pink perimeter), wind
  toward west. **BIG** on the east and north-east legs, **SMALL** in the
  sheltered south-west plaza channel; **RAMP** at the left/right double-arrow signs.
- **Gap:** only `Twilight City (Hard).png` exists; derive Normal by removing the
  obstacle cluster and one ramp.
- **Music:** `04_twilight_city.mp3`.

## 5. `fortress-reef` (hint: Marine Fortress)

- **Shape:** orange fort west with cross-shaped courtyard, gray pier extending
  east to a circular pad, green docks west; pink dotted perimeter.
- **Gate:** north-center, arrow **east** → clockwise.
- **Waypoints:** Gate (N-center) → east along north water → around east circular
  pad → south channel (buoy pairs) → west along south of fort → around west green
  docks → north → Gate. ~650 m.
- **Buoys:** ~9; the narrow pier is the difficulty point.
- **Land:** orange fort with cross courtyard, long gray pier + circular pad, green
  west docks; fort walls/props.
- **Waves:** origin **south** (open water below the perimeter), wind toward north.
  **BIG** on the exposed south channel and around the east circular pad,
  **SMALL** in the fort's sheltered north channel and inside the west docks.
- **Music:** `04_twilight_city.mp3` (reuse).

## 6. `mirror-lake` (hint: Drake Lake)

- **Shape:** big green rectangular island center, white/gray shore strip around
  north and right; water channel all around; outer black jagged boundary.
- **Gate:** north-east, arrow **west** → counter-clockwise.
- **Waypoints:** Gate (NE) → west along north channel → NW corner → south along
  west channel (oval white marker) → SW corner → east along south (buoy row) →
  SE corner → north along east channel (obstacle grid) → Gate. ~700 m.
- **Buoys:** ~9; four alternating up/down arrow icons along the south row.
- **Land:** central green rectangular island, white/gray shore strip north and
  right, small green islets; calm lake props.
- **Waves:** origin **south-west** (lake's open corner), wind toward north-east.
  **SMALL** almost everywhere (sheltered lake), **BIG** only on the exposed
  south-west corner and the east channel; the oval white marker is a **RAMP**.
- **Obstacles:** black square grid on the east channel.
- **Music:** `03_dolphin_park.mp3`.

## 7. `palm-atoll` (hint: Southern Island)

- **Shape:** dumbbell — two big round sand islands linked by a white bridge, green
  palm circles on each; T-shaped pier descending from the center to a third round
  island; pink dotted perimeter.
- **Gate:** north-center, arrow **west** → counter-clockwise.
- **Waypoints:** Gate (N-center) → west along north water → around west island →
  SW ramp section → south channel (buoy row) → SE ramp section → around east
  island → NE → Gate. ~750 m.
- **Buoys:** ~10; orange/yellow double-arrow ramp signs SW and SE.
- **Land:** two round sand islands + white bridge + T-pier + third round island;
  palms and beach props on the islands.
- **Waves:** origin **south** (open ocean beyond the dotted perimeter), wind
  toward north. **BIG** on the south channel and both outer ramp sections,
  **SMALL** in the north channel behind the dumbbell; **RAMP** at the SW and SE
  double-arrow signs.
- **Music:** `02_sunny_beach.mp3` (reuse).

## 8. `frost-coast` (hint: Glacier Coast)

- **Shape:** from `glacier_coast.png` (magazine page): big white ice/glacier mass
  with a **red drawn route** snaking around it, ice-block obstacles, narrow
  passages and a ramp section.
- **Gate:** **assumption** south-east heading **north** along the red route.
- **Waypoints:** Gate (SE) → north along east ice edge → NW around ice cap → south
  through narrow ice-block channel → east along south ramp → Gate. ~700 m.
- **Buoys:** ~8 alternating; obstacles = ice blocks, ramps.
- **Land:** white glacier/ice mass, floating ice blocks, cold rock outcrops.
- **Waves:** origin **south-east** (open cold sea), wind toward north-west.
  **BIG** on the east ice edge and the south ramp, **SMALL** inside the narrow
  ice-block channel; **RAMP** at the magazine's big-jump callout.
- **Gap:** no Normal/Hard map; derive both from the single red route with
  different obstacle density.
- **Music:** `06_glacier_coast.mp3`.

## 9. `dolphin-park` (open practice & stunt park, NOT a lap course)

- **Shape:** an **open water area**, deliberately not a closed circuit. No lap
  counting, no start/finish gate order, no championship buoy sequence. The user's
  inline screenshot shows a **large crescent / C-shaped green island with a tan
  sand shore** in dark-blue water, a small tree island at the south-west, and a
  **red route line with ~4-5 small yellow ramp/arrow signs** running along the
  island's inner edge. The right-side panels (`COURSE RECORD`, `BEST TIME`,
  `BEST LAP`) and the bottom `POINTS NEEDED TO ADVANCE` / `TO ADVANCE` fields are
  the standard course-introduction UI, not proof of a lap circuit.
- **Layout:** the red line + yellow signs are the **Stunt route / checkpoints**
  through the open area (rings, ramps, 4 checkpoint sections); warm-up is free
  roaming anywhere in the water around the crescent island.
- **Land:** the big crescent island (green with sand shore) plus the small SW
  tree island; pier/ramp platforms near the yellow signs; dolphin props in water.
- **Waves:** origin **south**, wind north; **SMALL** in the sheltered inner
  crescent, **BIG** on the exposed south/open side with **RAMP** zones at the
  yellow sign jumps for airtime.
- **Music:** `03_dolphin_park.mp3`.
- **Reference:** screenshot supplied inline by the user (not a file); if saved to
  `design/references/`, add its filename to `design/reference-index.md`.

## Circuit composition (authoritative, from the user)

The user fixed the circuit order and course count. IDs are our original names;
the reference hints are the Wave Race 64 course names used only for design.

**Normal (6 courses)**
1. `coral-bay` (Sunny Beach)
2. `amber-bay` (Sunset Bay)
3. `mirror-lake` (Drake Lake)
4. `fortress-reef` (Marine Fortress)
5. `harbor-blue` (Port Blue)
6. `palm-atoll` (Southern Island)

**Hard (7 courses)**
1. `coral-bay` · 2. `amber-bay` · 3. `mirror-lake` · 4. `fortress-reef`
5. `harbor-blue` · 6. `neon-city` (Twilight City) · 7. `palm-atoll`

**Expert / Reverse (8 courses)**
1. `coral-bay` · 2. `amber-bay` · 3. `mirror-lake` · 4. `fortress-reef`
5. `harbor-blue` · 6. `neon-city` · 7. `frost-coast` (Glacier Coast)
8. `palm-atoll`

- `dolphin-park` is an **open practice & stunt park** ("Free training with stunts"),
  not a lap course; it stays outside the championship circuits.
- 2P VS and Time Trials reuse the same layouts (`game-modes/spec.md`).
- **Expert / Reverse** means driving the courses **backwards**; Expert uses the
  `Reversed` orientation for all 8 courses (see orientation variants below).
- Image mapping confirmed by the user: `frost-coast` = `glacier_coast.png`,
  `neon-city` = `Twilight City (Hard).png` / `twiight_city.png`,
  `dolphin-park` = free training with stunts (no course map needed).

## Original display names (proposal)

The user wants **our own names, similar in style** to the reference names (no
exact Wave Race 64 course names shipped). Slugs stay as code/asset IDs; the
display name is what the player sees in Course Select / results.

| Slug | Display name | Reference hint |
|---|---|---|
| `coral-bay` | **Coral Bay** | Sunny Beach |
| `amber-bay` | **Amber Bay** | Sunset Bay |
| `mirror-lake` | **Mirror Lake** | Drake Lake |
| `fortress-reef` | **Fortress Reef** | Marine Fortress |
| `harbor-blue` | **Blue Harbor** | Port Blue |
| `neon-city` | **Neon City** | Twilight City |
| `frost-coast` | **Frost Coast** | Glacier Coast |
| `palm-atoll` | **Palm Atoll** | Southern Island |
| `dolphin-park` | **Dolphin Park — Free Training** | open practice & stunt park |

These are proposals; the user can swap any name. Encoding:
`CourseDefinition.displayName` plus `CourseLibrary.DisplayName(id)`.

## Course orientation variants (user decision)

"Expert / Reverse" means driving the course **backwards**, and the user wants
all four orientations available: **Standard · Mirrored (Spiegel) · Reversed
(falschrum) · MirroredReversed (Spiegel + falschrum)**.

Transformation rules for `CourseDefinition.ApplyOrientation()`:

- **Mirrored:** negate X on waypoints, buoys, boundary polygon, land polygons,
  obstacles, ramp/ring zones, wave origin and wind; buoy kinds and pass-side
  rules stay unchanged.
- **Reversed:** reverse waypoint and buoy order, flip the start-gate direction,
  **swap Red/Yellow buoy kinds** so "red = pass right, yellow = pass left" still
  holds when travelling the loop backwards; wave origin/wind stay as authored.
- **MirroredReversed:** apply mirroring first, then reversing.
- All 4 variants share one `CourseDefinition.asset`; `CourseLibrary.Get(id,
  variant)` caches the transformed copies. `CourseValidator.Run` checks 4 orientations × 2 difficulties × 8 = 64 variants plus the open Dolphin Park area.
- **Expert / Reverse** uses `Reversed` for all 8 courses. `Options` exposes an
  orientation selector for Time Trials and 2P VS. Records are keyed by
  `(courseId, variant)`, so a Mirrored best time never overwrites a Standard one.

### Validator orientation cases (task 4.7)

`CourseValidator.Run` validates every playable variant, difficulty first and
orientation on top (design.md Decision 11):

- **64 championship variant checks** — each of the 8 courses × 4 orientations
  (Standard, Mirrored, Reversed, MirroredReversed) × 2 difficulties (Normal,
  Hard). Every variant must pass the full body-rule set: Red-first alternating
  even buoy sequence, gate on `Waypoints[0]` within 20° of the first leg,
  waypoints/buoys/gate inside the closed Course Out boundary, no racing line
  inside a land polygon, 6 m obstacle safety radius, 5 m buoy-lane clearance,
  simple closed boundary, ±300 m extent.
- **Open Dolphin Park area** — all 4 orientations (no Hard variant;
  `ApplyDifficulty(Hard)` falls back to the Normal geometry), still required
  to be a course with no waypoints and no buoy sequence.

See also `specs/courses-and-water/spec.md` "Validator covers both".

See `specs/courses-and-water/spec.md` (Orientation requirements) and
`design.md` decision 11.

## Decisions (settled with the user)

1. **Normal/Hard deltas = all three**: Hard variants add obstacles, raise the AI
   target speed **and** change the buoy sequence / racing line. Where the
   reference maps show an obvious difference (e.g. `coral-bay` Hard's star
   cluster), use that; otherwise derive a stricter buoy order and line in the
   same visual grammar and let `CourseValidator.Run` approve it.
2. **`frost-coast` gate direction confirmed**: south-east heading **north**
   along the magazine's red route. `dolphin-park` has no gate (open area).
3. **Wave origins / wind table confirmed** as authored above per course.
4. **Display names confirmed**: Coral Bay, Amber Bay, Mirror Lake, Fortress
   Reef, Blue Harbor, Neon City, Frost Coast, Palm Atoll,
   `Dolphin Park — Free Training`.

Also settled: circuit order, "Expert / Reverse" meaning, all 4 orientation
variants, one asset per course with variant flags, image mapping, and
`dolphin-park` as an open free-training/stunt park.

No open design decisions remain. Start the autonomous run with `/overnight`.
