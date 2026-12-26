// Wave Race 86 — global game constants.
//
// Values are binding from openspec/changes/build-wave-race-86/specs/race-rules/spec.md
// and tasks.md task 1.3; confirmed against the Wave Race 64 manual in
// design/research-log.md (entry 1.3). Advancement tables live in Scoring.cs
// (task 2.2), not here.

/// <summary>
/// Single source of truth for version and race-rule constants. Pure C#,
/// headless-testable (see Editor/WaveRace86SelfTest.cs).
/// </summary>
public static class Constants
{
    // --- Versioning (design.md Decision 9; mirrors ProjectSettings bundleVersion) ---

    /// <summary>Semantic version string carried by the build.</summary>
    public const string VersionString = "0.1.0";

    /// <summary>Integer version code for packaging/updates.</summary>
    public const int VersionCode = 1;

    // --- Race rules (specs/race-rules/spec.md) ---

    /// <summary>Unity tag for watercraft colliders (player jetski and AI racers).
    /// Race trigger adapters (BuoyPassage, LapTracker, CourseOutTracker — task 2.3)
    /// use it to recognise watercraft trigger events; the tag is defined in
    /// ProjectSettings/TagManager.asset.</summary>
    public const string WatercraftTag = "Watercraft";

    /// <summary>Laps per race; default 3, configurable to 4 or more.</summary>
    public const int LapCount = 3;

    /// <summary>Engine power levels; a correct buoy pass raises power by one,
    /// level 5 is MAX POWER. A Miss resets power to 0.</summary>
    public const int MaxPower = 5;

    /// <summary>Misses allowed per race; the 5th miss disqualifies (RETIRE, 0 points).</summary>
    public const int MissLimit = 5;

    /// <summary>Course Out counter: leaving the pink buoy perimeter starts a
    /// 5-count; failing to return inside before the 5th count retires the racer.</summary>
    public const int CourseOutCount = 5;

    // --- Watercraft speeds (m/s) ---

    /// <summary>Cruise speed: auto-acceleration target at power level 0.</summary>
    public const float CruiseSpeed = 18f;

    /// <summary>Top speed reached at MAX power (level 5).</summary>
    public const float MaxSpeed = 26f;

    // --- Championship points (specs/race-rules/spec.md) ---

    /// <summary>Points per finishing position, indexed by position-1:
    /// 1st = 7, 2nd = 4, 3rd = 2, 4th = 1, retire/DQ = 0.</summary>
    public static readonly int[] PointsTable = { 7, 4, 2, 1, 0 };

    /// <summary>Championship points for a finishing position (1-based).
    /// Positions beyond the table (retire/DQ) award 0.</summary>
    public static int PointsForPosition(int position)
    {
        if (position < 1 || position > PointsTable.Length)
        {
            return 0;
        }
        return PointsTable[position - 1];
    }
}