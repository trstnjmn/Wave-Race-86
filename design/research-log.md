# Wave Race 64 Research Log

Filled by the autonomous `/overnight` run **before each tracked task**. One short,
bounded entry per task; this is design reference only, never a source of copied
code, assets or ROM data.

Format per entry:

```
## <task id> — <short topic>
- **Query:** Wave Race 64 <topic>
- **Sources:** <URL 1>, <URL 2> (max 3)
- **Findings:** 1-3 concrete facts relevant to this task
- **Applied:** how it shaped the implementation, or "no change; specs already definitive"
```

Rules:

- Max 2 queries and 3 sources per task; skip for pure tooling/build/git tasks.
- If online information conflicts with `specs/*/spec.md`, follow the spec and
  log the discrepancy in `design/assumptions-log.md`.
- Public manual scans, guides, wiki pages and recomp documentation are preferred;
  never download ROMs, soundtracks, textures or code, and never commit such files.
- Keep entries short so the log stays readable at 30+ tasks.

## 1.1 — Unity project bootstrap (tooling)
- **Query:** skipped — pure tooling/build task (Unity project bootstrap via `unity projects create`),
  no Wave Race 64 gameplay topic involved.
- **Sources:** n/a
- **Findings:** n/a
- **Applied:** no change; specs already definitive.

## 1.2 — Add Input System, Cinemachine, Test Framework packages (tooling)
- **Query:** skipped — pure tooling/build task (UPM package installation via
  `unity pipeline install` / `unity command package add`), no Wave Race 64
  gameplay topic involved.
- **Sources:** n/a
- **Findings:** n/a
- **Applied:** no change; specs already definitive.
