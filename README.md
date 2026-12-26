# Wave Race 86

A 3D jetski racing game inspired by **Wave Race 64**, built from scratch in Unity 6 (URP)
with a low-poly, semi-realistic art style and gamepad support.

## Status

- Phase 1 (active): Linux desktop build, packaged as **AppImage**, controller support.
- Phase 2 (later): Windows build.
- Phase 3 (later): Android build with touch controls.

This repository currently holds the OpenSpec plan and references. The Unity project and
game code are created by the implementation tasks in `openspec/changes/`.

## Workflow and tooling

- **Local AI:** `strata/qwen4-35b-a3b-ud-iq4_xs` (reasoning high) implements the
  plan via `/openspec-apply-change`; `glimmer-gsq-rco-iq2_xs` only for tiny edits.
- **Branches:** one `feature/wr86-g<N>-<topic>` branch per task group; merging
  happens in **OpenChamber** (see `AGENTS.md`).
- **OpenChamber actions:** `.openchamber/project.json` exposes OpenSpec status,
  plan validation, the Unity self-test, AppImage build and branch overview.
- **CI:** `.github/workflows/validate.yml` validates the OpenSpec change and
  YAML/task structure on `main` and `feature/**` branches.
- **Unity Smart Merge:** `.gitattributes`; configure Unity's `UnityYAMLMerge`
  driver once for clean scene/prefab merges.
- **Design docs:** `design/menu-style.md`, `design/course-map-guide.md`,
  `design/course-layouts.md`, `design/reference-index.md`.

## Prerequisites (Linux / AppImage phase)

- Unity **6000.3.31f1** (URP) plus the `unity` CLI; Unity Personal license active.
- `appimagetool` for packaging (not installed yet — `tools/build-appimage.sh`
  checks `PATH` and `/tmp/opencode/appimagetool` and prints the install command):

```bash
curl -L -o /tmp/opencode/appimagetool \
  https://github.com/AppImage/AppImageKit/releases/download/continuous/appimagetool-x86_64.AppImage
chmod +x /tmp/opencode/appimagetool
```

## Getting started

```bash
openspec list
openspec status --change build-wave-race-86
openspec validate build-wave-race-86 --strict
```

Implementation entry point: `/openspec-apply-change` (OpenCode skill) after the plan is reviewed.
Agent workflow, Unity CLI commands and guardrails: `AGENTS.md`.
Reference catalog: `design/reference-index.md`.
Project artifact rules: `openspec/config.yaml`.

## Ready for the overnight run

All design decisions are settled (see `design/course-layouts.md` → *Decisions
(settled with the user)*). No automation is scheduled; you start the run yourself.

```bash
openchamber-strata-select load qwen4-35b-a3b-ud-iq4_xs
openspec validate build-wave-race-86 --strict
# in OpenCode / OpenChamber:
/overnight
```

In the morning check `AUTONOMOUS_REPORT.md`, `design/research-log.md`,
`design/assumptions-log.md`, the `feature/wr86-g*` branches in OpenChamber and
`Builds/WaveRace86-x86_64.AppImage`. Full preflight and checklist:
`design/autonomous-run.md`.

## Legal note

The Wave Race 64 manual and course maps in `design/references/` are used as design reference
only. This is an unofficial, original low-poly game; no Nintendo/Kawasaki assets, logos,
characters or music are shipped.
