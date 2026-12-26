# Reference & Asset Catalog

Everything here is **reference input** for the local implementation agents (Qwen4 / Glimmer).
Files outside `Assets/` are not compiled or shipped by Unity.

## 1. Original manual (rules, modes, HUD, scoring)

`design/references/Wave_Race_64_1996_Nintendo_AS.pdf` — 11-page scan of the US
Wave Race 64 instruction booklet (NUS-NWRE-ASM). Page images were extracted for
easy reading into `design/references/manual/page-00.jpg` … `page-10.jpg`.

Key facts extracted (used by the OpenSpec change):

- Modes: **Championship**, **Time Trials**, **Stunt Mode**, **2P VS**, **Options**.
- Championship: multi-race circuit with 4 racers; overall winner by total points.
- Difficulty: Normal = 6-course circuit, Hard = 7 courses, Expert = 8 courses;
  higher difficulty increases opponent speed and obstacle count.
- Race rules: 3 laps (optionally more); start position depends on previous race
  (pole position in first race); red buoy passed on the **right**, yellow buoy on
  the **left**; correct passage increases engine power by 1 level (max 5) and speed;
  a Miss resets power to 0 and **5 misses = disqualification**; going outside the
  pink perimeter buoys starts a 5-count Course Out counter → retirement.
- Points: 1st = 7, 2nd = 4, 3rd = 2, 4th = 1, retire = 0; ties at circuit end
  decided by whoever passed the Start/Finish gate first in the final race.
- Points needed to advance (Normal / Hard / Expert), rounds 1–8:
  1/2/2, 2/4/4, 4/6/8, 8/10/12, 12/14/16, 16/21/23, (7th) -/28/30, (8th) -/-/37.
- HUD: elapsed time, lap time (best lap in red), rank, lap number, speed, order,
  number of misses (X marks), opponent indicator, power meter (MAX at level 5),
  red guide arrow when near Course Out, time difference to leading opponent at the
  Start/Finish gate.
- Watercraft setup: 4 riders with different Handling / Grip / Collision Stability /
  Max Speed / Acceleration / skill level; 3 tuning axes (Handling Light↔Heavy,
  Engine Dash↔Top End, Grip Loose↔Tight), NORMAL or CUSTOM preset.
- Stunt Mode: 4 course sections with Check Points and a time limit; Time Score
  (each tenth of a second remaining = 5 points), Ring Score (50 points per ring,
  +50 for consecutive rings), Stunt Score; acrobatics: Flip, Barrel Roll,
  Handstand, Backwards, Standing, Somersault; repeating a trick scores less.
- Options: name change, view records, wave conditions (Calm/Normal/Wild; non-default
  times are not ranked), sound (Stereo/Mono/Headphones, BGM on/off), erase records,
  save/load.
- 2P VS: split-screen (top = P1), handicap option, winner/retire ends the race.

## 2. Course maps (layout reference, not exact asset copies)

`design/references/` contains course-guide images for **Normal** and **Hard**
variants of: Sunny Beach, Sunset Bay, Port Blue, Twilight City, Marine Fortress,
Drake Lake, Southern Island, Glacier Coast. Smaller environment photos exist as
`*.jpg` / `*.png` (e.g. `suny_beach.jpg`, `glacier_coast.png`).
`design/references/course-maps/` holds two additional extracted course screenshots.

See `design/course-map-guide.md` for the conversion procedure into
`CourseDefinition` assets and `design/course-layouts.md` for the planned
Streckenführung incl. land, wave origin and wave zones. The drawn racing lines
(yellow in `course-maps/suny beach course.png`, red in `glacier_coast.png`)
are the best evidence for the center-line waypoints.

Map legend to derive course data from:

- Red/yellow striped or colored bars = start/finish and check markers.
- Circular red/white arrow icons = buoy passage direction and sequence.
- Pink/red dotted perimeter = Course Out boundary.
- Checkered pillar with arrow = Start/Finish gate and its direction.
- Red rounded boxes = callouts for obstacles / difficult sections.

## 3. Icon & art references

- `design/references/boje links.png` — yellow "L" buoy with left arrow.
- `design/references/boje_rechts.png` — red "R" buoy with right arrow.
- `design/references/stunts.jpg` — rider/jetski poses, stunt and sunset mood.
- `design/references/n64_waverace_label.jpg` — cartridge label mood.
- `design/references/wave-race-64-20261208-soundtrack-stickers.jpg` — rider colors,
  jetski shapes, helmets and suits (pose/color inspiration only).

Three **menu screenshots** (main menu, Watercraft Select, Circuit Ranking) were
provided inline by the user and are described in `design/menu-style.md`; see
`specs/menu-visual-design/spec.md` for the behavior contract. If they are placed
in `design/references/`, add the exact filenames here.

## 4. Music (the only thing kept from the old project)

`design/asset-library/music/` — 8 MP3 tracks, ~30 MB total. No code, scenes,
rider models or other assets were recovered from the discarded project:

| File | Intended use (from old PLAN.md) |
|---|---|
| `01_title_wave_racer.mp3` | Title / menu loop |
| `02_sunny_beach.mp3` | Race zone track 1 |
| `03_dolphin_park.mp3` | Race zone / warm-up track |
| `04_twilight_city.mp3` | Race zone track |
| `05_sunset_bay.mp3` | Race zone track |
| `06_glacier_coast.mp3` | Race zone track |
| `option.mp3` | Options menu |
| `victory.mp3` | Record / run-end jingle |

These are fan-extracted soundtrack pieces. Keep them as audio *reference*; if
licensing is unclear, the implementation may replace them with original procedural
music and SFX (the audio system spec allows both).

## 5. Raw asset library

`design/asset-library/` (outside `Assets/`, never compile as-is):

- `Fish PolyPack/` — low-poly fish and shark FBX + textures.
- `Low Poly Rock Pack/` — 24 rock DAE models + materials.
- `LowPoly Water/` — low-poly water meshes, shaders, island, demo.
- `Simple Beach Models/` — palms, parasols, sunbeds, lifebuoy, starfish, toys.
- `Farland Skies/` — skyboxes, sun/moon/star textures, controllers; **contains
  scripts with compile errors** (missing `Borodar.FarlandSkies.Core`), import only
  textures/shaders/materials, never whole folder.
- `music/` — the 8 recovered MP3 tracks (see section 4).

Import workflow for the local AI: pick individual `.fbx`/`.dae`/`.png`/`.mat`
files, copy them into `Assets/WaveRace86/Art/...`, let Unity generate `.meta`
files, and check for compile errors with a headless Unity run.

## 6. Course ↔ music ↔ image crosswalk

The specs use **original course IDs** (`coral-bay`, `amber-bay`, `harbor-blue`,
`neon-city`, `fortress-reef`, `mirror-lake`, `palm-atoll`, `frost-coast`,
`dolphin-park`) because exact Wave Race 64 course names must not be shipped.
This table is the translation from the reference material to those IDs, so a
local model knows which map and which recovered track belongs to which course.
The reference course names are **design hints only**, not shipped names.

| Our course ID | Reference course (hint) | Map / art images in `design/references/` | Recovered music |
|---|---|---|---|
| `coral-bay` | Sunny Beach | `Sunny Beach (Normal).png`, `Sunny Beach (Hard).png`, `suny_beach.jpg`, `course-maps/suny beach course.png` | `02_sunny_beach.mp3` |
| `amber-bay` | Sunset Bay | `Sunset Bay (Normal)\n\n.png` (filename contains two embedded newlines), `Sunset Bay (Hard).png`, `sunse_bay.jpg`, `course-maps/sunset bay course.png` | `05_sunset_bay.mp3` |
| `harbor-blue` | Port Blue | `Port Blue (Normal).png`, `Port Blue (Hard).png`, `port_blue.png` | `02_sunny_beach.mp3` (reuse) |
| `neon-city` | Twilight City | `Twilight City (Hard).png`, `twiight_city.png` (no Normal map) | `04_twilight_city.mp3` |
| `fortress-reef` | Marine Fortress | `Marine Fortress (Normal).png`, `Marine Fortress (Hard).png`, `marine_fortress.jpg` | `04_twilight_city.mp3` (reuse) |
| `mirror-lake` | Drake Lake | `Drake Lake (Normal).png`, `Drake Lake (Hard).png`, `drake_lake.jpg` | `03_dolphin_park.mp3` |
| `palm-atoll` | Southern Island | `Southern Island (Normal).png`, `Southern Island (Hard).png`, `souther_island.png` | `02_sunny_beach.mp3` (reuse) |
| `frost-coast` | Glacier Coast | `glacier_coast.png` (no Normal/Hard map) | `06_glacier_coast.mp3` |
| `dolphin-park` | Dolphin Park (open practice & stunt park, **no lap course**) | `stunts.jpg` for mood/poses; inline course-intro screenshot (crescent island, red stunt route, yellow ramp signs) | `03_dolphin_park.mp3` |

Global tracks: `01_title_wave_racer.mp3` → title/menu, `option.mp3` → Options,
`victory.mp3` → results. Buoy icons (`boje links.png`, `boje_rechts.png`),
`n64_waverace_label.jpg` and the soundtrack-sticker JPG apply to all courses.

There are only **6 race tracks for 9 courses**, so reuse (marked above) or the
procedural audio fallback is required. The old project's music mapping was
distance-based ("~1 km per biome") for an endless runner; this table adapts it
to circuit courses. It is a reference-catalog recommendation, not a spec
requirement: `courses-and-water/spec.md` fixes the course count and identities,
`hud-and-feedback/spec.md` fixes the BGM/SFX behavior.

## Display names and orientation

Original display names (Coral Bay, Amber Bay, Mirror Lake, Fortress Reef,
Blue Harbor, Neon City, Frost Coast, Palm Atoll, Dolphin Park — Free Training)
and the four course orientations (Standard / Mirrored / Reversed /
MirroredReversed) are specified in `design/course-layouts.md` and
`specs/courses-and-water/spec.md`. The user confirmed image mapping:
`frost-coast` → `glacier_coast.png`, `neon-city` → `Twilight City (Hard).png`
and `twiight_city.png`, `dolphin-park` → free training with stunts (no map).

## Legal note

Nintendo / Kawasaki names, logos, characters, music and exact course artwork are
**not** to be shipped. The manual and maps are used to derive rules, HUD structure
and level-layout ideas only. The game is an original low-poly interpretation.
