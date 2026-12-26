---
description: Autonomously implement the whole OpenSpec change overnight, without asking the user
agent: build
model: strata/qwen4-35b-a3b-ud-iq4_xs
subagent: false
---

AUTONOMOUS OVERNIGHT RUN — Wave Race 86. No human is available. Do not ask any
questions and do not use the question tool; `opencode.json` denies it.

Work in `/home/torsten/DEV/Wave-Race-86` and implement the OpenSpec change
`build-wave-race-86` end to end via the `/openspec-apply-change` workflow:

1. Read in this order before any decision: `AGENTS.md`,
   `openspec/config.yaml`, `openspec/changes/build-wave-race-86/proposal.md`,
   all `specs/*/spec.md`, `design.md`, `tasks.md`, `design/*.md` and
   `design/reference-index.md`. These documents answer every design question.
2. Resolve every ambiguity yourself, in this order and never stop to ask:
   a) the local documents above; b) if still unclear, search the web for
   "Wave Race 64" plus the specific topic (course maps, buoy/pass rules, HUD,
   race flow, stunt moves, controller behavior) and read the most relevant
   public pages/images as **design reference only**; c) choose the option
   consistent with the specs. Log each assumption with timestamp, question,
   decision and source (file path or URL) in `design/assumptions-log.md`.
   Never download or ship ROMs, copyrighted assets, logos or code; online
   material only informs our original low-poly implementation.
3. Work through `tasks.md` in order, marking each checkbox only after its
   verification command passed. Create one branch per task group
   (`feature/wr86-g<N>-<topic>` from the AGENTS.md table) as the first action
   of that group, commit after each green task and push the branch.
4. Use the Unity CLI with the XDG prefix from `AGENTS.md`; after each task run
   the headless self-test and report command + result. Retry a failed
   verification at most 3 times with the documented fix.
5. Only stop on a hard blocker (license missing, tool missing, repeated compile
   failure). Then write `AUTONOMOUS_REPORT.md` with what was done, what failed,
   the exact commands and results, and stop — never idle, loop or wait.
6. On completion run the full verification sweep
   (`WaveRace86SelfTest.Run`, `openspec validate build-wave-race-86 --strict`,
   `git status --short`, AppImage smoke test) and write the results to
   `AUTONOMOUS_REPORT.md` with the morning checklist from
   `design/autonomous-run.md`.

Do not modify `design/references/` or `design/asset-library/` (read-only).
Never run destructive commands. Keep going until all tasks are done or a hard
blocker forces a report.
