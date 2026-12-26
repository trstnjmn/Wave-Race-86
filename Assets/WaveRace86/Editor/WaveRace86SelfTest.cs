using System;
using UnityEngine;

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