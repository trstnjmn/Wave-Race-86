using UnityEngine;

// Wave Race 86 — buoy-passage trigger adapter.
//
// design.md Decision 3: RaceManager only feeds trigger events; the rules live in the
// pure RaceState (task 2.1). BuoyPassage sits on one route buoy (red or yellow) and,
// when a watercraft trigger overlaps it, determines which side of the craft the buoy
// was on and forwards the pass to RaceState.RegisterBuoyPass. The correct/wrong-side
// rule is binding from specs/race-rules/spec.md and the Wave Race 64 manual (pass to
// the right of a red buoy, left of a yellow buoy — see design/assumptions-log.md
// entry 2.1); the adapter only measures the side (assumptions-log entry 2.3).
// OnTriggerEnter is the thin physics entry; ReportPass/SideOfCraft are public so
// WaveRace86SelfTest can feed synthetic events headlessly (task 2.3).

/// <summary>
/// Trigger adapter for one route buoy: detects a watercraft pass, measures which side
/// of the craft the buoy was on and registers it with the bound <see cref="RaceState"/>.
/// </summary>
public class BuoyPassage : MonoBehaviour
{
    [SerializeField] private BuoyKind m_kind = BuoyKind.Red;

    private RaceState m_state;

    /// <summary>This buoy's colour; set by the course builder (task 4.1) or tests.</summary>
    public BuoyKind Kind
    {
        get => m_kind;
        set => m_kind = value;
    }

    /// <summary>Bind the racer state that receives the pass (call before the first pass).</summary>
    public void Bind(RaceState state)
    {
        m_state = state;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (m_state == null || !other.CompareTag(Constants.WatercraftTag))
        {
            return;
        }
        ReportPass(other.transform.position, other.transform.forward);
    }

    /// <summary>
    /// Feed a pass (headless entry point, task 2.3): measures the buoy's side relative
    /// to the craft and registers it with the bound state. Ignored when no state is
    /// bound; the state itself ignores passes after the race ended.
    /// </summary>
    public void ReportPass(Vector3 craftPosition, Vector3 craftForward)
    {
        m_state?.RegisterBuoyPass(m_kind, SideOfCraft(craftPosition, craftForward));
    }

    /// <summary>
    /// Side of the craft the buoy is on: projects (buoy − craft) onto the craft's right
    /// vector <c>Cross(up, forward)</c>; negative = <see cref="BuoySide.Left"/>,
    /// non-negative = <see cref="BuoySide.Right"/>. A buoy dead ahead (zero lateral
    /// offset) deterministically counts as Right; the real buoy colliders (tasks
    /// 4.1/5.x) can refine this later (assumptions-log entry 2.3).
    /// </summary>
    public BuoySide SideOfCraft(Vector3 craftPosition, Vector3 craftForward)
    {
        Vector3 right = Vector3.Cross(Vector3.up, craftForward);
        if (right.sqrMagnitude < 1e-6f)
        {
            right = Vector3.right; // degenerate forward (pointing up/down): fall back
        }
        float lateral = Vector3.Dot(transform.position - craftPosition, right.normalized);
        return lateral < 0f ? BuoySide.Left : BuoySide.Right;
    }
}