export const meta = {
  name: 'wave-race-86-apply',
  description: 'Implement OpenSpec change build-wave-race-86 task by task: a fresh Qwen4 session per task, a gate review per task group, targeted rework and a morning report.',
  phases: [
    'Preflight',
    'Group 1 · Unity bootstrap and foundation',
    'Group 2 · Pure race rules and headless tests',
    'Group 3 · LowPoly Water and watercraft control',
    'Group 4 · Courses, wave conditions and AI',
    'Group 5 · Jetskis, riders and low-poly art',
    'Group 6 · Shell, HUD, modes, audio and persistence',
    'Group 7 · Linux build, AppImage and final verification',
    'Report'
  ],
  args: {
    groups: {
      type: 'string',
      description: "Groups to run: 'all' or comma-separated numbers such as '1' or '3,4'.",
      default: 'all'
    }
  }
}

const MODEL = 'strata/qwen4-35b-a3b-ud-iq4_xs#high'
const REPO = '/home/torsten/DEV/Wave-Race-86'
const CHANGE = 'build-wave-race-86'
const SPECS = 'openspec/changes/build-wave-race-86/specs/'
const XDG = 'XDG_CONFIG_HOME="$HOME/.config" XDG_DATA_HOME="$HOME/.local/share" XDG_CACHE_HOME="$HOME/.cache"'
const MAX_CONTINUE = 2
const MAX_REWORK = 2

const TASK_RESULT = {
  type: 'object',
  properties: {
    status: { type: 'string', enum: ['done', 'continue', 'blocked'] },
    task: { type: 'string' },
    summary: { type: 'string' },
    verification: { type: 'string' },
    commit: { type: 'string' },
    blocker: { type: 'string' }
  },
  required: ['status', 'task', 'summary', 'verification', 'commit', 'blocker'],
  additionalProperties: false
}

const GATE_RESULT = {
  type: 'object',
  properties: {
    verdict: { type: 'string', enum: ['pass', 'fail'] },
    summary: { type: 'string' },
    findings: { type: 'string' },
    evidence: { type: 'string' }
  },
  required: ['verdict', 'summary', 'findings', 'evidence'],
  additionalProperties: false
}

const PREFLIGHT_RESULT = {
  type: 'object',
  properties: {
    ok: { type: 'boolean' },
    summary: { type: 'string' },
    checks: { type: 'string' },
    blocker: { type: 'string' }
  },
  required: ['ok', 'summary', 'checks', 'blocker'],
  additionalProperties: false
}

const PREFLIGHT_PROMPT = [
  'You are the preflight gate before an autonomous Wave Race 86 implementation run in ' + REPO + '.',
  'Do NOT edit or create any files. Never ask the user questions.',
  'Run these checks with the shell and record exact commands and outputs:',
  '1. git status --short  (must be empty) and git branch --show-current  (must be main).',
  '2. openspec validate ' + CHANGE + ' --strict  (must pass).',
  '3. ' + XDG + ' unity license status  (must show an active Unity Personal license).',
  '4. ls design/references and ls design/asset-library  (both must exist and be non-empty).',
  '5. git remote -v  (origin must exist for pushing branches).',
  '6. which appimagetool || ls /tmp/opencode/appimagetool  (report as a warning if missing; not a blocker for preflight).',
  '7. openspec status --change ' + CHANGE + '  (confirm the tasks artifact is ready).',
  'Return JSON matching the schema. ok=true only if checks 1-5 and 7 pass. If a check fails, set ok=false and put the exact failing command and output into blocker.'
].join('\n')

const GROUPS = [
  {
    n: 1,
    name: 'Unity bootstrap and foundation',
    branch: 'feature/wr86-g1-unity-bootstrap',
    prevBranch: null,
    tasks: [
      { id: '1.1', title: 'Bootstrap Unity project via unity projects create into /tmp/opencode/unity and copy Assets, Packages, ProjectSettings', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §1 (Project creation via Unity CLI bootstrap copy)'] },
      { id: '1.2', title: 'Add Input System, Cinemachine, Test Framework packages via unity pipeline/command package add', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §1 and §2', SPECS + 'build-and-release/spec.md'] },
      { id: '1.3', title: 'Create Assets/WaveRace86 tree, Core/Constants.cs and Editor/WaveRace86SelfTest.cs', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §2 and §3', SPECS + 'race-rules/spec.md', SPECS + 'build-and-release/spec.md'] },
      { id: '1.4', title: 'Create Core/GameFlow.cs and Platform/IPlatformServices.cs + DesktopPlatformServices.cs', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §2 and §3', SPECS + 'build-and-release/spec.md'] },
      { id: '1.5', title: 'Create WaveRace86Input.inputactions, IInputSource, InputSystemSource and UI/MenuNav.cs', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §7 (Input)', SPECS + 'watercraft-control/spec.md', SPECS + 'game-shell-and-flow/spec.md'] }
    ],
    gateReads: ['openspec/changes/build-wave-race-86/design.md — Decisions §1, §2, §7', SPECS + 'build-and-release/spec.md', SPECS + 'race-rules/spec.md', SPECS + 'watercraft-control/spec.md', SPECS + 'game-shell-and-flow/spec.md'],
    gateCommands: [
      XDG + ' unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-gate-g1-selftest.log'
    ],
    gateFocus: 'ProjectSettings/ProjectVersion.txt contains 6000.3.31f1; Packages/manifest.json contains the required packages; no platform APIs leaked outside Platform/; WaveRace86SelfTest.Run exits 0 with 0 failures.'
  },
  {
    n: 2,
    name: 'Pure race rules and headless tests',
    branch: 'feature/wr86-g2-race-rules',
    prevBranch: 'feature/wr86-g1-unity-bootstrap',
    tasks: [
      { id: '2.1', title: 'Implement Scripts/Race/RaceState.cs with buoy pass, lap, course-out, finish order, power/miss/lap fields and self-tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §3', SPECS + 'race-rules/spec.md'] },
      { id: '2.2', title: 'Implement Scripts/Race/Scoring.cs with points, advancement tables and tie-break tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §3', SPECS + 'race-rules/spec.md'] },
      { id: '2.3', title: 'Implement BuoyPassage.cs, LapTracker.cs, CourseOutTracker.cs as thin adapters with synthetic-event tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §3', SPECS + 'race-rules/spec.md'] },
      { id: '2.4', title: 'Implement Scripts/Race/RaceManager.cs MonoBehaviour driver with start grid, countdown, finish/RETIRE', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §3', SPECS + 'race-rules/spec.md'] }
    ],
    gateReads: ['openspec/changes/build-wave-race-86/design.md — Decisions §3', SPECS + 'race-rules/spec.md'],
    gateCommands: [
      XDG + ' unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-gate-g2-selftest.log'
    ],
    gateFocus: 'Self-tests must assert the real spec numbers: 3 laps, 5 misses DQ, MAX power at 5, 5-count Course Out return/fail, 7/4/2/1/0 points and the Normal/Hard/Expert advancement tables. Tests must not be trivial.'
  },
  {
    n: 3,
    name: 'LowPoly Water and watercraft control',
    branch: 'feature/wr86-g3-water-control',
    prevBranch: 'feature/wr86-g2-race-rules',
    tasks: [
      { id: '3.1', title: 'Import LowPoly Water subset into Assets/WaveRace86/Art/Water, write WaveRace86LowPolyWater.cs and WaveSettings', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §4', SPECS + 'courses-and-water/spec.md', 'design/reference-index.md'] },
      { id: '3.2', title: 'Implement Scripts/Watercraft/WaterHeight.cs matching the wave formula and test CPU vs mesh height', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §4', SPECS + 'courses-and-water/spec.md'] },
      { id: '3.3', title: 'Implement Scripts/Watercraft/JetskiController.cs with acceleration, yaw, top speed, wave pitch/roll and air/landing', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §4', SPECS + 'watercraft-control/spec.md'] },
      { id: '3.4', title: 'Implement RiderDefinition.cs and TuningPreset.cs with persistence via SaveServiceStub and rating tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §2', SPECS + 'watercraft-control/spec.md', SPECS + 'menu-visual-design/spec.md'] }
    ],
    gateReads: ['openspec/changes/build-wave-race-86/design.md — Decisions §4', SPECS + 'courses-and-water/spec.md', SPECS + 'watercraft-control/spec.md'],
    gateCommands: [
      XDG + ' unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-gate-g3-selftest.log'
    ],
    gateFocus: 'WaveHeight.Sample matches WaveRace86LowPolyWater within 0.05 m; waveHeight 0.5, waveFrequency 0.5, waveLength 15; WaveRace86LowPolyWater regenerates a 200x200-quad runtime mesh on the 750 m extent (~3.75 m facets) and deforms it with the same formula; no copied whole asset pack outside LowPoly Water subset; URP shader fallback evaluated if needed.'
  },
  {
    n: 4,
    name: 'Courses, wave conditions and AI',
    branch: 'feature/wr86-g4-courses-ai',
    prevBranch: 'feature/wr86-g3-water-control',
    tasks: [
      { id: '4.1', title: 'Implement CourseDefinition, CourseLibrary, CourseAuthoring with 8 courses + Dolphin Park and Editor/CourseValidator', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §6', SPECS + 'courses-and-water/spec.md', SPECS + 'race-rules/spec.md', 'design/course-layouts.md', 'design/course-map-guide.md', 'design/reference-index.md'], note: 'You may view the course map images under design/references/ and design/references/course-maps/ (see design/reference-index.md for which image belongs to which course ID).' },
      { id: '4.2', title: 'Extend CourseValidator.Run with safety-radius, buoy-lane and closed-boundary checks plus self-tests on generated assets', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §6', SPECS + 'courses-and-water/spec.md', 'design/course-layouts.md', 'design/course-map-guide.md'] },
      { id: '4.3', title: 'Implement WaveConditions.cs and per-course environment settings', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §4 and §6', SPECS + 'courses-and-water/spec.md', 'design/course-layouts.md'] },
      { id: '4.4', title: 'Implement Scripts/AI/AiRacer.cs and WaypointFollower.cs with tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §3 and §6', SPECS + 'ai-opponents/spec.md', SPECS + 'race-rules/spec.md', SPECS + 'courses-and-water/spec.md', 'design/course-layouts.md'] },
      { id: '4.5', title: 'Implement CourseVariant (Standard, Mirrored, Reversed, MirroredReversed) and CourseDefinition.ApplyOrientation with tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §11', SPECS + 'courses-and-water/spec.md', 'design/course-layouts.md'] },
      { id: '4.6', title: 'Extend CourseValidator.Run to validate 4 orientations x 2 difficulties x 8 courses (64) plus Dolphin Park and document orientation cases', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §11', SPECS + 'courses-and-water/spec.md', 'design/course-map-guide.md', 'design/course-layouts.md'] },
      { id: '4.7', title: 'Implement DifficultyVariant (Normal/Hard) with own waypoints, buoy sequence, obstacles and AI speed modifier plus tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §6 and §11', SPECS + 'courses-and-water/spec.md', SPECS + 'ai-opponents/spec.md', 'design/course-layouts.md'] }
    ],
    gateReads: ['openspec/changes/build-wave-race-86/design.md — Decisions §6 and §11', SPECS + 'courses-and-water/spec.md', SPECS + 'ai-opponents/spec.md', SPECS + 'race-rules/spec.md', 'design/course-layouts.md', 'design/course-map-guide.md'],
    gateCommands: [
      XDG + ' unity run . --timeout 600 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-gate-g4-selftest.log',
      XDG + ' unity run . --timeout 600 -- -nographics -executeMethod CourseValidator.Run -logFile /tmp/opencode/wr86-gate-g4-courses.log'
    ],
    gateFocus: 'CourseValidator.Run reports all 9 courses valid (8 championship courses + Dolphin Park open area), 4 orientations x 2 difficulties x 8 courses = 64 checks plus Dolphin Park; the validator performs real geometry checks (closed boundary, buoy lanes, safety radius, start-gate direction) and is not a no-op; orientation transform mirrors X and swaps Red/Yellow and reverses order correctly; Hard differs in waypoints, buoys and obstacles.'
  },
  {
    n: 5,
    name: 'Jetskis, riders and low-poly art',
    branch: 'feature/wr86-g5-art',
    prevBranch: 'feature/wr86-g4-courses-ai',
    tasks: [
      { id: '5.1', title: 'Implement Editor/MeshGenerator.cs building 4 jetski hulls and 4 rider bodies as .asset meshes', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §5', SPECS + 'art-assets/spec.md', 'design/reference-index.md'], note: 'You can view design/references/stunts.jpg, design/references/n64_waverace_label.jpg and any soundtrack-sticker image if present; derive silhouettes and color blocking only, no logos or copyrighted artwork.' },
      { id: '5.2', title: 'Extend MeshGenerator.Build with red R / yellow L buoys, pink perimeter buoys, Start/Finish gate, islands, ramps and obstacles', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §5', SPECS + 'art-assets/spec.md', SPECS + 'courses-and-water/spec.md', 'design/reference-index.md'], note: 'View design/references/boje links.png and design/references/boje_rechts.png for buoy semantics (yellow L/left, red R/right) and the course maps where helpful.' },
      { id: '5.3', title: 'Selectively copy individual assets from design/asset-library into Assets/WaveRace86/Art and compile-check', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §5', SPECS + 'art-assets/spec.md', 'design/reference-index.md'], note: 'Only individual files; never whole packs or .cs scripts (Farland Skies scripts break compilation).' },
      { id: '5.4', title: 'Write design/art-bible.md documenting palette, derived shapes and reference image mapping', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §5', SPECS + 'art-assets/spec.md', 'design/reference-index.md', 'design/menu-style.md'] }
    ],
    gateReads: ['openspec/changes/build-wave-race-86/design.md — Decisions §5', SPECS + 'art-assets/spec.md', SPECS + 'courses-and-water/spec.md', 'design/reference-index.md'],
    gateCommands: [
      XDG + ' unity run . --timeout 600 -- -nographics -executeMethod MeshGenerator.Build -logFile /tmp/opencode/wr86-gate-g5-meshes.log',
      XDG + ' unity run . --timeout 600 -- -nographics -executeMethod CourseValidator.Run -logFile /tmp/opencode/wr86-gate-g5-courses.log',
      XDG + ' unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-gate-g5-selftest.log'
    ],
    gateFocus: 'Mesh assets for 4 jetskis and 4 riders plus buoy/gate/obstacle assets exist under Assets/WaveRace86/Art/Meshes/; no scripts or whole packs from the asset library were copied; no logos/artwork copied; design/art-bible.md exists; compile log has no errors.'
  },
  {
    n: 6,
    name: 'Shell, HUD, modes, audio and persistence',
    branch: 'feature/wr86-g6-shell-hud',
    prevBranch: 'feature/wr86-g5-art',
    tasks: [
      { id: '6.1', title: 'Implement Editor/SceneBuilder.cs producing Boot/Menu/Race scenes and UI/MenuController.cs with full gamepad navigation', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §10', SPECS + 'game-shell-and-flow/spec.md', 'design/menu-style.md'] },
      { id: '6.2', title: 'Implement Scripts/UI/RaceHUD.cs with all HUD elements and formatting self-tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §3', SPECS + 'hud-and-feedback/spec.md', SPECS + 'race-rules/spec.md'] },
      { id: '6.3', title: 'Implement AudioManager, MusicZoneController, SfxLibrary, copy the 8 MP3 music tracks and add fallback tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §8', SPECS + 'hud-and-feedback/spec.md', SPECS + 'art-assets/spec.md', 'design/reference-index.md'] },
      { id: '6.4', title: 'Implement SaveService, OptionsMenu, ChampionshipCircuit, TimeTrial, TwoPlayerVs and swap SaveServiceStub', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §10', SPECS + 'game-modes/spec.md', SPECS + 'game-shell-and-flow/spec.md', SPECS + 'watercraft-control/spec.md'] },
      { id: '6.5', title: 'Implement Scripts/Stunt StuntRun, CheckpointGate, RingGate, TrickDetector and scoring self-tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §6', SPECS + 'stunt-system/spec.md', SPECS + 'courses-and-water/spec.md'] },
      { id: '6.6', title: 'Implement UI/MenuTheme.cs, Editor/MenuSpriteFactory.cs and generated menu sprite/prefab assets', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §10', SPECS + 'menu-visual-design/spec.md', 'design/menu-style.md'] },
      { id: '6.7', title: 'Implement main menu, Watercraft Select and Circuit Ranking screens per spec and design/menu-style.md', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §10', SPECS + 'menu-visual-design/spec.md', SPECS + 'game-shell-and-flow/spec.md', 'design/menu-style.md'] },
      { id: '6.8', title: 'Keep design/menu-style.md in sync with the implemented menus', read: ['design/menu-style.md', SPECS + 'menu-visual-design/spec.md'] },
      { id: '6.9', title: 'Add course orientation selector to OptionsMenu and Expert/Reverse behavior, key records by (courseId, variant) with tests', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §11', SPECS + 'courses-and-water/spec.md', SPECS + 'game-modes/spec.md', 'design/course-layouts.md'] }
    ],
    gateReads: ['openspec/changes/build-wave-race-86/design.md — Decisions §3, §8, §10, §11', SPECS + 'game-shell-and-flow/spec.md', SPECS + 'hud-and-feedback/spec.md', SPECS + 'game-modes/spec.md', SPECS + 'stunt-system/spec.md', SPECS + 'menu-visual-design/spec.md', SPECS + 'race-rules/spec.md', SPECS + 'watercraft-control/spec.md', 'design/menu-style.md'],
    gateCommands: [
      XDG + ' unity run . --timeout 600 -- -nographics -executeMethod SceneBuilder.BuildAll -logFile /tmp/opencode/wr86-gate-g6-scenes.log',
      XDG + ' unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-gate-g6-selftest.log'
    ],
    gateFocus: 'EditorBuildSettings lists Boot.unity, Menu.unity, Race.unity; self-tests cover 6.5 s -> 325 points, 5 rings -> 750, repeat penalty, ramp speed gate, HUD formatting, persistence round-trip and separate records per (courseId, variant); design/menu-style.md matches implemented screens; scene build log has no errors.'
  },
  {
    n: 7,
    name: 'Linux build, AppImage and final verification',
    branch: 'feature/wr86-g7-build-appimage',
    prevBranch: 'feature/wr86-g6-shell-hud',
    tasks: [
      { id: '7.1', title: 'Implement Editor/LinuxBuild.cs with BuildLinux() and build the StandaloneLinux64 player', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §9', SPECS + 'build-and-release/spec.md'] },
      { id: '7.2', title: 'Write tools/build-appimage.sh and tools/smoke-test-appimage.sh and produce Builds/WaveRace86-x86_64.AppImage', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §9', SPECS + 'build-and-release/spec.md', 'README.md'] },
      { id: '7.3', title: 'Run full verification sweep and update README.md with build/AppImage commands', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §9', SPECS + 'build-and-release/spec.md', 'README.md', 'design/autonomous-run.md'] },
      { id: '7.4', title: 'Commit the final state including all generated .meta files and verify clean git status', read: ['openspec/changes/build-wave-race-86/design.md — Decisions §9', SPECS + 'build-and-release/spec.md', 'design/autonomous-run.md'] }
    ],
    gateReads: ['openspec/changes/build-wave-race-86/design.md — Decisions §9', SPECS + 'build-and-release/spec.md', 'design/autonomous-run.md', 'README.md'],
    gateCommands: [
      XDG + ' unity run . --timeout 600 -- -nographics -executeMethod WaveRace86SelfTest.Run -logFile /tmp/opencode/wr86-gate-g7-selftest.log',
      'openspec validate ' + CHANGE + ' --strict',
      'tools/smoke-test-appimage.sh',
      'ls -lh Builds/WaveRace86/WaveRace86.x86_64 Builds/WaveRace86-x86_64.AppImage'
    ],
    gateFocus: 'Player and AppImage exist and the AppImage is executable; README commands match reality; git status is clean and no Library/, Temp/, Logs/, Builds/ are tracked; full sweep per tasks 7.3-7.4.'
  }
]

const COMMON_RULES = [
  '- Work in ' + REPO + ' on the current checkout; never use destructive commands (no git reset --hard, no rm -rf, no force push).',
  '- Never ask the user questions. Autonomous rules from AGENTS.md and design/autonomous-run.md apply.',
  '- design/references/ and design/asset-library/ are read-only; never modify them. Never download ROMs, copyrighted assets, logos, music or code; online research is design reference only.',
  '- Do not hand-edit generated .meta files (let Unity generate them). Never add Library/, Temp/, Logs/ or Builds/ to git.',
  '- Prefix every unity command with: ' + XDG,
  '- Before implementation do the bounded Wave Race 64 research pass required by the task (max 2 web queries, max 3 sources, 1-3 concrete facts; skip only for pure tooling/build/git tasks) and append it to design/research-log.md. Log ambiguities and decisions in design/assumptions-log.md. Research never overrides a spec.',
  '- Keep changes minimal and scoped to this task. Do not weaken, skip or simplify tests or acceptance checks.'
].join('\n')

function branchRule(group, first) {
  const prev = group.prevBranch
  if (group.n === 1) {
    if (first) {
      return '- Branch: as your VERY FIRST action, before any file edit, create and switch to branch ' + group.branch + ': git switch -c ' + group.branch + '  (if it already exists, run: git switch ' + group.branch + '). Confirm with: git branch --show-current'
    }
    return '- Branch: stay on ' + group.branch + ' (check git branch --show-current; if not on it, run: git switch ' + group.branch + ').'
  }
  if (first) {
    return '- Branch: as your VERY FIRST action, before any file edit, create and switch to the group branch ' + group.branch + '. Base it correctly: if `git merge-base --is-ancestor ' + prev + ' main` exits 0 (previous group already merged to main), run: git switch -c ' + group.branch + ' main ; otherwise run: git switch -c ' + group.branch + ' ' + prev + ' and mention that base in your summary. If the branch already exists, run: git switch ' + group.branch + '. Confirm with: git branch --show-current'
  }
  return '- Branch: stay on ' + group.branch + ' (check git branch --show-current; if not on it, run: git switch ' + group.branch + ').'
}

function taskPrompt(group, task, first, continuation) {
  const reads = task.read || []
  const cont = continuation
    ? '\nCONTINUATION: an earlier fresh session for this same task ended with status "continue". Its report:\n"""\n' + continuation + '\n"""\nThe working tree may contain its partial changes. Run git status --short and git diff --stat first and continue from there; do not restart from scratch.\n'
    : ''
  return [
    'You are implementing OpenSpec task ' + task.id + ' ("' + task.title + '") of change ' + CHANGE + ' for the game Wave Race 86.',
    'Work autonomously in ' + REPO + '. The task text has the full acceptance criteria: read it from openspec/changes/' + CHANGE + '/tasks.md (the line starting "- [ ] ' + task.id + ' ").',
    cont,
    '## Read first (keep context small; do not read unrelated specs unless this task needs them)',
    '- AGENTS.md',
    '- openspec/config.yaml',
    '- design/autonomous-run.md',
    '- openspec/changes/' + CHANGE + '/tasks.md -> task ' + task.id + ' only',
    reads.map(function (r) { return '- ' + r }).join('\n'),
    '',
    '## Rules',
    COMMON_RULES,
    branchRule(group, first),
    '- Earlier tasks are already implemented and committed by previous sessions on this branch; do not redo or revert them. Inspect existing code as needed.',
    '',
    '## Steps',
    '1. Confirm the correct branch (first action above).',
    '2. Do the bounded research pass and assumptions log if applicable.',
    '3. Implement task ' + task.id + ' exactly as specified. Paths, class names and constants in the task, specs and design.md are binding.' + (task.note ? ' Task hint: ' + task.note : ''),
    "4. Run the task's exact verification command(s), with the XDG prefix for unity commands. Record exact commands and observed results. If verification fails, diagnose and retry with a documented fix at most 3 times.",
    '5. Only when the acceptance check passes: change the checkbox for ' + task.id + ' in tasks.md from "- [ ]" to "- [x]" (touch no other task), commit everything that belongs to the task (including Unity-generated .meta files) with: git add -A && git commit -m "wr86 ' + task.id + ': <short description>" ; then push the branch: git push -u origin ' + group.branch + ' (if upstream already exists, git push suffices). Confirm git status --short is clean and report the commit hash.',
    '6. If you cannot finish: do NOT mark the checkbox.',
    '   - Hard blocker (missing tool or licence, repeated compile/verification failure after 3 documented attempts): write AUTONOMOUS_REPORT.md with what was done, exact commands/results and the blocker, and return status "blocked".',
    '   - Real progress but incomplete or unverified without a hard blocker (for example context or time running out): leave your work in the working tree (no checkbox change, no commit), describe exactly what is done and what remains, and return status "continue".',
    '7. Return JSON matching the schema: status ("done" | "continue" | "blocked"), task ("' + task.id + '"), summary (short facts: what changed, files, what remains), verification (exact command + observed result, or "not run: <why>"), commit (hash if done, else ""), blocker ("" if none).'
  ].join('\n')
}

function gatePrompt(group, taskIds) {
  return [
    'You are the read-only gate reviewer for task group ' + group.n + ' ("' + group.name + '") of Wave Race 86 in ' + REPO + ', after its tasks (' + taskIds + ') were implemented by separate fresh sessions.',
    'Do NOT edit source files, tasks.md, commit or push. You may run read-only commands plus the verification commands needed to judge.',
    'Never ask the user questions.',
    '',
    '## Read',
    '- AGENTS.md, openspec/config.yaml, design/autonomous-run.md',
    '- The group task lines ' + taskIds + ' in openspec/changes/' + CHANGE + '/tasks.md',
    '- Relevant specs: ' + group.gateReads.join(', '),
    '',
    '## Check and report evidence',
    '1. Git hygiene: git branch --show-current is ' + group.branch + '; git status --short is clean; git log --oneline -12 shows one commit per group task; the checkboxes for ' + taskIds + ' in tasks.md are ALL [x].',
    '2. Verification: run these commands yourself with the XDG prefix for unity and report exact commands + observed results:',
    group.gateCommands.map(function (c) { return '   - ' + c }).join('\n'),
    '3. Spec/design adherence: read the group implementation against its task lines and the specs above. Flag missing features, stubs (TODO, NotImplementedException), hardcoded values contradicting spec constants, or tests that do not actually assert the required numbers/scenarios. Spot-check the acceptance scenarios named in the task text. Extra focus for this group: ' + group.gateFocus,
    '4. Guardrails: the diff against main (or against the previous group branch if unmerged) shows no changes to design/references/ or design/asset-library/; no Library/, Temp/, Logs/, Builds/ tracked; gameplay folders do not contain forbidden platform APIs where AGENTS.md/design.md forbid them.',
    '',
    'Verdict: "pass" only if items 1-2 pass and no material spec gap (item 3) or guardrail violation (item 4) is found. Otherwise "fail".',
    'Return JSON matching the schema: verdict ("pass" | "fail"), summary (short), findings (numbered concrete gaps with file/line and required fix; "" if pass), evidence (commands + key results).'
  ].join('\n')
}

function fixPrompt(group, taskIds, gate) {
  return [
    'You are the fix session after the gate review of task group ' + group.n + ' ("' + group.name + '") of Wave Race 86 failed.',
    'Work autonomously in ' + REPO + '. Never ask the user. Autonomous rules in AGENTS.md and design/autonomous-run.md apply.',
    '- Branch: stay on ' + group.branch + ' (check git branch --show-current).',
    '',
    'Gate findings to fix (fix ONLY these; do not redo green tasks):',
    '"""',
    gate.findings,
    '"""',
    'Gate evidence:',
    '"""',
    gate.evidence,
    '"""',
    '',
    'Group tasks: ' + taskIds + '. Their checkboxes are already [x]; keep them [x] unless a task genuinely is not implemented.',
    '',
    '## Steps',
    '1. Read AGENTS.md, openspec/config.yaml, the task lines ' + taskIds + ' in tasks.md, and the specs: ' + group.gateReads.join(', ') + '.',
    '2. Fix every finding with minimal, spec-conformant changes. Do not weaken tests to make them pass; add real assertions if coverage was the gap.',
    '3. Re-run the group verification commands with the XDG prefix for unity:',
    group.gateCommands.map(function (c) { return '   - ' + c }).join('\n'),
    '4. When green: commit with git add -A && git commit -m "wr86 g' + group.n + ': gate fixes" and push (git push), confirm git status --short is clean.',
    '5. If blocked or unable to fix everything: do not commit a broken tree; write AUTONOMOUS_REPORT.md with exact commands/results and return status "blocked". If partial with no hard blocker: leave work in the working tree and return "continue".',
    'Return JSON matching the schema: status ("done" | "continue" | "blocked"), task ("g' + group.n + '-fix"), summary, verification (commands + observed results), commit (hash or ""), blocker ("").'
  ].join('\n')
}

function reportPrompt(runData) {
  return [
    'You write the morning report for the autonomous Wave Race 86 workflow run in ' + REPO + '.',
    'Never ask the user. Do NOT change code, tasks.md, specs or logs. Your only write is AUTONOMOUS_REPORT.md.',
    '',
    'Run data (authoritative):',
    '"""',
    JSON.stringify(runData, null, 2),
    '"""',
    '',
    'Write AUTONOMOUS_REPORT.md in English (concise markdown) with:',
    '- Overall status and which task groups were run.',
    '- Per group: gate verdict and rounds; per task: status, commit hash if any, short summary, verification result; blockers or remaining work verbatim where relevant.',
    '- The morning checklist commands from design/autonomous-run.md if the run completed, or the exact next step if it stopped early.',
    '- Do not claim anything passed that the run data marks failed, blocked or incomplete.',
    'After writing: if git status --short shows ONLY AUTONOMOUS_REPORT.md and the current branch is a feature/wr86-g* branch, commit it with git add AUTONOMOUS_REPORT.md && git commit -m "wr86 report: workflow run" and push (git push). Otherwise leave it uncommitted. Never commit on main.',
    'Return a one-paragraph summary.'
  ].join('\n')
}

function parseGroups(raw) {
  const text = String(raw == null ? 'all' : raw).trim().toLowerCase()
  if (text === '' || text === 'all') return GROUPS.map(function (g) { return g.n })
  const nums = text.split(',').map(function (s) { return Number(s.trim()) })
  const ok = nums.filter(function (n) { return Number.isInteger(n) && n >= 1 && n <= GROUPS.length })
  return Array.from(new Set(ok)).sort(function (a, b) { return a - b })
}

const selected = parseGroups(typeof args !== 'undefined' && args ? args.groups : 'all')
if (selected.length === 0) {
  return { status: 'error', message: 'No valid groups selected. Use groups: "all" or numbers 1-7.' }
}

phase('Preflight')
log('Preflight checks')
const pre = await agent(PREFLIGHT_PROMPT, {
  id: 'preflight',
  label: 'preflight',
  agent: 'build',
  model: MODEL,
  schema: PREFLIGHT_RESULT
})
if (!pre || pre.ok !== true) {
  return { status: 'blocked', stage: 'preflight', selectedGroups: selected, preflight: pre }
}
log('Preflight passed: ' + pre.summary)

const taskLog = []
const gateLog = []
let stop = null

for (const g of GROUPS) {
  if (selected.indexOf(g.n) === -1) continue
  const phaseLabel = 'Group ' + g.n + ' · ' + g.name
  phase(phaseLabel)
  log('Starting group ' + g.n + ': ' + g.name)
  let groupOk = true

  for (let ti = 0; ti < g.tasks.length && groupOk; ti++) {
    const task = g.tasks[ti]
    const first = ti === 0
    let done = false
    let cont = ''
    for (let attempt = 1; attempt <= MAX_CONTINUE + 1 && !done; attempt++) {
      log('Task ' + task.id + ' attempt ' + attempt + (attempt > 1 ? ' (continuation)' : ''))
      const res = await agent(taskPrompt(g, task, first, cont), {
        id: attempt === 1 ? 'task-' + task.id : 'task-' + task.id + '-cont-' + (attempt - 1),
        label: 'task ' + task.id + (attempt > 1 ? ' cont ' + (attempt - 1) : ''),
        agent: 'build',
        model: MODEL,
        schema: TASK_RESULT
      })
      if (!res) {
        taskLog.push({ task: task.id, status: 'failed', summary: 'agent returned no structured result', verification: '', commit: '', blocker: 'no structured result' })
        stop = { kind: 'task-failed', group: g.n, task: task.id, detail: 'agent returned no structured result' }
        groupOk = false
        done = true
        break
      }
      taskLog.push({
        task: task.id,
        attempt: attempt,
        status: res.status,
        summary: res.summary,
        verification: res.verification,
        commit: res.commit,
        blocker: res.blocker
      })
      log('Task ' + task.id + ': ' + res.status + ' — ' + res.summary)
      if (res.status === 'done') {
        done = true
      } else if (res.status === 'blocked') {
        stop = { kind: 'blocked', group: g.n, task: task.id, blocker: res.blocker, summary: res.summary, verification: res.verification }
        groupOk = false
        done = true
      } else {
        cont = res.summary + '\nVerification: ' + res.verification + (res.blocker ? '\nBlocker: ' + res.blocker : '')
        if (attempt === MAX_CONTINUE + 1) {
          stop = { kind: 'incomplete', group: g.n, task: task.id, detail: 'not done after ' + (MAX_CONTINUE + 1) + ' sessions: ' + res.summary }
          groupOk = false
        }
      }
    }
  }
  if (!groupOk) break

  const ids = g.tasks.map(function (t) { return t.id }).join(', ')
  let gatePass = false
  let gate = null
  for (let round = 0; round <= MAX_REWORK && !gatePass; round++) {
    log('Gate group ' + g.n + ' round ' + (round + 1))
    gate = await agent(gatePrompt(g, ids), {
      id: round === 0 ? 'gate-g' + g.n : 'gate-g' + g.n + '-r' + round,
      label: 'gate group ' + g.n + (round > 0 ? ' r' + round : ''),
      agent: 'build',
      model: MODEL,
      schema: GATE_RESULT
    })
    if (!gate) {
      stop = { kind: 'gate-failed', group: g.n, detail: 'gate agent returned no structured result' }
      break
    }
    gateLog.push({ group: g.n, round: round, verdict: gate.verdict, summary: gate.summary, findings: gate.findings, evidence: gate.evidence })
    log('Gate group ' + g.n + ' round ' + (round + 1) + ': ' + gate.verdict + ' — ' + gate.summary)
    if (gate.verdict === 'pass') {
      gatePass = true
      break
    }
    if (round === MAX_REWORK) {
      stop = { kind: 'gate-failed', group: g.n, summary: gate.summary, findings: gate.findings, evidence: gate.evidence }
      break
    }
    log('Fix group ' + g.n + ' round ' + (round + 1))
    const fix = await agent(fixPrompt(g, ids, gate), {
      id: 'fix-g' + g.n + '-r' + (round + 1),
      label: 'fix group ' + g.n + ' r' + (round + 1),
      agent: 'build',
      model: MODEL,
      schema: TASK_RESULT
    })
    if (!fix) {
      stop = { kind: 'fix-failed', group: g.n, detail: 'fix agent returned no structured result' }
      break
    }
    taskLog.push({
      task: 'g' + g.n + '-fix-r' + (round + 1),
      attempt: round + 1,
      status: fix.status,
      summary: fix.summary,
      verification: fix.verification,
      commit: fix.commit,
      blocker: fix.blocker
    })
    log('Fix group ' + g.n + ' r' + (round + 1) + ': ' + fix.status + ' — ' + fix.summary)
    if (fix.status === 'blocked') {
      stop = { kind: 'blocked', group: g.n, task: 'g' + g.n + '-fix', blocker: fix.blocker, summary: fix.summary, verification: fix.verification }
      break
    }
    if (fix.status === 'continue') {
      stop = { kind: 'incomplete', group: g.n, task: 'g' + g.n + '-fix', detail: fix.summary }
      break
    }
  }
  if (stop) break
  if (!gatePass) {
    if (!stop) stop = { kind: 'gate-failed', group: g.n }
    break
  }
  log('Group ' + g.n + ' gate passed')
}

const complete = !stop && selected.length === GROUPS.length
const finalStatus = stop ? stop.kind : (selected.length === GROUPS.length ? 'completed' : 'completed-selected-groups')

const runData = {
  status: finalStatus,
  selectedGroups: selected,
  completedAllGroups: complete,
  stoppedAt: stop,
  tasks: taskLog,
  gates: gateLog
}

phase('Report')
log('Writing AUTONOMOUS_REPORT.md')
try {
  await agent(reportPrompt(runData), {
    id: 'report',
    label: 'morning report',
    agent: 'build',
    model: MODEL
  })
} catch (e) {
  log('Report agent failed: ' + String(e))
}

return {
  status: finalStatus,
  selectedGroups: selected,
  stoppedAt: stop,
  tasksDone: taskLog.filter(function (t) { return t.status === 'done' }).length,
  tasksTotal: taskLog.filter(function (t) { return t.task.indexOf('g') !== 0 || t.task.indexOf('-fix') === -1 }).length,
  gates: gateLog.map(function (x) { return { group: x.group, round: x.round, verdict: x.verdict } }),
  report: 'AUTONOMOUS_REPORT.md'
}
