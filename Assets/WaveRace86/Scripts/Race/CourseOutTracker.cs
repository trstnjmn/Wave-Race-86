using UnityEngine;

// Wave Race 86 — Course Out trigger adapter.
//
// design.md Decision 3: RaceManager only feeds trigger events; the counter rules live
// in the pure RaceState (task 2.1). CourseOutTracker watches the pink boundary
// perimeter (specs/race-rules "Course Out counter": leaving starts a 5-count,
// returning inside within 5 counts MUST cancel it, otherwise the racer retires).
// Attach ONE wall-style trigger along the pink perimeter: OnTriggerEnter = the craft
// crossed outside (ReportOutside), OnTriggerExit = it returned inside (ReportInside);
// the inside/outside guards make repeated triggers harmless (assumptions-log 2.3).
// While outside, Tick forwards one count per CountIntervalSeconds — the WR64 counter
// is time-based (GameFAQs "Infinite Course Out Time" code) and the spec states no
// rate, so 1 Hz is an assumption (research-log/assumptions-log entry 2.3). Update
// drives Tick per frame; WaveRace86SelfTest drives it with synthetic deltas (task 2.3).

/// <summary>
/// Trigger adapter for the course boundary: reports leaving/returning to the pink
/// perimeter and ticks the Course Out counter while outside, forwarding everything to
/// the bound <see cref="RaceState"/> (which owns the 5-count retire rule).
/// </summary>
public class CourseOutTracker : MonoBehaviour
{
    [SerializeField] private float m_countInterval = 1f;

    private RaceState m_state;
    private bool m_inside = true;
    private float m_secondsOutside;

    /// <summary>Seconds between Course Out counts while outside (default 1 s).</summary>
    public float CountInterval
    {
        get => m_countInterval;
        set => m_countInterval = Mathf.Max(0.01f, value);
    }

    /// <summary>True while the craft is considered inside the perimeter.</summary>
    public bool IsInside => m_inside;

    /// <summary>Bind the racer state that receives the ticks (call before the first report).</summary>
    public void Bind(RaceState state)
    {
        m_state = state;
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(Constants.WatercraftTag))
        {
            ReportOutside();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(Constants.WatercraftTag))
        {
            ReportInside();
        }
    }

    /// <summary>
    /// Feed "craft left the perimeter" (headless entry point, task 2.3): the first
    /// count starts immediately; repeated reports while already outside are ignored.
    /// </summary>
    public void ReportOutside()
    {
        if (!m_inside)
        {
            return;
        }
        m_inside = false;
        m_secondsOutside = 0f;
        m_state?.TickCourseOut(false); // count 1 at the moment of leaving
    }

    /// <summary>
    /// Feed "craft returned inside" (headless entry point, task 2.3): cancels the
    /// counter and resets the timer; ignored while already inside.
    /// </summary>
    public void ReportInside()
    {
        if (m_inside)
        {
            return;
        }
        m_inside = true;
        m_secondsOutside = 0f;
        m_state?.TickCourseOut(true);
    }

    /// <summary>
    /// Advance the out-of-course timer (Update calls this per frame; the self-test
    /// calls it with synthetic deltas): one count per <see cref="CountInterval"/>
    /// seconds while outside, nothing while inside or after the race ended.
    /// </summary>
    public void Tick(float deltaTime)
    {
        if (m_state == null || m_inside || deltaTime <= 0f
            || m_state.Outcome != RaceOutcome.Racing)
        {
            return;
        }

        m_secondsOutside += deltaTime;
        while (m_secondsOutside >= m_countInterval)
        {
            m_secondsOutside -= m_countInterval;
            m_state.TickCourseOut(false);
            if (m_state.Outcome != RaceOutcome.Racing)
            {
                break; // retired: no further counts
            }
        }
    }
}