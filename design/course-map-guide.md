# Course Map Interpretation Guide

How the local model (Qwen4 / Glimmer) must read `design/references/` to author
`CourseDefinition` assets. The images are **design references, not blueprints**:
coordinates are approximate and must be validated with `CourseValidator.Run`.
Course names stay original (see `design/reference-index.md` §6 crosswalk).

## Two image families

1. **Top-down course guides** — `Sunny Beach (Normal).png`, `(Hard).png`, `Sunset Bay …`,
   `Port Blue …`, `Twilight City (Hard).png`, `Marine Fortress …`, `Drake Lake …`,
   `Southern Island …`. ~1090×760, Japanese vertical title bar on the left, red
   callout boxes and a pink dotted perimeter. Normal and Hard variants show the
   **same course shape with different obstacle density / extra sections**.
2. **Annotated / oblique guides** — `glacier_coast.png` (magazine page with a **red**
   drawn racing line and English callouts), `suny beach course.png` and
   `sunset bay course.png` in `design/references/course-maps/` (top-down with a
   **yellow** drawn racing line), plus small `*.jpg` / `*.png` environment photos
   (`suny_beach.jpg`, `port_blue.png`, `twiight_city.png`, `souther_island.png`,
   `drake_lake.jpg`, `marine_fortress.jpg`, `sunse_bay.jpg`). These give the
   racing line and the mood/look, not exact geometry.

## Legend

| Symbol in the images | Meaning for `CourseDefinition` |
|---|---|
| Checkered pillar + red arrow | Start/Finish gate and **race direction at the gate** |
| Red circular icon with white arrow | **Red buoy** — pass on the **RIGHT**; arrow = approach/travel direction |
| Yellow/gold circular icon (checkered/star) | **Yellow buoy** — pass on the **LEFT** |
| Yellow line (`suny beach course.png`) / red line (`glacier_coast.png`) | **Ideal racing line** → center-line waypoints |
| Pink/red dotted perimeter | **Course Out boundary** → boundary polygon (inset slightly) |
| Red rounded callout boxes | Difficult / obstacle sections → obstacle placements |
| Colored bars (red / yellow / white) on land | Start grid and check markers; not buoys |
| Yellow/orange double-arrow signs | Ramps / boost panels (Stunt Mode especially) |
| Black star / square icons | Obstacles (rocks, mines, ice blocks) |
| Tan/green/orange land masses, gray piers | Islands, shore, docks → environment props |

## Conversion procedure (for Qwen4, task 4.1)

1. Read the start-gate arrow to fix the **race direction**.
2. Trace the drawn racing line (yellow/red) into an ordered, closed waypoint path
   in local metres (X east, Z north, Y up). Where no line exists, infer the loop
   from the buoy sequence and shoreline.
3. Enumerate buoys **in passing order** along that path; alternate Red/Yellow;
   set `passSide` per the race-rules spec (Red = right, Yellow = left) and record
   the arrow direction as `approachDir`.
4. Build the boundary polygon from the pink dotted perimeter, inset by ~2 m.
5. Place obstacles inside red callout boxes, never in a buoy lane; respect the
   CourseValidator safety radius.
6. Compare the Normal and Hard images of the same course: Hard adds obstacles,
   stricter buoy sequences and sometimes a longer/alternate line. Encode both as
   variants of one `CourseDefinition`.
7. Assign the course's environment identity (sky, fog, light, water tint, props)
   from the small photos and the crosswalk's music track.
8. Run `unity run . -- -nographics -executeMethod CourseValidator.Run` and fix
   anything it reports — the validator is the acceptance gate, not the image.

## Known gaps (do not guess silently)

- `frost-coast` has no clean Normal/Hard map: only `glacier_coast.png` (magazine
  page with red route) and `06_glacier_coast.mp3`.
- `neon-city` has **only** `Twilight City (Hard).png` plus `twiight_city.png`.
- `dolphin-park` is an **open practice & stunt park**, not a circuit. The user's
  inline course-intro screenshot shows a crescent-shaped green island with tan
  shore, a red stunt route with yellow ramp signs and a small SW tree island;
  derive the open area and Stunt checkpoints from it, not a lap course.
- Some filenames contain embedded newlines (`Sunset Bay (Normal)\n\n.png`).

For these, author a layout in the same visual grammar, state the assumption in
`design/course-layouts.md`, and let `CourseValidator.Run` approve it. Never copy
Japanese text, logos or exact traced artwork into the game.

## Orientation variants

The four orientations (Standard, Mirrored, Reversed, MirroredReversed) are
derived from the authored `CourseDefinition` by `ApplyOrientation()` — see
`design/course-layouts.md`. Reversed swaps Red/Yellow buoy kinds and reverses
the buoy/waypoint order; Mirrored negates X on all geometry. Do not author
separate map files per orientation; validate all 64 variants (4 orientations × 2 difficulties × 8 courses) with `CourseValidator.Run`.
