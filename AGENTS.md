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
directly to `main`. There is **one branch per task group** of the active change:

| Group | Branch |
|---|---|
| 1 — Unity bootstrap and foundation | `feature/wr86-g1-unity-bootstrap` |
| 2 — Pure race rules and headless tests | `feature/wr86-g2-race-rules` |
| 3 — LowPoly Water and watercraft control | `feature/wr86-g3-water-control` |
| 4 — Courses, wave conditions and AI | `feature/wr86-g4-courses-ai` |
| 5 — Jetskis, riders and low-poly art | `feature/wr86-g5-art` |
| 6 — Shell, HUD, modes, audio and persistence | `feature/wr86-g6-shell-hud` |
| 7 — Linux build, AppImage and final verification | `feature/wr86-g7-build-appimage` |

- Before the first task of a group, run `git switch -c <branch>` as the **first
  action**, before any file edits. If the branch already exists, `git switch <branch>`.
- Base a new group's branch on `main` once the previous group's branch is merged in
  OpenChamber; if it is not merged yet, branch from the previous group's branch and
  say so explicitly.
- Commit after each green task on that branch (headless self-test passed) and push it
  with `git push -u origin <branch>`; merging is left to the user in OpenChamber.
- Setup/documentation-only edits explicitly requested by the user (AGENTS.md,
  `openspec/config.yaml`, `design/*.md`, `.openchamber/project.json`,
  `.github/workflows/`) may go directly to `main`.
- `.gitattributes` configures Unity Smart Merge for `.unity`/`.prefab`/`.asset`;
  its `unityyamlmerge` driver needs Unity's `UnityYAMLMerge` binary configured once
  in git, otherwise normal text merge is used.

## Preferred implementation model

Use `strata/qwen4-35b-a3b-ud-iq4_xs` with **reasoning high** for
`/openspec-apply-change` (load with
`openchamber-strata-select load qwen4-35b-a3b-ud-iq4_xs`).
`strata/glimmer-gsq-rco-iq2_xs` is for tiny mechanical edits only, never for a
full apply session. Both are local Strata models.

## Autonomous / overnight mode

`/overnight` (`.opencode/commands/overnight.md`) starts an unattended run of the
whole change. When that command or an automation prompt starts the run:

- **Never ask the user questions** and never wait for input; `opencode.json`
  denies the `question` permission.
- Resolve every ambiguity in this order, never asking the user: local docs
  (`AGENTS.md`, `openspec/config.yaml`, change's `proposal.md`, `specs/*/spec.md`,
  `design.md`, `tasks.md`, `design/*.md`, `design/reference-index.md`), then
  **online research**: search the web for "Wave Race 64" plus the specific topic
  (course maps, buoy/pass rules, HUD, race flow, stunt moves, controller feel)
  and use public pages/images as design reference only.
- Never download or ship ROMs, copyrighted assets, logos or code; online material
  only informs our original low-poly implementation.
- Then choose the option consistent with the specs and log the assumption
  (timestamp, question, decision, source file/URL, task) in
  `design/assumptions-log.md`, then continue.
- **Before each task**, do one bounded Wave Race 64 research pass on that task's
  topic (max 2 queries, max 3 sources, 1-3 concrete facts) and append a short
  entry with task id, query and source URLs to `design/research-log.md`. Skip
  only for pure tooling/build/git tasks. Research never overrides a spec;
  conflicts go to `design/assumptions-log.md`. No ROM/asset/code downloads.
- Work through `tasks.md` in order, mark checkboxes only after verification
  passed, commit per green task on the group's branch, and report each command
  and result. Retry a failed verification at most 3 times with the documented fix.
- Stop only on a hard blocker (license/tool missing, repeated compile failure):
  write `AUTONOMOUS_REPORT.md` with what was done, what failed and the exact
  commands/results, then stop. Never idle, loop or wait.
- Finish with the full verification sweep and the morning checklist from
  `design/autonomous-run.md`.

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
