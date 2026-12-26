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

## 1.3 — Folder tree and Constants.cs (race constants)
- **Query:** Wave Race 64 manual rules engine power meter MAX five misses disqualify laps;
  Wave Race 64 championship points 7/4/2/1
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf,
  https://en.wikipedia.org/wiki/Wave_Race_64, https://giantbomb.com/wiki/Games/Wave_Race_64
- **Findings:**
  1. Manual: engine power increases one level per correct buoy pass, maximum level five
     ("MAX POWER" display); a Miss resets power to zero and five Misses disqualify the racer.
  2. Manual: each race is three laps (option mode allows four or more); leaving the pink
     buoy perimeter starts a Course Out counter and failing to return within five counts
     retires the racer.
  3. Manual/Wikipedia/Giant Bomb: championship points 7 (1st), 4 (2nd), 2 (3rd), 1 (4th),
     0 (retire/DQ).
- **Applied:** confirms every constant in task 1.3 (LapCount 3, MaxPower 5, MissLimit 5,
  CourseOutCount 5, points 7/4/2/1/0); no spec change. Note: the manual says the player
  starts LAST in race 1, while race-rules/spec.md says pole position — spec wins, logged
  in assumptions-log.md (relevant to task 2.4, not to Constants).

## 1.4 — Boot/Menu/Race scene flow and platform boundary
- **Query:** Wave Race 64 title screen main menu flow start race options screens
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf,
  https://archive.org/download/Nintendo-Hi-Res-Manuals-2026/Nintendo%2064%20Games/Manual_Nintendo64_WaveRace64_EN_hocr.html,
  https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/12009
- **Findings:**
  1. Manual: after the demo, START shows the title screen; START again shows the
     Game Mode menu (Championship, Time Trials, Stunt Mode, 2P VS, OPTIONS) — the
     title screen and the mode menu are distinct screens, matching our Boot → Menu
     scene split (Boot scene = title, Menu scene = mode menu/setup).
  2. Manual (Time Trials pause): "Quit The Game — Quit this mode and return to the
     title screen"; WR64 returns to the title screen on quit, while
     game-shell-and-flow/spec.md says the Menu scene loads — spec wins.
  3. Manual: Watercraft Select is reached from the mode menu and B returns to the
     previous screen — consistent with our Menu hierarchy requirement (task 6.x),
     no change for 1.4.
- **Applied:** confirms the Boot/Menu/Race scene names and the Boot → Menu → Race
  order in GameFlow.cs; no spec change. The WR64 "return to title screen" quit
  behaviour differs from our spec (Menu scene) — spec is binding, noted here and
  in assumptions-log.md for task 6.1/6.4.

## 1.5 — Controller functions and menu buttons
- **Query:** Wave Race 64 controls manual A B button accelerate jump start pause
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf,
  https://strategywiki.org/wiki/Wave_Race_64/Controls,
  https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/3344
- **Findings:**
  1. Manual: A/Z = throttle, B = dampen waves, R = slide, Control Stick = handling,
     D-pad = menu cursor only, Start = pause — so in menus A confirms and B cancels,
     matching our Submit=A / Cancel=B gamepad binding.
  2. Manual/FAQ: D-pad is not used for racing (only menus), steering is the analog
     stick — matches binding Steer to left stick + D-pad (D-pad still usable, harmless).
  3. WR64 had no throttle-less cruise (A held to move); our spec makes acceleration
     automatic (watercraft-control/spec.md "Automatic acceleration"), so the WR64
     throttle button maps to our Trick action instead (no Throttle action in design §7).
- **Applied:** gamepad bindings A=buttonSouth (Trick+Submit), B=buttonEast (Cancel),
  Start=start (Pause), LB/RB=buttonLeft/buttonRight (Prev/NextTab); keyboard per
  design §7 (arrows/WASD, Space, Escape, Enter). No spec change.

## 2.1 — Buoy passage sides, power/miss and Course Out rules
- **Query:** Wave Race 64 buoy rules red buoy right yellow buoy left power meter miss
  disqualify; Wave Race 64 course out pink buoys leave course count disqualified
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (scan `design/references/manual/page-05.jpg`), https://en.wikipedia.org/wiki/Wave_Race_64,
  https://nexwavegames.eu/en/blogs/wave-race-64-n64-golven-boeien-sunset-bay
- **Findings:**
  1. Manual p.5 "Route Buoy": "Make sure to pass to the right of a red buoy, and left of
     a yellow buoy." A correct red pass therefore leaves the buoy on the craft's LEFT side
     (craft goes right of the buoy) and a correct yellow pass leaves it on the craft's
     RIGHT side — matching spec scenario "Correct red pass". Spec scenario "Wrong yellow
     pass" as written (buoy on right = Miss) describes the manual's CORRECT yellow side;
     inconsistency logged in assumptions-log.md.
  2. Manual p.5 "Engine Power"/"Miss": correct pass +1 level (max 5, MAX POWER), a Miss
     resets power to zero, five Misses disqualify — matches Constants and the spec.
  3. Manual p.5 "Course Out": leaving the pink perimeter starts the Course Out counter;
     failing to return within five counts retires the racer — matches Constants.CourseOutCount.
- **Applied:** `RaceState.RegisterBuoyPass` maps Red→correct on `BuoySide.Left` and
  Yellow→correct on `BuoySide.Right` (side = side of the craft the buoy was on);
  no spec change, scenario discrepancy logged in assumptions-log.md (task 2.1).

## 2.2 — Championship points, advancement tables and tie-break
- **Query:** Wave Race 64 championship mode points advancement tie break final race;
  "Wave Race 64" manual championship "points" first place seventh fourth second third tie
- **Sources:** https://nintendo64.pl/wp-content/uploads/Wave-Race-64-USA.pdf (US manual
  scan, "Point and Round Clear" table), https://en.wikipedia.org/wiki/Wave_Race_64,
  `design/reference-index.md` §1 (local extraction from the Nintendo e-Manual PDF and
  manual scans)
- **Findings:**
  1. US manual scan "Point and Round Clear": first place = 7 points, second = 4,
     third = 2, fourth = 1, retire = 0 — matches `Constants.PointsTable` (task 1.3)
     and the race-rules spec "Championship points".
  2. Local manual extraction: Normal = 6-course circuit, Hard = 7, Expert = 8; points
     needed to advance after rounds 1–8 (Normal/Hard/Expert): 1/2/2, 2/4/4, 4/6/8,
     8/10/12, 12/14/16, 16/21/23, –/28/30, –/–/37 → per-difficulty tables
     Normal (1,2,4,8,12,16), Hard (2,4,6,10,14,21,28), Expert (2,4,8,12,16,23,30,37),
     exactly the task 2.2 / spec tables; table length = circuit length per difficulty.
  3. Manual "Round Clear" concept: every round has a points threshold that must be
     met to clear it — matches the spec "the circuit SHALL advance only when the
     player's total points meet the round threshold" and the game-modes spec "end
     the circuit when advancement points are not met".
- **Applied:** `Scoring.cs` advancement tables exactly as the spec/task; points are
  forwarded from `Constants.PointsForPosition` (single source of truth); tie-break by
  final-race finish order (index 0 = crossed the Start/Finish gate first). No spec
  change; tie-break edge cases logged in assumptions-log.md (task 2.2).

## 2.3 — Trigger adapters: Start/Finish gate laps, Course Out count rate, buoy-side detection
- **Query:** Wave Race 64 start finish line lap counting grid "course out" counter how counts seconds
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (US manual; same text in `design/references/manual/`),
  https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/12009 (Pyro_Vesten FAQ,
  "Infinite Course Out Time" Gameshark code), http://obsoletegamer.com/wave-race-64/
  (course description)
- **Findings:**
  1. Manual: "Course Out — If you go outside the pink buoys that surround the course
     perimeter, the Course Out counter will begin. Unless you return to the course within
     five counts, you will be retired." The counter starts when leaving the perimeter and
     five counts retire — matches `Constants.CourseOutCount` and `RaceState.TickCourseOut`.
  2. GameFAQs FAQ Gameshark "Infinite Course Out Time" (801C2C23 00FF): the Course Out
     counter is TIME-based (it counts while time passes outside), not per-buoy or per-event.
  3. Manual (Time Trials): "When you pass the Start/Finish gate, the time difference
     between the current lap and your best time will be displayed" and "After you reach the
     Start/Finish gate, the top three times and best lap are displayed" — the Start/Finish
     gate is the lap boundary and the race ends by passing it; the grid (pole = previous
     race's first place) sits behind the gate, so the first crossing after the start begins
     lap 1 instead of completing one.
- **Applied:** `LapTracker` treats the first gate crossing as race start (raises
  `RaceStarted`, registers no lap) and every later crossing as `RaceState.RegisterLap`;
  `CourseOutTracker` forwards one Course Out count per second while outside (first count
  immediate on leaving) — the spec states no rate, so the 1 Hz choice is logged in
  design/assumptions-log.md; `BuoyPassage` computes the buoy's side from its lateral
  offset in the craft's local frame and forwards `RaceState.RegisterBuoyPass`. No spec
  change; adapter details logged in assumptions-log.md (task 2.3).

## 2.4 — Race start: start grid, countdown and finish/RETIRE
- **Query:** "Wave Race 64" race start countdown "3" "2" "1" GO jetski start line;
  "Wave Race 64" manual starting position pole position previous race finish order
- **Sources:** https://archive.org/download/N64Manuals/Wave%20Race%2064_hocr.html
  (manual text), https://games.davenportz.com/nintendo/n64/Wave-Race-64.php (strategy
  guide), https://youtu.be/FiI5GZHRIeg (playthrough audio: "3 2 1 go" at each race start)
- **Findings:**
  1. Manual ("Start Position"): "This will change depending on the finishing order of
     the previous race. The character that came in first place will start from the pole
     position. In the first race, the player always starts last." — grid follows the
     previous finish order confirms the spec, but the manual puts the player LAST in the
     first race while our spec says the player starts from pole; the spec wins
     (conflict logged in design/assumptions-log.md, task 2.4).
  2. Davenport guide + playthrough: the race begins with a start signal light and the
     commentator counting "3, 2, 1, GO"; pressing accelerate right at "GO" gives the
     fastest launch — the countdown is a short (~3 s) 3-2-1-GO before racing starts.
  3. Manual ("Rocket Start"): "press the A Button as the start signal light turns green.
     Time it correctly and the engine's power level will increase (Level Up) to Max
     Power." — the countdown's end (GO) is the hook for a launch bonus; that gameplay
     hook belongs to JetskiController (task 3.3), not to the RaceManager driver.
- **Applied:** `RaceManager` runs a 3-2-1 countdown (`CountdownSeconds` = 3 s default,
  assumption — the spec fixes no duration), raises `CountdownFinished` at GO, seeds the
  next grid from the previous finish order and ends the race with the player's
  Finished/RETIRE result. The manual's "player starts last" first-race rule is NOT
  applied (spec: player from pole); the rocket-start hook is deferred to task 3.3.
  No spec change.

## 3.1 — Low-poly water surface and wave look
- **Query:** "Wave Race 64" water waves low poly graphics jetski water surface look
- **Sources:** https://www.nintendolife.com/reviews/n64/wave-race-64 (2016 review),
  https://en.wikipedia.org/wiki/Wave_Race_64, https://www.cubed3.com/games/reviews/nintendo-64/wave-race-64-second-opinion
- **Findings:**
  1. Nintendo Life: the water "ripples and bobs away", waves "rise up and come crashing
     down"; the N64's limits pushed the developers toward exaggerated "cartoon water" —
     stylized, readable motion over photorealism.
  2. Wikipedia: WR64 used the N64's alpha-blending hardware so the water was
     simultaneously transparent and reflective; contemporaneous reviews describe it as
     clean/clear with foam and reflections.
  3. Cubed3: the "fake", low-poly, vibrantly coloured palette is deliberate art direction
     ("art style over graphics"); each course has its own water mood (turquoise swells,
     mirror-still lake, murky surge, icy blue).
- **Applied:** Confirms the chosen approach for task 3.1 — a stylized, faceted,
  animated low-poly surface with foam/shore shading (LowPoly Water base + `WaterShaded.shader`)
  rather than a realistic or Gerstner shader; per-course water tints stay task 4.3/4.1
  (environment identity spec). Wave parameters remain bound to design.md Decision 4
  (waveHeight 0.5, waveFrequency 0.5, waveLength 15; Calm/Normal/Wild scaling). No spec conflict.

## 3.2 — CPU water height sampling (physics matches the visible surface)
- **Query:** "Wave Race 64" jetski waves water physics bobbing riding waves gameplay
- **Sources:** https://www.nintendolife.com/reviews/n64/wave-race-64 (2016 review),
  https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), https://inthirdperson.com/2019/07/03/a-look-back-at-wave-race-64 (2019 retrospective)
- **Findings:**
  1. Nintendo Life: the waves visibly affect the jet ski — "gentle wobble" in choppier
    waters, sometimes throwing the rider off; the water height is a gameplay driver, not
    decoration, so the CPU height the craft rides on must match the rendered surface.
  2. Official manual: the B Button "dampens the waves" (softens bouncing over waves) and
    watercraft performance has a Normal setting — wave strength is a course/condition
    parameter the craft reacts to (Calm/Normal/Wild, task 4.3).
  3. In Third Person: the three wave variations "completely change your approach" per
    course; riders skim low points and jump off waves — vertical position from the wave
    surface must be sampled per frame at the craft position (JetskiController, task 3.3).
- **Applied:** Confirms `WaterHeight.Sample(x, z, time)` as the per-frame CPU query the
  JetskiController (3.3) will use for pitch/roll/bobbing, and that the ≤0.05 m CPU-vs-mesh
  agreement gate (specs/courses-and-water "Low-poly water surface") is what makes the
  craft ride the visible waves. Formula stays design.md Decision 4; no spec conflict.

## 3.3 — Jetski handling: yaw, speed and wave coupling feel
- **Query:** "Wave Race 64" jetski controls handling turning drift speed review manual
- **Sources:** https://www.nintendolife.com/reviews/n64/wave-race-64 (2016/2022 review),
  https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/12009 (FAQ)
- **Findings:**
  1. Manual: steering scales with stick deflection — "the farther off center you tilt the
     Control Stick, the sharper the turn" — and engine power level (0–5, MAX POWER) raises
     the craft's speed; the B button dampens wave bouncing.
  2. Nintendo Life: the water is a gameplay driver — "gentle wobble" in chop, waves can
     throw the rider; "a misjudged aerial movement ... can lead to some spectacular-looking
     crashes", i.e. waves launch the craft into the air and landings matter.
  3. GameFAQs FAQ: in WR64 the A/Z trigger is held for throttle and steering authority
     follows it; our spec replaces that with automatic acceleration (no throttle button),
     already decided in the 1.5 assumptions-log entry — the spec wins, research only
     informs the feel (yaw proportional to steering, power-scaled top speed).
- **Applied:** JetskiController (3.3) gets proportional yaw (stick deflection → yaw rate,
  capped at the spec's 90°/s), power-level-scaled top speed 18→26 m/s, per-frame water
  height sampling for pitch/roll/bobbing, and an airborne/landing transition when a wave
  crest rises ≥1.5 m above the craft (spec scenario "Ride a big wave"). No spec conflict.

## 3.4 — Rider statistics and watercraft tuning (NORMAL/CUSTOM)
- **Query:** "Wave Race 64" watercraft stats handling engine grip tuning N64 manual
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/12009
  (Pyro_Vesten FAQ), https://giantbomb.com/wiki/Characters/Ayumi_Stewart (rider wiki page)
- **Findings:**
  1. Manual "JET SKI WATERCRAFT PERFORMANCE": 4 riders each rated 1–5 stars on exactly
     Handling, Acceleration, Grip, Collision Stability and Maximum Speed — the same five
     axes and range our spec requires (task 3.4). The four WR64 rider names are NOT reused
     (menu-visual-design spec "Original derivation": original names only).
  2. Manual "Watercraft Setting": Normal = standard settings, Custom = player adjustments;
     Engine Dash = "Accelerate quickly – enables quick starts", Top End = "Accelerate slowly
     – enables a higher maximum speed"; Grip Tight = "Overall speed will decrease, but you
     are less likely to slip", Loose = "Overall speed will be increased, but you are more
     likely to slip when turning"; Handling Light = "Turn easily by pushing the Control
     Stick a small amount", Heavy = "Turning will require you to press the Control Stick
     far off center".
  3. GameFAQs FAQ / Giant Bomb: the three tuning gauges have 12 positions with the middle =
     Normal; Engine trades acceleration against maximum speed, Grip trades slip against
     speed, and riders are balanced archetypes (e.g. the acceleration/handling specialist
     has the lowest collision stability and top speed). The FAQ adds that Light handling
     slightly lowers top speed — third-party detail; our model keeps Handling on yaw only,
     per the official manual.
- **Applied:** RiderDefinition carries the five 1–5 rating axes for 4 original riders;
  TuningPreset models the three axes in the manual's directions (Dash → faster accel /
  lower top, Top End → slower accel / higher top, Loose → more drift / slightly higher
  speed, Tight → less drift / slightly lower speed, Light handling → sharper yaw), and the
  NORMAL preset = every axis at the neutral middle. Top speed stays capped at the spec's
  26 m/s at MAX power (race-rules spec), so Top End/Loose speed gains apply below the cap.
  No spec conflict.

## 4.1 — Course layouts, buoy sequences and circuit composition
- **Queries:** "Wave Race 64 course maps buoy rules red yellow pass right left championship
  courses"; "Wave Race 64 Sunny Beach course layout waypoints start finish gate direction"
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), https://games.davenportz.com/nintendo/n64/Wave-Race-64.php (course guide),
  https://en.wikipedia.org/wiki/Wave_Race_64
- **Findings:**
  1. Manual "Route Buoy": "Red and yellow buoys mark the race course. Make sure to pass to the
     right of a red buoy, and left of a yellow buoy." — matches race-rules spec and the
     RaceState.IsCorrectSide semantics already implemented (red = buoy on craft's left).
  2. Manual Course Select: nine courses selectable including Dolphin Park, and "Dolphin Park is
     not available in this mode" (Championship) — confirms dolphin-park is an open warm-up/practice
     area outside the championship circuits, not a lap course with a buoy sequence.
  3. Davenport Games course guide: Sunny Beach is "a simple oval circuit with minimal obstacles"
     and "in the harder modes, you will find spikes on the second straight" (Hard = same shape,
     more obstacles); Port Blue Expert "blocks off the original tunnel, requiring the alternate
     tunnel" (difficulty can change the line); Twilight City is built around ramps/walls. This
     backs the Normal/Hard variant approach (same course shape, extra obstacles, stricter line)
     and the ramp/wave-zone concept in design/course-layouts.md.
- **Applied:** CourseAuthoring generates the 8 lap courses + open dolphin-park with alternating
  red/yellow buoy sequences per design/course-layouts.md; research adds no new constraints —
  specs and layout docs were already definitive.

## 4.2 — Buoy passage lanes and the Course Out boundary
- **Queries:** "Wave Race 64 route buoy pass right red yellow buoy rules course out boundary
  perimeter"; "Wave Race 64 course out boundary \"course out\" penalty leave course perimeter buoy
  obstacles rocks"
- **Sources:** https://nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), https://en.wikipedia.org/wiki/Wave_Race_64,
  https://games.davenportz.com/nintendo/n64/Wave-Race-64.php (course guide)
- **Findings:**
  1. Manual "Course Out": "If you go outside the pink buoys that surround the course perimeter, the
     Course Out counter will begin. Unless you return to the course within five counts, you will be
     retired." — the boundary polygon is the pink-buoy perimeter and it must actually enclose the
     course water, which backs a closed-boundary (simple, area-enclosing polygon) validator check.
  2. Manual "Route Buoy" + Wikipedia: red buoys must be passed on the right, yellow on the left;
     the buoys mark the race course, i.e. the passage lanes the rider weaves through. An obstacle
     placed inside a lane would block the marked passage — backs the spec rule "obstacles MUST NOT
     overlap the buoy passage lanes".
  3. Davenport course guide: Hard/Expert modes add obstacles on the same course shape and open
     shortcut lines after buoy pairs — difficulty changes the line/obstacle count, not the lane
     semantics (relevant to task 4.6, not a new 4.2 constraint).
- **Applied:** CourseValidator gains (a) a buoy passage-lane check — each buoy marks a lane corridor
  along the centre-line at its position, obstacles must not overlap it — and (b) a closed-boundary
  check — the boundary polygon must be a simple closed loop enclosing a real water region. The 6 m
  obstacle safety radius from 4.1 stays the binding point-radius rule (4.1 addendum). No spec
  conflict; lane geometry constants are logged in design/assumptions-log.md.

## 4.3 — Wave conditions and per-course environment identity
- **Queries:** "Wave Race 64 courses list environment weather Frostpoint Cove Coral Bay different sky
  lighting per course"; "Wave Race 64 water waves wave size modes difficulty time trial records"
- **Sources:** https://en.wikipedia.org/wiki/Wave_Race_64 (course/weather overview),
  https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual, record display rules)
- **Findings:**
  1. Wikipedia: Wave Race 64 has players "race on personal watercraft in different weather conditions
     and on a variety of courses" — each course carries its own weather/look identity. Backs the
     "Environment identity" spec requirement: every course gets its own sky, fog, light color, water
     tint and prop set, authored per course, not one global palette.
  2. Manual (Time Trials records): "When a record is made with the Normal setting, an 'N' will be
     displayed next to the picture of the JET SKI watercraft. With custom settings, a 'C' will
     appear." — WR64 tags records by the setting they were run under. Backs the spec rule that only
     times under the default wave condition (Normal) are recorded as ranked records; Calm/Wild times
     must be flagged non-ranked.
- **Applied:** `Scripts/Courses/WaveConditions.cs` with Calm/Normal/Wild amplitude+frequency values
  (0.25/0.35, 0.5/0.5, 0.9/0.75 — absolute metres/Hz, Normal = design.md default), an
  `IsRanked` rule that is true only for the default (Normal), and `CourseEnvironment.PropSet` so each
  of the 9 courses owns a prop set; CourseValidator enforces prop-set assignment and environment
  uniqueness across assets. No spec conflict.

## 4.4 — AI opponents: roster size, difficulty scaling and buoy-side behavior
- **Queries:** "Wave Race 64 AI difficulty computer racers speed behavior manual";
  "Wave Race 64" difficulty levels computer opponents faster aggressive expert
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/12009 (Pyro_Vesten FAQ),
  https://wiki-origin.giantbomb.com/wiki/Games/Wave_Race_64 (Giant Bomb wiki)
- **Findings:**
  1. Manual (Championship): "You will race your JET SKI watercraft against three computer
     controlled opponents in a series of races" — exactly 3 AI opponents per race, matching
     specs/ai-opponents "Four racers per race" (player + 3 AI).
  2. Manual (Difficulty Level): "As the difficulty level increases, your opponent's speed will
     increase as will the number of obstacles on the course" — opponent target speed scales with
     Normal < Hard < Expert (obstacle density is task 4.6's DifficultyVariant, not 4.4).
  3. GameFAQs FAQ + Giant Bomb wiki (Expert): "The opponents are fast and make few mistakes" —
     Expert = highest target speed AND the fewest steering mistakes, matching the spec scenario.
     Manual (Route Buoy) re-confirms: pass right of red, left of yellow.
- **Applied:** `Scripts/AI/AiRacer.cs` with per-difficulty base target speeds (Normal 20, Hard 23,
  Expert 26 m/s — values are an assumption, design/assumptions-log.md 4.4), a per-difficulty
  steering-mistake rate (Expert lowest), correct-side buoy aiming in `Scripts/AI/
  WaypointFollower.cs` (red → pass point right of the buoy, yellow → left), and the spec's fair
  rubberband (≤ +2 m/s beyond a 100 m player gap, never above 26 m/s, no teleporting).

## 4.5 — Course orientation variants (reverse vs. mirror, buoy pass-side rule)
- **Queries:** "Wave Race 64 course map buoy arrows direction race backwards reverse mode"
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), https://en.wikipedia.org/wiki/Wave_Race_64 (difficulty/mode overview),
  https://gamefaqs.gamespot.com/n64/199278-wave-race-64/reviews/174533 (contemporary review)
- **Findings:**
  1. Manual (Route Buoy): "pass to the right of a red buoy, and left of a yellow buoy" — the
     pass-side rule is bound to the buoy COLOR, not to a fixed map side. When the loop is run
     backwards the craft meets every buoy from the opposite side (the inside of the loop swaps
     sides relative to travel direction), so keeping "red = pass right" physically meaningful
     requires swapping the Red/Yellow kinds when reversing. This is exactly the spec rationale
     ("swap red/yellow buoy kinds so the pass-side rule still holds").
  2. Wikipedia + review: "Reverse" is a distinct mode — "they're not simply mirrored versions of
     the original ones, you actually play the courses in reverse" — and it runs the 8 Expert
     courses. Mirroring (X flip) and reversing (opposite direction) are therefore different
     transformations; MirroredReversed applies both, matching the user's 4-variant request and
     design.md Decision 11.
  3. Review/manual (difficulty gating): Reverse is unlocked by clearing Expert and uses the same
     8-course circuit — backs the spec "Expert / Reverse SHALL run its 8 courses in the Reversed
     orientation" (wiring stays a task 6.x concern; 4.5 only provides the transformation).
- **Applied:** `CourseVariant` (Standard/Mirrored/Reversed/MirroredReversed) and
  `CourseDefinition.ApplyOrientation()`: mirror negates X on waypoints/buoys/boundary/land/
  obstacles/wave zones/wave origin/wind/gate (kinds unchanged per spec "Mirrored layout");
  reverse keeps the start gate anchored, reverses waypoint+buoy order, recomputes the gate
  direction along the new first leg (flipped circulation) and swaps Red/Yellow kinds;
  MirroredReversed mirrors first, then reverses. `CourseLibrary.Get(id, variant)` caches the
  transformed copies. No spec conflict.

## 4.6 — Difficulty variants (Normal vs Hard: obstacles, buoy line, AI speed)
- **Queries:** "Wave Race 64 Hard difficulty course obstacles opponents speed increase manual"
- **Sources:** https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  (official manual), a Japanese Hard-course walkthrough site (course-specific obstacle/route notes).
- **Findings:**
  1. Manual (difficulty section): "As the difficulty level increases, your opponent's speed
     will increase as will the number of obstacles on the course" — difficulty raises BOTH the
     AI target speed and the obstacle count, matching the spec's "more obstacles" + "faster AI
     target speed" deltas.
  2. Manual circuit table: Normal 6 courses / Hard 7 / Expert 8 — the Hard tier is a distinct
     step up (one extra course AND harder layouts), consistent with course-layouts.md
     "Every course gets Normal and Hard variants; Expert uses the Hard layouts".
  3. Hard walkthroughs show course-specific extra obstacle clusters (e.g. star/rock clusters)
     and tighter routes rather than completely new maps — supports deriving the Hard line from
     the Normal line ("stricter buoy order and line in the same visual grammar",
     course-layouts.md Decision 1) instead of authoring separate maps.
- **Applied:** `DifficultyVariant` (Normal/Hard) on `CourseDefinition`: Hard carries its own
  waypoints (a slightly stricter derived line), buoy sequence (re-sampled on the Hard line),
  obstacles (Normal set + extra cluster) and a higher AI speed modifier (1.1 vs 1.0);
  `ApplyDifficulty` returns a deep copy with the gate anchored at Waypoints[0]. Both variants
  must pass `CourseValidator`. No spec conflict; the 64-check validator extension stays 4.7.

## 4.7 — Validator coverage: orientations × difficulties
- **Query:** Wave Race 64 course layout reverse direction expert difficulty buoy order
- **Sources:** https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/3344 (Jdude84 FAQ),
  https://www.speedrun.com/wr64/guides/wvvos (Famimaga 64 course-map guide),
  https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf (official manual)
- **Findings:**
  1. WR64 Reverse mode runs the *same* courses in the opposite direction with Expert AI
     ("Unlike Mario Kart 64 where the tracks are only 'mirrored', in Wave Race 64 you can
     actually run the courses in their opposite direction") — reversed is a genuinely
     playable orientation, so every orientation of a course deserves full validation.
  2. Hard/Expert reuse the same course maps with stricter buoy placement and extra
     obstacles (Famimaga map list: same courses per tier; walkthroughs describe added
     clusters/tighter buoys) — supports validating Hard variants derived from the same
     asset instead of separate maps.
  3. Manual: red-right/yellow-left passage and the 6/7/8-course circuit structure hold
     across difficulties — the buoy-alternation and gate rules must therefore hold for
     all 64 orientation×difficulty variants, not just the base assets.
- **Applied:** `CourseValidator.Run` now validates 4 orientations × 2 difficulties ×
  8 courses = 64 variant checks plus the open Dolphin Park area in all 4 orientations
  (spec "Validator covers both"); each variant passes the full body-rule set.
  No spec conflict.

## 5.1 — Jetski hull and rider body color blocking from references
- **Query:** Wave Race 64 jetski rider colors four riders green helmet Kawasaki jetski design
- **Sources:** https://giantbomb.com/wiki/Games/Wave_Race_64 ,
  http://obsoletegamer.com/wave-race-64 ,
  https://retrogamespace.com/games/wave-race-64
- **Findings:**
  1. WR64 ships exactly four rider/watercraft pairs, each rider tied to his/her own
     machine ("four riders/watercraft to choose from, each with their own unique stats");
     per-rider color blocking is the readable identity ("Ryota Hayami wearing blue and
     green", "Ayumi Stewart pink and white") — supports our 1:1 hull↔rider pairing
     (RiderDefinition ids 1–4 ↔ hull schemes) and distinct suit colors per rider.
  2. The watercraft differ per rider in handling/acceleration/grip/collision stability/
     max speed (Obsolete Gamer) — the machine's look is part of the rider identity, so a
     distinct two-tone hull scheme per rider matches the reference grammar.
  3. N64-era polygonal look: low-poly faceted hulls and riders with saturated flat color
     regions (RetroGameSpace screenshot description) — confirms the faceted flat-shaded
     build strategy of design.md Decision §5.
- **Applied:** MeshGenerator builds 4 hulls (white/red, blue/purple, dark/checkered,
  red/yellow) and 4 rider bodies with distinct helmets/suits/poses; rider↔hull pairing
  follows RiderDefinition.DefaultRoster (Kai white/red, Mira blue/purple, Rex
  dark/checkered, Sunny red/yellow). Reference color blocking read from
  design/references/stunts.jpg (soundtrack sticker sheet, 8 rider stickers) and
  design/references/n64_waverace_label.jpg. No logos/decals copied. No spec conflict.

## 5.2 — Buoy, gate, island and obstacle visuals from references
- **Query:** Wave Race 64 buoy design red yellow buoy pass right left arrow
- **Sources:** https://www.oldschoolgamermagazine.com/nintendo-64-chronicles-2-mortal-kombat-trilogy-wave-race-64 ,
  https://archive.org/download/Nintendo64Manuals_201812/Wave%20Race%2064%20%28USA%29%20%28Rev%20A%29_text.pdf ,
  https://gamefaqs.gamespot.com/n64/199278-wave-race-64/faqs/35473
- **Findings:**
  1. The route buoys carry their pass-side letter visibly on the buoy itself
     ("a yellow buoy … it has left written on it … L"); red = pass right,
     yellow = pass left (Old School Gamer Magazine, USA manual text).
  2. Pink buoys line the course perimeter; leaving them starts the Course Out
     counter (manual: "outside the pink buoys that surround the course
     perimeter"), so perimeter buoys are a distinct small-pink-sphere look.
  3. Course obstacles in WR64 are rocks, mines, crates and ice-style blocks,
     and obstacle/crate counts increase with difficulty (GameFAQs Drake Lake
     FAQ: "mine", "crates … increase with higher difficulty") — matches our
     `ObstacleKind` enum (Rock, Mine, IceBlock, Crate).
- **Applied:** MeshGenerator gains `Buoy_RedR` (red head, black "R", striped
  tail, right arrow), `Buoy_YellowL` (yellow head, black "L", striped tail,
  left arrow), `Buoy_PinkPerimeter` (small pink sphere), `Gate_StartFinish`
  (checkered pillars + banner + direction arrow), `Island_Mound`, `Ramp_Jump`
  and one mesh per `ObstacleKind` (`Obstacle_Rock/Mine/IceBlock/Crate`).
  Semantics follow `design/references/boje links.png` / `boje_rechts.png`
  (yellow L + left arrow, red R + right arrow, pink perimeter spheres).
  No spec conflict.

## Task 5.3 — selective library import (rocks, fish, beach props, sky textures)

- **Date:** 2026-12-26
- **Queries:**
  1. "Wave Race 64 course environment rocks islands beach scenery decoration"
  2. "Wave Race 64 rocks obstacles course scenery palm trees cliffs"
- **Sources:**
  - https://www.facebook.com/100095238551414/ (Wave Race 64 VR playthrough description)
  - https://thevirtuaplanet.com/2022/07/31/ranking-every-beach-in-wave-race/
- **Findings:**
  1. WR64 courses sit in an open-ocean setting with distant tropical islands,
     palm trees and boats in the background under a partly cloudy sky — the
     shoreline decoration is what sells the beach vibe.
  2. The beach-style courses read as "tropical island vibe" (coral reef,
     turtles only in the sequel), so palms/parasols/rocks/fish are on-style
     environment dressing rather than gameplay obstacles.
- **Applied:** Imported individual low-poly assets only — Low Poly Rock Pack
  DAEs + colorsheet materials, Fish PolyPack FBXs + atlas material,
  Simple Beach Models FBXs + flat materials, Farland Skies sky/sun/moon/star
  PNG textures. No .cs files, no whole packs, no controllers/scripts (the
  Farland Skies scripts have known compile errors). No spec conflict.

## Task 5.4 — art bible: palette, jetski/rider shapes, reference mapping

- **Date:** 2026-12-26
- **Queries:**
  1. "Wave Race 64 jetski color schemes rider designs four racers art style"
  2. "Wave Race 64 N64 graphics low poly flat shaded saturated colors visual style analysis"
- **Sources:**
  - https://games.davenportz.com/nintendo/n64/Wave-Race-64.php
  - https://en.wikipedia.org/wiki/Wave_Race_64
  - https://gamefaqs.gamespot.com/n64/199278-wave-race-64/reviews/130385
- **Findings:**
  1. WR64's four riders each have a default and a "special" outfit, and each
     jetski carries a matching two-tone scheme (e.g. green/blue rider on a
     mostly-blue ski with red trim; pink rider on a pink/yellow ski) — this
     confirms our design of 4 distinct rider color blocks paired with 4
     two-tone hulls, and that per-rider suit+craft color pairing is the
     franchise-consistent way to tell riders apart.
  2. WR64 was praised for "clean waters" and textured polygons (Wikipedia
     reception; GameFAQs "one of the better looking N64 games"); N64-era style
     readers summarize it as saturated colors + low polycount + flat shading —
     matching our spec's "faceted flat-shaded geometry, readable saturated
     colors, no photoreal textures".
  3. WR64 mood references describe turquoise water, big exaggerated splash
     trails and a dreamy sunset sky — consistent with `stunts.jpg`'s sunset
     mood used for the rider pose references.
- **Applied:** The art bible documents the palette actually baked into
  MeshGenerator.cs (sampled from the reference stickers/label, original RGBs),
  the hull/rider/prop shape derivations and the per-asset reference-image
  mapping. Finding 1 confirms the hull↔rider pairing already implemented in
  5.1; no spec conflict. "Special outfit" alternate colorways are not in the
  specs, so they are noted as a future option only.

## Task 6.1 — SceneBuilder + Menu flow (Title → Menu → Mode Setup → Race, pause)

- **Date:** 2026-12-26
- **Queries:**
  1. "Wave Race 64 menu structure championship time trials stunt mode options screens"
  2. "Wave Race 64 pause menu \"start from beginning\" retire quit game"
- **Sources:**
  - https://games.davenportz.com/nintendo/n64/Wave-Race-64.php
  - https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf
  - https://archive.org/stream/Nintendo64GameManuals/WaveRace64a_djvu.txt (pause-menu entry text)
- **Findings:**
  1. WR64 offers three single-player modes plus multiplayer (Championship, Time
     Trials, Stunt Mode; a two-player mode exists) — matches our 5-entry main
     menu (Championship, Time Trials, Stunt Mode, 2P VS, Options).
  2. The WR64 pause menu is exactly four entries: Continue (restart/resume
     current race), Retire (quit the race, zero points), Start From Beginning
     (restart the circuit, same watercraft, same difficulty), Quit The Game
     (quit the mode and return). This confirms our spec's pause-menu wording
     and that Retire scores zero.
  3. WR64 flow is title → main menu → mode select → race, with the race
     returning to the menu (not a loop back into the race) — matches the
     game-shell-and-flow spec's MenuController state machine.
- **Applied:** Confirms the Task 6.1 flow and pause entries already fixed in
  specs/game-shell-and-flow/spec.md; no spec conflict. Mode list stays as the
  5 spec entries; "2P VS" is our original naming for the multiplayer entry.

## Task 6.2 — Race HUD elements and formatting

- **Date:** 2026-12-26
- **Queries:**
  1. "Wave Race 64 HUD elements best lap time red power meter MAX POWER misses X marks rank speed display"
- **Sources:**
  - https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf ("Screen Display" section)
  - https://refuge.tokyo/nintendo64/00003_01.html (Japanese championship walkthrough, race-screen layout)
  - https://shinkretrogamer.substack.com/p/wave-race-64-and-wave-race-blue-storm (speed display units)
- **Findings:**
  1. The WR64 manual's "Screen Display" list matches our task exactly: Elapsed
     Time, Lap Time ("The best lap time will be displayed in red"), Rank, Lap
     Number, Speed, Order, Number Of Misses ("an X mark will be made on the
     markers"), Opponent Indicator ("the position of the opponent closest behind
     you"), Power Meter ("When you reach level five, MAX POWER will be
     displayed") and Finishing Position For Advancement.
  2. The Japanese walkthrough confirms the layout and rules we implement: power
     meter bottom-right with MAX POWER at level 5, misses bottom-left as X marks
     on buoy icons, a red arrow pointing back to the route when off course,
     order at the right edge with the player's panel in red, total/lap time
     top-left with the best lap in red, and the gate time difference with the
     rival ahead shown on gate crossing but NOT when passing in 1st place.
  3. Speed display units differ per release: MPH (NA) vs KPH (JP/EU); the OpenSpec
     specs fix no unit for the HUD speed readout.
- **Applied:** All HUD elements of the task are implemented in `RaceHUD.cs`; the
  speed-unit gap is resolved as an assumption (integer km/h, design/assumptions-
  log.md task 6.2); the gate time difference follows the spec scenario (+1.3 s
  when 1.3 s behind the rival ahead, hidden when leading). No spec conflict.

## 6.3 — Audio: BGM structure, sound options and engine/splash SFX
- **Date:** 2026-12-26
- **Queries:**
  1. "Wave Race 64 soundtrack music engine sound jetski per-course BGM how many tracks"
  2. "Wave Race 64 engine sound pitch speed water splash sound effects review audio"
- **Sources:**
  - https://www.nintendo.com/eu/media/downloads/games_8/emanuals/nintendo_8/Manual_Nintendo64_WaveRace64_EN.pdf ("Sound" section)
  - https://retrogameman.com/2018-01-27/n64-review-wave-race-64/ (track unlock count)
  - https://gamefaqs.gamespot.com/n64/199278-wave-race-64/reviews/130385 and https://ign.com/articles/1996-11-16/wave-race-64 (engine/SFX character)
- **Findings:**
  1. The WR64 manual's Sound section confirms the exact option set we spec'd:
     Stereo/Mono/Headphones output plus a BGM on/off toggle during the game —
     matches specs/hud-and-feedback "Sound options" one-to-one.
  2. WR64 music is per-course BGM plus a title theme and results/victory cues
     (the OST lists a Title Theme, Main Theme and per-course tracks such as
     "Southern Island"; one review counts 6 starting race tracks growing to 8
     unlocked) — our 6 recovered race MP3s + title/option/victory tracks cover
     the same structure, with track reuse across courses (reference-index §6).
  3. Reviews consistently describe the jetski engine as a revving/roaring loop
     that follows speed ("revving engines as they speed across the water",
     "the roar of your jet-ski engine as you power around curves") and call out
     water-impact, crash and wave sounds as the key SFX besides the engine —
     confirming the spec's engine loop tied to speed plus splash/buoy/trick/
     crash/UI one-shots.
- **Applied:** AudioManager keeps an engine loop whose pitch/volume follow
  speed (Constants.CruiseSpeed→MaxSpeed band), one-shot SFX for splash/buoy/
  trick/crash/UI, BGM crossfade between title/menu, race-zone, options and
  victory tracks, and a Stereo/Mono/Headphones + BGM-toggle option surface for
  task 6.4's Options screen. No spec conflict.
