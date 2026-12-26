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

## 2026-12-26 — Task 1.3 constant values and version
- **Question:** Which exact values go into Constants.cs, and which version string/code?
- **Decision:** VersionString "0.1.0" / VersionCode 1, matching the existing
  `ProjectSettings/ProjectSettings.asset` bundleVersion 0.1.0 (design.md Decision §9 says
  the version lives in both Constants.cs and ProjectSettings). Gameplay constants taken
  verbatim from task 1.3 and race-rules/spec.md: LapCount 3, MaxPower 5, MissLimit 5,
  CourseOutCount 5, CruiseSpeed 18 m/s, MaxSpeed 26 m/s, points table 7/4/2/1/0.
  Advancement tables stay out of Constants.cs (they belong to Scoring.cs, task 2.2).
- **Source:** openspec/changes/build-wave-race-86/tasks.md 1.3; specs/race-rules/spec.md;
  ProjectSettings/ProjectSettings.asset (bundleVersion); WR64 manual research pass
  (see design/research-log.md entry 1.3).
- **Task:** 1.3

## 2026-12-26 — Start-position conflict (noted, not applied)
- **Question:** WR64 manual says the player starts LAST in race 1; race-rules/spec.md says
  the player starts from pole in the first race.
- **Decision:** the spec is binding (research never overrides a spec); no code written for
  start positions in task 1.3. Flagged here so task 2.4 (RaceManager start grid) follows
  the spec, not the manual.
- **Source:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf;
  openspec/changes/build-wave-race-86/specs/race-rules/spec.md ("Laps and start position").
- **Task:** 1.3 (note for 2.4)
