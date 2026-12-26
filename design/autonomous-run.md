# Autonomous Overnight Run

Goal: start once, let the local AI (Qwen4) work through `tasks.md` unattended
overnight, and read a report in the morning. The AI resolves its own questions
from the plan instead of asking the user.

## Pre-flight checklist (before starting)

```bash
cd /home/torsten/DEV/Wave-Race-86
openchamber-strata-select load qwen4-35b-a3b-ud-iq4_xs
XDG_CONFIG_HOME="$HOME/.config" XDG_DATA_HOME="$HOME/.local/share" XDG_CACHE_HOME="$HOME/.cache" \
  unity license status            # must show "Unity Personal"
openspec validate build-wave-race-86 --strict
git status --short                # should be clean
ls /tmp/opencode/appimagetool     # or on PATH (see README prerequisites)
```

Also: `design/references/` and `design/asset-library/` must exist locally
(they are gitignored, so a fresh clone lacks them), OpenChamber/OpenCode must
stay running, and the Strata server must stay up (idle-unload is configured in
`~/.local/share/strata-control/settings.json` — consider disabling
`idle_unload_enabled` for the night).

## Start

Type in OpenCode / OpenChamber:

```text
/overnight
```

The command is `.opencode/commands/overnight.md`; it selects
`strata/qwen4-35b-a3b-ud-iq4_xs` and submits a self-contained autonomous
prompt. `opencode.json` denies the `question` permission and allows all other
tools, so no interactive prompts can appear. Auto-compaction and a 12-hour
location idle timeout keep a long run alive.

Optional: schedule the same prompt for a fixed time (e.g. 22:00 Europe/Berlin)
with the OpenCode automation tool `tools.automation.create` using
`action.type = "prompt"`, `trigger = { "type": "at", "at": "2026-12-26T22:00", "tz": "Europe/Berlin" }`
and the prompt text from `.opencode/commands/overnight.md`.

## What the AI does

- Reads `AGENTS.md`, `openspec/config.yaml`, the change's proposal/specs/design/tasks
  and `design/*.md` before deciding anything.
- If still unclear, searches the web for "Wave Race 64" plus the specific topic
  (course maps, buoy/pass rules, HUD, race flow, stunt moves, controller feel)
  and uses public pages/images as **design reference only** — never ROMs,
  copyrighted assets, logos or code.
- Before each tracked task does one short, bounded research pass on the task's
  Wave Race 64 topic (max 2 queries, 3 sources) and logs findings plus source
  URLs in `design/research-log.md`; skips pure tooling tasks. Online material
  never overrides a spec.
- Logs every assumption in `design/assumptions-log.md` (timestamp, question,
  decision, source file/URL) instead of asking.
- Works task by task; one branch per task group; commits after each green task;
  runs the Unity headless self-test after each task.
- Stops only on a hard blocker, with `AUTONOMOUS_REPORT.md` explaining it.

## Morning checklist

```bash
cat AUTONOMOUS_REPORT.md
cat design/assumptions-log.md
cat design/research-log.md
git branch -a
openspec status --change build-wave-race-86
git status --short
ls -lh Builds/WaveRace86-x86_64.AppImage
```

Then review/merge the `feature/wr86-g*` branches in OpenChamber and decide
about `/openspec-archive-change`.

## Safety

- `opencode.json` denies `question`, `sudo *`, `rm -rf *`, `git push --force*`,
  and `.env` reads; all other tools are allowed for the unattended session.
- Autonomous rules are also in `AGENTS.md` and
  `openspec/config.yaml` → `operations.apply.guidance`, so they reach the
  `/openspec-apply-change` workflow via `openspec instructions apply --json`.
- Rollback: each task group is its own branch; unmerged branches can simply be
  dropped, `main` stays clean.
