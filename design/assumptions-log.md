# Assumptions Log

Filled by the autonomous `/overnight` run whenever the AI resolves an ambiguity
itself instead of asking the user. Format per entry:

```
## YYYY-MM-DD HH:MM — <short question>
- **Decision:** <what was chosen>
- **Source:** <file / spec requirement that decided it>
- **Task:** <tasks.md task id>
```

## 2026-12-26 12:50 — Editor version for the bootstrap project
- **Decision:** Run the task's exact `unity projects create` command without `--editor-version`;
  the only Editor installed on disk is 6000.3.31f1 (`~/Unity/Hub/Editor/`), so create resolves to it
  and `ProjectSettings/ProjectVersion.txt` must contain 6000.3.31f1 (task acceptance check).
  If create resolves to a different version, retry with `--editor-version 6000.3.31f1` as the
  documented fix.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.1; AGENTS.md Unity CLI runbook
  (Unity 6000.3.31f1 installed).
- **Task:** 1.1

## 2026-12-26 12:50 — What to copy from the bootstrap project
- **Decision:** Copy only `Assets/`, `Packages/`, `ProjectSettings/` from
  `/tmp/opencode/unity/Wave-Race-86-Bootstrap` into the repo root. The repo has none of these
  directories yet, so no OpenSpec/design file can be overwritten; nothing else from the bootstrap
  project (e.g. `.git`, IDE files) is copied.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.1; design.md Decisions §1.
- **Task:** 1.1

## 2026-12-26 13:25 — Cinemachine version selection
- **Decision:** added `com.unity.cinemachine` without a pinned version
  (`unity command package add --name com.unity.cinemachine`), letting the
  registry pick the latest compatible release (resolved to 3.1.8 for Unity
  6000.3.31f1). `com.unity.inputsystem` (1.20.2) and `com.unity.test-framework`
  (1.6.0) were already present from the task 1.1 bootstrap and were skipped.
  `com.unity.pipeline` 1.2.0 was added by `unity pipeline install` as the task
  specifies; manifest was never hand-edited.
- **Source:** `openspec/changes/build-wave-race-86/tasks.md` task 1.2; design.md
  Decisions §1.
- **Task:** 1.2

## 2026-12-26 13:25 — unity-pipeline skill folders from pipeline install
- **Decision:** `unity pipeline install` created `.github/skills/unity-pipeline/`
  and `.opencode/skills/unity-pipeline/` (agent skill docs shipped with the
  Pipeline package). They are a direct result of the task's mandated command,
  not hand-authored, so they are committed with task 1.2 to keep the tree clean.
- **Source:** observed filesystem change after `unity pipeline install --project-path .`.
- **Task:** 1.2
