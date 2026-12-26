// Wave Race 86 — course asset authoring (OpenSpec task 4.1).
//
// Generates the nine CourseDefinition assets under
// Assets/WaveRace86/Resources/Courses/ from the coordinates in
// design/course-layouts.md (Streckenführung, land polygons, wave origin/wind,
// BIG/SMALL/RAMP wave zones, original display names). The reference map images
// in design/references/ are design references, not blueprints
// (design/course-map-guide.md): coordinates are original, never traced, and
// CourseValidator.Run is the acceptance gate.
//
// Run via:
//   unity run . --timeout 600 -- -nographics -executeMethod CourseAuthoring.GenerateAll
// CourseValidator.Run regenerates the assets automatically when any are missing.
//
// Idempotent: re-running overwrites the nine assets with the coordinates below.
// Task 4.6 authors the Hard difficulty variant on top of these base (Normal)
// assets (Hard* fields + CourseDefinition.ApplyDifficulty); task 4.5 adds the
// orientation variants. GenerateAll also re-validates every Normal and Hard
// variant with CourseValidator so broken Hard data fails loudly at authoring.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WaveRace86;

/// <summary>
/// Editor generator for the 8 championship lap courses + the open dolphin-park
/// practice/stunt area (specs/courses-and-water/spec.md "Eight championship
/// courses", "Open practice and stunt area").
/// </summary>
public static class CourseAuthoring
{
    private const string CoursesFolder = "Assets/WaveRace86/Resources/Courses";

    // Wave-zone amplitude scales (design/course-layouts.md "Common model").
    private const float BigScale = 1.5f;
    private const float SmallScale = 0.4f;
    private const float RampScale = 1.5f;

    // Buoy sampling (design/assumptions-log.md 4.1 entry 4).
    private const float LaneOffset = 12f;        // lateral slalom offset, metres
    private const float BuoyWaypointMinDist = 22f; // keep this far from waypoints
    private const float BuoyMinSpacing = 12f;    // keep this far from other buoys
    private const float BoundaryMargin = 6f;     // buoys this far inside the perimeter
    private const float LandMargin = 3f;         // buoys this far outside land edges
    private const float ObstacleClearance = 8f;  // sampler keeps this far from obstacles
    private const float BuoyLaneExtent = 20f;    // matches CourseValidator.BuoyLaneExtent
    private const float BuoyLaneClearance = 5f;  // matches CourseValidator.BuoyLaneHalfWidth

    /// <summary>All nine course ids (championship order, dolphin-park last).</summary>
    public static readonly string[] CourseIds =
    {
        "coral-bay",
        "amber-bay",
        "mirror-lake",
        "fortress-reef",
        "harbor-blue",
        "neon-city",
        "frost-coast",
        "palm-atoll",
        "dolphin-park",
    };

    // Hard difficulty variant (task 4.6, specs/courses-and-water/spec.md
    // "Difficulty layout variants"): the Hard line is the Normal line with
    // every non-gate waypoint shifted HardLineOffset metres perpendicular to
    // its outgoing leg, alternating side (a stricter derived line in the same
    // visual grammar, course-layouts.md Decision 1). Hard obstacles = Normal
    // set + the course's extra cluster; Hard buoys are re-sampled on the Hard
    // line around the Hard obstacle set. Hard AI speed is HardAiSpeedModifier
    // (> Normal): the manual's difficulty section raises opponent speed AND
    // obstacle count together (research-log 4.6).
    private const float HardLineOffset = 7f;        // perpendicular waypoint shift, metres
    private const float HardAiSpeedModifier = 1.1f; // vs NormalAiSpeedModifier 1.0
    private const float HardClusterWaypointMin = 14f;  // cluster spot vs Hard waypoints
    private const float HardClusterLaneMin = 16f;      // cluster spot vs extended lane axes
    private const float HardClusterObstacleMin = 8f;   // cluster spot vs other obstacles
    private const float HardClusterBoundaryMin = 7f;   // cluster spot vs perimeter
    private const float HardClusterLandMin = 5f;       // cluster spot vs land edges
    private const float HardClusterRadius = 2.5f;      // cluster obstacle radius
    private const float HardClusterLaneExtent = 20f;  // matches CourseValidator.BuoyLaneExtent
    private const int HardClusterCount = 3;           // extra obstacles per course
    private const int HardExtraCandidates = 14;      // extra sampler candidates on the Hard line

    /// <summary>Generate (or regenerate) all nine course assets.</summary>
    public static void GenerateAll()
    {
        if (!AssetDatabase.IsValidFolder(CoursesFolder))
        {
            AssetDatabase.CreateFolder("Assets/WaveRace86/Resources", "Courses");
        }

        foreach (string id in CourseIds)
        {
            CourseDefinition course = BuildCourse(id);
            ApplyHardVariant(course);
            SaveCourse(course);
            Debug.Log(string.Format(
                "CourseAuthoring: {0} ({1}) — {2} buoys, {3} waypoints, {4:F0} m center line, {5} obstacles, {6} wave zones",
                course.DisplayName, course.CourseId, course.Buoys.Count,
                course.Waypoints.Count, course.CenterLineLength(),
                course.Obstacles.Count, course.WaveZones.Count));
            if (course.HasDifficultyVariant)
            {
                Debug.Log(string.Format(
                    "CourseAuthoring: {0} Hard variant — {1} waypoints, {2} buoys, {3} obstacles, AI speed {4:F1}× (Normal {5:F1}×)",
                    course.DisplayName, course.HardWaypoints.Count, course.HardBuoys.Count,
                    course.HardObstacles.Count, course.HardAiSpeedModifier, course.NormalAiSpeedModifier));

                // Authoring-time gate: the Hard copy must pass the same rules
                // the asset gate uses (spec: both variants validatable by
                // CourseValidator). Throws with the rule message on violation.
                CourseValidator.ValidateForSelfTest(
                    course.ApplyDifficulty(DifficultyVariant.Hard),
                    new HashSet<string>(StringComparer.Ordinal));
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static CourseDefinition BuildCourse(string id)
    {
        switch (id)
        {
            case "coral-bay": return BuildCoralBay();
            case "amber-bay": return BuildAmberBay();
            case "mirror-lake": return BuildMirrorLake();
            case "fortress-reef": return BuildFortressReef();
            case "harbor-blue": return BuildHarborBlue();
            case "neon-city": return BuildNeonCity();
            case "frost-coast": return BuildFrostCoast();
            case "palm-atoll": return BuildPalmAtoll();
            case "dolphin-park": return BuildDolphinPark();
            default: throw new ArgumentException("Unknown course id: " + id, nameof(id));
        }
    }

    private static void SaveCourse(CourseDefinition course)
    {
        string path = CoursesFolder + "/" + course.CourseId + ".asset";
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }
        AssetDatabase.CreateAsset(course, path);
    }

    // ---------- authoring helpers ----------

    private static Vector2 V(float x, float z)
    {
        return new Vector2(x, z);
    }

    private static List<Vector2> P(params Vector2[] points)
    {
        return new List<Vector2>(points);
    }

    private static Color Hex(uint rgb)
    {
        return new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f,
            1f);
    }

    private static CourseDefinition NewCourse(string id, string displayName, bool isLapCourse)
    {
        CourseDefinition course = ScriptableObject.CreateInstance<CourseDefinition>();
        course.CourseId = id;
        course.DisplayName = displayName;
        course.IsLapCourse = isLapCourse;
        return course;
    }

    private static void AddLand(CourseDefinition course, params Vector2[] polygon)
    {
        course.LandPolygons.Add(new LandPolygon { Points = P(polygon) });
    }

    private static void AddZone(CourseDefinition course, WaveZoneKind kind, string label,
        float scale, params Vector2[] polygon)
    {
        course.WaveZones.Add(new WaveZone
        {
            Kind = kind,
            Label = label,
            Polygon = P(polygon),
            AmplitudeScale = scale,
        });
    }

    private static void AddObstacle(CourseDefinition course, ObstacleKind kind,
        float x, float z, float radius)
    {
        course.Obstacles.Add(new CourseObstacle
        {
            Kind = kind,
            Position = V(x, z),
            Radius = radius,
        });
    }

    private static void SetEnvironment(CourseDefinition course, uint sky, uint fog,
        uint light, uint waterTint, CoursePropSet propSet)
    {
        course.Environment.SkyColor = Hex(sky);
        course.Environment.FogColor = Hex(fog);
        course.Environment.LightColor = Hex(light);
        course.Environment.WaterTint = Hex(waterTint);
        course.Environment.PropSet = propSet;
    }

    // ---------- geometry helpers ----------

    /// <summary>Ray-cast point-in-polygon test (Vector2.y is the north coordinate).</summary>
    private static bool PointInPolygon(Vector2 p, List<Vector2> poly)
    {
        bool inside = false;
        int n = poly.Count;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            Vector2 a = poly[i];
            Vector2 b = poly[j];
            if ((a.y > p.y) != (b.y > p.y) &&
                p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private static float DistPointSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float len2 = ab.sqrMagnitude;
        if (len2 < 1e-9f)
        {
            return (p - a).magnitude;
        }
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
        return (p - (a + ab * t)).magnitude;
    }

    /// <summary>Minimum distance from a point to any edge of a closed polygon.</summary>
    private static float DistToPolygon(Vector2 p, List<Vector2> poly)
    {
        float min = float.MaxValue;
        for (int i = 0; i < poly.Count; i++)
        {
            min = Mathf.Min(min, DistPointSeg(p, poly[i], poly[(i + 1) % poly.Count]));
        }
        return min;
    }

    private static float MinDistToPoints(Vector2 p, List<Vector2> points)
    {
        float min = float.MaxValue;
        foreach (Vector2 q in points)
        {
            min = Mathf.Min(min, (p - q).magnitude);
        }
        return min;
    }

    private static float MinDistToObstacles(Vector2 p, List<CourseObstacle> obstacles)
    {
        float min = float.MaxValue;
        foreach (CourseObstacle o in obstacles)
        {
            min = Mathf.Min(min, (p - o.Position).magnitude);
        }
        return min;
    }

    /// <summary>
    /// Mirror of CourseValidator.GetBuoyLane + CheckBuoyLane: the passage lane
    /// of a buoy at <paramref name="pos"/> runs along its nearest center-line
    /// leg of <paramref name="wp"/>, extended ±BuoyLaneExtent around the
    /// projection; every obstacle disc must keep BuoyLaneClearance from that
    /// axis. Same arithmetic as the validator (clamped projection, first-leg
    /// tie-break, identical DistPointSeg), so a candidate accepted here can
    /// never fail the validator's lane rule.
    /// </summary>
    private static bool LaneClear(Vector2 pos, List<Vector2> wp, List<CourseObstacle> obstacles)
    {
        int n = wp.Count;
        float bestSqr = float.MaxValue;
        Vector2 bestClosest = wp[0];
        Vector2 bestA = wp[0];
        Vector2 bestB = wp[1];
        for (int i = 0; i < n; i++)
        {
            Vector2 a = wp[i];
            Vector2 b = wp[(i + 1) % n];
            Vector2 ab = b - a;
            float t = Vector2.Dot(pos - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f);
            t = Mathf.Clamp01(t);
            Vector2 closest = a + ab * t;
            float sqr = (pos - closest).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                bestClosest = closest;
                bestA = a;
                bestB = b;
            }
        }
        Vector2 dir = (bestB - bestA).normalized;
        Vector2 laneStart = bestClosest - dir * BuoyLaneExtent;
        Vector2 laneEnd = bestClosest + dir * BuoyLaneExtent;
        foreach (CourseObstacle obstacle in obstacles)
        {
            if (DistPointSeg(obstacle.Position, laneStart, laneEnd) <
                obstacle.Radius + BuoyLaneClearance)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Samples the buoy sequence along the center line in race order (WR64 slalom):
    /// evenly spaced candidates, alternating Red (left of travel, passed on the
    /// right) / Yellow (right of travel, passed on the left) with a ±12 m lateral
    /// offset. Candidates are skipped near waypoints, outside the boundary margin,
    /// inside (or near) land, near obstacles or near already-placed buoys; an odd
    /// remainder is dropped so the Red/Yellow alternation also holds across the
    /// loop seam (assumptions-log 4.1 entry 4).
    /// </summary>
    private static List<CourseBuoy> SampleBuoys(CourseDefinition course, int targetCount)
    {
        return SampleBuoys(course.Waypoints, course.Obstacles, course.BoundaryPolygon,
            course.LandPolygons, targetCount, 0);
    }

    /// <summary>
    /// Buoy sampler over explicit waypoint/obstacle lists so the Hard
    /// difficulty variant (task 4.6) can re-sample its own line around its own
    /// obstacle set while sharing boundary and land polygons.
    /// <paramref name="extraCandidates"/> widens the candidate budget (used for
    /// the Hard line, where the shifted waypoints and the extra cluster filter
    /// many candidates out); every candidate that passes the filters is kept,
    /// so the placed count may exceed <paramref name="targetCount"/>.
    /// </summary>
    private static List<CourseBuoy> SampleBuoys(List<Vector2> wp, List<CourseObstacle> obstacles,
        List<Vector2> boundary, List<LandPolygon> land, int targetCount, int extraCandidates)
    {
        int n = wp.Count;
        var result = new List<CourseBuoy>();

        // Distribute candidates evenly over the center-line segments: each
        // segment gets basePer or basePer+1 candidates at fractions
        // (k+1)/(per+1), so no candidate lands on a waypoint corner (where the
        // 22 m waypoint filter would kill it). Keeps the placed count close to
        // targetCount even when individual candidates are filtered out.
        int totalCandidates = targetCount + extraCandidates;
        int basePer = totalCandidates / n;
        int extra = totalCandidates % n;
        for (int seg = 0; seg < n; seg++)
        {
            int per = basePer + (seg < extra ? 1 : 0);
            Vector2 a = wp[seg];
            Vector2 b = wp[(seg + 1) % n];
            Vector2 dir = (b - a).normalized;
            Vector2 left = new Vector2(-dir.y, dir.x);

            for (int k = 0; k < per; k++)
            {
                float t = (k + 1f) / (per + 1f);
                Vector2 center = Vector2.Lerp(a, b, t);

                // Parity of PLACED buoys keeps the alternation even after skips.
                bool red = result.Count % 2 == 0;
                Vector2 pos = center + (red ? left : -left) * LaneOffset;

                if (MinDistToPoints(pos, wp) < BuoyWaypointMinDist)
                {
                    continue;
                }
                if (!PointInPolygon(pos, boundary) ||
                    DistToPolygon(pos, boundary) < BoundaryMargin)
                {
                    continue;
                }
                bool nearLand = false;
                foreach (LandPolygon landPoly in land)
                {
                    if (PointInPolygon(pos, landPoly.Points) ||
                        DistToPolygon(pos, landPoly.Points) < LandMargin)
                    {
                        nearLand = true;
                        break;
                    }
                }
                if (nearLand)
                {
                    continue;
                }
                if (MinDistToObstacles(pos, obstacles) < ObstacleClearance)
                {
                    continue;
                }
                // Mirror CourseValidator.CheckBuoyLane so the sampler never
                // places a buoy whose passage lane an obstacle overlaps (the
                // Hard line shift can do this even when the Normal layout was
                // clean — frost-coast).
                if (!LaneClear(pos, wp, obstacles))
                {
                    continue;
                }
                // Mirror CourseValidator.CheckBuoyLane: the obstacle disc must
                // keep BuoyLaneClearance from the buoy's passage lane (its
                // nearest center-line leg extended ±BuoyLaneExtent). The Hard
                // line shift can move a lane onto a Normal obstacle even when
                // the Normal layout was clean (frost-coast).
                if (!LaneClear(pos, wp, obstacles))
                {
                    continue;
                }
                bool tooClose = false;
                foreach (CourseBuoy placed in result)
                {
                    if ((placed.Position - pos).magnitude < BuoyMinSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                {
                    continue;
                }

                result.Add(new CourseBuoy
                {
                    Kind = red ? BuoyKind.Red : BuoyKind.Yellow,
                    Position = pos,
                });
            }
        }

        if (result.Count % 2 != 0)
        {
            result.RemoveAt(result.Count - 1);
        }
        return result;
    }

    // ---------- Hard difficulty variant (task 4.6) ----------

    /// <summary>
    /// Authors the Hard difficulty variant onto a lap course (task 4.6,
    /// specs/courses-and-water/spec.md "Difficulty layout variants"):
    /// HardWaypoints — the Normal line with every non-gate waypoint shifted
    /// HardLineOffset metres perpendicular to its outgoing leg, alternating
    /// side (gate waypoint 0 stays put, so both lines share the physical
    /// Start/Finish gate); HardObstacles — the Normal set plus one extra
    /// cluster; HardBuoys — re-sampled on the Hard line around the Hard
    /// obstacle set (different passing line/sequence). Open areas carry no
    /// Hard variant. AI speed: Normal 1.0×, Hard HardAiSpeedModifier.
    /// </summary>
    private static void ApplyHardVariant(CourseDefinition course)
    {
        if (!course.IsLapCourse)
        {
            return; // open practice area (dolphin-park): no Hard variant
        }

        // 1. Hard line: shift every non-gate waypoint perpendicular to its
        //    ORIGINAL outgoing leg, alternating side; directions are computed
        //    from the Normal line so the result is independent of shift order.
        List<Vector2> hardWp = new List<Vector2>(course.Waypoints);
        int n = course.Waypoints.Count;
        for (int i = 1; i < n; i++)
        {
            Vector2 a = course.Waypoints[i];
            Vector2 b = course.Waypoints[(i + 1) % n];
            Vector2 dir = (b - a).normalized;
            Vector2 left = new Vector2(-dir.y, dir.x);
            float side = i % 2 == 0 ? 1f : -1f;
            hardWp[i] = a + left * (HardLineOffset * side);
        }
        course.HardWaypoints = hardWp;

        // 2. Hard obstacles: the Normal set + one extra cluster. The cluster
        //    uses the course's obstacle kind so its props match the course.
        course.HardObstacles = new List<CourseObstacle>(course.Obstacles);
        ObstacleKind kind = course.Obstacles.Count > 0 ? course.Obstacles[0].Kind : ObstacleKind.Rock;
        course.HardObstacles.AddRange(FindHardCluster(course, hardWp, course.Obstacles, kind));

        // 3. Hard buoys: same sampler, Hard line + Hard obstacle set. The
        //    shifted line and the extra cluster filter many candidates out, so
        //    Hard samples with a wider candidate budget (HardExtraCandidates).
        course.HardBuoys = SampleBuoys(hardWp, course.HardObstacles,
            course.BoundaryPolygon, course.LandPolygons, course.Buoys.Count,
            HardExtraCandidates);

        course.NormalAiSpeedModifier = 1f;
        course.HardAiSpeedModifier = HardAiSpeedModifier;
        course.AiSpeedModifier = 1f;
    }

    /// <summary>
    /// Finds <see cref="HardClusterCount"/> cluster spots along the Hard line:
    /// candidates are lateral offsets of points along each Hard leg. A spot is
    /// accepted only when it keeps clear of the Hard waypoints, the extended
    /// buoy lane axes, every existing obstacle, the boundary and the land —
    /// i.e. it satisfies every CourseValidator obstacle rule plus the sampler's
    /// clearance needs. Throws when no spot fits, so broken Hard data fails at
    /// authoring time instead of shipping a validator violation.
    /// </summary>
    private static List<CourseObstacle> FindHardCluster(CourseDefinition course,
        List<Vector2> hardWp, List<CourseObstacle> existing, ObstacleKind kind)
    {
        var cluster = new List<CourseObstacle>();
        int n = hardWp.Count;
        float[] fractions = { 0.3f, 0.5f, 0.7f };
        float[] distances = { 18f, 24f, 30f };

        // Note: C# has no labeled break — the loops stop through their
        // cluster-count conditions instead.
        for (int i = 0; i < n && cluster.Count < HardClusterCount; i++)
        {
            Vector2 a = hardWp[i];
            Vector2 b = hardWp[(i + 1) % n];
            Vector2 dir = (b - a).normalized;
            Vector2 left = new Vector2(-dir.y, dir.x);
            // The validator's lane axes extend BuoyLaneExtent past each leg end.
            Vector2 axisA = a - dir * HardClusterLaneExtent;
            Vector2 axisB = b + dir * HardClusterLaneExtent;

            for (int f = 0; f < fractions.Length && cluster.Count < HardClusterCount; f++)
            {
                for (int s = 0; s < 2 && cluster.Count < HardClusterCount; s++)
                {
                    for (int d = 0; d < distances.Length && cluster.Count < HardClusterCount; d++)
                    {
                        Vector2 spot = Vector2.Lerp(a, b, fractions[f]) +
                                      left * (distances[d] * (s == 0 ? 1f : -1f));
                        if (!HardClusterSpotFits(course, hardWp, existing, cluster, spot, axisA, axisB))
                        {
                            continue;
                        }
                        cluster.Add(new CourseObstacle
                        {
                            Kind = kind,
                            Position = spot,
                            Radius = HardClusterRadius,
                        });
                    }
                }
            }
        }

        if (cluster.Count < HardClusterCount)
        {
            throw new InvalidOperationException(
                $"Course '{course.CourseId}': only {cluster.Count}/{HardClusterCount} Hard cluster " +
                "spots fit — adjust the Hard line or cluster constraints.");
        }
        return cluster;
    }

    private static bool HardClusterSpotFits(CourseDefinition course, List<Vector2> hardWp,
        List<CourseObstacle> existing, List<CourseObstacle> cluster,
        Vector2 spot, Vector2 axisA, Vector2 axisB)
    {
        if (Mathf.Abs(spot.x) > 300f || Mathf.Abs(spot.y) > 300f)
        {
            return false;
        }
        if (MinDistToPoints(spot, hardWp) < HardClusterWaypointMin)
        {
            return false;
        }
        if (DistPointSeg(spot, axisA, axisB) < HardClusterLaneMin)
        {
            return false;
        }
        var all = new List<CourseObstacle>(existing);
        all.AddRange(cluster);
        if (MinDistToObstacles(spot, all) < HardClusterObstacleMin)
        {
            return false;
        }
        if (!PointInPolygon(spot, course.BoundaryPolygon) ||
            DistToPolygon(spot, course.BoundaryPolygon) < HardClusterBoundaryMin)
        {
            return false;
        }
        foreach (LandPolygon land in course.LandPolygons)
        {
            if (PointInPolygon(spot, land.Points) || DistToPolygon(spot, land.Points) < HardClusterLandMin)
            {
                return false;
            }
        }
        return true;
    }

    // ---------- 1. coral-bay (reference hint: Sunny Beach) ----------
    //
    // Elongated oval around a central east-west sandbar; gate north-center,
    // arrow west => counter-clockwise. Waves roll in from the open south:
    // BIG on the exposed south channel, SMALL in the north channel behind the
    // sandbar, RAMP near the SE corner. Normal has no obstacles — the SE
    // rock/star cluster belongs to the Hard variant (task 4.6).

    private static CourseDefinition BuildCoralBay()
    {
        CourseDefinition c = NewCourse("coral-bay", "Coral Bay", true);

        c.Waypoints = P(
            V(0f, 100f),     // W0 start/finish gate, north-center
            V(-120f, 80f),   // W1 NW corner
            V(-150f, 0f),    // W2 west end
            V(-120f, -80f),  // W3 SW corner
            V(0f, -100f),    // W4 south channel (buoy weaving)
            V(120f, -80f),   // W5 SE corner
            V(150f, 0f),     // W6 east end
            V(120f, 80f));   // W7 NE corner

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(-1f, 0f); // arrow west => CCW loop

        c.BoundaryPolygon = P(
            V(-150f, 150f), V(150f, 150f), V(190f, 70f), V(190f, -70f),
            V(150f, -150f), V(-150f, -150f), V(-190f, -70f), V(-190f, 70f));

        // Central sandbar + tan north shoreline strip.
        AddLand(c,
            V(-95f, 18f), V(-50f, 24f), V(0f, 26f), V(50f, 24f), V(95f, 18f),
            V(95f, -18f), V(50f, -24f), V(0f, -26f), V(-50f, -24f), V(-95f, -18f));
        AddLand(c,
            V(-148f, 120f), V(148f, 120f), V(148f, 147f), V(-148f, 147f));

        // Waves from the open south (beyond the pink dotted south perimeter).
        c.WaveOrigin = V(0f, -220f);
        c.WindDirection = V(0f, 1f);
        AddZone(c, WaveZoneKind.Big, "south channel", BigScale,
            V(-140f, -140f), V(140f, -140f), V(140f, -60f), V(-140f, -60f));
        AddZone(c, WaveZoneKind.Small, "north channel (lee of sandbar)", SmallScale,
            V(-140f, 60f), V(140f, 60f), V(140f, 115f), V(-140f, 115f));
        AddZone(c, WaveZoneKind.Ramp, "SE corner jump", RampScale,
            V(90f, -110f), V(150f, -110f), V(150f, -55f), V(90f, -55f));

        SetEnvironment(c, 0x7EC8E3, 0xBFE3F0, 0xFFF4D6, 0x1F8A8C, CoursePropSet.Tropical);
        c.Buoys = SampleBuoys(c, 10);
        return c;
    }

    // ---------- 2. amber-bay (reference hint: Sunset Bay) ----------
    //
    // L-shaped green island with a narrow peninsula pointing north-east; gate
    // center-west, arrow west. The loop runs south along the west perimeter,
    // past the island's south tip (striped ramp bars), up the peninsula's east
    // channel and back west across the north water. Sunset swell from the
    // west/south-west: BIG on the west and south legs, SMALL in the peninsula
    // lee, RAMP at the south ramp bars.

    private static CourseDefinition BuildAmberBay()
    {
        CourseDefinition c = NewCourse("amber-bay", "Amber Bay", true);

        c.Waypoints = P(
            V(-95f, 55f),     // W0 gate, center-west
            V(-175f, 40f),    // W1 west perimeter
            V(-160f, -55f),   // W2 south-west
            V(-75f, -115f),   // W3 island south tip approach
            V(25f, -125f),    // W4 south ramp section
            V(140f, -55f),    // W5 east channel along the peninsula
            V(160f, 85f),     // W6 peninsula north-east
            V(30f, 95f));     // W7 across the north water

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(-1f, 0f); // arrow west

        c.BoundaryPolygon = P(
            V(-195f, 45f), V(-195f, 120f), V(60f, 120f), V(190f, 90f),
            V(190f, -85f), V(60f, -155f), V(-145f, -155f), V(-195f, -65f));

        // Big green L-island + narrow peninsula pointing north-east.
        AddLand(c,
            V(-20f, -25f), V(-1f, -61f), V(45f, -75f), V(91f, -61f),
            V(110f, -25f), V(91f, 11f), V(45f, 25f), V(-1f, 11f));
        AddLand(c,
            V(70f, 0f), V(110f, 30f), V(125f, 55f), V(95f, 50f), V(75f, 30f));

        // Sunset swell from the west/south-west (pink dotted arc side).
        c.WaveOrigin = V(-230f, -140f);
        c.WindDirection = V(0.85f, 0.52f);
        AddZone(c, WaveZoneKind.Big, "west leg (sunset swell)", BigScale,
            V(-190f, -60f), V(-190f, 110f), V(-110f, 110f), V(-110f, -60f));
        AddZone(c, WaveZoneKind.Big, "south leg (sunset swell)", BigScale,
            V(-140f, -150f), V(60f, -150f), V(60f, -90f), V(-140f, -90f));
        AddZone(c, WaveZoneKind.Small, "peninsula lee (east channel)", SmallScale,
            V(90f, -40f), V(185f, -40f), V(185f, 80f), V(90f, 80f));
        AddZone(c, WaveZoneKind.Ramp, "south ramp bars", RampScale,
            V(-90f, -135f), V(-20f, -135f), V(-20f, -90f), V(-90f, -90f));

        // Two rocks off the racing line (the north-center star cluster is Hard, task 4.6).
        AddObstacle(c, ObstacleKind.Rock, -140f, 90f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, 85f, -130f, 2.5f);

        SetEnvironment(c, 0xF2A65A, 0xF5C89A, 0xFFD9A8, 0x2A6F77, CoursePropSet.SunsetShore);
        c.Buoys = SampleBuoys(c, 12);
        return c;
    }

    // ---------- 3. mirror-lake (reference hint: Drake Lake) ----------
    //
    // Big central rectangular island with shore strips north/east, water
    // channel all around; gate north-east, arrow west => counter-clockwise.
    // Sheltered lake: SMALL almost everywhere, BIG only on the exposed
    // south-west corner and the east channel, RAMP at the oval white marker
    // (west channel). The black square grid becomes four rock obstacles in
    // the east channel (the course's difficulty point; buoys weave around).

    private static CourseDefinition BuildMirrorLake()
    {
        CourseDefinition c = NewCourse("mirror-lake", "Mirror Lake", true);

        c.Waypoints = P(
            V(120f, 120f),    // W0 gate, north-east
            V(0f, 130f),      // W1 west along the north channel
            V(-140f, 90f),    // W2 NW corner
            V(-150f, -30f),   // W3 south along the west channel (oval marker)
            V(-90f, -130f),   // W4 SW corner
            V(60f, -140f),    // W5 east along the south (buoy row)
            V(150f, -80f),    // W6 SE corner
            V(160f, 40f));    // W7 north along the east channel (obstacle grid)

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(-1f, 0f); // arrow west => CCW loop

        c.BoundaryPolygon = P(
            V(-190f, 160f), V(170f, 170f), V(200f, 60f), V(190f, -110f),
            V(80f, -180f), V(-120f, -175f), V(-195f, -60f));

        // Central green island + white/gray shore strips (north and right).
        AddLand(c,
            V(-80f, -60f), V(80f, -60f), V(80f, 60f), V(-80f, 60f));
        AddLand(c,
            V(-85f, 63f), V(85f, 63f), V(85f, 82f), V(-85f, 82f));
        AddLand(c,
            V(83f, -65f), V(102f, -65f), V(102f, 65f), V(83f, 65f));
        AddLand(c,
            V(-45f, 98f), V(-15f, 98f), V(-15f, 114f), V(-45f, 114f));

        // Waves from the lake's open south-west corner (wind toward north-east).
        c.WaveOrigin = V(-230f, -210f);
        c.WindDirection = V(0.739f, 0.674f);
        AddZone(c, WaveZoneKind.Small, "sheltered lake", SmallScale,
            V(-185f, -170f), V(105f, -170f), V(105f, 165f), V(-185f, 165f));
        AddZone(c, WaveZoneKind.Big, "exposed SW corner", BigScale,
            V(-190f, -175f), V(-60f, -175f), V(-60f, -80f), V(-190f, -80f));
        AddZone(c, WaveZoneKind.Big, "east channel", BigScale,
            V(108f, -115f), V(198f, -115f), V(198f, 140f), V(108f, 140f));
        AddZone(c, WaveZoneKind.Ramp, "oval marker (west channel)", RampScale,
            V(-175f, -55f), V(-125f, -55f), V(-125f, -5f), V(-175f, -5f));

        // Black square grid: four rocks guarding the east channel.
        AddObstacle(c, ObstacleKind.Rock, 178f, -15f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, 178f, 15f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, 180f, 50f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, 176f, 80f, 2.5f);

        SetEnvironment(c, 0xA8DCE0, 0xCDE8E4, 0xF2FFF4, 0x2E7D6B, CoursePropSet.Lake);
        c.Buoys = SampleBuoys(c, 10);
        return c;
    }

    // ---------- 4. fortress-reef (reference hint: Marine Fortress) ----------
    //
    // Orange fort west with cross courtyard, gray pier extending east to a
    // circular pad, green docks west; gate north-center, arrow east =>
    // clockwise. The narrow pier is the difficulty point. Waves from the
    // open south: BIG on the south channel and around the east pad, SMALL in
    // the fort's sheltered north channel and inside the west docks (no RAMP
    // on this course per course-layouts.md).

    private static CourseDefinition BuildFortressReef()
    {
        CourseDefinition c = NewCourse("fortress-reef", "Fortress Reef", true);

        c.Waypoints = P(
            V(0f, 130f),      // W0 gate, north-center
            V(110f, 115f),    // W1 east along the north water
            V(170f, 40f),     // W2 around the east circular pad
            V(140f, -60f),    // W3 south channel (buoy pairs)
            V(30f, -110f),    // W4 west along the fort's south
            V(-90f, -95f),    // W5 south-west
            V(-160f, -100f),  // W6 south of the green docks
            V(-190f, 20f));   // W7 west of the docks, heading north

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(1f, 0f); // arrow east => CW loop

        c.BoundaryPolygon = P(
            V(-190f, 150f), V(190f, 150f), V(200f, 20f), V(185f, -110f),
            V(40f, -160f), V(-130f, -160f), V(-200f, -50f));

        // Orange fort with cross courtyard (west-center).
        AddLand(c,
            V(-90f, -50f), V(0f, -50f), V(0f, 50f), V(-90f, 50f));
        // Gray pier east + circular pad (octagon, r = 26).
        AddLand(c,
            V(0f, -15f), V(120f, -15f), V(120f, 15f), V(0f, 15f));
        AddLand(c,
            V(178f, 0f), V(170.4f, 18.4f), V(152f, 26f), V(133.6f, 18.4f),
            V(126f, 0f), V(133.6f, -18.4f), V(152f, -26f), V(170.4f, -18.4f));
        // Green docks west of the fort.
        AddLand(c,
            V(-155f, -55f), V(-105f, -55f), V(-105f, 35f), V(-155f, 35f));

        // Waves from the open south below the perimeter (wind toward north).
        c.WaveOrigin = V(0f, -240f);
        c.WindDirection = V(0f, 1f);
        AddZone(c, WaveZoneKind.Big, "south channel", BigScale,
            V(-180f, -165f), V(175f, -165f), V(175f, -70f), V(-180f, -70f));
        AddZone(c, WaveZoneKind.Big, "east circular pad", BigScale,
            V(115f, -75f), V(200f, -75f), V(200f, 75f), V(115f, 75f));
        AddZone(c, WaveZoneKind.Small, "fort sheltered north channel", SmallScale,
            V(-140f, 55f), V(130f, 55f), V(130f, 145f), V(-140f, 145f));
        AddZone(c, WaveZoneKind.Small, "west docks shelter", SmallScale,
            V(-195f, -110f), V(-100f, -110f), V(-100f, 45f), V(-195f, 45f));

        // Rocks off the racing line (south channel + pad approach).
        AddObstacle(c, ObstacleKind.Rock, 0f, -140f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, -60f, -140f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, 150f, -95f, 2.5f);

        SetEnvironment(c, 0x8FC9E8, 0xC5E2F0, 0xFFF2CC, 0x1E6F8E, CoursePropSet.Fortress);
        c.Buoys = SampleBuoys(c, 10);
        return c;
    }

    // ---------- 5. harbor-blue (reference hint: Port Blue) ----------
    //
    // Harbor with a long gray central island (east-west), dock/pier
    // rectangles north and south-east, yellow land strip on the east edge;
    // gate upper-left, arrow east => clockwise. Waves roll in from the open
    // west (harbor mouth): BIG at the west mouth and the outer north dock
    // leg, SMALL inside the sheltered south-east basin behind the docks,
    // RAMP at the west double-arrow signs. Collidable dock blocks (crates).

    private static CourseDefinition BuildHarborBlue()
    {
        CourseDefinition c = NewCourse("harbor-blue", "Blue Harbor", true);

        c.Waypoints = P(
            V(-150f, 120f),   // W0 gate, upper-left (NW)
            V(-30f, 125f),    // W1 east along the north docks
            V(90f, 100f),     // W2 north-east
            V(150f, 20f),     // W3 around the island's east end
            V(120f, -70f),    // W4 south winding channel (buoy pairs)
            V(30f, -110f),    // W5 south
            V(-80f, -100f),   // W6 south-west
            V(-150f, -20f),   // W7 around the west end
            V(-160f, 60f));   // W8 north back toward the gate

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(1f, 0f); // arrow east => CW loop

        c.BoundaryPolygon = P(
            V(-190f, 160f), V(120f, 160f), V(190f, 80f), V(190f, -100f),
            V(80f, -160f), V(-140f, -160f), V(-190f, -60f));

        // Central gray island (east-west) + north dock + SE pier + east strip.
        AddLand(c,
            V(-80f, 25f), V(60f, 35f), V(110f, 10f), V(60f, -25f),
            V(-80f, -30f), V(-100f, 0f));
        AddLand(c,
            V(10f, 130f), V(100f, 130f), V(100f, 152f), V(10f, 152f));
        AddLand(c,
            V(128f, -50f), V(168f, -50f), V(168f, -20f), V(128f, -20f));
        AddLand(c,
            V(168f, -95f), V(188f, -95f), V(188f, 70f), V(168f, 70f));

        // Waves from the west harbor mouth (wind toward east).
        c.WaveOrigin = V(-240f, 0f);
        c.WindDirection = V(1f, 0f);
        AddZone(c, WaveZoneKind.Big, "west mouth", BigScale,
            V(-195f, -70f), V(-110f, -70f), V(-110f, 110f), V(-195f, 110f));
        AddZone(c, WaveZoneKind.Big, "outer north dock leg", BigScale,
            V(-160f, 95f), V(120f, 95f), V(120f, 165f), V(-160f, 165f));
        AddZone(c, WaveZoneKind.Small, "sheltered SE basin", SmallScale,
            V(-90f, -165f), V(195f, -165f), V(195f, -10f), V(-90f, -10f));
        AddZone(c, WaveZoneKind.Ramp, "west double-arrow signs", RampScale,
            V(-195f, -45f), V(-135f, -45f), V(-135f, 15f), V(-195f, 15f));

        // Collidable dock blocks (crates) off the racing line.
        AddObstacle(c, ObstacleKind.Crate, 55f, 85f, 2f);
        AddObstacle(c, ObstacleKind.Crate, 95f, -45f, 2f);
        AddObstacle(c, ObstacleKind.Crate, -120f, 40f, 2f);

        SetEnvironment(c, 0x87CEEB, 0xBFE0EE, 0xFFF8E7, 0x2A7F9E, CoursePropSet.Harbor);
        c.Buoys = SampleBuoys(c, 10);
        return c;
    }

    // ---------- 6. neon-city (reference hint: Twilight City) ----------
    //
    // City block: central building with red bars, gray roads forming a big
    // loop, green parks north, circular plaza south-west; gate right-center,
    // arrow west => counter-clockwise. Waves from the open east beyond the
    // right perimeter: BIG on the east and north-east legs, SMALL in the
    // sheltered south-west plaza channel, RAMP at the double-arrow signs.
    // Normal derives from Twilight City (Hard) by removing the obstacle
    // cluster and one ramp — only two rocks remain here.

    private static CourseDefinition BuildNeonCity()
    {
        CourseDefinition c = NewCourse("neon-city", "Neon City", true);

        c.Waypoints = P(
            V(175f, 40f),     // W0 gate, right-center
            V(40f, 55f),      // W1 west along the north road
            V(-140f, 110f),   // W2 NW corner
            V(-165f, -30f),   // W3 south past the circular plaza
            V(-95f, -125f),   // W4 SW corner
            V(85f, -140f),    // W5 east along the south road
            V(175f, -55f));   // W6 SE corner, north back to the gate

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(-1f, 0f); // arrow west => CCW loop

        c.BoundaryPolygon = P(
            V(-190f, 150f), V(120f, 170f), V(200f, 90f), V(200f, -90f),
            V(100f, -175f), V(-120f, -170f), V(-195f, -60f));

        // Central building block + north parks + circular plaza (SW quadrant).
        AddLand(c,
            V(-40f, -30f), V(40f, -30f), V(40f, 30f), V(-40f, 30f));
        AddLand(c,
            V(-100f, 120f), V(0f, 120f), V(0f, 150f), V(-100f, 150f));
        AddLand(c,
            V(60f, 90f), V(140f, 90f), V(140f, 125f), V(60f, 125f));
        AddLand(c,
            V(-30f, -80f), V(-38.8f, -58.8f), V(-60f, -50f), V(-81.2f, -58.8f),
            V(-90f, -80f), V(-81.2f, -101.2f), V(-60f, -110f), V(-38.8f, -101.2f));

        // Waves from the open east (wind toward west).
        c.WaveOrigin = V(240f, 0f);
        c.WindDirection = V(-1f, 0f);
        AddZone(c, WaveZoneKind.Big, "east leg", BigScale,
            V(110f, -100f), V(205f, -100f), V(205f, 35f), V(110f, 35f));
        AddZone(c, WaveZoneKind.Big, "north-east leg", BigScale,
            V(60f, 35f), V(205f, 35f), V(205f, 175f), V(60f, 175f));
        AddZone(c, WaveZoneKind.Small, "sheltered SW plaza channel", SmallScale,
            V(-190f, -160f), V(-20f, -160f), V(-20f, -20f), V(-190f, -20f));
        AddZone(c, WaveZoneKind.Ramp, "right double-arrow sign", RampScale,
            V(140f, 10f), V(195f, 10f), V(195f, 70f), V(140f, 70f));
        AddZone(c, WaveZoneKind.Ramp, "left double-arrow sign", RampScale,
            V(-195f, 55f), V(-135f, 55f), V(-135f, 125f), V(-195f, 125f));

        // Hard's obstacle cluster and one ramp are removed in Normal: two rocks.
        AddObstacle(c, ObstacleKind.Rock, 120f, 80f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, -40f, -160f, 2.5f);

        SetEnvironment(c, 0x5B4A8A, 0x8A6FA8, 0xFFC9E8, 0x3A2E6E, CoursePropSet.CityNeon);
        c.Buoys = SampleBuoys(c, 10);
        return c;
    }

    // ---------- 7. frost-coast (reference hint: Glacier Coast) ----------
    //
    // From glacier_coast.png: a big white ice/glacier mass with a red drawn
    // route snaking around it, ice-block obstacles, narrow passages and a
    // ramp section. Gate south-east heading north along the red route (user
    // decision) => counter-clockwise. Waves from the open south-east cold
    // sea: BIG on the east ice edge and the south ramp, SMALL inside the
    // narrow west ice-block channel, RAMP at the magazine's big-jump
    // callout. Ice masses are land polygons; floating ice blocks are obstacles.

    private static CourseDefinition BuildFrostCoast()
    {
        CourseDefinition c = NewCourse("frost-coast", "Frost Coast", true);

        c.Waypoints = P(
            V(150f, -150f),   // W0 gate, south-east
            V(150f, -40f),    // W1 north along the east ice edge
            V(120f, 60f),     // W2 curving around the ice cap
            V(0f, 120f),      // W3 north of the ice cap
            V(-150f, 40f),    // W4 west side (water channel west of the ice)
            V(-60f, -80f),    // W5 south through the narrow ice channel
            V(60f, -110f));   // W6 east along the south ramp

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(0f, 1f); // heading north along the red route

        c.BoundaryPolygon = P(
            V(-190f, 170f), V(140f, 180f), V(205f, 60f), V(210f, -110f),
            V(110f, -195f), V(-120f, -195f), V(-195f, -60f));

        // Big white glacier/ice mass (center-north, north lobe kept below the
        // W3 north channel) + floating ice + rock.
        AddLand(c,
            V(-120f, -20f), V(-40f, -60f), V(60f, -50f), V(110f, 10f),
            V(85f, 70f), V(5f, 95f), V(-75f, 85f), V(-125f, 35f));
        AddLand(c,
            V(140f, 20f), V(170f, 30f), V(165f, 60f), V(135f, 50f));
        AddLand(c,
            V(-160f, 90f), V(-130f, 100f), V(-135f, 130f), V(-165f, 120f));
        AddLand(c,
            V(170f, -80f), V(190f, -70f), V(185f, -45f), V(165f, -55f));

        // Waves from the open south-east cold sea (wind toward north-west).
        c.WaveOrigin = V(220f, -220f);
        c.WindDirection = V(-0.707f, 0.707f);
        AddZone(c, WaveZoneKind.Big, "east ice edge", BigScale,
            V(115f, -160f), V(205f, -160f), V(205f, 90f), V(115f, 90f));
        AddZone(c, WaveZoneKind.Big, "south ramp", BigScale,
            V(-80f, -190f), V(110f, -190f), V(110f, -70f), V(-80f, -70f));
        AddZone(c, WaveZoneKind.Small, "narrow west ice channel", SmallScale,
            V(-190f, -60f), V(-105f, -60f), V(-105f, 120f), V(-190f, 120f));
        AddZone(c, WaveZoneKind.Ramp, "big-jump callout", RampScale,
            V(-20f, -150f), V(60f, -150f), V(60f, -90f), V(-20f, -90f));

        // Floating ice blocks in the channels (obstacles, not land).
        AddObstacle(c, ObstacleKind.IceBlock, -150f, -20f, 3f);
        AddObstacle(c, ObstacleKind.IceBlock, 20f, -140f, 3f);
        AddObstacle(c, ObstacleKind.IceBlock, 100f, -20f, 3f);
        AddObstacle(c, ObstacleKind.IceBlock, -40f, 108f, 3f);

        SetEnvironment(c, 0xBFD8E8, 0xD8E8F0, 0xEAF4FF, 0x4A7A9E, CoursePropSet.Frost);
        c.Buoys = SampleBuoys(c, 8);
        return c;
    }

    // ---------- 8. palm-atoll (reference hint: Southern Island) ----------
    //
    // Dumbbell: two big round sand islands linked by a white bridge, plus a
    // T-pier descending to a third round island; gate north-center, arrow
    // west => counter-clockwise. Waves from the open south ocean: BIG on the
    // south channel and both outer ramp sections, SMALL in the north channel
    // behind the dumbbell, RAMP at the SW and SE double-arrow signs.

    private static CourseDefinition BuildPalmAtoll()
    {
        CourseDefinition c = NewCourse("palm-atoll", "Palm Atoll", true);

        c.Waypoints = P(
            V(0f, 130f),      // W0 gate, north-center
            V(-110f, 110f),   // W1 west along the north water
            V(-170f, 30f),    // W2 around the west island
            V(-120f, -70f),   // W3 SW ramp section
            V(-30f, -130f),   // W4 south channel (buoy row)
            V(90f, -100f),    // W5 SE ramp section
            V(168f, -10f),    // W6 around the east island
            V(120f, 90f));    // W7 NE, back to the gate

        c.StartGatePosition = c.Waypoints[0];
        c.StartGateDirection = V(-1f, 0f); // arrow west => CCW loop

        c.BoundaryPolygon = P(
            V(-195f, 150f), V(150f, 160f), V(200f, 60f), V(195f, -60f),
            V(90f, -160f), V(-90f, -165f), V(-195f, -70f));

        // West sand island (octagon, center -110,10 r45) + east island
        // (center 110,-10 r45) + white bridge + T-pier + third island.
        AddLand(c,
            V(-65f, 10f), V(-78.2f, 41.8f), V(-110f, 55f), V(-141.8f, 41.8f),
            V(-155f, 10f), V(-141.8f, -21.8f), V(-110f, -35f), V(-78.2f, -21.8f));
        AddLand(c,
            V(155f, -10f), V(141.8f, 21.8f), V(110f, 35f), V(78.2f, 21.8f),
            V(65f, -10f), V(78.2f, -41.8f), V(110f, -55f), V(141.8f, -41.8f));
        AddLand(c,
            V(-62f, -4f), V(62f, -14f), V(62f, 14f), V(-62f, 24f));
        AddLand(c,
            V(-8f, 10f), V(8f, 10f), V(8f, -70f), V(-8f, -70f));
        AddLand(c,
            V(28f, -95f), V(19.8f, -75.2f), V(0f, -67f), V(-19.8f, -75.2f),
            V(-28f, -95f), V(-19.8f, -114.8f), V(0f, -123f), V(19.8f, -114.8f));

        // Waves from the open south ocean (wind toward north).
        c.WaveOrigin = V(0f, -240f);
        c.WindDirection = V(0f, 1f);
        AddZone(c, WaveZoneKind.Big, "south channel", BigScale,
            V(-140f, -170f), V(140f, -170f), V(140f, -60f), V(-140f, -60f));
        AddZone(c, WaveZoneKind.Big, "west outer ramp", BigScale,
            V(-195f, -90f), V(-100f, -90f), V(-100f, 40f), V(-195f, 40f));
        AddZone(c, WaveZoneKind.Big, "east outer ramp", BigScale,
            V(80f, -110f), V(195f, -110f), V(195f, 40f), V(80f, 40f));
        AddZone(c, WaveZoneKind.Small, "north channel behind dumbbell", SmallScale,
            V(-150f, 55f), V(150f, 55f), V(150f, 165f), V(-150f, 165f));
        AddZone(c, WaveZoneKind.Ramp, "SW double-arrow sign", RampScale,
            V(-160f, -110f), V(-90f, -110f), V(-90f, -50f), V(-160f, -50f));
        AddZone(c, WaveZoneKind.Ramp, "SE double-arrow sign", RampScale,
            V(60f, -130f), V(130f, -130f), V(130f, -70f), V(60f, -70f));

        // Rocks off the racing line at the outer ramp sections.
        AddObstacle(c, ObstacleKind.Rock, -180f, -40f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, 180f, -50f, 2.5f);
        AddObstacle(c, ObstacleKind.Rock, 40f, -145f, 2.5f);

        SetEnvironment(c, 0x6FC3E8, 0xB8E4F0, 0xFFF6D8, 0x18A0A8, CoursePropSet.PalmAtoll);
        c.Buoys = SampleBuoys(c, 10);
        return c;
    }

    // ---------- 9. dolphin-park (open practice & stunt area) ----------
    //
    // NOT a lap course: open water around a large crescent/C-shaped green
    // island with a tan sand shore, plus a small SW tree island. No buoy
    // sequence, no start/finish gate order, no lap counting (spec
    // "Open practice and stunt area"). The red stunt route with ~4-5 yellow
    // ramp signs becomes four RAMP zones along the island's inner edge.
    // Waves from the open south: BIG on the exposed south side, SMALL in the
    // sheltered inner crescent.

    private static CourseDefinition BuildDolphinPark()
    {
        CourseDefinition c = NewCourse("dolphin-park", "Dolphin Park — Free Training", false);

        // Open area: no waypoints, no buoys, no gate (all left empty/zero).
        c.Waypoints = new List<Vector2>();
        c.Buoys = new List<CourseBuoy>();
        c.StartGatePosition = Vector2.zero;
        c.StartGateDirection = Vector2.zero;

        // Playable region stays within ±300 m of the origin.
        c.BoundaryPolygon = P(
            V(-285f, -270f), V(270f, -285f), V(290f, 10f),
            V(260f, 280f), V(-270f, 285f), V(-290f, -10f));

        // Tan sand shore crescent (outer r155 / inner r70) under the green
        // crescent (outer r140 / inner r75); the C opens to the east.
        AddLand(c,
            V(77.5f, 134.2f), V(0f, 155f), V(-77.5f, 134.2f), V(-134.2f, 77.5f),
            V(-155f, 0f), V(-134.2f, -77.5f), V(-77.5f, -134.2f), V(0f, -155f),
            V(77.5f, -134.2f),
            V(35f, -60.6f), V(60.6f, -35f), V(70f, 0f), V(60.6f, 35f), V(35f, 60.6f));
        AddLand(c,
            V(70f, 121.2f), V(0f, 140f), V(-70f, 121.2f), V(-121.2f, 70f),
            V(-140f, 0f), V(-121.2f, -70f), V(-70f, -121.2f), V(0f, -140f),
            V(70f, -121.2f),
            V(37.5f, -65f), V(65f, -37.5f), V(75f, 0f), V(65f, 37.5f), V(37.5f, 65f));
        // Small SW tree island.
        AddLand(c,
            V(-160f, -170f), V(-168.8f, -148.8f), V(-190f, -140f), V(-211.2f, -148.8f),
            V(-220f, -170f), V(-211.2f, -191.2f), V(-190f, -200f), V(-168.8f, -191.2f));

        // Waves from the open south (wind north).
        c.WaveOrigin = V(0f, -300f);
        c.WindDirection = V(0f, 1f);
        AddZone(c, WaveZoneKind.Big, "exposed south side", BigScale,
            V(-290f, -290f), V(290f, -290f), V(290f, -40f), V(-290f, -40f));
        AddZone(c, WaveZoneKind.Small, "sheltered inner crescent", SmallScale,
            V(70f, 0f), V(49.5f, 49.5f), V(0f, 70f), V(-49.5f, 49.5f),
            V(-70f, 0f), V(-49.5f, -49.5f), V(0f, -70f), V(49.5f, -49.5f));
        // Yellow-sign jumps along the island's inner edge (stunt route).
        AddZone(c, WaveZoneKind.Ramp, "north inner jump", RampScale,
            V(-15f, 40f), V(15f, 40f), V(15f, 70f), V(-15f, 70f));
        AddZone(c, WaveZoneKind.Ramp, "west inner jump", RampScale,
            V(-70f, -15f), V(-40f, -15f), V(-40f, 15f), V(-70f, 15f));
        AddZone(c, WaveZoneKind.Ramp, "south inner jump", RampScale,
            V(-15f, -70f), V(15f, -70f), V(15f, -40f), V(-15f, -40f));
        AddZone(c, WaveZoneKind.Ramp, "SE inner jump", RampScale,
            V(25f, -55f), V(55f, -55f), V(55f, -25f), V(25f, -25f));

        SetEnvironment(c, 0x7ECDE8, 0xC2E8F2, 0xFFFBE8, 0x1560A8, CoursePropSet.DolphinPark);
        return c;
    }
}