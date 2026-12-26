// Wave Race 86 — AI course following (OpenSpec task 4.4).
//
// design.md Decision 3 keeps the AI headless-testable: this class is pure C#
// (no MonoBehaviour, no physics) and tracks one racer's progress along the
// CourseDefinition center-line. It gives AiRacer (task 4.4)
//   - the current aim point: the next center-line waypoint or — while the next
//     route buoy is close ahead — that buoy's correct-side pass point
//     (specs/ai-opponents "Waypoint and buoy following": AI opponents SHALL
//     follow the center-line waypoints and MUST pass red buoys on the right
//     and yellow buoys on the left; the side rule mirrors
//     RaceState.IsCorrectSide / CourseBuoy.ExpectedSide),
//   - BuoyPassed / LapCompleted events that AiRacer forwards to its RaceState
//     (the "real AI progress tracking" promised by assumptions-log 2.4). The
//     pass side is measured exactly like BuoyPassage.SideOfCraft (task 2.3):
//     project (buoy − craft) onto the travel-right vector; negative = Left.
//
// Geometry conventions follow design/course-layouts.md and the course
// authoring (CourseAuthoring.SampleBuoys): buoys are sampled along the
// center-line with alternating ±12 m lateral offsets — red left of travel
// (passed on the right), yellow right of travel (passed on the left).

using System;
using System.Collections.Generic;
using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// Pure center-line/buoy follower for one AI racer: advances the waypoint
    /// and buoy indices as the craft moves, computes the aim point (waypoint or
    /// correct-side buoy pass point) and raises <see cref="BuoyPassed"/> /
    /// <see cref="LapCompleted"/> for the owning <see cref="AiRacer"/> to feed
    /// its <see cref="RaceState"/>. Headless-safe: only Vector2 maths.
    /// </summary>
    public class WaypointFollower
    {
        /// <summary>Distance (m) within which the current waypoint counts as reached.</summary>
        public const float WaypointArrivalRadius = 12f;

        /// <summary>Distance (m) to the next buoy within which its pass point becomes
        /// the aim point (the craft starts weaving for the buoy).</summary>
        public const float BuoyAimRange = 45f;

        /// <summary>Distance (m) within which a craft that has crossed a buoy's
        /// course line counts as passing it.</summary>
        public const float BuoyPassRadius = 10f;

        /// <summary>Tolerance (m) for the course-line crossing test: a craft
        /// within this distance IN FRONT of the line also counts as crossed, so
        /// grazing passes and floating-point edge cases (a probe placed exactly
        /// on the line) register deterministically.</summary>
        public const float BuoyCrossEpsilon = 0.5f;

        /// <summary>Lateral clearance (m) between the craft's path and the buoy it
        /// passes: the pass point sits this far to the correct side of the buoy
        /// (inside the 5 m validator lane half-width, CourseValidator).</summary>
        public const float BuoyPassClearance = 4f;

        /// <summary>Safety net: a buoy this far behind the craft without a
        /// registerable pass (wide cut) is skipped unregistered, so the follower
        /// can never stall on one buoy (assumptions-log 4.4 entry 6).</summary>
        public const float BuoyGiveUpRange = 100f;

        private readonly CourseDefinition m_course;
        private readonly Vector2[] m_buoyDirections; // local travel direction per buoy
        private int m_waypointIndex = 1; // first target after the gate (Waypoints[0])
        private int m_buoyIndex;
        private int m_laps;
        private int m_totalBuoyPasses;

        /// <summary>Fires when the craft passes the next buoy; the side is the
        /// buoy's side relative to the craft (BuoyPassage.SideOfCraft convention).</summary>
        public event Action<BuoyKind, BuoySide> BuoyPassed;

        /// <summary>Fires when the craft reaches the start/finish waypoint again
        /// (a lap closed); AiRacer forwards it to RaceState.RegisterLap.</summary>
        public event Action LapCompleted;

        /// <param name="course">Course to follow; null or waypoint-less (open
        /// area) courses simply never advance and aim at the craft's position.</param>
        public WaypointFollower(CourseDefinition course)
        {
            m_course = course;
            int waypointCount = course != null ? course.Waypoints.Count : 0;
            int buoyCount = course != null ? course.Buoys.Count : 0;
            m_buoyDirections = new Vector2[buoyCount];
            for (int i = 0; i < buoyCount; i++)
            {
                m_buoyDirections[i] = waypointCount >= 2
                    ? CourseDirectionAt(course, course.Buoys[i].Position)
                    : Vector2.right;
            }
            if (waypointCount >= 2)
            {
                TargetPoint = course.Waypoints[1];
            }
        }

        /// <summary>Index of the waypoint the craft is heading for (cyclic).</summary>
        public int CurrentWaypointIndex => m_waypointIndex;

        /// <summary>Index of the next buoy to pass (cyclic).</summary>
        public int CurrentBuoyIndex => m_buoyIndex;

        /// <summary>Laps closed since the follower was created.</summary>
        public int LapsCompleted => m_laps;

        /// <summary>Buoy passes registered since creation (monotonic, no wrap).</summary>
        public int TotalBuoyPasses => m_totalBuoyPasses;

        /// <summary>Current aim point the AI steers toward (updated by <see cref="Update"/>).</summary>
        public Vector2 TargetPoint { get; private set; }

        /// <summary>Local travel direction (course segment direction) at buoy
        /// <paramref name="buoyIndex"/>, used for pass points and side measurement.</summary>
        public Vector2 BuoyTravelDirection(int buoyIndex)
        {
            if (buoyIndex < 0 || buoyIndex >= m_buoyDirections.Length)
            {
                return Vector2.right;
            }
            return m_buoyDirections[buoyIndex];
        }

        /// <summary>
        /// Advance the follower from the craft's map-plane position: waypoint
        /// arrival, buoy passage (raising <see cref="BuoyPassed"/>) and the lap
        /// wrap (raising <see cref="LapCompleted"/>), then refresh
        /// <see cref="TargetPoint"/>. Call once per tick before steering.
        /// </summary>
        public void Update(Vector2 position)
        {
            if (m_course == null || m_course.Waypoints.Count < 2)
            {
                TargetPoint = position; // open area: nothing to follow
                return;
            }

            // 1) Waypoint arrival — advance the center-line target; reaching the
            //    start/finish waypoint (index 0) again closes a lap.
            Vector2 waypoint = m_course.Waypoints[m_waypointIndex];
            if (Vector2.Distance(position, waypoint) <= WaypointArrivalRadius)
            {
                m_waypointIndex = (m_waypointIndex + 1) % m_course.Waypoints.Count;
                if (m_waypointIndex == 0)
                {
                    m_laps++;
                    LapCompleted?.Invoke();
                }
            }

            // 2) Buoy passage — the craft must have crossed the buoy's course
            //    line (local travel direction) and be within BuoyPassRadius.
            if (m_buoyIndex < m_course.Buoys.Count)
            {
                CourseBuoy buoy = m_course.Buoys[m_buoyIndex];
                Vector2 direction = m_buoyDirections[m_buoyIndex];
                Vector2 toBuoy = buoy.Position - position;
                float along = Vector2.Dot(toBuoy, direction); // > 0: buoy still ahead
                if (along <= BuoyCrossEpsilon &&
                    toBuoy.sqrMagnitude <= BuoyPassRadius * BuoyPassRadius)
                {
                    RegisterPass(buoy, position);
                }
                else if (along < -BuoyGiveUpRange)
                {
                    // Wide cut far behind: skip without registering (the aim
                    // logic keeps bots on the lane, so this is a safety net).
                    m_buoyIndex = (m_buoyIndex + 1) % m_course.Buoys.Count;
                }
            }

            TargetPoint = ComputeTargetPoint(position);
        }

        /// <summary>
        /// The point a craft must steer through to pass <paramref name="buoy"/>
        /// on the correct side (specs/race-rules + ai-opponents): red → the
        /// craft passes to the RIGHT of the buoy (the buoy ends on the craft's
        /// LEFT, the side RaceState counts as correct), yellow → to the LEFT.
        /// Pure geometry, headless-testable.
        /// </summary>
        public static Vector2 BuoyPassPoint(CourseBuoy buoy, Vector2 travelDirection, float clearance)
        {
            Vector2 offset = buoy.Kind == BuoyKind.Red
                ? RightOf(travelDirection)
                : -RightOf(travelDirection);
            return buoy.Position + offset * clearance;
        }

        /// <summary>
        /// Right-hand perpendicular of a map-plane direction: (d.y, -d.x) —
        /// facing north (0, 1), right is east (1, 0). Mirrors the
        /// Cross(up, forward) used by BuoyPassage.SideOfCraft and the
        /// CourseAuthoring left vector (-d.y, d.x).
        /// </summary>
        public static Vector2 RightOf(Vector2 direction)
        {
            Vector2 right = new Vector2(direction.y, -direction.x);
            return right.sqrMagnitude < 1e-8f ? Vector2.right : right.normalized;
        }

        private void RegisterPass(CourseBuoy buoy, Vector2 position)
        {
            // Mirror BuoyPassage.SideOfCraft (task 2.3): project (buoy − craft)
            // onto the travel-right vector; negative = buoy on the craft's LEFT,
            // non-negative = RIGHT (dead ahead counts as Right, deterministically).
            Vector2 right = RightOf(m_buoyDirections[m_buoyIndex]);
            float lateral = Vector2.Dot(buoy.Position - position, right);
            BuoySide side = lateral < 0f ? BuoySide.Left : BuoySide.Right;

            m_totalBuoyPasses++;
            m_buoyIndex = (m_buoyIndex + 1) % m_course.Buoys.Count;
            BuoyPassed?.Invoke(buoy.Kind, side);
        }

        private Vector2 ComputeTargetPoint(Vector2 position)
        {
            // While the next buoy is close and ahead, weave for its pass point;
            // otherwise aim at the next center-line waypoint.
            if (m_buoyIndex < m_course.Buoys.Count)
            {
                CourseBuoy buoy = m_course.Buoys[m_buoyIndex];
                Vector2 direction = m_buoyDirections[m_buoyIndex];
                Vector2 toBuoy = buoy.Position - position;
                if (Vector2.Dot(toBuoy, direction) > 0f &&
                    toBuoy.sqrMagnitude <= BuoyAimRange * BuoyAimRange)
                {
                    return BuoyPassPoint(buoy, direction, BuoyPassClearance);
                }
            }
            return m_course.Waypoints[m_waypointIndex];
        }

        /// <summary>
        /// Direction of the center-line segment closest to <paramref name="point"/>
        /// — the local travel direction used for pass points and side measurement.
        /// </summary>
        private static Vector2 CourseDirectionAt(CourseDefinition course, Vector2 point)
        {
            List<Vector2> waypoints = course.Waypoints;
            Vector2 best = Vector2.right;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < waypoints.Count; i++)
            {
                Vector2 a = waypoints[i];
                Vector2 b = waypoints[(i + 1) % waypoints.Count];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                Vector2 closest = a + ab * t;
                float sqr = (point - closest).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    if (ab.sqrMagnitude > 1e-8f)
                    {
                        best = ab.normalized;
                    }
                }
            }
            return best;
        }
    }
}