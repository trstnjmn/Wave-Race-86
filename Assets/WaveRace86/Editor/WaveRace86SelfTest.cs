using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using WaveRace86; // water types (WaveSettings, WaveRace86LowPolyWater, WaterHeight — task 3.2)

/// <summary>
/// Headless self-test entry point (specs/build-and-release/spec.md:
/// "Headless self-test"). Runs in Unity batch mode without Play Mode:
///
///   unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run
///
/// The run logs the failure count and exits 0 only when every check passes;
/// a non-zero failure count throws so the command exits non-zero.
/// Later tasks extend Run() with race-rule, course, scoring and persistence cases.
/// </summary>
public static class WaveRace86SelfTest
{
    private static int s_failures;

    public static void Run()
    {
        s_failures = 0;

        // Task 1.3: constants match the race-rules spec and design.md.
        Check("VersionString is non-empty", !string.IsNullOrEmpty(Constants.VersionString));
        Check("VersionCode is positive", Constants.VersionCode > 0);
        Check("LapCount == 3", Constants.LapCount == 3);
        Check("MaxPower == 5", Constants.MaxPower == 5);
        Check("MissLimit == 5", Constants.MissLimit == 5);
        Check("CourseOutCount == 5", Constants.CourseOutCount == 5);
        Check("CruiseSpeed == 18 m/s", Mathf.Approximately(Constants.CruiseSpeed, 18f));
        Check("MaxSpeed == 26 m/s", Mathf.Approximately(Constants.MaxSpeed, 26f));
        CheckPointsTable();

        // Task 1.4: scene-flow names and the platform boundary.
        CheckGameFlow();
        CheckPlatformServices();

        // Task 1.5: the input action asset loads and the abstraction is wired.
        CheckInputAsset();

        // Task 2.1: pure race rules (buoy passes, power, misses, laps, Course Out).
        CheckRaceState();

        // Task 2.2: championship scoring (points, advancement tables, tie-break).
        CheckScoring();

        // Task 2.3: trigger adapters forward synthetic events to RaceState.
        CheckRaceAdapters();

        // Task 2.4: RaceManager driver — grid from previous finish order, countdown,
        // finish/RETIRE result.
        CheckRaceManager();

        // Task 3.2: CPU water height equals the rendered mesh vertex height
        // (defaults, Calm/Normal/Wild presets, non-zero wave origin).
        CheckWaterHeight();

        // Task 3.3: jetski controller — automatic acceleration to 18 m/s within
        // 2 s, 90°/s yaw cap scaled by the rider ratings, power-based top speed
        // up to 26 m/s, wave pitch/roll coupling and airborne/landing transitions.
        CheckJetskiController();

        // Task 3.4: rider statistics (4 riders, five 1–5 ratings affecting
        // control) and watercraft tuning (three axes, NORMAL/CUSTOM, CUSTOM
        // persists through the SaveServiceStub seam).
        CheckRidersAndTuning();

        // Task 4.2: course validation gate — the nine generated assets pass the
        // buoy passage-lane and closed-boundary rules, and broken variants
        // (obstacle in a lane, obstacle inside the safety radius, self-
        // intersecting boundary, zero-length boundary edge) are rejected.
        CheckCourseValidator();

        // Task 4.3: wave conditions (Calm/Normal/Wild amplitude+frequency,
        // ranked-record rule) and per-course environment identity (prop set
        // assigned, identities unique across the 9 assets).
        CheckWaveConditions();

        // Task 4.4: AI opponents — 3-bot roster, correct-side buoy aiming
        // (red right / yellow left), Normal < Hard < Expert target speeds with
        // the fewest Expert mistakes, ≤ +2 m/s rubberband beyond a 100 m gap
        // never above 26 m/s, stability-scaled collisions and no teleporting.
        CheckAiRacers();

        // Task 4.5: course orientation variants — Standard/Mirrored/Reversed/
        // MirroredReversed transforms (X flip on all geometry, gate-anchored
        // reversal with Red/Yellow swap and gate re-point), CourseLibrary
        // variant caching, and every transformed copy still passes
        // CourseValidator (4 orientations × 9 assets).
        CheckOrientationVariants();

        // Task 4.6: difficulty variants — every championship course carries a
        // Hard variant with its own waypoints, buoy sequence, obstacle set and
        // AI speed modifier (extra obstacles, different line/sequence, higher
        // speed); both variants pass CourseValidator; CourseLibrary.Get(id,
        // difficulty) caches the Hard copies; the open area carries none.
        CheckDifficultyVariants();

        // Task 6.2: HUD formatting and guidance geometry — lap-time format
        // (mm:ss.ff, best lap in red), integer km/h speed, X-mark misses,
        // "+1.3 s" gate gap hidden when leading, 5-segment power meter with
        // MAX POWER at level 5, 8 m Course Out guide-arrow band, nearest valid
        // course point, live order and the closest-opponent-behind indicator.
        CheckRaceHud();

        // Task 6.3: audio fallback — the 8 recovered MP3s exist on disk, the
        // procedural generators (BGM loop, engine loop, splash/buoy/trick/
        // crash/UI one-shots) are deterministic and in range, the equal-power
        // crossfade never dips to silence, engine pitch/volume follow speed,
        // every course resolves to a race track, BGM-off mutes music but not
        // engine/UI, and music-zone selection picks the nearest zone.
        CheckAudioFallback();

        if (s_failures > 0)
        {
            throw new Exception(
                $"WaveRace86SelfTest: {s_failures} failure(s) — see errors above.");
        }

        Debug.Log($"WaveRace86SelfTest: {s_failures} failures (version {Constants.VersionString}+{Constants.VersionCode})");
    }

    private static void CheckPointsTable()
    {
        int[] expected = { 7, 4, 2, 1, 0 }; // 1st, 2nd, 3rd, 4th, retire/DQ
        if (Constants.PointsTable.Length != expected.Length)
        {
            Fail($"PointsTable length == {expected.Length} (was {Constants.PointsTable.Length})");
            return;
        }
        for (int i = 0; i < expected.Length; i++)
        {
            Check($"PointsTable[{i}] == {expected[i]}", Constants.PointsTable[i] == expected[i]);
        }
        Check("PointsForPosition(1) == 7", Constants.PointsForPosition(1) == 7);
        Check("PointsForPosition(4) == 1", Constants.PointsForPosition(4) == 1);
        Check("PointsForPosition(5) == 0 (retire)", Constants.PointsForPosition(5) == 0);
        Check("PointsForPosition(0) == 0 (invalid)", Constants.PointsForPosition(0) == 0);
    }

    private static void CheckGameFlow()
    {
        // Scene names are binding from specs/game-shell-and-flow/spec.md and
        // design.md Decision 2 (Scenes/Boot.unity, Menu.unity, Race.unity).
        Check("GameFlow.BootSceneName == \"Boot\"", GameFlow.BootSceneName == "Boot");
        Check("GameFlow.MenuSceneName == \"Menu\"", GameFlow.MenuSceneName == "Menu");
        Check("GameFlow.RaceSceneName == \"Race\"", GameFlow.RaceSceneName == "Race");
    }

    private static void CheckPlatformServices()
    {
        // Platform boundary: DesktopPlatformServices implements IPlatformServices
        // and its pure members work headlessly. Side-effecting members
        // (Vibrate, SetFullscreen, QuitApplication) are not invoked in batch mode.
        Check("DesktopPlatformServices implements IPlatformServices",
            typeof(IPlatformServices).IsAssignableFrom(typeof(DesktopPlatformServices)));

        IPlatformServices services = new DesktopPlatformServices();
        Check("PlatformName is non-empty", !string.IsNullOrEmpty(services.PlatformName));
        Check("SaveDataDirectory is non-empty", !string.IsNullOrEmpty(services.SaveDataDirectory));
    }

    private static void CheckInputAsset()
    {
        // design.md Decision 7: the asset must exist, open without errors and
        // define exactly the eight actions on the "Player" map.
        const string path = "Assets/WaveRace86/Settings/WaveRace86Input.inputactions";
        InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        Check("WaveRace86Input.inputactions loads", asset != null);
        if (asset == null)
        {
            return;
        }

        InputActionMap map = asset.FindActionMap("Player", throwIfNotFound: false);
        Check("Action map \"Player\" exists", map != null);
        if (map == null)
        {
            return;
        }

        Check("Action count == 8", map.actions.Count == 8);
        Check("Steer is a Vector2 value action",
            map.FindAction("Steer", throwIfNotFound: false)?.expectedControlType == "Vector2");
        Check("Navigate is a Vector2 value action",
            map.FindAction("Navigate", throwIfNotFound: false)?.expectedControlType == "Vector2");
        string[] buttonActions = { "Trick", "Pause", "Submit", "Cancel", "NextTab", "PrevTab" };
        foreach (string name in buttonActions)
        {
            InputAction action = map.FindAction(name, throwIfNotFound: false);
            Check($"{name} is a button action",
                action != null && action.type == InputActionType.Button);
        }

        // Gamepad + keyboard bindings (design.md Decision 7; watercraft-control
        // spec: same steering from stick/D-pad and arrow keys).
        InputAction steer = map.FindAction("Steer", throwIfNotFound: false);
        Check("Steer has a gamepad binding",
            steer != null && steer.bindings.Any(b => b.path.Contains("<Gamepad>")));
        Check("Steer has a keyboard binding",
            steer != null && steer.bindings.Any(b => b.path.Contains("<Keyboard>")));

        // InputSystemSource implements the abstraction and reads neutral values
        // while disabled (headless-safe, no device needed).
        Check("InputSystemSource implements IInputSource",
            typeof(IInputSource).IsAssignableFrom(typeof(InputSystemSource)));
        IInputSource source = new InputSystemSource(asset);
        Check("Disabled source reads neutral Steer", source.Steer == Vector2.zero);
        Check("Disabled source reads neutral Navigate", source.Navigate == Vector2.zero);
        Check("Disabled source reads no buttons",
            !source.Trick && !source.Pause && !source.Submit && !source.Cancel
            && !source.NextTab && !source.PrevTab);

        // MenuNav focus logic with a fake source (game-shell-and-flow spec:
        // D-pad/stick moves focus, wrap-around at list ends).
        GameObject navGO = new GameObject("MenuNavSelfTest");
        try
        {
            MenuNav nav = navGO.AddComponent<MenuNav>();
            FakeInputSource fake = new FakeInputSource();
            nav.SetSource(fake);
            nav.ItemCount = 3;
            Check("MenuNav starts on first item", nav.SelectedIndex == 0);
            fake.Navigate = new Vector2(0, -1); // down
            nav.Tick();
            Check("MenuNav moves down", nav.SelectedIndex == 1);
            nav.Tick(); // same direction held: no second move (edge-triggered)
            Check("MenuNav does not repeat on held direction", nav.SelectedIndex == 1);
            fake.Navigate = Vector2.zero;
            nav.Tick();
            fake.Navigate = new Vector2(0, -1);
            nav.Tick();
            Check($"MenuNav moves down after release (got {nav.SelectedIndex})", nav.SelectedIndex == 2);
            fake.Navigate = Vector2.zero;
            nav.Tick();
            fake.Navigate = new Vector2(0, -1);
            nav.Tick();
            Check($"MenuNav wraps to first item (got {nav.SelectedIndex})", nav.SelectedIndex == 0);
            fake.Navigate = Vector2.zero;
            nav.Tick();
            fake.Navigate = new Vector2(0, 1); // up from first wraps to last
            nav.Tick();
            Check($"MenuNav wraps backwards to last item (got {nav.SelectedIndex})", nav.SelectedIndex == 2);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(navGO);
        }
    }

    /// <summary>Task 2.1: RaceState pure race rules per specs/race-rules/spec.md.
    /// Side rule from the manual (page-05.jpg "Route Buoy"): correct red pass = buoy on
    /// the craft's LEFT, correct yellow pass = buoy on the craft's RIGHT; the spec
    /// scenario "Wrong yellow pass" discrepancy is logged in design/assumptions-log.md.</summary>
    private static void CheckRaceState()
    {
        RaceState state = new RaceState();
        Check("New RaceState starts at power 0 / 0 misses / 0 laps",
            state.Power == 0 && state.MissCount == 0 && state.LapsCompleted == 0);
        Check("New RaceState outcome is Racing", state.Outcome == RaceOutcome.Racing);

        // Scenario "Correct red pass": buoy on the craft's left side.
        state.RegisterBuoyPass(BuoyKind.Red, BuoySide.Left);
        Check("Correct red pass is not a Miss", state.MissCount == 0);
        Check("Correct red pass raises power to 1", state.Power == 1);

        // Wrong red pass: buoy on the craft's right side.
        state.RegisterBuoyPass(BuoyKind.Red, BuoySide.Right);
        Check("Wrong red pass counts as a Miss", state.MissCount == 1);
        Check("Miss resets engine power to 0", state.Power == 0);

        // Correct yellow pass: buoy on the craft's right side (craft passes left of it).
        state.RegisterBuoyPass(BuoyKind.Yellow, BuoySide.Right);
        Check("Correct yellow pass is not a Miss", state.MissCount == 1);
        Check("Correct yellow pass raises power to 1", state.Power == 1);

        // Wrong yellow pass: buoy on the craft's left side (see assumptions-log 2.1).
        state.RegisterBuoyPass(BuoyKind.Yellow, BuoySide.Left);
        Check("Wrong yellow pass counts as a Miss", state.MissCount == 2);
        Check("Wrong yellow pass resets power", state.Power == 0);

        // Scenario "Reach MAX power": five consecutive correct passes from level 0.
        RaceState max = new RaceState();
        for (int i = 0; i < Constants.MaxPower; i++)
        {
            bool red = i % 2 == 0;
            max.RegisterBuoyPass(red ? BuoyKind.Red : BuoyKind.Yellow,
                red ? BuoySide.Left : BuoySide.Right);
        }
        Check("Five correct passes reach MAX power",
            max.Power == Constants.MaxPower && max.IsMaxPower);
        max.RegisterBuoyPass(BuoyKind.Red, BuoySide.Left);
        Check("Power stays at MAX on further correct passes",
            max.Power == Constants.MaxPower && max.MissCount == 0);

        // Scenario "Fifth miss": disqualification with a RETIRE result and 0 points.
        RaceState dq = new RaceState();
        for (int i = 0; i < Constants.MissLimit - 1; i++)
        {
            dq.RegisterBuoyPass(BuoyKind.Red, BuoySide.Right); // wrong side = Miss
        }
        Check("Four misses do not disqualify",
            !dq.IsDisqualified && dq.Outcome == RaceOutcome.Racing && dq.MissCount == 4);
        dq.RegisterBuoyPass(BuoyKind.Red, BuoySide.Right);
        Check("Fifth miss disqualifies (RETIRE)",
            dq.IsDisqualified && dq.Outcome == RaceOutcome.Retired);
        Check("Disqualified racer scores 0 points", dq.ComputePoints() == 0);
        dq.RegisterBuoyPass(BuoyKind.Red, BuoySide.Left); // race over: ignored
        Check("Passes after disqualification are ignored",
            dq.Power == 0 && dq.MissCount == Constants.MissLimit);

        // Laps: 3 by default, configurable to 4 or more.
        RaceState laps = new RaceState();
        Check("Default lap count is 3", laps.LapCount == Constants.LapCount);
        laps.RegisterLap();
        laps.RegisterLap();
        Check("Two laps keep the race running",
            laps.LapsCompleted == 2 && laps.Outcome == RaceOutcome.Racing);
        laps.RegisterLap();
        Check("Third lap finishes the race",
            laps.LapsCompleted == 3 && laps.Outcome == RaceOutcome.Finished);
        laps.RegisterLap();
        Check("Laps after the finish are ignored", laps.LapsCompleted == 3);
        RaceState longRace = new RaceState(4);
        for (int i = 0; i < 3; i++)
        {
            longRace.RegisterLap();
        }
        Check("Configurable 4-lap race still running after 3 laps",
            longRace.Outcome == RaceOutcome.Racing);
        longRace.RegisterLap();
        Check("4-lap race finishes on the 4th lap", longRace.Outcome == RaceOutcome.Finished);

        // Scenario "Return in time": outside ticks then inside cancels the counter.
        RaceState courseOut = new RaceState();
        for (int i = 0; i < Constants.CourseOutCount - 1; i++)
        {
            courseOut.TickCourseOut(false);
        }
        Check("Four outside ticks do not retire",
            courseOut.Outcome == RaceOutcome.Racing && courseOut.CourseOutCount == 4);
        courseOut.TickCourseOut(true);
        Check("Returning inside cancels the Course Out counter",
            courseOut.CourseOutCount == 0 && !courseOut.IsOutside
            && courseOut.Outcome == RaceOutcome.Racing);

        // Scenario "Fail to return": the 5th count retires with 0 points.
        for (int i = 0; i < Constants.CourseOutCount; i++)
        {
            courseOut.TickCourseOut(false);
        }
        Check("Fifth outside count retires the racer",
            courseOut.Outcome == RaceOutcome.Retired);
        Check("Course Out retire scores 0 points", courseOut.ComputePoints() == 0);

        // Finish order and points (design.md Decision 3; circuit tables: task 2.2).
        RaceState podium = new RaceState();
        podium.RacerId = 7;
        for (int i = 0; i < 3; i++)
        {
            podium.RegisterLap();
        }
        podium.ApplyFinishOrder(new int[] { 3, 7, 1, 2 }); // racer 7 finishes 2nd
        Check("Finish order is recorded", podium.FinishOrder.Length == 4);
        Check("Racer position comes from the finish order", podium.FinishPosition == 2);
        Check("Second place awards 4 points", podium.ComputePoints() == 4);
        RaceState third = new RaceState();
        third.RacerId = 1;
        for (int i = 0; i < 3; i++)
        {
            third.RegisterLap();
        }
        third.ApplyFinishOrder(new int[] { 3, 7, 1, 2 }); // racer 1 finishes 3rd
        Check("Third place awards 2 points",
            third.FinishPosition == 3 && third.ComputePoints() == 2);
    }

    /// <summary>Task 2.2: championship scoring per specs/race-rules/spec.md —
    /// points 7/4/2/1/0 (forwarded from Constants.PointsTable), the Normal/Hard/
    /// Expert advancement tables and the circuit-end tie-break (whoever crossed the
    /// Start/Finish gate first in the final race; edge cases in
    /// design/assumptions-log.md task 2.2 entry).</summary>
    private static void CheckScoring()
    {
        // Advancement tables exactly as the spec requires; table length = circuit
        // length (Normal 6, Hard 7, Expert 8 rounds; specs/courses-and-water
        // "Difficulty circuits").
        CheckAdvancementTable(RaceDifficulty.Normal, new[] { 1, 2, 4, 8, 12, 16 });
        CheckAdvancementTable(RaceDifficulty.Hard, new[] { 2, 4, 6, 10, 14, 21, 28 });
        CheckAdvancementTable(RaceDifficulty.Expert, new[] { 2, 4, 8, 12, 16, 23, 30, 37 });

        // Race points 7/4/2/1/0, forwarded from Constants.PointsTable.
        Check("Scoring points: 1st = 7", Scoring.PointsForFinish(1) == 7);
        Check("Scoring points: 2nd = 4", Scoring.PointsForFinish(2) == 4);
        Check("Scoring points: 3rd = 2", Scoring.PointsForFinish(3) == 2);
        Check("Scoring points: 4th = 1", Scoring.PointsForFinish(4) == 1);
        Check("Scoring points: retire/DQ = 0", Scoring.PointsForFinish(5) == 0);

        // Scenario "Normal circuit round 3": 3 points at the end of round 3 on
        // Normal end the circuit because 4 points are needed to advance.
        Check("Normal round 3 needs 4 points",
            Scoring.PointsRequired(RaceDifficulty.Normal, 3) == 4);
        Check("3 points at end of Normal round 3 do not advance",
            !Scoring.ShouldAdvance(RaceDifficulty.Normal, 3, 3));
        Check("4 points at end of Normal round 3 advance (threshold met)",
            Scoring.ShouldAdvance(RaceDifficulty.Normal, 4, 3));

        // Scenario "Expert round 4": 11 points at the end of round 4 on Expert end
        // the circuit because 12 points are required.
        Check("Expert round 4 needs 12 points",
            Scoring.PointsRequired(RaceDifficulty.Expert, 4) == 12);
        Check("11 points at end of Expert round 4 do not advance",
            !Scoring.ShouldAdvance(RaceDifficulty.Expert, 11, 4));
        Check("12 points at end of Expert round 4 advance (threshold met)",
            Scoring.ShouldAdvance(RaceDifficulty.Expert, 12, 4));

        // Hard thresholds and round boundaries.
        Check("Hard round 1 needs 2 points",
            Scoring.PointsRequired(RaceDifficulty.Hard, 1) == 2);
        Check("Hard round 7 needs 28 points",
            Scoring.PointsRequired(RaceDifficulty.Hard, 7) == 28);
        Check("1 point at end of Hard round 1 does not advance",
            !Scoring.ShouldAdvance(RaceDifficulty.Hard, 1, 1));
        Check("Expert final round 8 needs 37 points",
            Scoring.PointsRequired(RaceDifficulty.Expert, 8) == 37);
        Check("Round past the circuit has no threshold",
            Scoring.PointsRequired(RaceDifficulty.Normal, 7) == 0
            && !Scoring.ShouldAdvance(RaceDifficulty.Normal, 99, 7));
        Check("Round 0 has no threshold",
            Scoring.PointsRequired(RaceDifficulty.Expert, 0) == 0);

        // Scenario "Tie at circuit end": equal points are decided by whoever
        // crossed the Start/Finish gate first in the final race; the finish order
        // from RaceState.ApplyFinishOrder is exactly that gate order (index 0 first).
        int[] finalOrder = { 10, 20, 30, 40 };
        Check("Tie between 3rd and 2nd: 2nd (crossed earlier) wins",
            Scoring.ResolveTie(new[] { 30, 20 }, finalOrder) == 20);
        Check("Tie-break is independent of the tied-list order",
            Scoring.ResolveTie(new[] { 20, 30 }, finalOrder) == 20);
        Check("Tie between 1st and 4th: 1st wins",
            Scoring.ResolveTie(new[] { 40, 10 }, finalOrder) == 10);
        Check("Retired racer (not in the order) loses the tie",
            Scoring.ResolveTie(new[] { 99, 20 }, finalOrder) == 20);
        Check("All tied racers outside the order: first listed wins (deterministic)",
            Scoring.ResolveTie(new[] { 99, 98 }, finalOrder) == 99);
        Check("Single tied racer wins",
            Scoring.ResolveTie(new[] { 40 }, finalOrder) == 40);
        Check("No tied racers: no winner (-1)",
            Scoring.ResolveTie(new int[0], finalOrder) == -1);
    }

    /// <summary>Task 2.3: the thin trigger adapters (BuoyPassage, LapTracker,
    /// CourseOutTracker) forward synthetic events to the bound RaceState without
    /// physics (design.md Decision 3: adapters only feed trigger events; the rules
    /// stay in RaceState). Gate-start semantics, the 1 Hz Course Out rate and the
    /// side-detection rule are logged in design/assumptions-log.md (2.3 entry).</summary>
    private static void CheckRaceAdapters()
    {
        CheckBuoyPassageAdapter();
        CheckLapTrackerAdapter();
        CheckCourseOutTrackerAdapter();
    }

    /// <summary>BuoyPassage: side measurement from the craft's local frame + forwarding
    /// to RaceState.RegisterBuoyPass (manual rule: red correct with the buoy on the
    /// craft's LEFT, yellow correct on its RIGHT — assumptions-log 2.1).</summary>
    private static void CheckBuoyPassageAdapter()
    {
        GameObject go = new GameObject("BuoyPassageSelfTest");
        try
        {
            BuoyPassage buoy = go.AddComponent<BuoyPassage>(); // buoy at the origin
            Check("BuoyPassage default kind is Red", buoy.Kind == BuoyKind.Red);

            // Craft facing +z at x=+6: the buoy (origin) is on the craft's LEFT.
            Check("Buoy on the craft's left measures Left",
                buoy.SideOfCraft(new Vector3(6f, 0f, 0f), Vector3.forward) == BuoySide.Left);
            // Craft facing +z at x=-6: the buoy is on the craft's RIGHT.
            Check("Buoy on the craft's right measures Right",
                buoy.SideOfCraft(new Vector3(-6f, 0f, 0f), Vector3.forward) == BuoySide.Right);
            // Rotated craft facing +x (its right = -z): buoy at -z is on its right,
            // buoy at +z on its left.
            Check("Rotated craft facing +x: buoy at -z measures Right",
                buoy.SideOfCraft(new Vector3(0f, 0f, 5f), Vector3.right) == BuoySide.Right);
            Check("Rotated craft facing +x: buoy at +z measures Left",
                buoy.SideOfCraft(new Vector3(0f, 0f, -5f), Vector3.right) == BuoySide.Left);
            // Dead-ahead buoy (zero lateral offset) deterministically counts as Right.
            Check("Buoy dead ahead counts as Right",
                buoy.SideOfCraft(new Vector3(0f, 0f, -10f), Vector3.forward) == BuoySide.Right);

            // Correct red pass through the adapter: buoy on the craft's left.
            RaceState state = new RaceState();
            buoy.Bind(state);
            buoy.ReportPass(new Vector3(6f, 0f, 0f), Vector3.forward);
            Check("Adapter forwards correct red pass (power 1, no miss)",
                state.Power == 1 && state.MissCount == 0);

            // Wrong red pass: buoy on the craft's right = Miss (power reset).
            buoy.ReportPass(new Vector3(-6f, 0f, 0f), Vector3.forward);
            Check("Adapter forwards wrong red pass as Miss",
                state.MissCount == 1 && state.Power == 0);

            // Yellow buoy: correct on the craft's right, wrong on its left.
            buoy.Kind = BuoyKind.Yellow;
            buoy.ReportPass(new Vector3(-6f, 0f, 0f), Vector3.forward);
            Check("Adapter forwards correct yellow pass (power 1)",
                state.Power == 1 && state.MissCount == 1);
            buoy.ReportPass(new Vector3(6f, 0f, 0f), Vector3.forward);
            Check("Adapter forwards wrong yellow pass as Miss",
                state.MissCount == 2 && state.Power == 0);

            // Unbound adapter must not throw (thin, defensive).
            GameObject unbound = new GameObject("BuoyPassageUnbound");
            try
            {
                BuoyPassage loose = unbound.AddComponent<BuoyPassage>();
                loose.ReportPass(new Vector3(6f, 0f, 0f), Vector3.forward);
                Check("Unbound BuoyPassage ignores the pass", true);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(unbound);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>LapTracker: first gate crossing starts the race (no lap), later
    /// crossings register laps; the race finishes on the fourth crossing (3-lap race).</summary>
    private static void CheckLapTrackerAdapter()
    {
        GameObject go = new GameObject("LapTrackerSelfTest");
        try
        {
            LapTracker lap = go.AddComponent<LapTracker>();
            RaceState state = new RaceState(); // 3 laps
            lap.Bind(state);
            int startedCount = 0;
            lap.RaceStarted += () => startedCount++;

            lap.ReportGateCrossed();
            Check("First gate crossing starts the race without a lap",
                startedCount == 1 && lap.IsRaceStarted
                && state.LapsCompleted == 0 && state.Outcome == RaceOutcome.Racing);

            lap.ReportGateCrossed();
            Check("Second crossing completes lap 1",
                state.LapsCompleted == 1 && state.Outcome == RaceOutcome.Racing);
            lap.ReportGateCrossed();
            Check("Third crossing completes lap 2",
                state.LapsCompleted == 2 && state.Outcome == RaceOutcome.Racing);
            lap.ReportGateCrossed();
            Check("Fourth crossing completes lap 3 (race finished)",
                state.LapsCompleted == 3 && state.Outcome == RaceOutcome.Finished);
            Check("RaceStarted fires only on the first crossing", startedCount == 1);

            lap.ReportGateCrossed();
            Check("Crossings after the finish are ignored",
                state.LapsCompleted == 3 && startedCount == 1);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>CourseOutTracker: leaving starts the count (immediate first tick),
    /// timed ticks count up at CountInterval, returning inside cancels, the 5th count
    /// retires; repeated/inside/after-retire reports are inert.</summary>
    private static void CheckCourseOutTrackerAdapter()
    {
        GameObject go = new GameObject("CourseOutTrackerSelfTest");
        try
        {
            CourseOutTracker tracker = go.AddComponent<CourseOutTracker>();
            Check("CourseOutTracker starts inside", tracker.IsInside);
            RaceState state = new RaceState();
            tracker.Bind(state);

            tracker.ReportOutside();
            Check("Leaving the perimeter starts the count at 1",
                !tracker.IsInside && state.CourseOutCount == 1 && state.IsOutside
                && state.Outcome == RaceOutcome.Racing);
            tracker.ReportOutside();
            Check("Repeated outside report while outside is ignored",
                state.CourseOutCount == 1);

            tracker.Tick(0.5f);
            Check("Sub-interval tick does not count", state.CourseOutCount == 1);
            tracker.Tick(0.5f);
            Check("Full interval tick counts once", state.CourseOutCount == 2);
            tracker.Tick(1f);
            tracker.Tick(1f);
            Check("Four counts total do not retire",
                state.CourseOutCount == 4 && state.Outcome == RaceOutcome.Racing);

            tracker.ReportInside();
            Check("Returning inside cancels the counter",
                tracker.IsInside && state.CourseOutCount == 0 && !state.IsOutside
                && state.Outcome == RaceOutcome.Racing);
            tracker.Tick(5f);
            Check("Ticks while inside do not count", state.CourseOutCount == 0);

            // Scenario "Fail to return": leave, then count up to the 5th tick.
            tracker.ReportOutside(); // count 1
            tracker.Tick(1f); // 2
            tracker.Tick(1f); // 3
            tracker.Tick(1f); // 4
            tracker.Tick(1f); // 5 → retire
            Check("Fifth count retires the racer",
                state.Outcome == RaceOutcome.Retired && state.CourseOutCount == 5);
            tracker.Tick(1f);
            tracker.ReportOutside();
            Check("Counts after retirement are inert",
                state.CourseOutCount == 5 && state.Outcome == RaceOutcome.Retired);

            // Custom interval: 0.5 s counts twice as fast.
            CourseOutTracker fast = go.AddComponent<CourseOutTracker>();
            fast.CountInterval = 0.5f;
            RaceState fastState = new RaceState();
            fast.Bind(fastState);
            fast.ReportOutside(); // 1
            fast.Tick(0.5f); // 2
            fast.Tick(0.5f); // 3
            Check("Custom 0.5 s interval counts per interval",
                fastState.CourseOutCount == 3 && fastState.Outcome == RaceOutcome.Racing);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>Task 2.4: the RaceManager driver — first-race grid with the player on
    /// pole, grid from the previous finish order (spec "Grid after a second place"),
    /// the 3-2-1-GO countdown and the finish/RETIRE result. Batch mode never runs
    /// Update, so every transition is driven through Tick(dt) with synthetic deltas;
    /// the assumptions (3 s countdown, three-group finish order) are logged in
    /// design/assumptions-log.md (task 2.4 entry).</summary>
    private static void CheckRaceManager()
    {
        GameObject go = new GameObject("RaceManagerSelfTest");
        try
        {
            RaceManager mgr = go.AddComponent<RaceManager>();
            Check("RaceManager starts NotStarted", mgr.Phase == RacePhase.NotStarted);

            // First race: player on pole, rest of the roster behind in roster order.
            mgr.SetupRace(new int[] { 1, 2, 3, 4 }, playerRacerId: 3);
            Check("First race puts the player on pole",
                mgr.Phase == RacePhase.Countdown && mgr.GridOrder.Count == 4
                && mgr.GridOrder[0] == 3 && mgr.GridOrder[1] == 1
                && mgr.GridOrder[2] == 2 && mgr.GridOrder[3] == 4);
            Check("Default countdown is 3 seconds",
                Mathf.Approximately(mgr.CountdownSeconds, 3f));
            Check("Player state exists with 3 laps and is racing",
                mgr.PlayerState != null && mgr.PlayerState.LapCount == 3
                && mgr.PlayerState.Outcome == RaceOutcome.Racing);
            Check("RacerState lookup finds registered and unknown riders",
                mgr.RacerState(1) != null && mgr.RacerState(99) == null);

            // Invalid setup (player missing from the roster) leaves the race stopped.
            mgr.SetupRace(new int[] { 1, 2 }, playerRacerId: 9);
            Check("Setup without the player in the roster stays NotStarted",
                mgr.Phase == RacePhase.NotStarted && mgr.PlayerState == null);
            mgr.SetupRace(new int[] { 1, 2, 3, 4 }, playerRacerId: 3); // valid again

            // Countdown shows 3, 2, 1 in order, then ends at GO.
            System.Collections.Generic.List<int> shown = new System.Collections.Generic.List<int>();
            bool countdownFinished = false;
            mgr.CountdownChanged += seconds => shown.Add(seconds);
            mgr.CountdownFinished += () => countdownFinished = true;
            mgr.Tick(0.1f); // 2.9 s left → shows 3
            mgr.Tick(1f);   // 1.9 s left → shows 2
            mgr.Tick(1f);   // 0.9 s left → shows 1
            Check("Countdown shows 3, 2, 1 in order",
                shown.Count == 3 && shown[0] == 3 && shown[1] == 2 && shown[2] == 1);
            Check("Countdown does not end early",
                !countdownFinished && mgr.Phase == RacePhase.Countdown);
            mgr.Tick(0.9f); // 0 s left → GO
            Check("Countdown ends at GO and the race is live",
                countdownFinished && mgr.Phase == RacePhase.Racing);
            mgr.Tick(1f);
            Check("Ticking after GO keeps racing without re-showing countdown",
                mgr.Phase == RacePhase.Racing && shown.Count == 3);

            // A rival finishes before the player: the race keeps running until the
            // player's outcome ends it.
            RaceState rival = mgr.RacerState(1);
            for (int i = 0; i < 3; i++)
            {
                rival.RegisterLap();
            }
            mgr.Tick(0.016f);
            Check("Rival finishing first does not end the race",
                mgr.Phase == RacePhase.Racing && mgr.PlayerState.Outcome == RaceOutcome.Racing);

            // Player completes 3 laps → race ends with a finish result (2nd place).
            RacePhase endedPhase = RacePhase.NotStarted;
            int endedPosition = -1;
            mgr.RaceEnded += (phase, position) =>
            {
                endedPhase = phase;
                endedPosition = position;
            };
            for (int i = 0; i < 3; i++)
            {
                mgr.PlayerState.RegisterLap();
            }
            mgr.Tick(0.016f);
            Check("Player finishing 2nd ends the race (Finished)",
                mgr.Phase == RacePhase.Finished && mgr.PlayerFinishPosition == 2);
            Check("RaceEnded reports Finished and the player's position",
                endedPhase == RacePhase.Finished && endedPosition == 2);
            Check("Finish order: rival first, player second, unfinished riders in grid order",
                mgr.FinishOrder.Length == 4
                && mgr.FinishOrder[0] == 1 && mgr.FinishOrder[1] == 3
                && mgr.FinishOrder[2] == 2 && mgr.FinishOrder[3] == 4);
            Check("Second place awards 4 points", mgr.PlayerPoints == 4);
            mgr.Tick(1f);
            Check("Ticking after the race end is inert",
                mgr.Phase == RacePhase.Finished && mgr.FinishOrder.Length == 4);

            // Scenario "Grid after a second place": the next grid follows the
            // previous finish order, so the player starts 2nd.
            mgr.SetupRace(new int[] { 1, 2, 3, 4 }, playerRacerId: 3,
                previousFinishOrder: mgr.FinishOrder);
            Check("Next grid follows the previous finish order (player starts 2nd)",
                mgr.GridOrder[0] == 1 && mgr.GridOrder[1] == 3
                && mgr.GridOrder[2] == 2 && mgr.GridOrder[3] == 4
                && mgr.Phase == RacePhase.Countdown && mgr.PlayerState.Outcome == RaceOutcome.Racing);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }

        // RETIRE results: 5th miss and Course Out both end the race with 0 points.
        GameObject retireGO = new GameObject("RaceManagerRetireSelfTest");
        try
        {
            RaceManager mgr = retireGO.AddComponent<RaceManager>();
            mgr.SetupRace(new int[] { 1, 2 }, playerRacerId: 1);
            mgr.Tick(mgr.CountdownSeconds + 0.1f); // one big delta skips the countdown
            Check("A single large tick skips the countdown to Racing",
                mgr.Phase == RacePhase.Racing);

            // Scenario "Fifth miss": disqualification with a RETIRE result.
            for (int i = 0; i < Constants.MissLimit; i++)
            {
                mgr.PlayerState.RegisterBuoyPass(BuoyKind.Red, BuoySide.Right); // wrong side
            }
            mgr.Tick(0.016f);
            Check("Fifth miss retires the player (RETIRE, 0 points)",
                mgr.Phase == RacePhase.Retired && mgr.PlayerPoints == 0);
            Check("Retired rider starts the next race behind the rider still racing",
                mgr.FinishOrder.Length == 2
                && mgr.FinishOrder[0] == 2 && mgr.FinishOrder[1] == 1
                && mgr.PlayerFinishPosition == 2);

            // Scenario "Fail to return": Course Out retires with 0 points.
            mgr.SetupRace(new int[] { 1, 2 }, playerRacerId: 1);
            mgr.Tick(mgr.CountdownSeconds + 0.1f);
            for (int i = 0; i < Constants.CourseOutCount; i++)
            {
                mgr.PlayerState.TickCourseOut(false);
            }
            mgr.Tick(0.016f);
            Check("Course Out retires the player (RETIRE, 0 points)",
                mgr.Phase == RacePhase.Retired && mgr.PlayerPoints == 0);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(retireGO);
        }
    }

    /// <summary>Task 3.2: CPU vs mesh water-height agreement per
    /// specs/courses-and-water/spec.md ("Low-poly water surface" — WaterHeight.Sample
    /// equals the rendered vertex height within 0.05 m). Batch mode never runs
    /// Awake/Update, so the test drives the component through its public entry
    /// points (BuildGridMesh/GenerateWaves) and compares EVERY one of the 40,401
    /// deformed mesh vertices against the CPU sample. Covers the design.md
    /// defaults, the Calm/Normal/Wild presets (design.md §4 amplitude/frequency
    /// values, implemented as WaveConditions in task 4.3) and a non-zero
    /// waveOriginPosition; assumptions are logged in design/assumptions-log.md
    /// (task 3.2 entries).</summary>
    private static void CheckWaterHeight()
    {
        // The design.md Decision 4 defaults the task pins (0.5 / 0.5 / 15, origin 0).
        WaveSettings defaults = WaveSettings.CreateDefault();
        Check("WaveSettings default waveHeight == 0.5", defaults.WaveHeight == 0.5f);
        Check("WaveSettings default waveFrequency == 0.5", defaults.WaveFrequency == 0.5f);
        Check("WaveSettings default waveLength == 15", defaults.WaveLength == 15f);
        Check("WaveSettings default waveOriginPosition == (0,0,0)",
            defaults.WaveOriginPosition == Vector3.zero);

        GameObject go = new GameObject("WaterHeightSelfTest");
        try
        {
            go.AddComponent<MeshFilter>();
            WaveRace86LowPolyWater water = go.AddComponent<WaveRace86LowPolyWater>();
            water.BuildGridMesh();

            // Coupling contract (design.md §4): the SAME asset drives the mesh and
            // the CPU sample; both sides follow one edit.
            CheckCpuMatchesMesh(water, defaults, "defaults");
            CheckCpuMatchesMesh(water, MakeWaveSettings(0.25f, 0.35f, 15f, Vector3.zero),
                "Calm preset (0.25/0.35)");
            CheckCpuMatchesMesh(water, MakeWaveSettings(0.5f, 0.5f, 15f, Vector3.zero),
                "Normal preset (0.5/0.5)");
            CheckCpuMatchesMesh(water, MakeWaveSettings(0.9f, 0.75f, 15f, Vector3.zero),
                "Wild preset (0.9/0.75)");
            CheckCpuMatchesMesh(water,
                MakeWaveSettings(0.5f, 0.5f, 15f, new Vector3(120f, 0f, -80f)),
                "non-zero waveOriginPosition (120,0,-80)");
            CheckCpuMatchesMesh(water,
                MakeWaveSettings(0.9f, 0.75f, 15f, new Vector3(-250f, 0f, 300f)),
                "Wild preset with non-zero waveOriginPosition");
        }
        finally
        {
            WaterHeight.Settings = null; // don't leak the shared setting into later tests
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>Task 3.3: JetskiController per specs/watercraft-control/spec.md —
    /// automatic acceleration (no throttle button) to the 18 m/s cruise within 2 s,
    /// yaw proportional to steering capped at 90°/s and scaled by the Handling/Grip
    /// ratings (RiderDefinition arrives with task 3.4; the controller carries the
    /// ratings as 1–5 fields, default 3), grip-scaled lateral drift, power-based top
    /// speed 18→26 m/s, pitch/roll matching the local wave normal via
    /// WaterHeight.Sample, and the airborne/landing transition when a crest rises
    /// ≥1.5 m above the ride height. Batch mode never runs Update, so every check
    /// drives the public Tick(dt) entry point; assumptions are logged in
    /// design/assumptions-log.md (task 3.3 entries).</summary>
    private static void CheckJetskiController()
    {
        // --- Power-based top speed table (18 m/s cruise → 26 m/s MAX POWER) ---
        Check("TopSpeedForPower(0) == 18 m/s (cruise)",
            Mathf.Approximately(JetskiController.TopSpeedForPower(0), Constants.CruiseSpeed));
        Check("TopSpeedForPower(5) == 26 m/s (MAX POWER)",
            Mathf.Approximately(JetskiController.TopSpeedForPower(5), Constants.MaxSpeed));
        Check("TopSpeedForPower(2) is linear between cruise and max",
            Mathf.Abs(JetskiController.TopSpeedForPower(2) - 21.2f) <= 0.001f);
        Check("TopSpeedForPower clamps out-of-range levels",
            Mathf.Approximately(JetskiController.TopSpeedForPower(-3), 18f)
            && Mathf.Approximately(JetskiController.TopSpeedForPower(9), 26f));

        const float dt = 1f / 60f;

        // --- Scenario "Start of race": automatic acceleration, no throttle input ---
        GameObject speedGO = new GameObject("JetskiSpeedSelfTest");
        try
        {
            JetskiController ski = speedGO.AddComponent<JetskiController>();
            Check("Jetski starts stopped and not airborne",
                ski.Speed == 0f && !ski.IsAirborne);
            Check("PowerLevel clamps to 0..MaxPower",
                ClampProbe(ski));

            // No IInputSource at all: the craft still moves forward on its own.
            float reachedAt = -1f;
            float elapsed = 0f;
            for (int i = 0; i < 240 && reachedAt < 0f; i++)
            {
                ski.Tick(dt);
                elapsed += dt;
                if (ski.Speed >= Constants.CruiseSpeed - 0.001f)
                {
                    reachedAt = elapsed;
                }
            }
            Check($"Auto-acceleration reaches 18 m/s within 2 s without throttle " +
                  $"(reached at {reachedAt:0.00} s)",
                reachedAt > 0f && reachedAt <= 2f);
            Check("Cruise speed holds at exactly 18 m/s",
                Mathf.Abs(ski.Speed - Constants.CruiseSpeed) <= 0.01f);

            // MAX power lifts the cap to 26 m/s.
            ski.PowerLevel = Constants.MaxPower;
            for (int i = 0; i < 300; i++)
            {
                ski.Tick(dt);
            }
            Check("MAX POWER accelerates to 26 m/s",
                Mathf.Abs(ski.Speed - Constants.MaxSpeed) <= 0.01f);
            Check("Default 0.5 m waves never trigger the 1.5 m launch",
                !ski.IsAirborne);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(speedGO);
        }

        // --- Scenario "Full lock turn": yaw cap, rating scaling and grip drift ---
        WaterHeight.Settings = MakeWaveSettings(0f, 0.5f, 15f, Vector3.zero); // flat: pure yaw
        GameObject yawGO = new GameObject("JetskiYawSelfTest");
        GameObject looseGO = new GameObject("JetskiDriftLooseSelfTest");
        GameObject tightGO = new GameObject("JetskiDriftTightSelfTest");
        try
        {
            FakeInputSource fake = new FakeInputSource();
            JetskiController ski = yawGO.AddComponent<JetskiController>();
            ski.Input = fake;
            fake.Steer = new Vector2(1f, 0f); // full lock right, default ratings 3/3

            float startHeading = ski.transform.rotation.eulerAngles.y;
            float maxTickDelta = 0f;
            float prevHeading = startHeading;
            for (int i = 0; i < 60; i++)
            {
                ski.Tick(dt);
                float heading = ski.transform.rotation.eulerAngles.y;
                float delta = heading - prevHeading;
                if (delta < 0f)
                {
                    delta += 360f; // eulerAngles wrap guard
                }
                maxTickDelta = Mathf.Max(maxTickDelta, delta);
                prevHeading = heading;
            }
            float totalYaw = prevHeading - startHeading;
            Check($"Full lock at rating 3/3 turns exactly 90° in 1 s (got {totalYaw:0.00}°)",
                Mathf.Abs(totalYaw - 90f) <= 0.5f);
            Check("Yaw rate never exceeds the 90°/s cap",
                maxTickDelta <= JetskiController.MaxYawRateDegPerSec * dt + 0.01f);

            // Half steering → half the yaw rate.
            ski.transform.rotation = Quaternion.identity;
            fake.Steer = new Vector2(0.5f, 0f);
            for (int i = 0; i < 60; i++)
            {
                ski.Tick(dt);
            }
            Check("Half steering yields about half the yaw (45°/s)",
                Mathf.Abs(ski.transform.rotation.eulerAngles.y - 45f) <= 1f);

            // Low ratings (1/1) turn visibly slower than the 3/3 default.
            ski.transform.rotation = Quaternion.identity;
            ski.HandlingRating = 1;
            ski.GripRating = 1;
            fake.Steer = new Vector2(1f, 0f);
            for (int i = 0; i < 60; i++)
            {
                ski.Tick(dt);
            }
            float lowRatingYaw = ski.transform.rotation.eulerAngles.y;
            Check($"Handling/Grip 1/1 turns slower than the default (got {lowRatingYaw:0.00}°)",
                lowRatingYaw > 20f && lowRatingYaw < 40f);

            // Scenario "Full lock turn ... drifts laterally according to the Grip
            // rating": identical crafts (same yaw factor 1.0) except the grip —
            // loose grip slides outward, tight grip does not drift at all.
            JetskiController loose = looseGO.AddComponent<JetskiController>();
            JetskiController tight = tightGO.AddComponent<JetskiController>();
            loose.HandlingRating = 5;
            loose.GripRating = 1;
            tight.HandlingRating = 1;
            tight.GripRating = 5;
            loose.Input = fake;
            tight.Input = fake;
            fake.Steer = new Vector2(1f, 0f);
            for (int i = 0; i < 60; i++)
            {
                loose.Tick(dt);
                tight.Tick(dt);
            }
            Check("Tight grip (5) has no lateral drift", tight.CurrentDriftSpeed == 0f);
            Check("Loose grip (1) drifts outward (negative = left when steering right)",
                loose.CurrentDriftSpeed < 0f
                && Mathf.Abs(loose.CurrentDriftSpeed
                    + JetskiController.MaxDriftSpeed * 0.8f) <= 0.01f);
            Check("Loose grip ends laterally displaced from the tight-grip craft",
                (loose.transform.position - tight.transform.position).sqrMagnitude > 0.01f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(yawGO);
            UnityEngine.Object.DestroyImmediate(looseGO);
            UnityEngine.Object.DestroyImmediate(tightGO);
        }

        // --- Requirement "Water surface coupling": pitch/roll match the normal ---
        GameObject waveGO = new GameObject("JetskiWaveSelfTest");
        try
        {
            // Flat water: no tilt, the craft rides y = 0.
            WaterHeight.Settings = MakeWaveSettings(0f, 0.5f, 15f, Vector3.zero);
            JetskiController flat = waveGO.AddComponent<JetskiController>();
            flat.transform.position = new Vector3(1f, 0f, 1f);
            flat.Tick(0.1f);
            Check("Flat water: zero pitch and roll, y stays 0",
                flat.WaterPitchDegrees == 0f && flat.WaterRollDegrees == 0f
                && Mathf.Abs(flat.transform.position.y) <= 0.001f);

            // Normal waves: pitch/roll equal the finite-difference slopes of
            // WaterHeight.Sample and the craft's up axis follows the wave normal.
            WaterHeight.Settings = MakeWaveSettings(0.5f, 0.5f, 15f, Vector3.zero);
            JetskiController ski = waveGO.AddComponent<JetskiController>();
            ski.transform.position = new Vector3(3f, 0f, -2f); // faces +z
            ski.Tick(0.1f);
            Vector3 pos = ski.transform.position;
            float time = ski.SimTime;
            float off = JetskiController.WaterSampleOffset;
            float gradX = (WaterHeight.Sample(pos.x + off, pos.z, time)
                         - WaterHeight.Sample(pos.x - off, pos.z, time)) / (2f * off);
            float gradZ = (WaterHeight.Sample(pos.x, pos.z + off, time)
                         - WaterHeight.Sample(pos.x, pos.z - off, time)) / (2f * off);
            float expectedPitch = Mathf.Atan(gradZ) * Mathf.Rad2Deg;  // forward = +z
            float expectedRoll = Mathf.Atan(gradX) * Mathf.Rad2Deg;   // right = +x
            Check($"Pitch matches the wave slope (got {ski.WaterPitchDegrees:0.000}, " +
                  $"expected {expectedPitch:0.000})",
                Mathf.Abs(ski.WaterPitchDegrees - expectedPitch) <= 0.5f);
            Check($"Roll matches the wave slope (got {ski.WaterRollDegrees:0.000}, " +
                  $"expected {expectedRoll:0.000})",
                Mathf.Abs(ski.WaterRollDegrees - expectedRoll) <= 0.5f);
            float maxSlopeDeg = Mathf.Atan(0.5f * Mathf.PI * 2f / 15f) * Mathf.Rad2Deg;
            Check("Pitch/roll stay within the maximum wave slope angle " +
                  $"({maxSlopeDeg:0.0}° for 0.5 m / 15 m)",
                Mathf.Abs(ski.WaterPitchDegrees) <= maxSlopeDeg + 0.5f
                && Mathf.Abs(ski.WaterRollDegrees) <= maxSlopeDeg + 0.5f);
            Vector3 normal = new Vector3(-gradX, 1f, -gradZ).normalized;
            Vector3 expectedUp = Vector3.Normalize(
                normal - Vector3.Dot(normal, Vector3.forward) * Vector3.forward);
            Check("Craft up axis matches the local wave normal",
                Vector3.Dot(ski.transform.up, expectedUp) >= 0.999f);
            Check("Craft rides the water surface (y == WaterHeight.Sample)",
                Mathf.Abs(pos.y - WaterHeight.Sample(pos.x, pos.z, time)) <= 0.01f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(waveGO);
        }

        // --- Scenario "Ride a big wave": crest ≥ 1.5 m above → airborne, keeps
        // velocity, lands with a splash (LandingSplash is the FX/audio hook). ---
        GameObject airGO = new GameObject("JetskiAirSelfTest");
        try
        {
            WaterHeight.Settings = MakeWaveSettings(2.5f, 0.5f, 15f, Vector3.zero);
            JetskiController ski = airGO.AddComponent<JetskiController>();
            ski.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // faces +x
            ski.transform.position = Vector3.zero;

            bool launched = false;
            int splashes = 0;
            ski.Launched += () => launched = true;
            ski.LandingSplash += () => splashes++;

            // Find a spot on the 2.5 m wave where the surface LaunchLookAhead
            // metres ahead is ≥ 1.55 m above the ride height at the first tick's
            // time (margin for the one-tick move before the launch check).
            float firstTickTime = dt;
            float launchX = -1f;
            for (float x = 0f; x < 14f; x += 0.05f)
            {
                float height = WaterHeight.Sample(x, 0f, firstTickTime);
                float ahead = WaterHeight.Sample(x + ski.LaunchLookAhead, 0f, firstTickTime);
                if (ahead - height >= 1.55f)
                {
                    launchX = x;
                    break;
                }
            }
            Check("A 2.5 m wave contains a ≥1.5 m crest-above-rise spot", launchX >= 0f);

            ski.transform.position = new Vector3(launchX, 0f, 0f);
            ski.Tick(dt);
            Check("Crest ≥1.5 m above the ride height launches the craft airborne",
                ski.IsAirborne && launched);
            float speedAfterLaunch = ski.Speed;
            Vector3 launchPos = ski.transform.position;
            Check("Launch keeps a positive forward speed", speedAfterLaunch > 0f);

            for (int i = 0; i < 600 && splashes == 0; i++)
            {
                ski.Tick(dt);
            }
            Check("The craft lands back on the water (splash fired exactly once)",
                splashes == 1 && !ski.IsAirborne);
            Check("Speed is kept while airborne (no acceleration in the air)",
                Mathf.Abs(ski.Speed - speedAfterLaunch) <= 0.001f);
            Check("Landed craft sits on the water surface",
                Mathf.Abs(ski.transform.position.y -
                    WaterHeight.Sample(ski.transform.position.x, ski.transform.position.z,
                        ski.SimTime)) <= 0.05f);
            Check("Airborne craft kept moving forward (velocity carried the jump)",
                Vector3.Distance(ski.transform.position, launchPos) > 0.05f);
        }
        finally
        {
            WaterHeight.Settings = null; // don't leak settings into later tests
            UnityEngine.Object.DestroyImmediate(airGO);
        }
    }

    /// <summary>
    /// Task 3.4 — rider statistics and watercraft tuning. Spec scenarios:
    /// "Compare riders" (Handling 5 turns tighter than Handling 1 with the same
    /// input) and "Save custom tuning" (Top End survives a restart through the
    /// SaveServiceStub seam that task 6.4 swaps for the real SaveService).
    /// </summary>
    private static void CheckRidersAndTuning()
    {
        const float dt = 1f / 60f;

        // --- Requirement "Rider statistics": 4 riders, five 1–5 ratings ---
        Check("RiderDefinition.RiderCount == 4", RiderDefinition.RiderCount == 4);
        Check("DefaultRoster holds exactly 4 riders",
            RiderDefinition.DefaultRoster.Count == RiderDefinition.RiderCount);
        bool idsOk = true;
        bool namesOk = true;
        bool ratingsOk = true;
        for (int i = 0; i < RiderDefinition.DefaultRoster.Count; i++)
        {
            RiderDefinition rider = RiderDefinition.DefaultRoster[i];
            idsOk &= rider.RiderId == i + 1; // stable 1-based ids, unique
            namesOk &= !string.IsNullOrEmpty(rider.DisplayName);
            ratingsOk &= rider.Handling >= 1 && rider.Handling <= 5
                && rider.Grip >= 1 && rider.Grip <= 5
                && rider.CollisionStability >= 1 && rider.CollisionStability <= 5
                && rider.MaxSpeed >= 1 && rider.MaxSpeed <= 5
                && rider.Acceleration >= 1 && rider.Acceleration <= 5;
        }
        Check("Roster ids are the stable 1..4", idsOk);
        Check("Every rider has an original display name", namesOk);
        Check("Every rating sits in the legal 1–5 range", ratingsOk);
        Check("GetDefaultRider returns the roster entry for ids 1–4",
            RiderDefinition.GetDefaultRider(1) == RiderDefinition.DefaultRoster[0]
            && RiderDefinition.GetDefaultRider(4) == RiderDefinition.DefaultRoster[3]);
        Check("GetDefaultRider returns null outside the roster",
            RiderDefinition.GetDefaultRider(0) == null
            && RiderDefinition.GetDefaultRider(5) == null);
        Check("ClampRating clamps to 1–5",
            RiderDefinition.ClampRating(0) == 1 && RiderDefinition.ClampRating(-4) == 1
            && RiderDefinition.ClampRating(9) == 5 && RiderDefinition.ClampRating(3) == 3);

        // --- ApplyRider copies ratings and clamps out-of-range values ---
        GameObject riderGO = new GameObject("RiderApplySelfTest");
        try
        {
            JetskiController ski = riderGO.AddComponent<JetskiController>();
            RiderDefinition rogue = ScriptableObject.CreateInstance<RiderDefinition>();
            rogue.Handling = 9;
            rogue.Grip = -2;
            rogue.CollisionStability = 7;
            rogue.MaxSpeed = 0;
            rogue.Acceleration = 12;
            ski.ApplyRider(rogue);
            Check("ApplyRider copies and clamps all five ratings to 1–5",
                ski.HandlingRating == 5 && ski.GripRating == 1
                && ski.CollisionStabilityRating == 5 && ski.MaxSpeedRating == 1
                && ski.AccelerationRating == 5);
            ski.ApplyRider(null);
            Check("ApplyRider(null) keeps the previous ratings",
                ski.HandlingRating == 5 && ski.MaxSpeedRating == 1);
            UnityEngine.Object.DestroyImmediate(rogue);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(riderGO);
        }

        // --- Scenario "Compare riders": Handling 5 vs Handling 1, same input ---
        WaterHeight.Settings = MakeWaveSettings(0f, 0.5f, 15f, Vector3.zero); // flat
        GameObject sharpGO = new GameObject("RiderCompareSharpSelfTest");
        GameObject dullGO = new GameObject("RiderCompareDullSelfTest");
        try
        {
            FakeInputSource fake = new FakeInputSource();
            fake.Steer = new Vector2(1f, 0f); // full lock right

            // Mira: Handling 5 / Grip 4 → ratingFactor (5+4)/6 clamps to 1 → 90°/s.
            // Rex:  Handling 1 / Grip 2 → ratingFactor 3/6 = 0.5 → 45°/s.
            // (One JetskiController per GameObject: each owns its transform.)
            JetskiController sharp = sharpGO.AddComponent<JetskiController>();
            JetskiController dull = dullGO.AddComponent<JetskiController>();
            sharp.ApplyRider(RiderDefinition.GetDefaultRider(2)); // Mira
            dull.ApplyRider(RiderDefinition.GetDefaultRider(3));  // Rex
            sharp.Input = fake;
            dull.Input = fake;
            for (int i = 0; i < 60; i++)
            {
                sharp.Tick(dt);
                dull.Tick(dt);
            }
            float sharpYaw = sharp.transform.rotation.eulerAngles.y;
            float dullYaw = dull.transform.rotation.eulerAngles.y;
            Check($"Scenario \"Compare riders\": Handling 5 turns ~90° in 1 s " +
                  $"(got {sharpYaw:0.00}°)", Mathf.Abs(sharpYaw - 90f) <= 0.5f);
            Check($"Scenario \"Compare riders\": Handling 1 turns ~45° in 1 s " +
                  $"(got {dullYaw:0.00}°)", Mathf.Abs(dullYaw - 45f) <= 0.5f);
            Check("The Handling-5 rider's turn is visibly tighter with the same input",
                sharpYaw > dullYaw + 40f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sharpGO);
            UnityEngine.Object.DestroyImmediate(dullGO);
        }

        // --- MaxSpeed rating scales the cruise→top-speed band, capped at 26 ---
        GameObject speedGO = new GameObject("RiderSpeedSelfTest");
        try
        {
            JetskiController kai = speedGO.AddComponent<JetskiController>(); // all 3
            JetskiController rex = speedGO.AddComponent<JetskiController>(); // MaxSpeed 5
            JetskiController mira = speedGO.AddComponent<JetskiController>(); // MaxSpeed 2
            kai.ApplyRider(RiderDefinition.GetDefaultRider(1));
            rex.ApplyRider(RiderDefinition.GetDefaultRider(3));
            mira.ApplyRider(RiderDefinition.GetDefaultRider(2));

            Check("Neutral rider (all 3) keeps the spec's 18/26 m/s anchors",
                Mathf.Approximately(kai.CurrentTargetSpeedAt(0), 18f)
                && Mathf.Approximately(kai.CurrentTargetSpeedAt(5), 26f));
            Check("MaxSpeed 5 rider is faster than the neutral rider at cruise",
                rex.CurrentTargetSpeedAt(0) > kai.CurrentTargetSpeedAt(0) + 1f);
            Check("MaxSpeed 2 rider is slower than the neutral rider at cruise",
                mira.CurrentTargetSpeedAt(0) < kai.CurrentTargetSpeedAt(0) - 0.5f);
            Check("MaxSpeed 2 rider never reaches the full 26 m/s cap",
                mira.CurrentTargetSpeedAt(5) < Constants.MaxSpeed - 0.5f);

            bool capped = true;
            for (int power = 0; power <= Constants.MaxPower; power++)
            {
                capped &= rex.CurrentTargetSpeedAt(power) <= Constants.MaxSpeed + 0.001f;
                capped &= kai.CurrentTargetSpeedAt(power) <= Constants.MaxSpeed + 0.001f;
                capped &= mira.CurrentTargetSpeedAt(power) <= Constants.MaxSpeed + 0.001f;
            }
            Check("No rider/tuning target ever exceeds the 26 m/s MAX cap", capped);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(speedGO);
        }

        // --- Acceleration rating scales how fast the craft closes on target ---
        GameObject accelGO = new GameObject("RiderAccelSelfTest");
        try
        {
            JetskiController quick = accelGO.AddComponent<JetskiController>();
            JetskiController lazy = accelGO.AddComponent<JetskiController>();
            quick.AccelerationRating = 5; // factor 1.2 → 12 m/s²
            lazy.AccelerationRating = 1;  // factor 0.8 → 8 m/s²
            for (int i = 0; i < 30; i++) // 0.5 s from standstill
            {
                quick.Tick(dt);
                lazy.Tick(dt);
            }
            Check("Acceleration 5 outruns Acceleration 1 over 0.5 s " +
                  $"({quick.Speed:0.00} vs {lazy.Speed:0.00} m/s)",
                quick.Speed > lazy.Speed + 1f
                && Mathf.Abs(quick.Speed - 6f) <= 0.01f
                && Mathf.Abs(lazy.Speed - 4f) <= 0.01f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(accelGO);
        }

        // --- TuningPreset: NORMAL is the neutral middle, axes clamp to 0..1 ---
        TuningPreset normal = TuningPreset.Normal;
        Check("NORMAL preset is neutral and not CUSTOM",
            normal.Mode == TuningPresetMode.Normal && !normal.IsCustom && normal.IsNeutral);
        Check("NORMAL preset makes every effect factor exactly 1.0",
            Mathf.Approximately(normal.YawFactor, 1f)
            && Mathf.Approximately(normal.AccelerationFactor, 1f)
            && Mathf.Approximately(normal.TopSpeedFactor, 1f)
            && Mathf.Approximately(normal.DriftFactor, 1f));
        TuningPreset clamped = new TuningPreset();
        clamped.HandlingLightHeavy = 2f;
        clamped.EngineDashTopEnd = -1f;
        clamped.GripLooseTight = 7f;
        Check("Axis values clamp to 0..1",
            clamped.HandlingLightHeavy == 1f && clamped.EngineDashTopEnd == 0f
            && clamped.GripLooseTight == 1f);

        // --- Axis directions (manual "Watercraft Setting", research-log 3.4) ---
        TuningPreset light = new TuningPreset { Mode = TuningPresetMode.Custom, HandlingLightHeavy = 0f };
        TuningPreset heavy = new TuningPreset { Mode = TuningPresetMode.Custom, HandlingLightHeavy = 1f };
        Check("Light handling turns sharper than heavy handling",
            Mathf.Approximately(light.YawFactor, 1.2f)
            && Mathf.Approximately(heavy.YawFactor, 0.8f));
        TuningPreset dash = new TuningPreset { Mode = TuningPresetMode.Custom, EngineDashTopEnd = 0f };
        TuningPreset topEnd = new TuningPreset { Mode = TuningPresetMode.Custom, EngineDashTopEnd = 1f };
        Check("Dash accelerates quicker, Top End accelerates slower",
            Mathf.Approximately(dash.AccelerationFactor, 1.2f)
            && Mathf.Approximately(topEnd.AccelerationFactor, 0.8f));
        Check("Top End raises top speed, Dash lowers it (grip neutral)",
            Mathf.Approximately(topEnd.TopSpeedFactor, 1.15f)
            && Mathf.Approximately(dash.TopSpeedFactor, 0.85f));
        TuningPreset loose = new TuningPreset { Mode = TuningPresetMode.Custom, GripLooseTight = 0f };
        TuningPreset tight = new TuningPreset { Mode = TuningPresetMode.Custom, GripLooseTight = 1f };
        Check("Loose grip slips more than tight grip",
            Mathf.Approximately(loose.DriftFactor, 1.3f)
            && Mathf.Approximately(tight.DriftFactor, 0.7f));
        Check("Loose grip is slightly faster, tight slightly slower (engine neutral)",
            loose.TopSpeedFactor > normal.TopSpeedFactor
            && tight.TopSpeedFactor < normal.TopSpeedFactor);

        // --- Tuning changes craft behaviour: yaw (capped), drift, acceleration,
        // top speed below the cap --- (one GameObject per JetskiController: each
        // owns its transform; sharing one would stack the rotations/positions)
        GameObject tuningLightGO = new GameObject("TuningLightSelfTest");
        GameObject tuningHeavyGO = new GameObject("TuningHeavySelfTest");
        GameObject tuningLooseGO = new GameObject("TuningLooseSelfTest");
        GameObject tuningTightGO = new GameObject("TuningTightSelfTest");
        GameObject tuningDashGO = new GameObject("TuningDashSelfTest");
        GameObject tuningTopEndGO = new GameObject("TuningTopEndSelfTest");
        GameObject tuningSpeedGO = new GameObject("TuningSpeedSelfTest");
        try
        {
            FakeInputSource fake = new FakeInputSource();
            fake.Steer = new Vector2(1f, 0f);

            // Yaw: top rating 5/5 (factor 1) with Light vs Heavy handling.
            JetskiController lightSki = tuningLightGO.AddComponent<JetskiController>();
            JetskiController heavySki = tuningHeavyGO.AddComponent<JetskiController>();
            lightSki.HandlingRating = 5;
            lightSki.GripRating = 5;
            heavySki.HandlingRating = 5;
            heavySki.GripRating = 5;
            lightSki.Input = fake;
            heavySki.Input = fake;
            lightSki.ApplyTuning(light);
            heavySki.ApplyTuning(heavy);
            for (int i = 0; i < 60; i++)
            {
                lightSki.Tick(dt);
                heavySki.Tick(dt);
            }
            Check("Light handling turns sharper than heavy at rating 5/5 " +
                  $"({lightSki.transform.rotation.eulerAngles.y:0.00}° vs " +
                  $"{heavySki.transform.rotation.eulerAngles.y:0.00}° in 1 s)",
                Mathf.Abs(lightSki.transform.rotation.eulerAngles.y - 90f) <= 0.5f
                && Mathf.Abs(heavySki.transform.rotation.eulerAngles.y - 72f) <= 0.5f);
            Check("Tuning can never push yaw past the 90°/s spec cap",
                lightSki.transform.rotation.eulerAngles.y <= 90.5f);

            // ApplyTuning(null) falls back to NORMAL.
            lightSki.ApplyTuning(null);
            Check("ApplyTuning(null) falls back to the NORMAL preset",
                lightSki.Tuning != null && lightSki.Tuning.IsNeutral
                && !lightSki.Tuning.IsCustom);

            // Drift: same Grip rating 3, Loose vs Tight tuning.
            JetskiController looseSki = tuningLooseGO.AddComponent<JetskiController>();
            JetskiController tightSki = tuningTightGO.AddComponent<JetskiController>();
            looseSki.GripRating = 3;
            tightSki.GripRating = 3;
            looseSki.Input = fake;
            tightSki.Input = fake;
            looseSki.ApplyTuning(loose);
            tightSki.ApplyTuning(tight);
            looseSki.Tick(dt);
            tightSki.Tick(dt);
            Check("Loose tuning drifts more than tight tuning at the same grip rating " +
                  $"({looseSki.CurrentDriftSpeed:0.000} vs {tightSki.CurrentDriftSpeed:0.000} m/s)",
                Mathf.Abs(looseSki.CurrentDriftSpeed + 4f * 0.4f * 1.3f) <= 0.001f
                && Mathf.Abs(tightSki.CurrentDriftSpeed + 4f * 0.4f * 0.7f) <= 0.001f);

            // Acceleration: Dash vs Top End over 0.5 s from standstill.
            JetskiController dashSki = tuningDashGO.AddComponent<JetskiController>();
            JetskiController topEndSki = tuningTopEndGO.AddComponent<JetskiController>();
            dashSki.Input = fake;
            topEndSki.Input = fake;
            dashSki.ApplyTuning(dash);
            topEndSki.ApplyTuning(topEnd);
            for (int i = 0; i < 30; i++)
            {
                dashSki.Tick(dt);
                topEndSki.Tick(dt);
            }
            Check("Dash tuning accelerates quicker than Top End " +
                  $"({dashSki.Speed:0.00} vs {topEndSki.Speed:0.00} m/s after 0.5 s)",
                Mathf.Abs(dashSki.Speed - 6f) <= 0.01f
                && Mathf.Abs(topEndSki.Speed - 4f) <= 0.01f);

            // Top speed: Top End vs Dash at power 2 (21.2 m/s baseline, below cap).
            JetskiController speedSki = tuningSpeedGO.AddComponent<JetskiController>();
            speedSki.PowerLevel = 2;
            speedSki.ApplyTuning(topEnd);
            Check("Top End tuning raises the power-2 target above the Dash target " +
                  $"(got {speedSki.CurrentTargetSpeed:0.00} m/s)",
                Mathf.Abs(speedSki.CurrentTargetSpeed - 21.2f * 1.15f) <= 0.01f);
            speedSki.ApplyTuning(dash);
            Check("Dash tuning lowers the power-2 target " +
                  $"(got {speedSki.CurrentTargetSpeed:0.00} m/s)",
                Mathf.Abs(speedSki.CurrentTargetSpeed - 21.2f * 0.85f) <= 0.01f);
            speedSki.PowerLevel = Constants.MaxPower;
            speedSki.ApplyTuning(topEnd);
            Check("Top End tuning at MAX power stays capped at 26 m/s",
                Mathf.Approximately(speedSki.CurrentTargetSpeed, Constants.MaxSpeed));
        }
        finally
        {
            WaterHeight.Settings = null; // don't leak settings into later tests
            UnityEngine.Object.DestroyImmediate(tuningLightGO);
            UnityEngine.Object.DestroyImmediate(tuningHeavyGO);
            UnityEngine.Object.DestroyImmediate(tuningLooseGO);
            UnityEngine.Object.DestroyImmediate(tuningTightGO);
            UnityEngine.Object.DestroyImmediate(tuningDashGO);
            UnityEngine.Object.DestroyImmediate(tuningTopEndGO);
            UnityEngine.Object.DestroyImmediate(tuningSpeedGO);
        }

        // --- Scenario "Save custom tuning": Engine Top End → CUSTOM → restart →
        // same watercraft restores Top End. Restart is simulated with a fresh
        // TuningStore over the same SaveServiceStub (the real SaveService of
        // task 6.4 makes it survive real restarts; assumptions-log 3.4). ---
        SaveServiceStub stub = new SaveServiceStub();
        TuningStore store = new TuningStore(stub);
        Check("Tuning without saved data reads NORMAL",
            store.Load(1).Mode == TuningPresetMode.Normal && store.Load(1).IsNeutral);

        TuningPreset custom = new TuningPreset
        {
            Mode = TuningPresetMode.Custom,
            EngineDashTopEnd = 1f, // Top End
        };
        store.Save(1, custom);
        Check("Save writes a CUSTOM entry under the per-watercraft key",
            stub.ContainsKey(TuningStore.KeyFor(1)));

        TuningStore restarted = new TuningStore(stub); // "restart the game"
        TuningPreset restored = restarted.Load(1);
        Check("Scenario \"Save custom tuning\": Top End is restored for the same watercraft",
            restored.IsCustom
            && Mathf.Approximately(restored.EngineDashTopEnd, 1f)
            && Mathf.Approximately(restored.HandlingLightHeavy, 0.5f)
            && Mathf.Approximately(restored.GripLooseTight, 0.5f));

        // Tuning is per watercraft: saving for 2 leaves 1 untouched.
        restarted.Save(2, new TuningPreset());
        Check("Per-watercraft tuning: watercraft 2 stays NORMAL, watercraft 1 keeps Top End",
            restarted.Load(2).Mode == TuningPresetMode.Normal
            && restarted.Load(1).IsCustom);

        // Missing/corrupt data never crashes and reads NORMAL.
        stub.Save(TuningStore.KeyFor(3), "garbage|data");
        Check("Corrupt save data reads as NORMAL",
            restarted.Load(3).Mode == TuningPresetMode.Normal);
        Check("Never-saved watercraft reads NORMAL",
            restarted.Load(99).Mode == TuningPresetMode.Normal);

        // Full round-trip precision (F3 invariant format).
        TuningPreset roundTrip = new TuningPreset
        {
            Mode = TuningPresetMode.Custom,
            HandlingLightHeavy = 0.123f,
            EngineDashTopEnd = 0.876f,
            GripLooseTight = 0.456f,
        };
        restarted.Save(4, roundTrip);
        TuningPreset loaded = restarted.Load(4);
        Check("CUSTOM axes survive the storage round-trip within 0.001",
            loaded.IsCustom
            && Mathf.Abs(loaded.HandlingLightHeavy - 0.123f) <= 0.001f
            && Mathf.Abs(loaded.EngineDashTopEnd - 0.876f) <= 0.001f
            && Mathf.Abs(loaded.GripLooseTight - 0.456f) <= 0.001f);

        // Reset and null-save semantics.
        restarted.ResetToNormal(1);
        Check("ResetToNormal deletes the entry so the watercraft reads NORMAL",
            !stub.ContainsKey(TuningStore.KeyFor(1))
            && restarted.Load(1).Mode == TuningPresetMode.Normal);
        restarted.Save(5, null);
        Check("Saving null stores NORMAL",
            restarted.Load(5).Mode == TuningPresetMode.Normal);

        // The stub seam itself: ISaveService contract.
        Check("SaveServiceStub Load/Save/Delete/ContainsKey behave as key/value store",
            stub.Load("x") == null && stub.Save("x", "y") && stub.Load("x") == "y"
            && stub.ContainsKey("x") && stub.Delete("x") && !stub.ContainsKey("x")
            && !stub.Delete("x"));
    }

    /// <summary>Checks that the PowerLevel setter clamps to 0..MaxPower.</summary>
    private static bool ClampProbe(JetskiController ski)
    {
        ski.PowerLevel = -3;
        bool low = ski.PowerLevel == 0;
        ski.PowerLevel = Constants.MaxPower + 4;
        bool high = ski.PowerLevel == Constants.MaxPower;
        ski.PowerLevel = 0;
        return low && high;
    }

    /// <summary>Builds a detached WaveSettings with the given design.md §4 values.</summary>
    private static WaveSettings MakeWaveSettings(float waveHeight, float waveFrequency,
        float waveLength, Vector3 origin)
    {
        WaveSettings settings = WaveSettings.CreateDefault();
        settings.WaveHeight = waveHeight;
        settings.WaveFrequency = waveFrequency;
        settings.WaveLength = waveLength;
        settings.WaveOriginPosition = origin;
        return settings;
    }

    /// <summary>
    /// Scenario "Wave and physics agreement": deforms the real mesh with
    /// <paramref name="settings"/> at several times and asserts every vertex's
    /// y equals <c>WaterHeight.Sample(x, z, time)</c> within 0.05 m. The sample
    /// goes through the shared <see cref="WaterHeight.Settings"/> property (the
    /// spec's three-argument signature), which the test points at the same asset
    /// the mesh reads — the coupling contract of design.md Decision 4.
    /// </summary>
    private static void CheckCpuMatchesMesh(WaveRace86LowPolyWater water,
        WaveSettings settings, string label)
    {
        water.Settings = settings;
        WaterHeight.Settings = settings; // same asset on both sides

        float[] times = { 0f, 1.37f, 7.91f };
        foreach (float time in times)
        {
            water.GenerateWaves(time);
            // Read the component's authoritative mesh — the one it assigns to the
            // MeshFilter and renders in play mode. The test must not read
            // meshFilter.mesh here: in batch mode that getter returns a frozen
            // snapshot of the assigned mesh taken at first access (proven by
            // instance-ID diagnostics; see design/assumptions-log.md, task 3.2).
            Mesh mesh = water.GetWaterMesh();
            Vector3[] vertices = mesh.vertices;
            Check($"{label}: mesh has {WaveRace86LowPolyWater.VertexCount} vertices",
                vertices.Length == WaveRace86LowPolyWater.VertexCount);

            float maxDelta = 0f;
            int worstIndex = -1;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 v = vertices[i];
                float cpu = WaterHeight.Sample(v.x, v.z, time);
                float delta = Mathf.Abs(cpu - v.y);
                if (delta > maxDelta)
                {
                    maxDelta = delta;
                    worstIndex = i;
                }
            }

            Check($"{label} at t={time}: CPU height == mesh vertex height within 0.05 m " +
                  $"(max delta {maxDelta:0.000000} m at vertex {worstIndex})",
                maxDelta <= 0.05f);
        }
    }

    /// <summary>Checks a full advancement table value by value and that
    /// AdvancementTable hands out a copy (mutating the result must not leak).</summary>
    private static void CheckAdvancementTable(RaceDifficulty difficulty, int[] expected)
    {
        int[] table = Scoring.AdvancementTable(difficulty);
        Check($"{difficulty} advancement table length == {expected.Length}",
            table.Length == expected.Length);
        if (table.Length != expected.Length)
        {
            return;
        }
        for (int i = 0; i < expected.Length; i++)
        {
            Check($"{difficulty} advancement table[{i}] == {expected[i]}",
                table[i] == expected[i]);
        }
        table[0] = -1;
        Check($"{difficulty} AdvancementTable returns a copy",
            Scoring.AdvancementTable(difficulty)[0] == expected[0]);
    }

    /// <summary>Headless fake input source for MenuNav logic tests.</summary>
    private sealed class FakeInputSource : IInputSource
    {
        public Vector2 Steer { get; set; }
        public Vector2 Navigate { get; set; }
        public bool Trick { get; set; }
        public bool Pause { get; set; }
        public bool Submit { get; set; }
        public bool Cancel { get; set; }
        public bool NextTab { get; set; }
        public bool PrevTab { get; set; }
    }

    // ---------- task 4.3: wave conditions and environment identity ----------

    /// <summary>
    /// Task 4.3: `WaveConditions` (Calm/Normal/Wild amplitude+frequency per
    /// design.md §4, the ranked-record rule from spec "Wave conditions") and
    /// the per-course environment identity from spec "Environment identity"
    /// (every course owns a prop set; the 9 identities stay unique).
    /// </summary>
    private static void CheckWaveConditions()
    {
        // design.md Decision 4 values: amplitude in metres, frequency in Hz.
        Check("WaveConditions Calm == 0.25 m / 0.35 Hz",
            Mathf.Approximately(WaveConditions.Amplitude(WaveCondition.Calm), 0.25f) &&
            Mathf.Approximately(WaveConditions.Frequency(WaveCondition.Calm), 0.35f));
        Check("WaveConditions Normal == 0.5 m / 0.5 Hz (design default)",
            Mathf.Approximately(WaveConditions.Amplitude(WaveCondition.Normal), 0.5f) &&
            Mathf.Approximately(WaveConditions.Frequency(WaveCondition.Normal), 0.5f));
        Check("WaveConditions Wild == 0.9 m / 0.75 Hz",
            Mathf.Approximately(WaveConditions.Amplitude(WaveCondition.Wild), 0.9f) &&
            Mathf.Approximately(WaveConditions.Frequency(WaveCondition.Wild), 0.75f));
        Check("WaveConditions.Default == Normal",
            WaveConditions.Default == WaveCondition.Normal);

        // Spec "Wave conditions": only the default condition's times are ranked.
        Check("Normal (default) times are ranked records",
            WaveConditions.IsRanked(WaveCondition.Normal));
        Check("Calm times are not ranked", !WaveConditions.IsRanked(WaveCondition.Calm));
        Check("Wild times are not ranked", !WaveConditions.IsRanked(WaveCondition.Wild));

        // Apply replaces amplitude/frequency; waveLength and origin stay shared.
        WaveSettings settings = WaveSettings.CreateDefault();
        WaveConditions.Apply(WaveCondition.Wild, settings);
        Check("Apply(Wild) sets 0.9 m / 0.75 Hz on the shared settings",
            Mathf.Approximately(settings.WaveHeight, 0.9f) &&
            Mathf.Approximately(settings.WaveFrequency, 0.75f));
        Check("Apply leaves waveLength and origin untouched",
            settings.WaveLength == 15f && settings.WaveOriginPosition == Vector3.zero);
        WaveConditions.Apply(WaveCondition.Calm, settings);
        Check("Apply(Calm) sets 0.25 m / 0.35 Hz",
            Mathf.Approximately(settings.WaveHeight, 0.25f) &&
            Mathf.Approximately(settings.WaveFrequency, 0.35f));
        WaveConditions.Apply(WaveCondition.Normal, settings);
        Check("Apply(Normal) restores the design default",
            Mathf.Approximately(settings.WaveHeight, 0.5f) &&
            Mathf.Approximately(settings.WaveFrequency, 0.5f));
        bool threwOnNull = false;
        try
        {
            WaveConditions.Apply(WaveCondition.Normal, null);
        }
        catch (ArgumentNullException)
        {
            threwOnNull = true;
        }
        Check("Apply(null) throws ArgumentNullException", threwOnNull);

        // Environment identity (spec "Environment identity"): every course owns
        // a prop set and no two courses share the full identity tuple.
        CourseLibrary.ClearCache();
        IReadOnlyList<CourseDefinition> courses = CourseLibrary.All;
        var propSets = new HashSet<CoursePropSet>();
        bool allAssigned = true;
        foreach (CourseDefinition course in courses)
        {
            if (course == null || course.Environment.PropSet == CoursePropSet.None)
            {
                allAssigned = false;
            }
            else
            {
                propSets.Add(course.Environment.PropSet);
            }
        }
        Check("All 9 courses own a prop set (none unassigned)", allAssigned && courses.Count == 9);
        Check("All 9 prop sets are distinct", propSets.Count == 9);

        try
        {
            CourseValidator.ValidateEnvironmentIdentity(courses);
            Check("CourseValidator accepts the 9 unique environment identities", true);
        }
        catch (Exception e)
        {
            Fail($"CourseValidator accepts the 9 unique environment identities — {e.Message}");
        }

        // Spec scenario "Frost coast look": frost-coast differs visibly from
        // coral-bay (cold sky, pale water tint, ice props vs tropical props).
        CourseDefinition coral = null;
        CourseDefinition frost = null;
        foreach (CourseDefinition course in courses)
        {
            if (course == null)
            {
                continue;
            }
            if (course.CourseId == "coral-bay")
            {
                coral = course;
            }
            else if (course.CourseId == "frost-coast")
            {
                frost = course;
            }
        }
        Check("Frost-coast scenario: coral-bay and frost-coast loaded", coral != null && frost != null);
        if (coral != null && frost != null)
        {
            Check("Frost-coast sky differs from coral-bay",
                frost.Environment.SkyColor != coral.Environment.SkyColor);
            Check("Frost-coast water tint differs from coral-bay",
                frost.Environment.WaterTint != coral.Environment.WaterTint);
            Check("Frost-coast props (Frost) differ from coral-bay props (Tropical)",
                frost.Environment.PropSet == CoursePropSet.Frost &&
                coral.Environment.PropSet == CoursePropSet.Tropical);
        }

        // Rejection: two courses sharing one environment identity.
        if (coral != null)
        {
            CourseDefinition duplicate = CopyCourse(coral);
            duplicate.CourseId = "coral-bay-duplicate";
            duplicate.DisplayName = "Coral Bay Duplicate";
            try
            {
                CourseValidator.ValidateEnvironmentIdentity(
                    new List<CourseDefinition> { coral, duplicate });
                Fail("duplicate environment identity — validator accepted the pair");
            }
            catch (Exception e)
            {
                Check("duplicate environment identity rejected",
                    e.Message.Contains("share the same environment"));
            }

            // Rejection: an unassigned prop set fails the per-course validator.
            CourseDefinition noProps = CopyCourse(coral);
            noProps.Environment.PropSet = CoursePropSet.None;
            CheckCourseRejected("course without a prop set", noProps, "unassigned");
        }
    }

    // ---------- task 4.4: AI opponents ----------

    // Acceptance: a 3-bot roster (Wave Race 64 manual: "three computer
    // controlled opponents"); buoy pass points on the correct side (red → the
    // craft passes right of the buoy, yellow → left) mirroring
    // CourseBuoy.ExpectedSide / RaceState; Normal < Hard < Expert target speeds
    // with the fewest Expert steering mistakes; rubberband ≤ +2 m/s beyond a
    // 100 m player gap, hard-capped at 26 m/s; collision stability scales the
    // disturbance and never changes power; movement never teleports (each step
    // ≤ Speed·dt).
    private static void CheckAiRacers()
    {
        CourseLibrary.ClearCache();
        IReadOnlyList<CourseDefinition> courses = CourseLibrary.All;
        CourseDefinition course = null;
        foreach (CourseDefinition candidate in courses)
        {
            if (candidate.IsLapCourse && candidate.Waypoints.Count >= 3 &&
                candidate.Buoys.Count >= 2)
            {
                course = candidate;
                break;
            }
        }
        Check("AI tests found a lap course with buoys", course != null);
        if (course == null)
        {
            return;
        }

        // Roster: exactly 3 bots, unique ids, Watercraft tag, staggered slots.
        List<AiRacer> roster = AiRacer.CreateRoster(course, RaceDifficulty.Normal);
        Check("AiRacer.OpponentCount == 3", AiRacer.OpponentCount == 3);
        Check("CreateRoster makes 3 bots", roster.Count == 3);
        var ids = new HashSet<int>();
        var slots = new HashSet<Vector3>();
        bool tagged = true;
        foreach (AiRacer racer in roster)
        {
            ids.Add(racer.RacerId);
            slots.Add(racer.Position);
            tagged &= racer.gameObject.CompareTag(Constants.WatercraftTag);
        }
        Check("roster ids are unique", ids.Count == 3);
        Check("roster slots are staggered", slots.Count == 3);
        Check("roster bots carry the Watercraft tag", tagged);
        foreach (AiRacer racer in roster)
        {
            UnityEngine.Object.DestroyImmediate(racer.gameObject);
        }

        // Buoy geometry: pass point on the correct side, and the craft-side
        // measurement at that point matches CourseBuoy.ExpectedSide (the side
        // RaceState counts as correct) for every buoy of the course.
        WaypointFollower follower = new WaypointFollower(course);
        bool geometryOk = true;
        for (int i = 0; i < course.Buoys.Count; i++)
        {
            CourseBuoy buoy = course.Buoys[i];
            Vector2 direction = follower.BuoyTravelDirection(i);
            Vector2 right = WaypointFollower.RightOf(direction);
            Vector2 pass = WaypointFollower.BuoyPassPoint(buoy, direction,
                WaypointFollower.BuoyPassClearance);
            // The pass point sits right of a red buoy and left of a yellow one.
            float offsetSide = Vector2.Dot(pass - buoy.Position, right);
            geometryOk &= buoy.Kind == BuoyKind.Red ? offsetSide > 0f : offsetSide < 0f;
            // A craft AT the pass point measures the buoy on the expected side
            // (same projection as BuoyPassage.SideOfCraft / RegisterPass).
            float lateral = Vector2.Dot(buoy.Position - pass, right);
            BuoySide measured = lateral < 0f ? BuoySide.Left : BuoySide.Right;
            geometryOk &= measured == buoy.ExpectedSide;
        }
        Check("buoy pass points are correct-sided for every buoy (red right, yellow left)",
            geometryOk);

        // Aim point: within BuoyAimRange ahead of the next buoy the follower
        // aims at its pass point instead of the center-line waypoint.
        CourseBuoy first = course.Buoys[0];
        Vector2 firstDir = follower.BuoyTravelDirection(0);
        Vector2 stand = first.Position - firstDir * 20f; // 20 m before the buoy
        follower.Update(stand);
        Vector2 expectedAim = WaypointFollower.BuoyPassPoint(first, firstDir,
            WaypointFollower.BuoyPassClearance);
        Check("aim point switches to the buoy pass point within range",
            Vector2.Distance(follower.TargetPoint, expectedAim) < 1e-3f);

        // Progress wiring: a synthetic correct-side pass through the bot's own
        // follower raises its RaceState power (spec "AI passes a buoy correctly").
        GameObject driverGO = new GameObject("AiDriverTest");
        AiRacer driver = driverGO.AddComponent<AiRacer>();
        driver.Configure(course, RaceDifficulty.Expert, 7, 424242);
        Check("Configure adopts the racer id into RaceState", driver.State.RacerId == 7);
        Vector2 pass0 = WaypointFollower.BuoyPassPoint(first, firstDir,
            WaypointFollower.BuoyPassClearance);
        driver.Follower.Update(pass0);
        Check("correct-side buoy pass raises AI power", driver.State.Power == 1);
        Check("follower counted the pass", driver.Follower.TotalBuoyPasses == 1);

        // Difficulty ordering and the fair-rubberband bounds.
        Check("Normal < Hard < Expert base target speeds",
            AiRacer.NormalTargetSpeed < AiRacer.HardTargetSpeed &&
            AiRacer.HardTargetSpeed < AiRacer.ExpertTargetSpeed);
        Check("Expert base speed equals MaxSpeed (26 m/s)",
            Mathf.Approximately(AiRacer.BaseTargetSpeed(RaceDifficulty.Expert),
                Constants.MaxSpeed));
        Check("rubberband: no bonus at or below a 100 m gap",
            AiRacer.RubberbandBonus(0f) == 0f && AiRacer.RubberbandBonus(100f) == 0f);
        Check("rubberband: linear ramp (150 m gap → +1 m/s)",
            Mathf.Approximately(AiRacer.RubberbandBonus(150f), 1f));
        Check("rubberband: full +2 m/s from a 200 m gap on",
            Mathf.Approximately(AiRacer.RubberbandBonus(200f), 2f) &&
            Mathf.Approximately(AiRacer.RubberbandBonus(1000f), 2f));
        Check("rubberband never pushes the target above 26 m/s",
            AiRacer.ComputeTargetSpeed(RaceDifficulty.Expert, 1000f) <=
                Constants.MaxSpeed + 1e-4f);
        Check("Normal + full bonus is 22 m/s",
            Mathf.Approximately(AiRacer.ComputeTargetSpeed(RaceDifficulty.Normal, 1000f),
                AiRacer.NormalTargetSpeed + AiRacer.RubberbandMaxBonus));

        // No teleporting: 10 s of Expert ticking with a full rubberband bonus —
        // every step (and the returned distance) is ≤ Speed·dt, speed and target
        // stay ≤ 26 m/s, and the bot actually moves.
        float dt = 1f / 60f;
        driver.UpdatePlayerGap(500f);
        Vector3 last = driver.Position;
        bool noTeleport = true;
        bool capped = true;
        float travelled = 0f;
        for (int i = 0; i < 600; i++)
        {
            float returned = driver.Tick(dt);
            float step = Vector3.Distance(last, driver.Position);
            noTeleport &= returned <= driver.Speed * dt + 1e-4f &&
                          step <= driver.Speed * dt + 1e-4f;
            capped &= driver.Speed <= Constants.MaxSpeed + 1e-4f &&
                      driver.TargetSpeed <= Constants.MaxSpeed + 1e-4f;
            travelled += step;
            last = driver.Position;
        }
        Check("AI movement never teleports (step ≤ Speed·dt)", noTeleport);
        Check("AI speed and target stay ≤ 26 m/s under full rubberband", capped);
        Check("AI bot actually moves", travelled > 10f);
        UnityEngine.Object.DestroyImmediate(driverGO);

        // Collision stability: identical hits disturb a rating-1 bot more than a
        // rating-5 bot, and never change power.
        GameObject wobblyGO = new GameObject("AiWobbly");
        GameObject steadyGO = new GameObject("AiSteady");
        AiRacer wobbly = wobblyGO.AddComponent<AiRacer>();
        AiRacer steady = steadyGO.AddComponent<AiRacer>();
        wobbly.Configure(course, RaceDifficulty.Normal, 11, 555);
        steady.Configure(course, RaceDifficulty.Normal, 12, 555);
        wobbly.CollisionStabilityRating = 1;
        steady.CollisionStabilityRating = 5;
        for (int i = 0; i < 120; i++) // 2 s: both accelerate to the same speed
        {
            wobbly.Tick(dt);
            steady.Tick(dt);
        }
        Check("identical seeds reach identical speeds",
            Mathf.Approximately(wobbly.Speed, steady.Speed));
        int powerBefore = wobbly.State.Power;
        Vector2 hit = new Vector2(1f, 0f);
        wobbly.ApplyCollisionImpact(hit, 4f);
        steady.ApplyCollisionImpact(hit, 4f);
        Check("stability 5 loses less speed than stability 1",
            steady.Speed > wobbly.Speed);
        Check("collision never changes power",
            wobbly.State.Power == powerBefore && steady.State.Power == powerBefore);
        Check("DisturbanceScale ordered (1 > 5)",
            AiRacer.DisturbanceScale(1) > AiRacer.DisturbanceScale(5));
        UnityEngine.Object.DestroyImmediate(wobblyGO);
        UnityEngine.Object.DestroyImmediate(steadyGO);

        // Mistake model: rates strictly ordered, wander inside the pass
        // clearance (a mistake can never flip a buoy side), and a seeded 600 s
        // run shows Expert wandering less than Normal.
        Check("mistake rates ordered Normal > Hard > Expert",
            AiRacer.MistakeRateNormalPerSec > AiRacer.MistakeRateHardPerSec &&
            AiRacer.MistakeRateHardPerSec > AiRacer.MistakeRateExpertPerSec);
        Check("wander stays inside the buoy pass clearance",
            AiRacer.WanderMagnitudeMeters < WaypointFollower.BuoyPassClearance);
        int normalWanders = CountAiWanders(course, RaceDifficulty.Normal, 1234);
        int expertWanders = CountAiWanders(course, RaceDifficulty.Expert, 1234);
        Check("Expert makes fewer steering mistakes than Normal (seeded run)",
            expertWanders < normalWanders);
    }

    /// <summary>Counts wander starts of one AI bot over 600 simulated seconds
    /// (0.1 s ticks); used to compare the per-difficulty mistake rates.</summary>
    private static int CountAiWanders(CourseDefinition course, RaceDifficulty difficulty,
        int seed)
    {
        GameObject go = new GameObject("AiWanderTest");
        AiRacer racer = go.AddComponent<AiRacer>();
        racer.Configure(course, difficulty, 21, seed);
        int starts = 0;
        bool wasActive = false;
        for (int i = 0; i < 6000; i++)
        {
            racer.Tick(0.1f);
            bool active = racer.WanderActive;
            if (active && !wasActive)
            {
                starts++;
            }
            wasActive = active;
        }
        UnityEngine.Object.DestroyImmediate(go);
        return starts;
    }

    // ---------- task 4.5: course orientation variants ----------

    // Acceptance (specs/courses-and-water "Course orientation variants"):
    // - Standard is an identical deep copy (source asset never modified);
    // - Mirrored negates X on waypoints, buoys, boundary, land, obstacles,
    //   wave zones, wave origin/wind and gate — kinds/order unchanged;
    // - Reversed keeps the gate anchored at Waypoints[0], re-points the gate
    //   along the new first leg, reverses waypoint/buoy order with Red/Yellow
    //   kinds swapped, leaves world geometry (boundary/land/obstacles/zones/
    //   wave origin/wind) as authored;
    // - MirroredReversed = mirror first, then reverse;
    // - every transformed copy of every asset still passes CourseValidator;
    // - CourseLibrary.Get(id, variant) caches the transformed copies and
    //   returns the shared asset for Standard.
    private static void CheckOrientationVariants()
    {
        CourseLibrary.ClearCache();
        IReadOnlyList<CourseDefinition> courses = CourseLibrary.All;
        Check("CourseLibrary loads all 9 course assets", courses.Count == 9);

        CourseVariant[] variants =
        {
            CourseVariant.Standard,
            CourseVariant.Mirrored,
            CourseVariant.Reversed,
            CourseVariant.MirroredReversed,
        };

        foreach (CourseDefinition course in courses)
        {
            string id = course.CourseId;
            CourseDefinition standard = course.ApplyOrientation(CourseVariant.Standard);
            CourseDefinition mirrored = course.ApplyOrientation(CourseVariant.Mirrored);
            CourseDefinition reversed = course.ApplyOrientation(CourseVariant.Reversed);
            CourseDefinition combined = course.ApplyOrientation(CourseVariant.MirroredReversed);

            // Standard: identical geometry, independent instance, source intact.
            Check($"'{id}' Standard is an identical deep copy",
                  standard != null && !ReferenceEquals(standard, course) &&
                  SameGeometry(course, standard));
            Check($"'{id}' Standard copy does not mutate the source",
                  SameGeometry(course, course.ApplyOrientation(CourseVariant.Standard)));

            // Mirrored: X flipped everywhere, kinds/order/radii unchanged.
            Check($"'{id}' Mirrored flips X on all geometry",
                  mirrored != null && IsMirrorOf(course, mirrored));

            // Reversed: gate anchored, traversal flipped, kinds swapped.
            Check($"'{id}' Reversed keeps the gate and flips traversal",
                  reversed != null && IsReverseOf(course, reversed));
            Check($"'{id}' Reversed resets BestLapSeconds", reversed.BestLapSeconds == 0f);
            Check($"'{id}' Mirrored resets BestLapSeconds", mirrored.BestLapSeconds == 0f);

            // MirroredReversed = mirror first, then reverse: combined must be
            // the X-mirror of the reversed copy (same order/kinds, flipped X).
            Check($"'{id}' MirroredReversed = mirror + reverse",
                  combined != null && IsMirrorOf(reversed, combined));

            // All four variants stay validatable by the asset gate.
            foreach (CourseVariant variant in variants)
            {
                try
                {
                    CourseValidator.ValidateForSelfTest(
                        course.ApplyOrientation(variant),
                        new HashSet<string>(StringComparer.Ordinal));
                    Check($"'{id}' {variant} passes CourseValidator", true);
                }
                catch (Exception e)
                {
                    Fail($"'{id}' {variant} passes CourseValidator — {e.Message}");
                }
            }
        }

        // CourseLibrary variant cache (design.md Decision 11).
        CourseDefinition coral = CourseLibrary.Get("coral-bay");
        Check("Get(id, Standard) returns the shared asset",
              ReferenceEquals(CourseLibrary.Get("coral-bay", CourseVariant.Standard), coral));
        CourseDefinition cachedMirrored = CourseLibrary.Get("coral-bay", CourseVariant.Mirrored);
        Check("Get(id, Mirrored) is a cached X-flipped copy",
              cachedMirrored != null && !ReferenceEquals(cachedMirrored, coral) &&
              ReferenceEquals(cachedMirrored, CourseLibrary.Get("coral-bay", CourseVariant.Mirrored)) &&
              IsMirrorOf(coral, cachedMirrored));
        CourseDefinition cachedReversed = CourseLibrary.Get("coral-bay", CourseVariant.Reversed);
        Check("Get(id, Reversed) is a cached reversed copy",
              cachedReversed != null &&
              ReferenceEquals(cachedReversed, CourseLibrary.Get("coral-bay", CourseVariant.Reversed)) &&
              IsReverseOf(coral, cachedReversed));
        Check("Get(unknown id, variant) is null",
              CourseLibrary.Get("no-such-course", CourseVariant.Reversed) == null);
    }

    // Full-geometry equality (waypoints, buoys, boundary, land, obstacles,
    // wave zones, wave origin/wind, gate). Used for the Standard copy check.
    private static bool SameGeometry(CourseDefinition a, CourseDefinition b)
    {
        if (a.Waypoints.Count != b.Waypoints.Count ||
            a.Buoys.Count != b.Buoys.Count ||
            a.BoundaryPolygon.Count != b.BoundaryPolygon.Count ||
            a.LandPolygons.Count != b.LandPolygons.Count ||
            a.Obstacles.Count != b.Obstacles.Count ||
            a.WaveZones.Count != b.WaveZones.Count)
        {
            return false;
        }
        for (int i = 0; i < a.Waypoints.Count; i++)
        {
            if (a.Waypoints[i] != b.Waypoints[i]) return false;
        }
        for (int i = 0; i < a.Buoys.Count; i++)
        {
            if (a.Buoys[i].Kind != b.Buoys[i].Kind || a.Buoys[i].Position != b.Buoys[i].Position)
            {
                return false;
            }
        }
        for (int i = 0; i < a.BoundaryPolygon.Count; i++)
        {
            if (a.BoundaryPolygon[i] != b.BoundaryPolygon[i]) return false;
        }
        for (int i = 0; i < a.LandPolygons.Count; i++)
        {
            if (a.LandPolygons[i].Points.Count != b.LandPolygons[i].Points.Count) return false;
            for (int j = 0; j < a.LandPolygons[i].Points.Count; j++)
            {
                if (a.LandPolygons[i].Points[j] != b.LandPolygons[i].Points[j]) return false;
            }
        }
        for (int i = 0; i < a.Obstacles.Count; i++)
        {
            if (a.Obstacles[i].Kind != b.Obstacles[i].Kind ||
                a.Obstacles[i].Position != b.Obstacles[i].Position ||
                a.Obstacles[i].Radius != b.Obstacles[i].Radius)
            {
                return false;
            }
        }
        for (int i = 0; i < a.WaveZones.Count; i++)
        {
            if (a.WaveZones[i].Kind != b.WaveZones[i].Kind ||
                a.WaveZones[i].Label != b.WaveZones[i].Label ||
                !Mathf.Approximately(a.WaveZones[i].AmplitudeScale, b.WaveZones[i].AmplitudeScale) ||
                a.WaveZones[i].Polygon.Count != b.WaveZones[i].Polygon.Count)
            {
                return false;
            }
            for (int j = 0; j < a.WaveZones[i].Polygon.Count; j++)
            {
                if (a.WaveZones[i].Polygon[j] != b.WaveZones[i].Polygon[j]) return false;
            }
        }
        return a.WaveOrigin == b.WaveOrigin &&
               a.WindDirection == b.WindDirection &&
               a.StartGatePosition == b.StartGatePosition &&
               a.StartGateDirection == b.StartGateDirection;
    }

    // True when dst is src with X negated on every point (waypoints, buoys,
    // boundary, land, obstacles, wave zones, wave origin, wind, gate) while
    // kinds, order, radii and amplitude scales stay unchanged.
    private static bool IsMirrorOf(CourseDefinition src, CourseDefinition dst)
    {
        if (src.Waypoints.Count != dst.Waypoints.Count ||
            src.Buoys.Count != dst.Buoys.Count ||
            src.BoundaryPolygon.Count != dst.BoundaryPolygon.Count ||
            src.LandPolygons.Count != dst.LandPolygons.Count ||
            src.Obstacles.Count != dst.Obstacles.Count ||
            src.WaveZones.Count != dst.WaveZones.Count)
        {
            return false;
        }
        for (int i = 0; i < src.Waypoints.Count; i++)
        {
            if (dst.Waypoints[i].x != -src.Waypoints[i].x || dst.Waypoints[i].y != src.Waypoints[i].y)
            {
                return false;
            }
        }
        for (int i = 0; i < src.Buoys.Count; i++)
        {
            if (dst.Buoys[i].Kind != src.Buoys[i].Kind ||
                dst.Buoys[i].Position.x != -src.Buoys[i].Position.x ||
                dst.Buoys[i].Position.y != src.Buoys[i].Position.y)
            {
                return false;
            }
        }
        for (int i = 0; i < src.BoundaryPolygon.Count; i++)
        {
            if (dst.BoundaryPolygon[i].x != -src.BoundaryPolygon[i].x ||
                dst.BoundaryPolygon[i].y != src.BoundaryPolygon[i].y)
            {
                return false;
            }
        }
        for (int i = 0; i < src.LandPolygons.Count; i++)
        {
            if (src.LandPolygons[i].Points.Count != dst.LandPolygons[i].Points.Count) return false;
            for (int j = 0; j < src.LandPolygons[i].Points.Count; j++)
            {
                if (dst.LandPolygons[i].Points[j].x != -src.LandPolygons[i].Points[j].x ||
                    dst.LandPolygons[i].Points[j].y != src.LandPolygons[i].Points[j].y)
                {
                    return false;
                }
            }
        }
        for (int i = 0; i < src.Obstacles.Count; i++)
        {
            if (dst.Obstacles[i].Position.x != -src.Obstacles[i].Position.x ||
                dst.Obstacles[i].Position.y != src.Obstacles[i].Position.y ||
                dst.Obstacles[i].Radius != src.Obstacles[i].Radius)
            {
                return false;
            }
        }
        for (int i = 0; i < src.WaveZones.Count; i++)
        {
            if (dst.WaveZones[i].Kind != src.WaveZones[i].Kind ||
                dst.WaveZones[i].Label != src.WaveZones[i].Label ||
                !Mathf.Approximately(dst.WaveZones[i].AmplitudeScale, src.WaveZones[i].AmplitudeScale) ||
                src.WaveZones[i].Polygon.Count != dst.WaveZones[i].Polygon.Count)
            {
                return false;
            }
            for (int j = 0; j < src.WaveZones[i].Polygon.Count; j++)
            {
                if (dst.WaveZones[i].Polygon[j].x != -src.WaveZones[i].Polygon[j].x ||
                    dst.WaveZones[i].Polygon[j].y != src.WaveZones[i].Polygon[j].y)
                {
                    return false;
                }
            }
        }
        return dst.WaveOrigin.x == -src.WaveOrigin.x && dst.WaveOrigin.y == src.WaveOrigin.y &&
               dst.WindDirection.x == -src.WindDirection.x && dst.WindDirection.y == src.WindDirection.y &&
               dst.StartGatePosition.x == -src.StartGatePosition.x &&
               dst.StartGatePosition.y == src.StartGatePosition.y &&
               dst.StartGateDirection.x == -src.StartGateDirection.x &&
               dst.StartGateDirection.y == src.StartGateDirection.y;
    }

    // True when dst drives src backwards: the gate stays anchored at
    // Waypoints[0] and the gate direction re-points along the new first leg;
    // waypoints follow newW[i] = W[(n − i) mod n]; buoys are re-ordered with
    // Red/Yellow kinds swapped; world geometry (boundary, land, obstacles,
    // wave zones, wave origin, wind) stays as authored.
    private static bool IsReverseOf(CourseDefinition src, CourseDefinition dst)
    {
        int n = src.Waypoints.Count;
        if (dst.Waypoints.Count != n) return false;
        for (int i = 0; i < n; i++)
        {
            if (dst.Waypoints[i] != src.Waypoints[(n - i) % n]) return false;
        }
        if (dst.StartGatePosition != src.StartGatePosition) return false;
        if (n >= 2)
        {
            Vector2 firstLeg = (dst.Waypoints[1] - dst.Waypoints[0]).normalized;
            if (Vector2.Angle(dst.StartGateDirection.normalized, firstLeg) > 0.5f) return false;
        }

        int m = src.Buoys.Count;
        if (dst.Buoys.Count != m) return false;
        for (int j = 0; j < m; j++)
        {
            CourseBuoy source = src.Buoys[m - 1 - j];
            BuoyKind swapped = source.Kind == BuoyKind.Red ? BuoyKind.Yellow : BuoyKind.Red;
            if (dst.Buoys[j].Kind != swapped || dst.Buoys[j].Position != source.Position)
            {
                return false;
            }
        }

        // World geometry as authored (no mirroring on Reversed).
        if (src.BoundaryPolygon.Count != dst.BoundaryPolygon.Count) return false;
        for (int i = 0; i < src.BoundaryPolygon.Count; i++)
        {
            if (src.BoundaryPolygon[i] != dst.BoundaryPolygon[i]) return false;
        }
        if (src.LandPolygons.Count != dst.LandPolygons.Count) return false;
        for (int i = 0; i < src.LandPolygons.Count; i++)
        {
            if (src.LandPolygons[i].Points.Count != dst.LandPolygons[i].Points.Count) return false;
            for (int j = 0; j < src.LandPolygons[i].Points.Count; j++)
            {
                if (src.LandPolygons[i].Points[j] != dst.LandPolygons[i].Points[j]) return false;
            }
        }
        if (src.Obstacles.Count != dst.Obstacles.Count) return false;
        for (int i = 0; i < src.Obstacles.Count; i++)
        {
            if (src.Obstacles[i].Kind != dst.Obstacles[i].Kind ||
                src.Obstacles[i].Position != dst.Obstacles[i].Position ||
                src.Obstacles[i].Radius != dst.Obstacles[i].Radius)
            {
                return false;
            }
        }
        if (src.WaveZones.Count != dst.WaveZones.Count) return false;
        for (int i = 0; i < src.WaveZones.Count; i++)
        {
            if (src.WaveZones[i].Kind != dst.WaveZones[i].Kind ||
                src.WaveZones[i].Label != dst.WaveZones[i].Label ||
                !Mathf.Approximately(src.WaveZones[i].AmplitudeScale, dst.WaveZones[i].AmplitudeScale) ||
                src.WaveZones[i].Polygon.Count != dst.WaveZones[i].Polygon.Count)
            {
                return false;
            }
            for (int j = 0; j < src.WaveZones[i].Polygon.Count; j++)
            {
                if (src.WaveZones[i].Polygon[j] != dst.WaveZones[i].Polygon[j]) return false;
            }
        }
        return src.WaveOrigin == dst.WaveOrigin && src.WindDirection == dst.WindDirection;
    }

    // ---------- task 4.2: course validation gate ----------

    // Acceptance: every generated course asset passes CourseValidator (safety
    // radius, buoy passage lanes, closed Course Out boundary, structure).
    // Rejection: broken copies of coral-bay — the course authored without
    // obstacles, so obstacle/boundary rules are the only thing under test.
    private static void CheckCourseValidator()
    {
        CourseLibrary.ClearCache();
        IReadOnlyList<CourseDefinition> courses = CourseLibrary.All;
        Check("CourseLibrary loads all 9 course assets", courses.Count == 9);

        // Gate fix (g4): land polygons must survive the asset YAML round-trip.
        // Unity 6000.3.31f1 silently drops List<List<Vector2>> fields — the old
        // LandPolygons shape — so every land rule below ran against empty lists
        // and the 9 assets shipped with zero land. LandPolygons is now a
        // List<LandPolygon> wrapper; these checks run on the assets as loaded
        // from disk and fail if the serializer ever drops the field again.
        // design/course-layouts.md gives every course a "Land:" description and
        // the spec requires islands for the open dolphin-park area.
        int landPolygons = 0;
        bool everyCourseHasLand = courses.Count == 9;
        CourseDefinition dolphinPark = null;
        foreach (CourseDefinition course in courses)
        {
            if (course == null)
            {
                everyCourseHasLand = false;
                continue;
            }
            if (course.LandPolygons.Count == 0)
            {
                everyCourseHasLand = false;
            }
            foreach (LandPolygon poly in course.LandPolygons)
            {
                if (poly == null || poly.Points.Count < 3)
                {
                    everyCourseHasLand = false;
                }
            }
            landPolygons += course.LandPolygons.Count;
            if (course.CourseId == "dolphin-park")
            {
                dolphinPark = course;
            }
        }
        Check("All 9 assets on disk carry land polygons (YAML round-trip)", everyCourseHasLand);
        Check("Land polygons total ≥ 20 across the 9 assets", landPolygons >= 20);
        Check("dolphin-park carries ≥ 2 land polygons (islands, spec 'Open practice and stunt area')",
              dolphinPark != null && dolphinPark.LandPolygons.Count >= 2);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (CourseDefinition course in courses)
        {
            string id = course != null ? course.CourseId : "<null>";
            try
            {
                CourseValidator.ValidateForSelfTest(course, seen);
                Check($"Course '{id}' passes CourseValidator", true);
            }
            catch (Exception e)
            {
                Fail($"Course '{id}' passes CourseValidator — {e.Message}");
            }
        }

        CourseDefinition baseCourse = null;
        foreach (CourseDefinition course in courses)
        {
            if (course != null && course.CourseId == "coral-bay")
            {
                baseCourse = course;
            }
        }
        if (baseCourse == null)
        {
            Fail("coral-bay asset missing — cannot build validator rejection fixtures");
            return;
        }

        // (a) an obstacle sitting on a buoy's passage lane is rejected. The lane
        // axis passes through the buoy's projection on its nearest center-line
        // leg; an obstacle there is far from every buoy (buoys sit 12 m off the
        // line) so only the lane rule can fire.
        CourseBuoy probe = baseCourse.Buoys[0];
        Vector2 laneAxis = ClosestCenterLinePoint(probe.Position, baseCourse.Waypoints);
        Check("lane fixture: probe point ≥ 8 m from every waypoint and buoy",
              MinDistance(laneAxis, baseCourse.Waypoints) >= 8f &&
              MinDistance(laneAxis, baseCourse.Buoys) >= 8f);
        CourseDefinition inLane = CopyCourse(baseCourse);
        inLane.Obstacles.Add(new CourseObstacle
        {
            Kind = ObstacleKind.Rock,
            Position = laneAxis,
            Radius = 2.5f,
        });
        CheckCourseRejected("obstacle inside a buoy passage lane", inLane, "overlaps the passage lane");

        // (b) an obstacle inside the 6 m safety radius of a buoy is rejected
        // (radius check runs before the lane check).
        CourseDefinition tooClose = CopyCourse(baseCourse);
        tooClose.Obstacles.Add(new CourseObstacle
        {
            Kind = ObstacleKind.Mine,
            Position = probe.Position + new Vector2(3f, 0f),
            Radius = 2f,
        });
        CheckCourseRejected("obstacle inside the buoy safety radius", tooClose, "safety radius");

        // (c) a self-intersecting boundary is rejected. This bowtie has a
        // non-zero enclosed area (600 m²), so the intersection rule — not the
        // area rule — is what fires.
        CourseDefinition bowtie = CopyCourse(baseCourse);
        bowtie.BoundaryPolygon = new List<Vector2>
        {
            new Vector2(0f, 0f),
            new Vector2(100f, 90f),
            new Vector2(120f, 0f),
            new Vector2(0f, 100f),
        };
        CheckCourseRejected("self-intersecting boundary polygon", bowtie, "intersect");

        // (d) a boundary with a zero-length edge is rejected.
        CourseDefinition degenerate = CopyCourse(baseCourse);
        degenerate.BoundaryPolygon.Insert(2, degenerate.BoundaryPolygon[2]);
        CheckCourseRejected("boundary polygon with a zero-length edge", degenerate, "zero-length edge");
    }

    // Task 4.6 — difficulty variants (specs/courses-and-water/spec.md
    // "Difficulty layout variants"): every championship course carries a Hard
    // variant that differs in all three ways — extra obstacles, a different
    // buoy passing line/sequence and a higher AI target speed — and both
    // variants stay validatable by CourseValidator. The Hard data lives on
    // the same asset (Hard* fields) and is applied via ApplyDifficulty;
    // CourseLibrary.Get(id, difficulty) caches the runtime copies; the open
    // practice area (dolphin-park) carries no Hard variant.
    private static void CheckDifficultyVariants()
    {
        CourseLibrary.ClearCache();
        IReadOnlyList<CourseDefinition> courses = CourseLibrary.All;
        Check("CourseLibrary loads all 9 course assets", courses.Count == 9);

        foreach (CourseDefinition course in courses)
        {
            string id = course.CourseId;

            if (!course.IsLapCourse)
            {
                Check($"{id}: open area carries no Hard variant", !course.HasDifficultyVariant);
                continue;
            }

            // --- Hard data authored on the asset ---
            Check($"{id}: carries a Hard variant", course.HasDifficultyVariant);
            Check($"{id}: Hard waypoints match the Normal count",
                course.HardWaypoints.Count == course.Waypoints.Count && course.HardWaypoints.Count >= 3);
            Check($"{id}: both lines share the gate waypoint",
                course.HardWaypoints.Count > 0 && course.HardWaypoints[0] == course.Waypoints[0]);

            // (1) extra obstacles: Hard = Normal set + extra cluster.
            Check($"{id}: Hard has more obstacles than Normal",
                course.HardObstacles.Count > course.Obstacles.Count);
            bool keepsNormal = true;
            foreach (CourseObstacle o in course.Obstacles)
            {
                bool found = false;
                foreach (CourseObstacle h in course.HardObstacles)
                {
                    if (h.Kind == o.Kind && h.Radius == o.Radius && (h.Position - o.Position).sqrMagnitude < 1e-6f)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    keepsNormal = false;
                    break;
                }
            }
            Check($"{id}: Hard keeps every Normal obstacle", keepsNormal);

            // (2) different buoy line/sequence: re-sampled on the Hard line,
            //     valid count (≥ 6, even) and positions differ from Normal.
            Check($"{id}: Hard buoy count is valid (≥ 6, even)",
                course.HardBuoys.Count >= 6 && course.HardBuoys.Count % 2 == 0);
            bool lineDiffers = false;
            for (int i = 1; i < course.Waypoints.Count; i++)
            {
                if ((course.HardWaypoints[i] - course.Waypoints[i]).sqrMagnitude > 1e-4f)
                {
                    lineDiffers = true;
                    break;
                }
            }
            Check($"{id}: Hard racing line differs from Normal", lineDiffers);
            bool buoysDiffer = false;
            foreach (CourseBuoy h in course.HardBuoys)
            {
                bool same = false;
                foreach (CourseBuoy n in course.Buoys)
                {
                    if ((h.Position - n.Position).sqrMagnitude < 1e-4f)
                    {
                        same = true;
                        break;
                    }
                }
                if (!same)
                {
                    buoysDiffer = true;
                    break;
                }
            }
            Check($"{id}: Hard buoy sequence differs from Normal", buoysDiffer);

            // (3) higher AI target speed.
            Check($"{id}: Hard AI speed modifier above Normal",
                course.HardAiSpeedModifier > course.NormalAiSpeedModifier);

            // --- both variants pass CourseValidator (spec requirement) ---
            try
            {
                CourseValidator.ValidateForSelfTest(course, new HashSet<string>(StringComparer.Ordinal));
                Check($"{id}: Normal variant passes CourseValidator", true);
            }
            catch (Exception e)
            {
                Fail($"{id}: Normal variant rejected by CourseValidator — {e.Message}");
            }

            CourseDefinition hard = course.ApplyDifficulty(DifficultyVariant.Hard);
            Check($"{id}: ApplyDifficulty(Hard) swaps in the Hard data",
                hard.Waypoints.Count == course.HardWaypoints.Count &&
                hard.Buoys.Count == course.HardBuoys.Count &&
                hard.Obstacles.Count == course.HardObstacles.Count &&
                Mathf.Approximately(hard.AiSpeedModifier, course.HardAiSpeedModifier));
            Check($"{id}: Hard gate stays on the shared waypoint",
                (hard.StartGatePosition - hard.Waypoints[0]).sqrMagnitude < 1e-6f);
            Check($"{id}: Hard copy resets the best-lap record", hard.BestLapSeconds == 0f);
            try
            {
                CourseValidator.ValidateForSelfTest(hard, new HashSet<string>(StringComparer.Ordinal));
                Check($"{id}: Hard variant passes CourseValidator", true);
            }
            catch (Exception e)
            {
                Fail($"{id}: Hard variant rejected by CourseValidator — {e.Message}");
            }
        }

        // CourseLibrary.Get(id, difficulty): Normal returns the shared asset,
        // Hard returns a cached runtime copy; unknown ids stay null.
        CourseDefinition shared = CourseLibrary.Get("coral-bay");
        CourseDefinition normalCopy = CourseLibrary.Get("coral-bay", DifficultyVariant.Normal);
        Check("Get(id, Normal) returns the shared asset", ReferenceEquals(normalCopy, shared));
        CourseDefinition hardCopy = CourseLibrary.Get("coral-bay", DifficultyVariant.Hard);
        Check("Get(id, Hard) returns a runtime copy, cached per (id, difficulty)",
            hardCopy != null && !ReferenceEquals(hardCopy, shared) &&
            ReferenceEquals(hardCopy, CourseLibrary.Get("coral-bay", DifficultyVariant.Hard)));
        Check("Get(id, Hard) applies the Hard obstacle set and AI speed",
            hardCopy != null &&
            hardCopy.Obstacles.Count > shared.Obstacles.Count &&
            Mathf.Approximately(hardCopy.AiSpeedModifier, hardCopy.HardAiSpeedModifier));
        CourseDefinition openHard = CourseLibrary.Get("dolphin-park", DifficultyVariant.Hard);
        Check("Get(id, Hard) on the open area falls back to Normal geometry",
            openHard != null && openHard.Waypoints.Count == 0 && openHard.Buoys.Count == 0);
        Check("Get(unknown, Hard) stays null",
            CourseLibrary.Get("no-such-course", DifficultyVariant.Hard) == null);
    }

    // Runs the validator on a broken course and asserts the expected rule fires.
    private static void CheckCourseRejected(string description, CourseDefinition broken,
                                            string expectedFragment)
    {
        try
        {
            CourseValidator.ValidateForSelfTest(broken, new HashSet<string>(StringComparer.Ordinal));
            Fail($"{description} — validator accepted the broken course");
        }
        catch (Exception e)
        {
            bool ok = e.Message.Contains(expectedFragment);
            if (!ok)
            {
                Debug.LogError($"WaveRace86SelfTest: {description} threw an unexpected message: {e.Message}");
            }
            Check($"{description} rejected ({expectedFragment})", ok);
        }
    }

    // Deep copy of a course asset so fixtures never touch the loaded instance.
    private static CourseDefinition CopyCourse(CourseDefinition source)
    {
        CourseDefinition copy = ScriptableObject.CreateInstance<CourseDefinition>();
        copy.CourseId = source.CourseId;
        copy.DisplayName = source.DisplayName;
        copy.IsLapCourse = source.IsLapCourse;
        copy.Waypoints = new List<Vector2>(source.Waypoints);
        copy.Buoys = new List<CourseBuoy>(source.Buoys);
        copy.BoundaryPolygon = new List<Vector2>(source.BoundaryPolygon);
        copy.LandPolygons = source.LandPolygons
            .Select(l => new LandPolygon { Points = new List<Vector2>(l.Points) })
            .ToList();
        copy.Obstacles = new List<CourseObstacle>(source.Obstacles);
        copy.WavePreset = source.WavePreset;
        copy.WaveOrigin = source.WaveOrigin;
        copy.WindDirection = source.WindDirection;
        copy.WaveZones = source.WaveZones
            .Select(z => { z.Polygon = new List<Vector2>(z.Polygon); return z; })
            .ToList();
        copy.StartGatePosition = source.StartGatePosition;
        copy.StartGateDirection = source.StartGateDirection;
        copy.BestLapSeconds = source.BestLapSeconds;
        copy.Environment = source.Environment;
        copy.HardWaypoints = new List<Vector2>(source.HardWaypoints);
        copy.HardBuoys = new List<CourseBuoy>(source.HardBuoys);
        copy.HardObstacles = new List<CourseObstacle>(source.HardObstacles);
        copy.NormalAiSpeedModifier = source.NormalAiSpeedModifier;
        copy.HardAiSpeedModifier = source.HardAiSpeedModifier;
        copy.AiSpeedModifier = source.AiSpeedModifier;
        return copy;
    }

    // Closest point of the closed center-line loop to p (same projection as
    // CourseValidator.GetBuoyLane).
    private static Vector2 ClosestCenterLinePoint(Vector2 p, List<Vector2> waypoints)
    {
        Vector2 best = waypoints[0];
        float bestSqr = float.MaxValue;
        int n = waypoints.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = waypoints[i];
            Vector2 b = waypoints[(i + 1) % n];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            Vector2 closest = a + ab * t;
            float sqr = (p - closest).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = closest;
            }
        }
        return best;
    }

    private static float MinDistance(Vector2 p, List<Vector2> points)
    {
        float min = float.MaxValue;
        foreach (Vector2 q in points)
        {
            min = Mathf.Min(min, Vector2.Distance(p, q));
        }
        return min;
    }

    private static float MinDistance(Vector2 p, List<CourseBuoy> buoys)
    {
        float min = float.MaxValue;
        foreach (CourseBuoy b in buoys)
        {
            min = Mathf.Min(min, Vector2.Distance(p, b.Position));
        }
        return min;
    }

    /// <summary>
    /// Task 6.2: the pure HUD rules in RaceHudFormat — time/speed/gap/ordinal
    /// formatting, X-mark misses, the 5-segment MAX POWER band, the 8 m Course
    /// Out guide-arrow visibility, nearest-valid-course-point geometry, live
    /// order and the closest-opponent-behind indicator.
    /// </summary>
    private static void CheckRaceHud()
    {
        // FormatLapTime: "mm:ss.ff" (assumptions-log 6.2), invalid reads dashes.
        Check("FormatLapTime(0) == 00:00.00", RaceHudFormat.FormatLapTime(0f) == "00:00.00");
        Check("FormatLapTime(83.45) == 01:23.45", RaceHudFormat.FormatLapTime(83.45f) == "01:23.45");
        Check("FormatLapTime(65.5) == 01:05.50", RaceHudFormat.FormatLapTime(65.5f) == "01:05.50");
        Check("FormatLapTime(3671.25) == 61:11.25", RaceHudFormat.FormatLapTime(3671.25f) == "61:11.25");
        Check("FormatLapTime(-1) == --:--.--", RaceHudFormat.FormatLapTime(-1f) == "--:--.--");

        // FormatSpeed: integer km/h, floored so it never overstates (assumptions-log 6.2).
        Check("FormatSpeed(18 m/s) == 64", RaceHudFormat.FormatSpeed(18f) == "64");
        Check("FormatSpeed(26 m/s) == 93", RaceHudFormat.FormatSpeed(26f) == "93");
        Check("FormatSpeed(0) == 0", RaceHudFormat.FormatSpeed(0f) == "0");
        Check("FormatSpeed(-3) == 0", RaceHudFormat.FormatSpeed(-3f) == "0");

        // Power meter: 5 segments, MAX POWER at level 5 (spec "Power meter MAX state").
        Check("PowerSegmentCount clamps low", RaceHudFormat.PowerSegmentCount(-2) == 0);
        Check("PowerSegmentCount(3) == 3", RaceHudFormat.PowerSegmentCount(3) == 3);
        Check("PowerSegmentCount(5) == 5", RaceHudFormat.PowerSegmentCount(5) == 5);
        Check("PowerSegmentCount clamps high", RaceHudFormat.PowerSegmentCount(9) == Constants.MaxPower);
        Check("IsMaxPower(4) false", !RaceHudFormat.IsMaxPower(4));
        Check("IsMaxPower(5) true", RaceHudFormat.IsMaxPower(Constants.MaxPower));

        // Miss X marks: one X per miss, clamped to the miss limit (WR64 markers).
        Check("MissMarks(0) empty", RaceHudFormat.MissMarks(0) == "");
        Check("MissMarks(2) == X X", RaceHudFormat.MissMarks(2) == "X X");
        Check("MissMarks(5) == five X", RaceHudFormat.MissMarks(5) == "X X X X X");
        Check("MissMarks clamps to limit", RaceHudFormat.MissMarks(9) == "X X X X X");

        // Start/Finish gap: "+1.3 s" behind, hidden when leading (spec scenario).
        Check("FormatGateGap(1.3) == +1.3 s", RaceHudFormat.FormatGateGap(1.3f) == "+1.3 s");
        Check("FormatGateGap(1.26) rounds to +1.3 s", RaceHudFormat.FormatGateGap(1.26f) == "+1.3 s");
        Check("FormatGateGap(0) hidden", RaceHudFormat.FormatGateGap(0f) == "");
        Check("FormatGateGap(-0.5) hidden when leading", RaceHudFormat.FormatGateGap(-0.5f) == "");

        // Ordinal suffixes for rank/order.
        Check("Ordinal(1) == 1ST", RaceHudFormat.Ordinal(1) == "1ST");
        Check("Ordinal(2) == 2ND", RaceHudFormat.Ordinal(2) == "2ND");
        Check("Ordinal(3) == 3RD", RaceHudFormat.Ordinal(3) == "3RD");
        Check("Ordinal(4) == 4TH", RaceHudFormat.Ordinal(4) == "4TH");
        Check("Ordinal(11) == 11TH", RaceHudFormat.Ordinal(11) == "11TH");
        Check("Ordinal(21) == 21ST", RaceHudFormat.Ordinal(21) == "21ST");
        Check("Ordinal(0) == --", RaceHudFormat.Ordinal(0) == "--");

        // Boundary distance and the 8 m guide-arrow band (spec "Course Out guide arrow").
        List<Vector2> square = new List<Vector2>
        {
            new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 10f), new Vector2(0f, 10f),
        };
        Check("DistanceToBoundary below edge == 3",
            Mathf.Approximately(RaceHudFormat.DistanceToBoundary(new Vector2(5f, -3f), square), 3f));
        Check("DistanceToBoundary right edge == 2",
            Mathf.Approximately(RaceHudFormat.DistanceToBoundary(new Vector2(12f, 5f), square), 2f));
        Check("DistanceToBoundary inside == 5",
            Mathf.Approximately(RaceHudFormat.DistanceToBoundary(new Vector2(5f, 5f), square), 5f));
        Check("GuideArrowRange == 8 m", Mathf.Approximately(RaceHudFormat.GuideArrowRangeMeters, 8f));
        Check("Arrow visible 3 m from boundary",
            RaceHudFormat.GuideArrowVisible(new Vector2(5f, -3f), square, false));
        Check("Arrow hidden 20 m from boundary",
            !RaceHudFormat.GuideArrowVisible(new Vector2(5f, -20f), square, false));
        Check("Arrow visible while outside",
            RaceHudFormat.GuideArrowVisible(new Vector2(5f, -50f), square, true));

        // Nearest valid course point: waypoint win, centroid-nudge fallback for open areas.
        List<Vector2> waypoints = new List<Vector2>
        {
            new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 10f),
        };
        Check("NearestValidCoursePoint picks the near waypoint",
            RaceHudFormat.NearestValidCoursePoint(new Vector2(9.5f, 0.5f), waypoints, square) == new Vector2(10f, 0f));
        Vector2 nudged = RaceHudFormat.NearestValidCoursePoint(new Vector2(5f, -3f), null, square);
        Check("Open-area fallback nudges 2 m inward",
            Mathf.Approximately(nudged.x, 5f) && Mathf.Approximately(nudged.y, 2f));

        // Live order: 1 + strictly-ahead opponents (ties keep the player's place).
        Check("ComputeOrder all behind == 1ST", RaceHudFormat.ComputeOrder(50, new[] { 40, 45 }) == 1);
        Check("ComputeOrder two ahead == 3rd", RaceHudFormat.ComputeOrder(50, new[] { 40, 60, 70 }) == 3);
        Check("ComputeOrder null opponents == 1ST", RaceHudFormat.ComputeOrder(50, null) == 1);

        // Nearest waypoint index (the player's progress-key stand-in).
        Check("NearestWaypointIndex mid-leg", RaceHudFormat.NearestWaypointIndex(new Vector2(10f, 1f), waypoints) == 1);
        Check("NearestWaypointIndex last leg", RaceHudFormat.NearestWaypointIndex(new Vector2(9f, 9.5f), waypoints) == 2);

        // Opponent indicator: closest rival BEHIND only, within range (WR64).
        List<Vector2> rivals = new List<Vector2>
        {
            new Vector2(5f, 10f),    // ahead — never an indicator
            new Vector2(-3f, -10f),  // behind, ~10.4 m — the closest
            new Vector2(0f, -100f),  // behind but beyond the 60 m range
        };
        Check("ClosestOpponentBehind picks the nearest behind",
            RaceHudFormat.ClosestOpponentBehind(Vector2.zero, new Vector2(0f, 1f), rivals,
                RaceHudFormat.OpponentIndicatorRangeMeters) == 1);
        Check("ClosestOpponentBehind -1 when nobody behind",
            RaceHudFormat.ClosestOpponentBehind(Vector2.zero, new Vector2(0f, 1f),
                new List<Vector2> { new Vector2(5f, 10f) }, 60f) == -1);
    }

    private static void CheckAudioFallback()
    {
        // --- Task deliverable: the 8 recovered MP3s are on disk -------------
        string[] musicFiles =
        {
            "01_title_wave_racer.mp3", "02_sunny_beach.mp3", "03_dolphin_park.mp3",
            "04_twilight_city.mp3", "05_sunset_bay.mp3", "06_glacier_coast.mp3",
            "option.mp3", "victory.mp3",
        };
        foreach (string file in musicFiles)
        {
            Check($"Music asset exists: {file}",
                AssetDatabase.LoadMainAssetAtPath($"Assets/WaveRace86/Audio/Music/{file}") != null);
        }

        // --- Procedural BGM fallback: deterministic, in range, seamless ------
        float[] titleA = SfxLibrary.GenerateTrack(AudioManager.TitleTrackId);
        float[] titleB = SfxLibrary.GenerateTrack(AudioManager.TitleTrackId);
        int expectedTrackSamples = Mathf.RoundToInt(SfxLibrary.TrackLoopSeconds * SfxLibrary.SampleRate);
        Check("GenerateTrack length == 15 s @ 44.1 kHz", titleA.Length == expectedTrackSamples);
        Check("GenerateTrack deterministic for the same id", SameSamples(titleA, titleB));
        Check("GenerateTrack in [-1, 1]", InUnitRange(titleA));
        Check("GenerateTrack has energy", HasEnergy(titleA));
        Check("GenerateTrack loop seam silent at both ends",
            Mathf.Abs(titleA[0]) < 0.01f && Mathf.Abs(titleA[titleA.Length - 1]) < 0.05f);

        float[] options = SfxLibrary.GenerateTrack(AudioManager.OptionsTrackId);
        Check("GenerateTrack differs between ids", !SameSamples(titleA, options));
        Check("GenerateTrack handles unknown ids (fallback, no error)",
            InUnitRange(SfxLibrary.GenerateTrack("race_does_not_exist")) &&
            HasEnergy(SfxLibrary.GenerateTrack("race_does_not_exist")));

        // Every race track id the crosswalk uses generates cleanly.
        string[] raceTrackIds =
        {
            AudioManager.SunnyBeachTrackId, AudioManager.DolphinParkTrackId,
            AudioManager.TwilightCityTrackId, AudioManager.SunsetBayTrackId,
            AudioManager.GlacierCoastTrackId,
        };
        foreach (string trackId in raceTrackIds)
        {
            float[] samples = SfxLibrary.GenerateTrack(trackId);
            Check($"GenerateTrack('{trackId}') in range + energy",
                InUnitRange(samples) && HasEnergy(samples));
        }

        // --- Engine loop: deterministic, integer-cycle seamless --------------
        float[] engineA = SfxLibrary.GenerateEngineLoop();
        float[] engineB = SfxLibrary.GenerateEngineLoop();
        int expectedEngineSamples = Mathf.RoundToInt(SfxLibrary.EngineLoopSeconds * SfxLibrary.SampleRate);
        Check("GenerateEngineLoop length == 2 s @ 44.1 kHz", engineA.Length == expectedEngineSamples);
        Check("GenerateEngineLoop deterministic", SameSamples(engineA, engineB));
        Check("GenerateEngineLoop in [-1, 1]", InUnitRange(engineA));
        Check("GenerateEngineLoop has energy", HasEnergy(engineA));
        Check("GenerateEngineLoop seam silent (integer cycles + spray envelope)",
            Mathf.Abs(engineA[0]) < 0.01f && Mathf.Abs(engineA[engineA.Length - 1]) < 0.05f);

        // --- One-shots: every kind generates, differs from the others --------
        SfxKind[] kinds = { SfxKind.Splash, SfxKind.Buoy, SfxKind.Trick, SfxKind.Crash, SfxKind.Ui };
        foreach (SfxKind kind in kinds)
        {
            float[] samples = SfxLibrary.GenerateOneShot(kind);
            int expected = Mathf.RoundToInt(SfxLibrary.DurationFor(kind) * SfxLibrary.SampleRate);
            Check($"GenerateOneShot({kind}) length", samples.Length == expected);
            Check($"GenerateOneShot({kind}) in range + energy", InUnitRange(samples) && HasEnergy(samples));
            Check($"GenerateOneShot({kind}) deterministic", SameSamples(samples, SfxLibrary.GenerateOneShot(kind)));
        }
        Check("One-shots differ between kinds",
            !SameSamples(SfxLibrary.GenerateOneShot(SfxKind.Splash), SfxLibrary.GenerateOneShot(SfxKind.Buoy)) &&
            !SameSamples(SfxLibrary.GenerateOneShot(SfxKind.Crash), SfxLibrary.GenerateOneShot(SfxKind.Ui)));

        // --- AudioClip factory works headlessly (no sound device) ------------
        AudioClip clip = SfxLibrary.ToClip(titleA, "test_title");
        Check("ToClip creates a mono clip at 44.1 kHz",
            clip != null && clip.channels == 1 && clip.samples == titleA.Length);

        // --- Equal-power crossfade: no silent gap (spec "Change race zone") --
        // Note: Mathf.Approximately is relative, so comparing against 0/1 needs
        // an explicit absolute tolerance (cos(float π/2) = -4.37e-8, correct).
        var start = AudioManager.CrossfadeGains(0f);
        var end = AudioManager.CrossfadeGains(1f);
        var mid = AudioManager.CrossfadeGains(0.5f);
        Check("CrossfadeGains(0) == (1, 0)",
            Mathf.Abs(start.outGain - 1f) < 1e-6f && Mathf.Abs(start.inGain) < 1e-6f);
        Check("CrossfadeGains(1) == (0, 1)",
            Mathf.Abs(end.outGain) < 1e-6f && Mathf.Abs(end.inGain - 1f) < 1e-6f);
        Check("CrossfadeGains(0.5) equal power ≈ 0.7071",
            Mathf.Approximately(mid.outGain, 0.70710678f) &&
            Mathf.Approximately(mid.inGain, 0.70710678f));
        bool powerConserved = true;
        float previousOut = float.MaxValue;
        float previousIn = 0f;
        for (int i = 0; i <= 20; i++)
        {
            var gains = AudioManager.CrossfadeGains(i / 20f);
            float power = gains.outGain * gains.outGain + gains.inGain * gains.inGain;
            if (!Mathf.Approximately(power, 1f) ||
                gains.outGain > previousOut || gains.inGain < previousIn)
            {
                powerConserved = false;
                break;
            }
            previousOut = gains.outGain;
            previousIn = gains.inGain;
        }
        Check("Crossfade conserves power (no silent gap) and is monotonic", powerConserved);
        Check("CrossfadeGains clamps out-of-range t",
            AudioManager.CrossfadeGains(-1f).outGain == 1f &&
            AudioManager.CrossfadeGains(2f).inGain == 1f);

        // --- Engine pitch/volume follow speed (spec "Audio system") ----------
        Check("EnginePitch clamped low/high",
            Mathf.Approximately(AudioManager.EnginePitchForSpeed(-5f), AudioManager.EngineMinPitch) &&
            Mathf.Approximately(AudioManager.EnginePitchForSpeed(99f), AudioManager.EngineMaxPitch));
        Check("EnginePitch at cruise is between bounds and above idle",
            AudioManager.EnginePitchForSpeed(Constants.CruiseSpeed) > AudioManager.EngineMinPitch &&
            AudioManager.EnginePitchForSpeed(Constants.CruiseSpeed) < AudioManager.EngineMaxPitch);
        Check("EnginePitch at MaxSpeed == max",
            Mathf.Approximately(AudioManager.EnginePitchForSpeed(Constants.MaxSpeed), AudioManager.EngineMaxPitch));
        Check("EngineVolume clamped low/high",
            Mathf.Approximately(AudioManager.EngineVolumeForSpeed(-1f), AudioManager.EngineMinVolume) &&
            Mathf.Approximately(AudioManager.EngineVolumeForSpeed(99f), AudioManager.EngineMaxVolume));
        Check("EngineVolume rises with speed",
            AudioManager.EngineVolumeForSpeed(5f) < AudioManager.EngineVolumeForSpeed(18f) &&
            AudioManager.EngineVolumeForSpeed(18f) < AudioManager.EngineVolumeForSpeed(26f));

        // --- Course → track resolution (reference-index §6 crosswalk) --------
        Check("coral-bay → sunny_beach",
            AudioManager.ResolveCourseTrackId("coral-bay") == AudioManager.SunnyBeachTrackId);
        Check("amber-bay → sunset_bay",
            AudioManager.ResolveCourseTrackId("amber-bay") == AudioManager.SunsetBayTrackId);
        Check("harbor-blue → sunny_beach (reuse)",
            AudioManager.ResolveCourseTrackId("harbor-blue") == AudioManager.SunnyBeachTrackId);
        Check("neon-city → twilight_city",
            AudioManager.ResolveCourseTrackId("neon-city") == AudioManager.TwilightCityTrackId);
        Check("fortress-reef → twilight_city (reuse)",
            AudioManager.ResolveCourseTrackId("fortress-reef") == AudioManager.TwilightCityTrackId);
        Check("mirror-lake → dolphin_park",
            AudioManager.ResolveCourseTrackId("mirror-lake") == AudioManager.DolphinParkTrackId);
        Check("palm-atoll → sunny_beach (reuse)",
            AudioManager.ResolveCourseTrackId("palm-atoll") == AudioManager.SunnyBeachTrackId);
        Check("frost-coast → glacier_coast",
            AudioManager.ResolveCourseTrackId("frost-coast") == AudioManager.GlacierCoastTrackId);
        Check("dolphin-park → dolphin_park",
            AudioManager.ResolveCourseTrackId("dolphin-park") == AudioManager.DolphinParkTrackId);
        Check("unknown course → default race track (never an error)",
            AudioManager.ResolveCourseTrackId("no-such-course") == AudioManager.DefaultRaceTrackId &&
            AudioManager.ResolveCourseTrackId(null) == AudioManager.DefaultRaceTrackId);

        // --- BGM toggle rule (spec "Mute BGM") -------------------------------
        Check("Music inaudible when BGM off, audible when on",
            !AudioManager.IsMusicAudible(false) && AudioManager.IsMusicAudible(true));
        Check("Engine/UI SFX keep playing with BGM off",
            AudioManager.IsSfxAudible(false) && AudioManager.IsSfxAudible(true));

        // --- Output mode mapping (Sound options; Headphones = Stereo placeholder)
        Check("SpeakerModeFor Stereo/Mono/Headphones",
            AudioManager.SpeakerModeFor(SoundOutputMode.Stereo) == AudioSpeakerMode.Stereo &&
            AudioManager.SpeakerModeFor(SoundOutputMode.Mono) == AudioSpeakerMode.Mono &&
            AudioManager.SpeakerModeFor(SoundOutputMode.Headphones) == AudioSpeakerMode.Stereo);

        // --- Music zone selection (MusicZoneController.SelectTrackId) --------
        var zones = new List<MusicZoneController.MusicZone>
        {
            new MusicZoneController.MusicZone
            {
                TrackId = AudioManager.SunnyBeachTrackId,
                Center = Vector3.zero,
                Radius = 10f,
            },
            new MusicZoneController.MusicZone
            {
                TrackId = AudioManager.TwilightCityTrackId,
                Center = new Vector3(50f, 0f, 0f),
                Radius = 10f,
            },
            new MusicZoneController.MusicZone
            {
                TrackId = AudioManager.DolphinParkTrackId,
                Center = new Vector3(5f, 0f, 0f),
                Radius = 10f,
            },
        };
        Check("Zone inside A only picks A",
            MusicZoneController.SelectTrackId(new Vector3(-8f, 0f, 0f), zones,
                AudioManager.DefaultRaceTrackId) == AudioManager.SunnyBeachTrackId);
        Check("Nearest zone wins on overlap (C at 2 m beats A at 3 m)",
            MusicZoneController.SelectTrackId(new Vector3(3f, 0f, 0f), zones,
                AudioManager.DefaultRaceTrackId) == AudioManager.DolphinParkTrackId);
        Check("Zone B picked at its center",
            MusicZoneController.SelectTrackId(new Vector3(50f, 0f, 0f), zones,
                AudioManager.DefaultRaceTrackId) == AudioManager.TwilightCityTrackId);
        Check("Outside all zones → fallback",
            MusicZoneController.SelectTrackId(new Vector3(25f, 0f, 0f), zones,
                AudioManager.DefaultRaceTrackId) == AudioManager.DefaultRaceTrackId);
        Check("Boundary inclusive (exactly at radius counts)",
            MusicZoneController.SelectTrackId(new Vector3(-10f, 0f, 0f), zones,
                AudioManager.DefaultRaceTrackId) == AudioManager.SunnyBeachTrackId);
        Check("Null/empty zone list → fallback",
            MusicZoneController.SelectTrackId(Vector3.zero, null, "fallback") == "fallback" &&
            MusicZoneController.SelectTrackId(Vector3.zero,
                new List<MusicZoneController.MusicZone>(), "fallback") == "fallback");
        Check("Zone without track id is skipped",
            MusicZoneController.SelectTrackId(Vector3.zero,
                new List<MusicZoneController.MusicZone>
                {
                    new MusicZoneController.MusicZone { TrackId = string.Empty, Center = Vector3.zero, Radius = 99f },
                }, "fallback") == "fallback");

        // --- Track id constants match the 8 recovered files ------------------
        Check("Track ids are the 8 file-derived ids",
            AudioManager.TitleTrackId == "title" &&
            AudioManager.OptionsTrackId == "options" &&
            AudioManager.VictoryTrackId == "victory" &&
            AudioManager.SunnyBeachTrackId == "race_sunny_beach" &&
            AudioManager.DolphinParkTrackId == "race_dolphin_park" &&
            AudioManager.TwilightCityTrackId == "race_twilight_city" &&
            AudioManager.SunsetBayTrackId == "race_sunset_bay" &&
            AudioManager.GlacierCoastTrackId == "race_glacier_coast");
    }

    private static bool SameSamples(float[] a, float[] b)
    {
        if (a == null || b == null || a.Length != b.Length)
        {
            return false;
        }
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }
        return true;
    }

    private static bool InUnitRange(float[] samples)
    {
        foreach (float sample in samples)
        {
            if (sample < -1f || sample > 1f)
            {
                return false;
            }
        }
        return true;
    }

    private static bool HasEnergy(float[] samples)
    {
        float peak = 0f;
        foreach (float sample in samples)
        {
            float abs = Mathf.Abs(sample);
            if (abs > peak)
            {
                peak = abs;
            }
        }
        return peak > 0.01f;
    }

    private static void Check(string description, bool condition)
    {
        if (!condition)
        {
            Fail(description);
        }
    }

    private static void Fail(string description)
    {
        s_failures++;
        Debug.LogError($"WaveRace86SelfTest FAIL: {description}");
    }
}