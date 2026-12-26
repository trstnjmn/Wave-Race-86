// Wave Race 86 — pure race-rule state for one racer.
//
// design.md Decision 3: RaceManager owns a RaceState instance with pure methods
// (RegisterBuoyPass, RegisterLap, TickCourseOut, ApplyFinishOrder, ComputePoints)
// and only feeds trigger events; WaveRace86SelfTest.Run exercises this class
// headlessly in batch mode. Rules are binding from
// openspec/changes/build-wave-race-86/specs/race-rules/spec.md and the Wave Race 64
// manual (design/references/manual/page-05.jpg): a correct red pass leaves the buoy on
// the craft's LEFT side (craft passes right of the buoy), a correct yellow pass leaves
// it on the craft's RIGHT side — see design/assumptions-log.md (2.1 entry) for the
// spec scenario "Wrong yellow pass" discrepancy.

/// <summary>Colour of the route buoy being passed.</summary>
public enum BuoyKind
{
    Red,
    Yellow,
}

/// <summary>
/// Side of the watercraft the buoy was on during the pass. Trigger adapters
/// (task 2.3) supply this from the buoy position relative to the craft.
/// </summary>
public enum BuoySide
{
    Left,
    Right,
}

/// <summary>Outcome of the race for the racer this state belongs to.</summary>
public enum RaceOutcome
{
    /// <summary>Race still running.</summary>
    Racing,

    /// <summary>All laps completed; finishing position known.</summary>
    Finished,

    /// <summary>Disqualified (MissLimit-th miss) or retired (Course Out): 0 points.</summary>
    Retired,
}

/// <summary>
/// Pure, headless-testable race rules for one racer: buoy passes and engine power,
/// misses and disqualification, laps, the Course Out counter and the finishing order
/// (design.md Decision 3). No Unity API, no MonoBehaviour; RaceManager (task 2.4)
/// drives it from trigger events.
/// </summary>
public sealed class RaceState
{
    private readonly int m_Laps;

    /// <param name="laps">Laps for this race; default <see cref="Constants.LapCount"/>
    /// (3), configurable to 4 or more per the race-rules spec.</param>
    public RaceState(int laps = Constants.LapCount)
    {
        m_Laps = laps < 1 ? Constants.LapCount : laps;
    }

    /// <summary>Racer this state belongs to; index into the finishing order (task 2.4).</summary>
    public int RacerId { get; set; }

    /// <summary>Engine power level 0..<see cref="Constants.MaxPower"/>; a correct pass
    /// raises it by one, a Miss resets it to 0 (spec: engine power meter / miss penalty).</summary>
    public int Power { get; private set; }

    /// <summary>True at power level <see cref="Constants.MaxPower"/> (HUD shows MAX POWER).</summary>
    public bool IsMaxPower => Power >= Constants.MaxPower;

    /// <summary>Misses this race; the <see cref="Constants.MissLimit"/>-th miss disqualifies.</summary>
    public int MissCount { get; private set; }

    /// <summary>True once <see cref="MissCount"/> reaches <see cref="Constants.MissLimit"/>
    /// (race over with a RETIRE result and 0 points).</summary>
    public bool IsDisqualified => MissCount >= Constants.MissLimit;

    /// <summary>Laps completed; the race ends for this racer at <see cref="LapCount"/>.</summary>
    public int LapsCompleted { get; private set; }

    /// <summary>Total laps for this race (default 3, configurable to 4 or more).</summary>
    public int LapCount => m_Laps;

    /// <summary>Course Out count: 0 inside/cancelled, 1..<see cref="Constants.CourseOutCount"/>
    /// while outside; the 5th consecutive outside tick retires the racer.</summary>
    public int CourseOutCount { get; private set; }

    /// <summary>True while outside the pink perimeter (drives the HUD guide arrow, task 6.2).</summary>
    public bool IsOutside { get; private set; }

    /// <summary>Race outcome for this racer.</summary>
    public RaceOutcome Outcome { get; private set; }

    /// <summary>Racer IDs in finishing order (index 0 = first place); empty until
    /// <see cref="ApplyFinishOrder"/>. Seeds the next race's start grid (task 2.4).</summary>
    public int[] FinishOrder { get; private set; } = System.Array.Empty<int>();

    /// <summary>This racer's finishing position (1-based); 0 until the order is applied
    /// or the racer is not listed in it.</summary>
    public int FinishPosition { get; private set; }

    /// <summary>
    /// Registers a buoy pass. Correct = the craft passed on the buoy's right (Red) or
    /// left (Yellow): a correct pass raises <see cref="Power"/> by one up to MAX; any
    /// wrong side is a Miss (power reset, +1 miss, disqualification at the miss limit).
    /// Ignored once the race ended for this racer.
    /// </summary>
    public void RegisterBuoyPass(BuoyKind kind, BuoySide passedOnSide)
    {
        if (Outcome != RaceOutcome.Racing)
        {
            return;
        }

        if (IsCorrectSide(kind, passedOnSide))
        {
            if (Power < Constants.MaxPower)
            {
                Power++;
            }
        }
        else
        {
            RegisterMiss();
        }
    }

    /// <summary>
    /// Registers a completed lap; the race finishes for this racer when the last lap
    /// ends. Ignored once the race ended.
    /// </summary>
    public void RegisterLap()
    {
        if (Outcome != RaceOutcome.Racing)
        {
            return;
        }

        LapsCompleted++;
        if (LapsCompleted >= m_Laps)
        {
            Outcome = RaceOutcome.Finished;
        }
    }

    /// <summary>
    /// Advances the Course Out counter by one tick. <c>inside=true</c> cancels the
    /// counter (spec: returning inside within 5 counts MUST cancel it);
    /// <c>inside=false</c> counts up and the <see cref="Constants.CourseOutCount"/>-th
    /// consecutive outside tick retires the racer. Ignored once the race ended.
    /// </summary>
    public void TickCourseOut(bool inside)
    {
        if (Outcome != RaceOutcome.Racing)
        {
            return;
        }

        if (inside)
        {
            CourseOutCount = 0;
            IsOutside = false;
            return;
        }

        IsOutside = true;
        CourseOutCount++;
        if (CourseOutCount >= Constants.CourseOutCount)
        {
            Outcome = RaceOutcome.Retired;
        }
    }

    /// <summary>
    /// Applies the finishing order of the completed race: racer IDs in finishing order
    /// (index 0 = first place). Records the order for the next start grid and this
    /// racer's position for championship points (circuit tables: task 2.2 Scoring).
    /// </summary>
    public void ApplyFinishOrder(int[] finishOrder)
    {
        FinishOrder = finishOrder == null ? System.Array.Empty<int>() : (int[])finishOrder.Clone();
        FinishPosition = System.Array.IndexOf(FinishOrder, RacerId) + 1;
    }

    /// <summary>
    /// Championship points for this race: 7/4/2/1 by finishing position, 0 for
    /// retire/DQ (<see cref="Constants.PointsTable"/>). The circuit advancement tables
    /// and tie-break live in Scoring.cs (task 2.2).
    /// </summary>
    public int ComputePoints()
    {
        if (Outcome != RaceOutcome.Finished)
        {
            return 0;
        }
        return Constants.PointsForPosition(FinishPosition);
    }

    /// <summary>
    /// Manual p.5 "Route Buoy": pass to the right of a red buoy (buoy on the craft's
    /// left) and to the left of a yellow buoy (buoy on the craft's right).
    /// </summary>
    private static bool IsCorrectSide(BuoyKind kind, BuoySide side)
    {
        return kind == BuoyKind.Red
            ? side == BuoySide.Left
            : side == BuoySide.Right;
    }

    /// <summary>A Miss resets engine power to 0, adds one X mark and disqualifies
    /// at <see cref="Constants.MissLimit"/> misses (RETIRE result, 0 points).</summary>
    private void RegisterMiss()
    {
        Power = 0;
        MissCount++;
        if (MissCount >= Constants.MissLimit)
        {
            Outcome = RaceOutcome.Retired;
        }
    }
}