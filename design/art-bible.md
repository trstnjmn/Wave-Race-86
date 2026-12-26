# Art Bible — Wave Race 86

Single source of truth for the low-poly art direction: the palette, the derived
jetski/rider/prop shapes and which reference image inspired each asset.
Implementation lives in `Assets/WaveRace86/Editor/MeshGenerator.cs` (procedural
meshes, tasks 5.1/5.2) and `Assets/WaveRace86/Art/` (imported library assets,
task 5.3). Behavior contracts: `openspec/changes/build-wave-race-86/specs/art-assets/spec.md`;
art decisions: `design.md` Decision §5; reference catalog: `design/reference-index.md`.

**Legal note:** everything here is an original low-poly interpretation. No
Nintendo/Kawasaki logos, characters, decals, exact artwork or course names are
copied or shipped; reference images inform silhouettes, color blocking and moods
only (see `AGENTS.md` guardrails).

## 1. Style rules (spec "Low-poly semi-realistic style")

- **Faceted, flat-shaded geometry.** Every triangle carries its own vertices
  (`MeshGenerator.Builder` never shares vertices), so recalculated normals are
  per-facet; no smoothing groups, no photoreal textures.
- **Color is baked as vertex colors** (`Color32` per triangle) — no texture
  atlases on generated meshes. Materials only appear on imported library assets.
- **Readable saturated colors.** Palette values below were sampled from the
  reference stickers/label but rewritten as original RGBs; they stay legible at
  chase-camera distance on bright water.
- **Stylized water, not photoreal:** faceted LowPoly Water surface
  (`Assets/WaveRace86/Art/Water/`, decision §4) with the foam/shore shader.
- **Silhouettes first:** riders are told apart by helmet shape + suit color +
  pose, hulls by two-tone color blocking (spec scenarios "Distinct rider
  silhouettes" / "Jetski color schemes").
- **Scale:** metres; jetski ≈ 2.8 m long × 1.16 m beam, rider ≈ 1.7 m tall
  standing; buoys ≈ 1.2 m head above the waterline.

## 2. Palette (single source: `MeshGenerator.cs` constants)

All values are the `Color32` constants in `Assets/WaveRace86/Editor/MeshGenerator.cs`.
Change a color **there** and rebuild; this table documents it.

### 2.1 Core rider/hull palette (task 5.1)

| Token | RGB | Hex | Use |
|---|---|---|---|
| `White` | 238, 238, 240 | `#EEEEF0` | Hull_WhiteRed body; gate/checker light squares; Rex helmet base |
| `Red` | 198, 32, 42 | `#C6202A` | Hull_WhiteRed deck, Hull_RedYellow body; "R" buoy head; mine primer tips; right-arrow fin |
| `Blue` | 38, 78, 198 | `#264EC6` | Hull_BluePurple body; Kai pants |
| `Purple` | 112, 52, 190 | `#7034BE` | Hull_BluePurple deck; Mira suit/pants |
| `Dark` | 34, 37, 44 | `#22252C` | Hull accent/seat/windscreen/handlebars; ramp sides; Rex pants; mine core |
| `Black` | 16, 16, 19 | `#101013` | Checker dark squares; buoy letters; mine spikes; ramp lip stripe |
| `Yellow` | 248, 198, 32 | `#F8C620` | Hull_RedYellow deck; Sunny helmet/pants; buoy tail stripes; ramp slope |
| `Green` | 62, 158, 72 | `#3E9E48` | Kai helmet; Rex suit |
| `Teal` | 42, 168, 160 | `#2AA8A0` | Mira helmet |
| `Orange` | 238, 122, 32 | `#EE7A20` | Kai suit (label rider) |

### 2.2 Course-prop palette (task 5.2, sampled from `boje links.png` / `boje_rechts.png`)

| Token | RGB | Hex | Use |
|---|---|---|---|
| `Pink` | 222, 116, 186 | `#DE74BA` | Perimeter (Course Out) buoys |
| `Cream` | 240, 234, 208 | `#F0EAD0` | "L" buoy left-arrow fin; Start/Finish direction arrow |
| `IceBlue` | 168, 216, 238 | `#A8D8EE` | IceBlock body |
| `IceWhite` | 224, 242, 250 | `#E0F2FA` | IceBlock snow cap |
| `RockGray` | 128, 124, 118 | `#807C76` | Obstacle_Rock main boulder; island mid band |
| `RockDark` | 92, 90, 86 | `#5C5A56` | Rock secondary boulder; island base band; ramp support |
| `Sand` | 226, 196, 132 | `#E2C484` | Island top cap |
| `Brown` | 150, 102, 56 | `#966638` | Obstacle_Crate body |

### 2.3 UI palette (out of mesh scope)

Menu plates/accents are specified separately in `design/menu-style.md`
(`MenuTheme.asset` tokens, task 6.6): dark teal/green plates `#0E3B4A`/`#1E7A4B`,
lime accent `#B6E52A`, purple backdrop `#6A4B7A`, cyan preview `#29A9E0`→`#7FD8F0`.
They reuse the same saturated, readable language but are uGUI sprites, not meshes.

## 3. Mesh pipeline

- Generator: `Assets/WaveRace86/Editor/MeshGenerator.cs`, entry `MeshGenerator.Build()`.
- Output: one `.asset` mesh per name under `Assets/WaveRace86/Art/Meshes/`
  (18 meshes: 4 hulls, 4 riders, 3 buoys, gate, island, ramp, 4 obstacles).
- Idempotent: re-running overwrites the assets; Unity generates the `.meta`
  files, which are committed with the meshes.
- Verify: `unity run . --timeout 600 -- -nographics -executeMethod MeshGenerator.Build -logFile /tmp/opencode/wr86-meshes.log`
  (XDG prefix per `AGENTS.md`); the generator throws if any expected mesh is missing.
- Hull↔rider pairing follows `RiderDefinition.DefaultRoster` ids 1–4 (Kai, Mira,
  Rex, Sunny) — see `Assets/WaveRace86/Scripts/Watercraft/RiderDefinition.cs`.

## 4. Jetski hulls (task 5.1)

**Derived shape** (from the sticker-sheet jetski silhouettes in `stunts.jpg`):
a lofted faceted hull — five 8-point cross-section rings (keel L, chine L, beam L,
deck L, deck R, beam R, chine R, keel R) from bow blade to stern, stitched with
quads and fan-capped at bow and stern:

| Ring | z (bow +) | half-beam | keel y | deck y |
|---|---|---|---|---|
| bow blade | +1.50 | 0.06 | 0.10 | 0.30 |
| fore | +1.05 | 0.34 | 0.02 | 0.38 |
| mid-front | +0.30 | 0.52 | −0.04 | 0.42 |
| mid (widest) | −0.55 | 0.58 | −0.06 | 0.44 |
| stern | −1.30 | 0.50 | 0.00 | 0.46 |

Deck furniture (boxes): seat, rear hump, bar post + handlebars, nose stripe
(deck color), tilted windscreen. Ring segments 1/5 are the flanks, 3 the deck top;
everything else takes the body color.

**The 4 schemes** (spec scenario "Jetski color schemes"):

| Mesh | Body | Deck | Accent | Flanks | Rider |
|---|---|---|---|---|---|
| `Hull_WhiteRed` | White | Red | Dark | body | Kai |
| `Hull_BluePurple` | Blue | Purple | Dark | body | Mira |
| `Hull_DarkCheckered` | Dark | Dark | Black | white/black checker | Rex |
| `Hull_RedYellow` | Red | Yellow | Dark | body | Sunny |

The dark/checkered scheme swaps the second tone for alternating white/black
flank quads (checker sides), matching the checkered-hull sticker.

## 5. Riders (task 5.1)

**Derived shape** (from the eight rider stickers in `stunts.jpg` and the label
rider in `n64_waverace_label.jpg`): a jointed low-poly body built from oriented
limb prisms and boxes — legs (thigh + shin + boot), pelvis + pitched chest box,
arms (shoulder → elbow → hand), neck + head with a distinct helmet. Pose is a
joint-layout table (hip height, shoulder/head/knee/hand Z, chest lean angle);
helmets are one of four kinds so silhouettes stay distinct at race distance.

**The 4 riders** (spec scenario "Distinct rider silhouettes"):

| Mesh | Helmet kind | Helmet | Suit | Pants | Pose | Reference inspiration |
|---|---|---|---|---|---|---|
| `Rider_Kai` | Round | Green | Orange | Blue | Upright (lean 8°) | `n64_waverace_label.jpg` label rider (green helmet, orange suit) |
| `Rider_Mira` | Angular | Teal | Purple | Purple | Leaning (lean 25°, shoulders forward) | `stunts.jpg` sticker 1/6 (teal/purple rider, forward lean) |
| `Rider_Rex` | FullFace | White + black checker bands | Green | Dark | Crouching (lean 40°, low hips) | `stunts.jpg` stickers 3/7 (checkered helmet, crouch) |
| `Rider_Sunny` | OpenFace | Yellow | Red | Yellow | Standing (arms spread) | `stunts.jpg` stickers 2/8 (yellow helmet, red suit, standing) |

Helmet kinds: **Round** = stretched-octahedron dome + visor; **Angular** =
faceted wedge box pitched −10°; **FullFace** = box with black side bands
(checker echo); **OpenFace** = cap + separate face plate.

Note: `wave-race-64-20261208-soundtrack-stickers.jpg` named in tasks 5.1 does not
exist on disk; `stunts.jpg` **is** the PCCG-00425 soundtrack sticker sheet and
fills that role (see `design/assumptions-log.md`, 2026-12-26 Task 5.1).

## 6. Course props (task 5.2)

Semantics follow `design/references/boje links.png` (yellow "L", pass left) and
`boje_rechts.png` (red "R", pass right) and the manual's pink-perimeter rule.

| Mesh | Shape | Colors | Reference |
|---|---|---|---|
| `Buoy_RedR` | faceted head (octahedron r 0.55, y 0.60) + black block "R" on the −Z face + yellow/black striped tail cone (+Z travel direction) + arrow fin pointing +X (right) | Red head, Black letter, Yellow/Black stripes, Red fin | `boje_rechts.png` |
| `Buoy_YellowL` | same, letter "L", fin pointing −X (left), cream fin | Yellow head, Black letter, Cream fin | `boje links.png` |
| `Buoy_PinkPerimeter` | small plain pink sphere (r 0.28, y 0.26) | Pink | manual: pink buoys surround the course perimeter (Course Out) |
| `Gate_StartFinish` | two checkered pillars (10 alternating blocks, x ±3.5, ≈5 m) + 12-segment checkered banner + cream direction arrow on top pointing local +Z | White/Black checker, Cream arrow | map legend: checkered pillar with arrow |
| `Island_Mound` | three deterministic-jitter rings (base r 5.5, mid 3.4, top 1.4) + apex fan (y 2.5) | RockDark base, RockGray mid, Sand cap | WR64 distant-island scenery (research log 5.3) |
| `Ramp_Jump` | wedge 3×4 m, slope 0.15→1.3 m, launch lip +Z, black lip stripe, support block | Yellow slope, Dark sides, Black stripe, RockDark support | Dolphin Park yellow ramp signs (reference-index §6) |
| `Obstacle_Rock` | two octahedron boulders (main + small) | RockGray, RockDark | WR64 rock obstacles / Low Poly Rock Pack mood |
| `Obstacle_Mine` | dark octahedron core + 6 black spikes with red primer tips | Dark, Black, Red tips | WR64 mines (GameFAQs, research log 5.2) |
| `Obstacle_IceBlock` | ice-blue box + snow cap | IceBlue, IceWhite | Glacier Coast ice blocks |
| `Obstacle_Crate` | brown box with horizontal + vertical dark straps | Brown, Dark | WR64 crates (GameFAQs, research log 5.2) |

Obstacle mesh names follow the `ObstacleKind` enum one-to-one (Rock, Mine,
IceBlock, Crate) so the scene builder maps kind → mesh without a lookup table.

## 7. Environment & water (tasks 3.x / 5.3)

Imported individually from `design/asset-library/` (never whole packs, no pack
scripts — Farland Skies scripts stay out), each with its original `.meta` GUID:

| Folder | Content | Source pack |
|---|---|---|
| `Art/Water/` | `Ocean50x50W750H750.asset` (look reference), `WaterShaded.shader`, `LowPolyWaterMaterial.mat`, `Foam.tga`, rewritten `WaveRace86LowPolyWater.cs` + `WaveSettings.cs` | LowPoly Water |
| `Art/Rocks/` | 4 rock DAEs + colorsheet materials/textures (Green/Grey/Orange/Sand) | Low Poly Rock Pack |
| `Art/Fish/` | fish/shark FBX + `PolyPackFish.png` atlas material | Fish PolyPack |
| `Art/BeachProps/` | palms, parasols, sunbeds, lifebuoy, starfish, toys + per-prop materials | Simple Beach Models |
| `Art/Sky/` | cloud/sun/moon/star PNG textures only | Farland Skies (textures only) |

Runtime water is regenerated by `WaveRace86LowPolyWater` (200×200 quads, 750 m
extent) and sampled by `WaterHeight.Sample()` from the same `WaveSettings`
(decision §4); the imported 50×50 mesh stays as look reference only.

## 8. Reference-image mapping (summary)

| Reference image | Role | Assets inspired |
|---|---|---|
| `design/references/stunts.jpg` | soundtrack sticker sheet (PCCG-00425): 8 rider/jetski stickers — poses + color blocking | Rider poses (upright/leaning/crouching/standing), Mira/Rex/Sunny colors, hull silhouettes and two-tone schemes |
| `design/references/n64_waverace_label.jpg` | cartridge label mood + label rider | Kai (green helmet, orange suit, upright), overall sunset mood |
| `design/references/boje links.png` | yellow "L" buoy with left arrow | `Buoy_YellowL` (letter, stripes, left fin) |
| `design/references/boje_rechts.png` | red "R" buoy with right arrow | `Buoy_RedR` (letter, stripes, right fin) |
| WR64 manual (PDF, §1) | rules → art semantics | pink perimeter buoys, checkered Start/Finish gate + arrow |
| Course maps (`design/references/`, `course-maps/`) | layout + legend | gate direction, ramp placement, island/obstacle dressing per course |
| `design/asset-library/` packs | raw low-poly sources | water, rocks, fish, beach props, sky textures (§7) |

Menu screenshots (provided inline, described in `design/menu-style.md`) drive the
UI palette only, not the 3D art.

## 9. Future options (not in current specs)

- WR64 gave each rider a "special" alternate outfit; our specs fix one design per
  rider, so alternate colorways are a possible later phase only (research log,
  task 5.4) — they would need a spec change first.
- Material pass: hulls/riders currently ship as vertex-colored meshes; if a
  later task wants per-part materials (e.g. glossy deck), add them under
  `Art/Materials/` without changing the baked vertex colors.