// Wave Race 86 — pure championship scoring: race points, advancement tables, tie-break.
//
// design.md Decision 3: RaceManager only feeds trigger events; the scoring rules are
// pure C# so WaveRace86SelfTest.Run exercises them headlessly in batch mode. Rules
// are binding from openspec/changes/build-wave-race-86/specs/race-rules/spec.md
// (championship points, circuit advancement and tie-break, points needed to advance)
// and confirmed against the Wave Race 64 manual in design/research-log.md (entry 2.2).
// Race points live in Constants.PointsTable (task 1.3) and are forwarded here to keep
// a single source of truth; the advancement tables live here per the Constants.cs
// header. Tie-break edge cases (riders outside the final race order) are logged in
// design/assumptions-log.md (task 2.2 entry).

/// <summary>
/// Championship difficulty. Selects the circuit length and the advancement table:
/// Normal = 6 rounds, Hard = 7, Expert = 8 (specs/courses-and-water "Difficulty
/// circuits"; specs/game-modes: "Championship SHALL run a multi-race circuit of
/// 6/7/8 courses (Normal/Hard/Expert)").
/// </summary>
public enum RaceDifficulty
{
    Normal,
    Hard,
    Expert,
}

/// <summary>
/// Pure championship scoring: race finishing points, the per-difficulty advancement
/// tables and the circuit-end tie-break (design.md Decision 3, specs/race-rules).
/// No Unity API, no MonoBehaviour; deterministic and headless-testable.
/// </summary>
public static class Scoring
{
    // Advancement thresholds from specs/race-rules/spec.md "Points needed to
    // advance" (confirmed by design/reference-index.md §1): total points the player
    // must reach after each round to keep advancing. Table length = circuit length
    // (Normal 6, Hard 7, Expert 8 rounds).
    private static readonly int[] s_Normal = { 1, 2, 4, 8, 12, 16 };
    private static readonly int[] s_Hard = { 2, 4, 6, 10, 14, 21, 28 };
    private static readonly int[] s_Expert = { 2, 4, 8, 12, 16, 23, 30, 37 };

    /// <summary>
    /// Championship points for a race finishing position (1-based): 1st = 7, 2nd = 4,
    /// 3rd = 2, 4th = 1; retire/DQ and invalid positions = 0. Forwards to
    /// <see cref="Constants.PointsForPosition"/> (single source of truth).
    /// </summary>
    public static int PointsForFinish(int position)
    {
        return Constants.PointsForPosition(position);
    }

    /// <summary>
    /// The advancement table for a difficulty: the points threshold after round 1..N
    /// (N = circuit length). The returned array is a copy; callers may mutate it.
    /// </summary>
    public static int[] AdvancementTable(RaceDifficulty difficulty)
    {
        return (int[])TableFor(difficulty).Clone();
    }

    /// <summary>
    /// Points required after <paramref name="round"/> (1-based) to advance on the
    /// given difficulty. Returns 0 when the round is outside the circuit (round &lt; 1
    /// or past the final round): there is no threshold left to meet.
    /// </summary>
    public static int PointsRequired(RaceDifficulty difficulty, int round)
    {
        int[] table = TableFor(difficulty);
        if (round < 1 || round > table.Length)
        {
            return 0;
        }
        return table[round - 1];
    }

    /// <summary>
    /// True when the player's total points meet the threshold for the round just
    /// completed (spec: "the circuit SHALL advance only when the player's total
    /// points meet the round threshold for the chosen difficulty"). False ends the
    /// circuit (game-modes spec: "end the circuit when advancement points are not
    /// met"); true after the final round means the circuit is cleared and the next
    /// difficulty unlocks (game-modes spec scenario).
    /// </summary>
    public static bool ShouldAdvance(RaceDifficulty difficulty, int totalPoints, int roundCompleted)
    {
        int required = PointsRequired(difficulty, roundCompleted);
        return required > 0 && totalPoints >= required;
    }

    /// <summary>
    /// Circuit-end tie-break (spec: "a points tie at circuit end MUST be decided by
    /// whoever crossed the Start/Finish gate first in the final race"): among
    /// <paramref name="tiedRacerIds"/>, returns the racer that appears earliest in
    /// <paramref name="finalRaceFinishOrder"/> (index 0 = crossed the gate first).
    /// Racers missing from the order (retired/DNF) lose to any racer in it; if all
    /// tied racers are missing, the first of the list wins (deterministic). Returns
    /// -1 when <paramref name="tiedRacerIds"/> is null or empty. See
    /// design/assumptions-log.md (task 2.2 entry).
    /// </summary>
    public static int ResolveTie(int[] tiedRacerIds, int[] finalRaceFinishOrder)
    {
        if (tiedRacerIds == null || tiedRacerIds.Length == 0)
        {
            return -1;
        }

        int winner = tiedRacerIds[0];
        int bestKey = TieKey(winner, finalRaceFinishOrder);
        for (int i = 1; i < tiedRacerIds.Length; i++)
        {
            int key = TieKey(tiedRacerIds[i], finalRaceFinishOrder);
            if (key < bestKey)
            {
                bestKey = key;
                winner = tiedRacerIds[i];
            }
        }
        return winner;
    }

    /// <summary>
    /// Finish-order rank used for the tie-break; racers not in the order
    /// (retired/DNF) sort behind every finisher.
    /// </summary>
    private static int TieKey(int racerId, int[] finalRaceFinishOrder)
    {
        if (finalRaceFinishOrder == null)
        {
            return int.MaxValue;
        }
        int index = System.Array.IndexOf(finalRaceFinishOrder, racerId);
        return index < 0 ? int.MaxValue : index;
    }

    private static int[] TableFor(RaceDifficulty difficulty)
    {
        switch (difficulty)
        {
            case RaceDifficulty.Hard:
                return s_Hard;
            case RaceDifficulty.Expert:
                return s_Expert;
            default:
                return s_Normal;
        }
    }
}