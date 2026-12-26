# Menu Style — Wave Race 86

Style specification derived from the three menu screenshots supplied by the user.
It is an **original interpretation**, not a copy: no Nintendo/Kawasaki logos, no
copied fonts, no Wave Race 64 rider names, no traced artwork. Implementation is
procedural (uGUI + generated sprites), see `design.md` decision 10 and
`specs/menu-visual-design/spec.md`.

The screenshots were provided inline in conversation, not as files. If they are
later placed in `design/references/`, add the exact filenames to
`design/reference-index.md` §3.

## Common visual language

- **Plates:** glossy dark-teal → green vertical gradients, thin white/green double
  borders, subtle bevel/highlight on the top edge.
- **Typography:** bold, condensed, uppercase, white with a dark outline/shadow;
  tight letter spacing. English only.
- **Accent:** lime / yellow-green (`#B6E52A`-ish) for the selected entry, points
  values, markers and the 1st-place rank.
- **Submenu backdrop:** mottled purple/mauve (`#6A4B7A`-ish) texture.
- **Preview panels:** cyan → light-blue gradient (`#29A9E0` → `#7FD8F0`) with a
  white ground/spray effect.
- **Controller hints:** `(A) ENTER` and `(B) GO BACK` in the title bar; `LB`/`RB`
  for tabs. All menus fully gamepad-navigable (see `game-shell-and-flow/spec.md`).
- **Everything is generated:** `MenuTheme` ScriptableObject + `MenuSpriteFactory`
  9-slice sprites; no imported fonts or UI artwork.

## Screen 1 — Main Menu

- Live 3D background: water, sky, a jet ski at the left, a buoy or two; **not** a
  static image. The 3D scene stays visible and animating behind the UI.
- Centered vertical stack of **5** gradient bars, thin white/green borders:
  1. `CHAMPIONSHIP`
  2. `TIME TRIALS`
  3. `STUNT MODE`
  4. `2P VS.`
  5. `OPTIONS`
- Selected bar: lime/yellow-green label (screenshot shows `TIME TRIALS` selected),
  others white. Focus moves with D-pad/left stick, A confirms, B goes back.

## Screen 2 — Watercraft Select

- **Title bar:** green plate `WATERCRAFT SELECT`, right-aligned `(A) ENTER` /
  `(B) GO BACK`.
- **Thumbnails:** 4 black tiles in one row, each with a small low-poly jet ski
  render. Selected tile: green border + small `1P` label in the corner.
- **Left panel `WATERCRAFT SETTINGS`:** tab row `NORMAL` / `CUSTOM` (LB/RB), then
  three horizontal slider rows:
  - `HANDLING` — `LIGHT` ↔ `HEAVY`
  - `ENGINE` — `DASH` ↔ `TOP END`
  - `GRIP` — `LOOSE` ↔ `TIGHT`
  Each slider is a red → yellow → blue/violet gradient bar with a **yellow marker**.
- **Right panel:** large cyan gradient preview showing the selected rider on the
  craft with spray; rider name in white at the bottom (our own 4 rider names).
- Backdrop: mottled purple.

## Screen 3 — Circuit Ranking

- Teal/cyan plate with a slightly 3D bevel and white/green border.
- Header bar: `CIRCUIT RANKING` in bold white uppercase.
- **4 rows**, each: rank number (1st in green), small jet ski thumbnail, rider
  name in bold white, and `POINTS n` in small lime text underneath.
- Bottom line: `POINTS NEEDED TO ADVANCE` + the required number in lime.
- Row separators are subtle dark-teal lines; no external logos.

## Palette (for `MenuTheme.asset`)

| Token | Approx. color | Use |
|---|---|---|
| `PlateDark` | `#0E3B4A` | plate gradient bottom, borders shadow |
| `PlateGreen` | `#1E7A4B` → `#0E3B2E` | main menu / title bars |
| `AccentLime` | `#B6E52A` | selection, points, markers |
| `BorderWhite` | `#E8FFFF` | thin borders, labels |
| `RankingTeal` | `#0B6E7A` → `#0E4B5A` | ranking plate |
| `BackdropPurple` | `#6A4B7A` | submenu backdrop |
| `PreviewCyan` | `#29A9E0` → `#7FD8F0` | rider preview |
| `SliderRed/Yellow/Blue` | `#D23B3B` / `#E8C22A` / `#3B4FD2` | tuning sliders |
