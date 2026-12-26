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

## Legal note

Nintendo / Kawasaki names, logos, characters, music and exact course artwork are
**not** to be shipped. The manual and maps are used to derive rules, HUD structure
and level-layout ideas only. The game is an original low-poly interpretation.
