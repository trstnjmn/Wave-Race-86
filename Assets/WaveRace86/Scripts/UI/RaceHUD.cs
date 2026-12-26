using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using WaveRace86; // CourseDefinition, AiRacer, WaypointFollower (tasks 3.1/4.4)

// Wave Race 86 — race HUD (OpenSpec task 6.2).
//
// Binding from openspec/changes/build-wave-race-86/specs/hud-and-feedback/
// spec.md: "Race HUD elements" (elapsed time, lap time, best lap time in red,
// rank, lap number, speed, live order, number of misses as X marks, opponent
// indicator and power meter), "Power meter MAX state" (5 segments + MAX POWER
// label at level 5), "Course Out guide arrow" (red arrow within 8 m of the
// perimeter pointing back toward the course) and "Start/Finish time
// difference" (+1.3 s behind the opponent ahead, MUST NOT appear when
// leading). WR64 layout per research-log task 6.2: best lap in red, misses as
// X marks bottom-left, power meter bottom-right, order at the right edge with
// the player's row highlighted, rank top-center, gate time difference vs the
// rider ahead.
//
// design.md Decision 3: `RaceHudFormat` below is pure C# (no MonoBehaviour,
// no physics) so every formatting/geometry rule is headless-testable —
// WaveRace86SelfTest.CheckRaceHud covers them. `RaceHUD` is the thin uGUI
// driver: it builds its own overlay canvas in code (design.md Decision 10:
// plain UnityEngine.UI.Text, no TMP; same palette as MenuController) and
// forwards race state to the pure helpers each frame.
//
// Wiring: add this component to any GameObject in the Race scene; it finds
// RaceManager/JetskiController itself (like MenuController does). The
// CourseDefinition field is optional — the guide arrow and the live order
// need the course waypoints/boundary; without it those elements stay hidden
// (course instantiation wires the course with the AI roster).
//
// Time bookkeeping: RaceState records laps but no timestamps, so the HUD
// anchors its own clocks — elapsed/lap time start at GO (RaceManager.
// CountdownFinished) and opponent gate times are polled from their RaceState
// lap counts (assumptions-log task 6.2).

/// <summary>
/// Pure HUD formatting and guidance geometry (design.md Decision 3): every
/// rule the specs state about what the HUD SHOWS lives here as a static
/// function so WaveRace86SelfTest can verify it headlessly. The MonoBehaviour
/// driver (<see cref="RaceHUD"/>) owns presentation only.
/// </summary>
public static class RaceHudFormat
{
    /// <summary>Spec scenario "Near boundary": the guide arrow appears within
    /// 8 m of the perimeter boundary.</summary>
    public const float GuideArrowRangeMeters = 8f;

    /// <summary>WR64 shows the opponent indicator only when a rival is close
    /// behind; the specs fix no range, 60 m is an assumption (assumptions-log
    /// task 6.2).</summary>
    public const float OpponentIndicatorRangeMeters = 60f;

    /// <summary>
    /// Lap/elapsed/best-lap display format "mm:ss.ff" (assumptions-log 6.2);
    /// minutes are not capped (a long race reads e.g. "61:11.25"). Invalid or
    /// negative input (no lap yet) reads "--:--.--".
    /// </summary>
    public static string FormatLapTime(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
        {
            return "--:--.--";
        }
        int centis = Mathf.RoundToInt(seconds * 100f);
        int minutes = centis / 6000;
        int secs = (centis / 100) % 60;
        int cs = centis % 100;
        // InvariantCulture: the HUD format is locale-independent (a de-DE
        // culture would otherwise render the decimal separator as a comma).
        return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}.{2:00}", minutes, secs, cs);
    }

    /// <summary>
    /// Speed readout as integer km/h (assumptions-log 6.2 — the specs fix no
    /// unit; WR64 NA shows MPH, JP/EU KPH, research-log 6.2). Floored so the
    /// display never overstates the craft speed; negative input clamps to 0.
    /// </summary>
    public static string FormatSpeed(float metersPerSecond)
    {
        float kmh = Mathf.Max(0f, metersPerSecond) * 3.6f;
        return Mathf.FloorToInt(kmh).ToString();
    }

    /// <summary>Filled power-meter segments: engine power clamped to the
    /// 0–<see cref="Constants.MaxPower"/> band (spec "Power meter MAX state":
    /// the meter shows 5 segments).</summary>
    public static int PowerSegmentCount(int power)
    {
        return Mathf.Clamp(power, 0, Constants.MaxPower);
    }

    /// <summary>True once level 5 is reached — the MAX POWER label appears
    /// (spec scenario "Reach level 5").</summary>
    public static bool IsMaxPower(int power)
    {
        return power >= Constants.MaxPower;
    }

    /// <summary>
    /// Miss marks: one "X" per miss, space-separated (WR64 draws an X on the
    /// markers per miss, research-log 6.2), clamped to the miss limit; no
    /// misses read as an empty string.
    /// </summary>
    public static string MissMarks(int misses)
    {
        int count = Mathf.Clamp(misses, 0, Constants.MissLimit);
        if (count <= 0)
        {
            return string.Empty;
        }
        string[] marks = new string[count];
        for (int i = 0; i < count; i++)
        {
            marks[i] = "X";
        }
        return string.Join(" ", marks);
    }

    /// <summary>
    /// Start/Finish gate time difference vs the opponent immediately ahead,
    /// spec scenario format "+1.3 s" (one decimal). Empty when the player
    /// leads (<paramref name="secondsBehind"/> &lt;= 0) — the spec MUST NOT
    /// show the difference when leading.
    /// </summary>
    public static string FormatGateGap(float secondsBehind)
    {
        if (float.IsNaN(secondsBehind) || secondsBehind <= 0f)
        {
            return string.Empty;
        }
        // InvariantCulture: "+1.3 s" must keep the period decimal separator
        // regardless of the player's locale (the "0.0" specifier would
        // otherwise follow the current culture, e.g. "+1,3 s" on de-DE).
        return string.Format(CultureInfo.InvariantCulture, "+{0:0.0} s", secondsBehind);
    }

    /// <summary>Position ordinal for the rank/order displays: "1ST", "2ND",
    /// "3RD", "4TH" … (11th–13th take "TH"); positions below 1 read "--".</summary>
    public static string Ordinal(int position)
    {
        if (position < 1)
        {
            return "--";
        }
        string suffix;
        int lastTwo = position % 100;
        if (lastTwo >= 11 && lastTwo <= 13)
        {
            suffix = "TH";
        }
        else
        {
            switch (position % 10)
            {
                case 1: suffix = "ST"; break;
                case 2: suffix = "ND"; break;
                case 3: suffix = "RD"; break;
                default: suffix = "TH"; break;
            }
        }
        return position.ToString() + suffix;
    }

    /// <summary>
    /// Shortest distance from <paramref name="p"/> to the closed boundary
    /// polyline (min over all edges); float.MaxValue when the polygon is
    /// missing or degenerate.
    /// </summary>
    public static float DistanceToBoundary(Vector2 p, IList<Vector2> polygon)
    {
        if (polygon == null || polygon.Count < 2)
        {
            return float.MaxValue;
        }
        return Vector2.Distance(p, NearestPointOnPolygon(p, polygon));
    }

    /// <summary>
    /// The point of the closed polyline closest to <paramref name="p"/> (the
    /// polyline is treated as closed: last vertex connects to the first).
    /// </summary>
    public static Vector2 NearestPointOnPolygon(Vector2 p, IList<Vector2> polygon)
    {
        if (polygon == null || polygon.Count < 2)
        {
            return p;
        }
        Vector2 best = polygon[0];
        float bestSq = float.MaxValue;
        int n = polygon.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % n];
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float t = lenSq <= 1e-9f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 q = a + ab * t;
            float sq = (q - p).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = q;
            }
        }
        return best;
    }

    /// <summary>
    /// Spec "Course Out guide arrow": the red arrow shows while the craft is
    /// within <see cref="GuideArrowRangeMeters"/> of the perimeter boundary,
    /// or while it is actually outside (<see cref="RaceState.IsOutside"/>).
    /// </summary>
    public static bool GuideArrowVisible(Vector2 position, IList<Vector2> boundaryPolygon, bool isOutside)
    {
        if (isOutside)
        {
            return true;
        }
        return DistanceToBoundary(position, boundaryPolygon) <= GuideArrowRangeMeters;
    }

    /// <summary>
    /// The nearest point that counts as valid course water: the nearest
    /// center-line waypoint (CourseValidator guarantees waypoints sit inside
    /// the boundary, so they are always valid). Open areas without waypoints
    /// fall back to the nearest boundary point nudged 2 m toward the polygon
    /// centroid; with neither, the position itself.
    /// </summary>
    public static Vector2 NearestValidCoursePoint(Vector2 position, IList<Vector2> waypoints,
        IList<Vector2> boundaryPolygon)
    {
        if (waypoints != null && waypoints.Count > 0)
        {
            return waypoints[NearestWaypointIndex(position, waypoints)];
        }
        if (boundaryPolygon != null && boundaryPolygon.Count >= 2)
        {
            Vector2 centroid = Vector2.zero;
            foreach (Vector2 q in boundaryPolygon)
            {
                centroid += q;
            }
            centroid /= boundaryPolygon.Count;
            Vector2 nearest = NearestPointOnPolygon(position, boundaryPolygon);
            Vector2 inward = centroid - nearest;
            return inward.sqrMagnitude > 1e-6f ? nearest + inward.normalized * 2f : nearest;
        }
        return position;
    }

    /// <summary>
    /// Index of the waypoint closest to <paramref name="position"/> — the
    /// player's progress key stand-in (the AI racers report their follower's
    /// current waypoint directly; the player has no follower yet).
    /// </summary>
    public static int NearestWaypointIndex(Vector2 position, IList<Vector2> waypoints)
    {
        if (waypoints == null || waypoints.Count == 0)
        {
            return 0;
        }
        int best = 0;
        float bestSq = float.MaxValue;
        for (int i = 0; i < waypoints.Count; i++)
        {
            float sq = (waypoints[i] - position).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = i;
            }
        }
        return best;
    }

    /// <summary>
    /// Live order: 1 + the number of opponents strictly ahead of the player
    /// (progress key = laps * span + waypoint index). Ties keep the player's
    /// place — WR64 breaks gate ties by crossing time, which this key ignores
    /// (assumptions-log 6.2).
    /// </summary>
    public static int ComputeOrder(int playerKey, int[] opponentKeys)
    {
        int order = 1;
        if (opponentKeys != null)
        {
            foreach (int key in opponentKeys)
            {
                if (key > playerKey)
                {
                    order++;
                }
            }
        }
        return order;
    }

    /// <summary>
    /// WR64 "Opponent Indicator" (research-log 6.2): index of the opponent
    /// closest BEHIND the player within <paramref name="rangeMeters"/>
    /// (behind = the vector to the rival points against the heading), or -1
    /// when nobody qualifies.
    /// </summary>
    public static int ClosestOpponentBehind(Vector2 playerPosition, Vector2 playerHeading,
        IList<Vector2> opponentPositions, float rangeMeters)
    {
        int best = -1;
        float bestSq = rangeMeters * rangeMeters;
        Vector2 heading = playerHeading.sqrMagnitude > 1e-6f ? playerHeading.normalized : Vector2.up;
        int count = opponentPositions != null ? opponentPositions.Count : 0;
        for (int i = 0; i < count; i++)
        {
            Vector2 to = opponentPositions[i] - playerPosition;
            if (Vector2.Dot(to, heading) >= 0f)
            {
                continue; // ahead or beside — not an indicator
            }
            float sq = to.sqrMagnitude;
            if (sq <= bestSq)
            {
                bestSq = sq;
                best = i;
            }
        }
        return best;
    }
}
/// <summary>
/// Thin uGUI driver for the race HUD (task 6.2): builds an overlay canvas in
/// code, subscribes to <see cref="RaceManager"/>'s countdown/finish events and
/// forwards the live race state to the pure <see cref="RaceHudFormat"/> rules
/// every frame. Add it to any GameObject in the Race scene (it locates
/// RaceManager/JetskiController itself, like MenuController).
/// </summary>
public class RaceHUD : MonoBehaviour
{
    // Palette shared with MenuController (design/menu-style.md colors).
    private static readonly Color AccentLime = new Color(0.714f, 0.898f, 0.165f); // #B6E52A
    private static readonly Color TextWhite = new Color(0.910f, 1.000f, 1.000f);  // #E8FFFF
    private static readonly Color DimWhite = new Color(0.750f, 0.800f, 0.800f);
    private static readonly Color BestLapRed = new Color(1.000f, 0.300f, 0.300f);
    private static readonly Color GuideRed = new Color(1.000f, 0.200f, 0.200f);
    private static readonly Color SegmentOff = new Color(0.150f, 0.180f, 0.200f);

    /// <summary>Progress-key lap span: waypoint indices stay far below this,
    /// so laps dominate and the waypoint index breaks ties within a lap.</summary>
    private const int ProgressLapSpan = 10000;

    [Tooltip("Race driver; found in the scene when null (like MenuController).")]
    [SerializeField] private RaceManager m_raceManager;

    [Tooltip("Player watercraft (speed readout, heading); found in the scene when null.")]
    [SerializeField] private JetskiController m_jetski;

    [Tooltip("Optional course geometry for the guide arrow and the live order; " +
              "those two elements stay hidden while null.")]
    [SerializeField] private CourseDefinition m_course;

    private RaceManager m_race;
    private RectTransform m_root;

    private Text m_elapsedText;
    private Text m_lapText;
    private Text m_bestLapText;
    private Text m_rankText;
    private Text m_lapNumberText;
    private Text m_countdownText;
    private Text m_gapText;
    private Text m_speedText;
    private Text m_missText;
    private Text m_orderText;
    private Text m_opponentText;
    private Text m_maxPowerText;
    private Text m_guideArrow;
    private readonly List<Image> m_segments = new List<Image>();

    // Clocks anchored by this HUD (RaceState records laps, not timestamps).
    private float m_raceStart = -1f;   // Time.time at GO
    private float m_lapStart = -1f;    // Time.time at the last gate crossing
    private float m_bestLap = -1f;     // best completed lap this race (-1 = none)
    private int m_lastLaps = -1;       // LapsCompleted seen last frame (-1 = clocks unset)
    private bool m_goShown;
    private float m_goFlashUntil = -1f;
    private float m_gapUntil = -1f;

    // Opponent tracking (the AI roster arrives with course instantiation, so
    // the scan repeats while empty and stays cheap once populated).
    private readonly List<AiRacer> m_opponents = new List<AiRacer>();
    private readonly List<Vector2> m_opponentPositions = new List<Vector2>();
    private readonly Dictionary<int, int> m_lastOpponentLaps = new Dictionary<int, int>();
    private readonly Dictionary<int, float> m_opponentGateTimes = new Dictionary<int, float>();
    private float m_rescanTimer;

    // Live order (rebuilt every frame; at most roster-size entries).
    private readonly List<int> m_orderIds = new List<int>();
    private readonly List<int> m_orderKeys = new List<int>();
    private int m_rank = 1;

    private static Font s_font;

    private void Start()
    {
        m_race = m_raceManager != null ? m_raceManager : FindFirstObjectByType<RaceManager>();
        if (m_jetski == null)
        {
            m_jetski = FindFirstObjectByType<JetskiController>();
        }
        if (m_race != null)
        {
            m_race.CountdownChanged += OnCountdownChanged;
            m_race.CountdownFinished += OnCountdownFinished;
            m_race.RaceEnded += OnRaceEnded;
        }
        BuildCanvas();
    }

    private void OnDestroy()
    {
        if (m_race != null)
        {
            m_race.CountdownChanged -= OnCountdownChanged;
            m_race.CountdownFinished -= OnCountdownFinished;
            m_race.RaceEnded -= OnRaceEnded;
        }
    }

    // --- UI construction ------------------------------------------------------

    private void BuildCanvas()
    {
        GameObject canvasGo = new GameObject("RaceHudCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10; // above the MenuCanvas overlay

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        m_root = canvasGo.GetComponent<RectTransform>();
        Stretch(m_root);

        // Top-left: elapsed / lap / best-lap times (best lap in red — spec
        // "Race HUD elements", WR64 manual "Screen Display").
        m_elapsedText = CreateText("Elapsed", "TIME  --:--.--", 32, TextWhite,
            new Vector2(0.02f, 0.955f), TextAnchor.UpperLeft);
        m_lapText = CreateText("LapTime", "LAP   --:--.--", 32, TextWhite,
            new Vector2(0.02f, 0.915f), TextAnchor.UpperLeft);
        m_bestLapText = CreateText("BestLap", "BEST  --:--.--", 32, BestLapRed,
            new Vector2(0.02f, 0.875f), TextAnchor.UpperLeft);

        // Top-center: rank + lap number; countdown takes the screen middle.
        m_rankText = CreateText("Rank", "--", 64, TextWhite,
            new Vector2(0.5f, 0.93f), TextAnchor.MiddleCenter);
        m_lapNumberText = CreateText("LapNumber", "LAP 1/3", 28, TextWhite,
            new Vector2(0.5f, 0.865f), TextAnchor.MiddleCenter);
        m_countdownText = CreateText("Countdown", string.Empty, 120, AccentLime,
            new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter);
        m_countdownText.gameObject.SetActive(false);

        // Start/Finish time difference vs the rider ahead (hidden until a
        // gate crossing while not leading; spec "Start/Finish time difference").
        m_gapText = CreateText("GateGap", string.Empty, 44, TextWhite,
            new Vector2(0.5f, 0.72f), TextAnchor.MiddleCenter);
        m_gapText.gameObject.SetActive(false);

        // Right edge: live order (WR64 "Order" panel; the player's row red).
        m_orderText = CreateText("Order", string.Empty, 26, TextWhite,
            new Vector2(0.98f, 0.72f), TextAnchor.UpperRight);
        m_orderText.rectTransform.sizeDelta = new Vector2(0f, 140f);

        // Bottom-right: speed + 5-segment power meter with MAX POWER label.
        m_speedText = CreateText("Speed", "0 KM/H", 44, TextWhite,
            new Vector2(0.98f, 0.115f), TextAnchor.UpperRight);
        m_maxPowerText = CreateText("MaxPower", string.Empty, 26, BestLapRed,
            new Vector2(0.94f, 0.095f), TextAnchor.MiddleCenter);
        m_maxPowerText.gameObject.SetActive(false);
        BuildPowerMeter();

        // Bottom-left: miss X marks (WR64: one X per miss).
        m_missText = CreateText("Misses", string.Empty, 40, BestLapRed,
            new Vector2(0.02f, 0.05f), TextAnchor.LowerLeft);

        // Bottom-center: opponent indicator (closest rival behind).
        m_opponentText = CreateText("OpponentIndicator", string.Empty, 26, DimWhite,
            new Vector2(0.5f, 0.06f), TextAnchor.MiddleCenter);
        m_opponentText.gameObject.SetActive(false);

        // Guide arrow: red "→" rotated toward the nearest valid course point
        // (spec "Course Out guide arrow"; LegacyRuntime.ttf covers U+2192).
        m_guideArrow = CreateText("GuideArrow", "\u2192", 72, GuideRed,
            new Vector2(0.5f, 0.62f), TextAnchor.MiddleCenter);
        m_guideArrow.gameObject.SetActive(false);
    }

    private void BuildPowerMeter()
    {
        RectTransform meter = new GameObject("PowerMeter").AddComponent<RectTransform>();
        meter.SetParent(m_root, false);
        meter.anchorMin = meter.anchorMax = new Vector2(0.94f, 0.05f);
        meter.sizeDelta = Vector2.zero;
        meter.anchoredPosition = Vector2.zero;

        // Five segments in a row; filled = lime, empty = dark (spec "Power
        // meter MAX state": the meter shows 5 segments, MAX POWER at level 5).
        for (int i = 0; i < Constants.MaxPower; i++)
        {
            GameObject seg = new GameObject("Segment" + i, typeof(RectTransform));
            seg.transform.SetParent(meter, false);
            Image image = seg.AddComponent<Image>();
            image.color = SegmentOff;
            RectTransform rect = image.rectTransform;
            rect.sizeDelta = new Vector2(36f, 16f);
            rect.anchoredPosition = new Vector2((i - (Constants.MaxPower - 1) * 0.5f) * 44f, 0f);
            m_segments.Add(image);
        }
    }

    private Text CreateText(string name, string content, float size, Color color,
        Vector2 anchor, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(m_root, false);

        Text text = go.AddComponent<Text>();
        text.font = HudFont();
        text.fontSize = Mathf.RoundToInt(size);
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = content;

        // Dark outline for readability on the water (same as MenuController).
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(size * 0.03f, -size * 0.03f);

        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(0f, size * 1.6f);
        rect.anchoredPosition = Vector2.zero;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Font HudFont()
    {
        // Unity 6 built-in font (Liberation Sans based), same as MenuController.
        if (s_font == null)
        {
            s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        return s_font;
    }

    // --- Per-frame driver -----------------------------------------------------

    private void Update()
    {
        if (m_root == null || m_race == null)
        {
            return;
        }
        RaceState player = m_race.PlayerState;
        if (player == null)
        {
            return; // no race set up yet
        }

        // Anchor the clocks on the first live frame (the HUD may attach before
        // SetupRace runs; adopting the current lap count avoids a fake crossing).
        if (m_race.Phase == RacePhase.Racing && m_lastLaps < 0)
        {
            m_raceStart = Time.time;
            m_lapStart = Time.time;
            m_lastLaps = player.LapsCompleted;
        }

        bool racing = m_race.Phase == RacePhase.Racing;
        if (racing)
        {
            bool crossedGate = player.LapsCompleted > m_lastLaps;
            if (crossedGate)
            {
                float lapTime = Time.time - m_lapStart;
                m_lapStart = Time.time;
                m_lastLaps = player.LapsCompleted;
                if (m_bestLap < 0f || lapTime < m_bestLap)
                {
                    m_bestLap = lapTime;
                }
            }

            RefreshOpponents();
            UpdateOrder(player);
            if (crossedGate)
            {
                ShowGateGap();
            }

            m_rankText.text = RaceHudFormat.Ordinal(m_rank);
            UpdateOrderText(player.RacerId);
            if (m_raceStart >= 0f)
            {
                m_elapsedText.text = "TIME  " + RaceHudFormat.FormatLapTime(Time.time - m_raceStart);
            }
            if (m_lapStart >= 0f)
            {
                m_lapText.text = "LAP   " + RaceHudFormat.FormatLapTime(Time.time - m_lapStart);
            }
        }
        else if (m_race.Phase == RacePhase.Finished || m_race.Phase == RacePhase.Retired)
        {
            // Race over: freeze the clocks and drop the transient warnings.
            m_gapText.gameObject.SetActive(false);
            m_guideArrow.gameObject.SetActive(false);
            m_opponentText.gameObject.SetActive(false);
        }

        m_bestLapText.text = "BEST  " + RaceHudFormat.FormatLapTime(m_bestLap);

        // GO! flash expiry (shown for one second after CountdownFinished).
        if (m_goShown && Time.time >= m_goFlashUntil)
        {
            m_goShown = false;
            m_countdownText.gameObject.SetActive(false);
        }

        // Gate-gap expiry (WR64 shows the difference briefly after the gate).
        if (m_gapUntil > 0f && Time.time >= m_gapUntil)
        {
            m_gapUntil = -1f;
            m_gapText.gameObject.SetActive(false);
        }

        // Lap number (capped at the final lap once the race ended).
        int lapShown = Mathf.Min(player.LapsCompleted + 1, player.LapCount);
        m_lapNumberText.text = "LAP " + lapShown + "/" + player.LapCount;

        // Speed readout (integer km/h, assumptions-log 6.2).
        if (m_jetski != null)
        {
            m_speedText.text = RaceHudFormat.FormatSpeed(m_jetski.Speed) + " KM/H";
        }

        // Power meter: filled segments + MAX POWER label at level 5.
        int segments = RaceHudFormat.PowerSegmentCount(player.Power);
        for (int i = 0; i < m_segments.Count; i++)
        {
            m_segments[i].color = i < segments ? AccentLime : SegmentOff;
        }
        bool maxPower = RaceHudFormat.IsMaxPower(player.Power);
        if (maxPower != m_maxPowerText.gameObject.activeSelf)
        {
            if (maxPower)
            {
                m_maxPowerText.text = "MAX POWER";
            }
            m_maxPowerText.gameObject.SetActive(maxPower);
        }

        // Miss X marks (hidden while clean).
        string marks = RaceHudFormat.MissMarks(player.MissCount);
        if (marks.Length > 0)
        {
            m_missText.text = marks;
            m_missText.gameObject.SetActive(true);
        }
        else
        {
            m_missText.gameObject.SetActive(false);
        }

        // Guide arrow + opponent indicator need the craft position/heading.
        if (m_jetski != null && racing)
        {
            Vector2 pos = MapPlane(m_jetski.transform.position);
            Vector2 heading = MapPlane(m_jetski.transform.forward);
            UpdateGuideArrow(pos, player.IsOutside);
            UpdateOpponentIndicator(pos, heading);
        }
    }

    // --- Event handlers -------------------------------------------------------

    private void OnCountdownChanged(int seconds)
    {
        // RaceManager fires 3, 2, 1 — the HUD syncs with it (task 6.2 hook).
        m_countdownText.text = seconds.ToString();
        m_countdownText.gameObject.SetActive(true);
    }

    private void OnCountdownFinished()
    {
        m_raceStart = Time.time;
        m_lapStart = Time.time;
        m_lastLaps = 0;
        m_bestLap = -1f;
        m_countdownText.text = "GO!";
        m_countdownText.gameObject.SetActive(true);
        m_goShown = true;
        m_goFlashUntil = Time.time + 1f;
    }

    private void OnRaceEnded(RacePhase phase, int position)
    {
        // Freeze on the applied finish position; the clocks stop with it.
        m_rankText.text = RaceHudFormat.Ordinal(position);
        m_gapText.gameObject.SetActive(false);
        m_guideArrow.gameObject.SetActive(false);
        m_opponentText.gameObject.SetActive(false);
    }

    // --- Element updates ------------------------------------------------------

    /// <summary>
    /// Re-scans the AI roster (it arrives with course instantiation) and polls
    /// each opponent's lap count for gate crossings, recording the crossing
    /// time used by the Start/Finish difference.
    /// </summary>
    private void RefreshOpponents()
    {
        m_rescanTimer -= Time.deltaTime;
        if (m_rescanTimer <= 0f || m_opponents.Count == 0)
        {
            m_opponents.Clear();
            m_opponents.AddRange(FindObjectsByType<AiRacer>(FindObjectsSortMode.None));
            m_rescanTimer = 0.5f;
        }

        foreach (AiRacer ai in m_opponents)
        {
            int laps = ai.State != null ? ai.State.LapsCompleted : 0;
            int last;
            if (!m_lastOpponentLaps.TryGetValue(ai.RacerId, out last))
            {
                m_lastOpponentLaps[ai.RacerId] = laps; // first sighting: no gate time
                continue;
            }
            if (laps != last)
            {
                m_lastOpponentLaps[ai.RacerId] = laps;
                m_opponentGateTimes[ai.RacerId] = Time.time; // crossed the gate
            }
        }
    }

    /// <summary>
    /// Rebuilds the live order (progress key = laps * span + waypoint index;
    /// the player's waypoint index is the nearest center-line waypoint, the AI
    /// racers report their follower) and the player's rank via
    /// <see cref="RaceHudFormat.ComputeOrder"/>.
    /// </summary>
    private void UpdateOrder(RaceState player)
    {
        m_orderIds.Clear();
        m_orderKeys.Clear();
        m_orderIds.Add(player.RacerId);
        m_orderKeys.Add(PlayerProgressKey(player));
        foreach (AiRacer ai in m_opponents)
        {
            m_orderIds.Add(ai.RacerId);
            m_orderKeys.Add(AiProgressKey(ai));
        }

        // Descending by key (insertion sort, roster-size); ties keep the
        // player first so the list position matches ComputeOrder.
        for (int i = 1; i < m_orderKeys.Count; i++)
        {
            int key = m_orderKeys[i];
            int id = m_orderIds[i];
            int j = i - 1;
            while (j >= 0 && m_orderKeys[j] < key)
            {
                m_orderKeys[j + 1] = m_orderKeys[j];
                m_orderIds[j + 1] = m_orderIds[j];
                j--;
            }
            m_orderKeys[j + 1] = key;
            m_orderIds[j + 1] = id;
        }

        int[] opponentKeys = new int[m_orderKeys.Count - 1];
        for (int i = 1; i < m_orderKeys.Count; i++)
        {
            opponentKeys[i - 1] = m_orderKeys[i];
        }
        m_rank = RaceHudFormat.ComputeOrder(m_orderKeys[0], opponentKeys);
    }

    /// <summary>Right-edge order list; the player's row is highlighted red
    /// (WR64 "Order" panel, research-log 6.2). uGUI rich text carries the color.</summary>
    private void UpdateOrderText(int playerRacerId)
    {
        List<string> rows = new List<string>();
        for (int i = 0; i < m_orderIds.Count; i++)
        {
            bool isPlayer = m_orderIds[i] == playerRacerId;
            string row = RaceHudFormat.Ordinal(i + 1) + " " + (isPlayer ? "YOU" : "R" + m_orderIds[i]);
            if (isPlayer)
            {
                row = "<color=#FF4D4D>" + row + "</color>";
            }
            rows.Add(row);
        }
        m_orderText.text = "ORDER\n" + string.Join("\n", rows);
    }

    /// <summary>
    /// Start/Finish difference vs the racer immediately ahead at this crossing;
    /// hidden when the player leads (spec MUST NOT) or when the rival's gate
    /// time is unknown (no AI in the scene yet).
    /// </summary>
    private void ShowGateGap()
    {
        if (m_rank <= 1 || m_orderIds.Count <= 1)
        {
            m_gapText.gameObject.SetActive(false);
            return;
        }
        int aheadId = m_orderIds[m_rank - 2]; // sorted descending: index 0 = leader
        float aheadGate;
        if (m_opponentGateTimes.TryGetValue(aheadId, out aheadGate))
        {
            string text = RaceHudFormat.FormatGateGap(Time.time - aheadGate);
            if (!string.IsNullOrEmpty(text))
            {
                m_gapText.text = text;
                m_gapText.gameObject.SetActive(true);
                m_gapUntil = Time.time + 3f;
                return;
            }
        }
        m_gapText.gameObject.SetActive(false);
    }

    /// <summary>
    /// Red Course Out guide arrow: visible within 8 m of the perimeter or while
    /// outside (spec scenario), rotated toward the nearest valid course point.
    /// </summary>
    private void UpdateGuideArrow(Vector2 playerPosition, bool isOutside)
    {
        bool show = false;
        if (m_course != null)
        {
            show = RaceHudFormat.GuideArrowVisible(playerPosition, m_course.BoundaryPolygon, isOutside);
            if (show)
            {
                Vector2 target = RaceHudFormat.NearestValidCoursePoint(playerPosition,
                    m_course.Waypoints, m_course.BoundaryPolygon);
                Vector2 dir = target - playerPosition;
                if (dir.sqrMagnitude > 1e-4f)
                {
                    // Map plane: X east, Z north; screen up = north, so the
                    // counter-clockwise angle from east is the screen rotation.
                    m_guideArrow.rectTransform.localEulerAngles =
                        new Vector3(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                }
            }
        }
        m_guideArrow.gameObject.SetActive(show);
    }

    /// <summary>
    /// Opponent indicator: WR64 shows the rival closest behind (research-log
    /// 6.2); hidden when nobody is within range behind the player.
    /// </summary>
    private void UpdateOpponentIndicator(Vector2 playerPosition, Vector2 heading)
    {
        int index = -1;
        if (m_opponents.Count > 0)
        {
            m_opponentPositions.Clear();
            foreach (AiRacer ai in m_opponents)
            {
                m_opponentPositions.Add(MapPlane(ai.Position));
            }
            index = RaceHudFormat.ClosestOpponentBehind(playerPosition, heading,
                m_opponentPositions, RaceHudFormat.OpponentIndicatorRangeMeters);
        }
        if (index >= 0)
        {
            m_opponentText.text = "RIVAL R" + m_opponents[index].RacerId + " BEHIND";
            m_opponentText.gameObject.SetActive(true);
        }
        else
        {
            m_opponentText.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Player progress key: laps completed plus the nearest center-line
    /// waypoint (the player has no WaypointFollower — the AI racers do).
    /// Without course geometry the key reduces to the lap count alone.
    /// </summary>
    private int PlayerProgressKey(RaceState player)
    {
        int waypoint = 0;
        if (m_course != null && m_course.Waypoints.Count > 0 && m_jetski != null)
        {
            waypoint = RaceHudFormat.NearestWaypointIndex(
                MapPlane(m_jetski.transform.position), m_course.Waypoints);
        }
        return player.LapsCompleted * ProgressLapSpan + waypoint;
    }

    /// <summary>AI progress key: laps completed plus the follower's current
    /// waypoint index (WaypointFollower, task 4.4).</summary>
    private static int AiProgressKey(AiRacer ai)
    {
        int laps = ai.State != null ? ai.State.LapsCompleted : 0;
        int waypoint = ai.Follower != null ? ai.Follower.CurrentWaypointIndex : 0;
        return laps * ProgressLapSpan + waypoint;
    }

    /// <summary>Map-plane projection (X east, Z north) of a world position.</summary>
    private static Vector2 MapPlane(Vector3 v)
    {
        return new Vector2(v.x, v.z);
    }
}
