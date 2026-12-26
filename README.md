# Wave Race 86

A 3D jetski racing game inspired by **Wave Race 64**, built from scratch in Unity 6 (URP)
with a low-poly, semi-realistic art style and gamepad support.

## Status

- Phase 1 (active): Linux desktop build, packaged as **AppImage**, controller support.
- Phase 2 (later): Windows build.
- Phase 3 (later): Android build with touch controls.

This repository currently holds the OpenSpec plan and references. The Unity project and
game code are created by the implementation tasks in `openspec/changes/`.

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

## Legal note

The Wave Race 64 manual and course maps in `design/references/` are used as design reference
only. This is an unofficial, original low-poly game; no Nintendo/Kawasaki assets, logos,
characters or music are shipped.
