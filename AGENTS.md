# Agent Guide — Wave Race 86

New Unity 6 (URP) game inspired by Wave Race 64, built from scratch. Title: **Wave Race 86**.
Primary target: **Linux desktop, shipped as an AppImage**. Controller support from the first
playable build. Windows and Android (touch) are later phases.

OpenSpec is the source of truth for behavior. The active change lives in
`openspec/changes/`; project rules are in `openspec/config.yaml`.

## OpenSpec workflow

```bash
openspec list                  # active changes
openspec list --specs          # current capabilities
openspec status --change <name>
openspec validate <name> --strict
openspec show <name>
```

Propose (planning only, no code) → review → apply (implement tasks) → verify → archive.
Project skills under `.agents/skills/` implement this in OpenCode
(`/openspec-propose`, `/openspec-apply-change`, `/openspec-archive-change`).
All artifacts are written in English; keep SHALL/MUST keywords in English.

## Git workflow (OpenChamber)

The user reviews and merges in **OpenChamber**. Never commit implementation work
directly to `main`.

- Before implementing any new feature or OpenSpec change, create a dedicated branch:
  `git switch -c feature/<change-name>` (kebab-case, e.g. `feature/build-wave-race-86`).
- For work inside an ongoing change, one branch per feature or task group is fine:
  `feature/<change-name>-<short-topic>` (e.g. `feature/build-wave-race-86-water`).
- Commit after each green task on that branch (headless self-test passed) and push it
  with `git push -u origin <branch>`; merging is left to the user in OpenChamber.
- If a session starts on `main`, create the branch **as the first action** before any
  file edits. If the feature branch already exists, continue on it.
- Setup/documentation-only edits explicitly requested by the user (AGENTS.md,
  `openspec/config.yaml`, `design/reference-index.md`) may go directly to `main`.

## Repository layout

- `Assets/` — Unity project (created by the implementation tasks)
  - `Assets/WaveRace86/` — all game code, art, scenes, settings
  - `Assets/WaveRace86/Scripts/` — runtime code (Core, Input, Watercraft, Race, Courses, AI, UI, Audio, Platform)
  - `Assets/WaveRace86/Editor/` — scene builders, headless self-tests, build scripts
- `design/references/` — Wave Race 64 manual scans, course maps, buoy icons, art references (read-only)
- `design/asset-library/` — raw Asset Store packs + recovered music (read-only source; NOT inside `Assets/`)
- `openspec/` — specs and changes
- `Builds/` — build output (ignored by git)
- `tools/` — AppImage packaging scripts (created by the implementation tasks)

See `design/reference-index.md` for the reference catalog.

## Unity CLI runbook

Unity 6000.3.31f1 is installed at `~/Unity/Hub/Editor/6000.3.31f1/Editor/Unity`.
Use the `unity` CLI and the global `unity-cli` / `new-unity-project` skills. Run commands
from the project root. `unity run` manages batch mode itself; do not pass
`-batchmode`, `-quit`, or `-projectPath` after `--`.

If `unity license status` reports no active license (OpenCode Flatpak redirects XDG dirs),
prefix Unity commands with the host config:

```bash
XDG_CONFIG_HOME="$HOME/.config" XDG_DATA_HOME="$HOME/.local/share" XDG_CACHE_HOME="$HOME/.cache" \
  unity license status   # must show "Unity Personal"
# Use the same prefix for unity run / test / build / open / status commands.
```

Common commands:

```bash
unity status --project-path .
unity run . --timeout 600 -- -nographics -executeMethod <Class.Method>
unity test . --mode EditMode --output /tmp/opencode/wr86-editmode.xml
unity build . --target StandaloneLinux64 -o Builds/WaveRace86/WaveRace86.x86_64
```

Headless checks and AppImage packaging are defined in the active change's `tasks.md`.
Use `/tmp/opencode/` for temporary logs and reports, never inside the repository.

## Guardrails

- Do not edit `Library/`, `Temp/`, `Logs/`, `Builds/`, or generated `.meta` files by hand.
- Use Unity CLI/editor scripts; let Unity generate `.meta` files and commit them with their assets.
- `design/references/` is copyrighted reference material: derive rules and layout ideas only.
  Do not copy Nintendo/Kawasaki logos, characters, music, exact course names or artwork.
- `design/asset-library/` packs can contain broken scripts (e.g. Farland Skies). Import only
  selected models/materials/textures into `Assets/`, never whole packs.
- Keep gameplay logic deterministic and testable headlessly. Add or extend a headless self-test
  when changing rules; report which commands you ran and their results.
- During the OpenSpec propose phase do not modify project code; implementation starts with apply.
