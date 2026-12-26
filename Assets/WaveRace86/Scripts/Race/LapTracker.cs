using System;
using UnityEngine;

// Wave Race 86 — Start/Finish gate trigger adapter.
//
// design.md Decision 3: RaceManager only feeds trigger events; the lap rules live in
// the pure RaceState (task 2.1). LapTracker sits on the course's Start/Finish gate —
// the manual's lap boundary ("When you pass the Start/Finish gate, the time difference
// between the current lap and your best time will be displayed"). The grid sits behind
// the gate, so the FIRST crossing after the start begins lap 1 (raises RaceStarted,
// registers no lap) and every later crossing completes one lap via
// RaceState.RegisterLap (assumptions-log entry 2.3). OnTriggerEnter is the thin
// physics entry; ReportGateCrossed is public so WaveRace86SelfTest can feed synthetic
// events headlessly (task 2.3).

/// <summary>
/// Trigger adapter for the Start/Finish gate: the first watercraft crossing starts the
/// race (<see cref="RaceStarted"/>), later crossings register completed laps with the
/// bound <see cref="RaceState"/>.
/// </summary>
public class LapTracker : MonoBehaviour
{
    /// <summary>Raised when the craft first crosses the gate (lap 1 begins; RaceManager
    /// uses it to sync the countdown/lap display — task 2.4).</summary>
    public event Action RaceStarted;

    private RaceState m_state;
    private bool m_raceStarted;

    /// <summary>True once the first gate crossing happened (lap 1 under way or later).</summary>
    public bool IsRaceStarted => m_raceStarted;

    /// <summary>Bind the racer state that receives the laps (call before the first crossing).</summary>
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
        ReportGateCrossed();
    }

    /// <summary>
    /// Feed a gate crossing (headless entry point, task 2.3): the first crossing raises
    /// <see cref="RaceStarted"/> and registers no lap; every later crossing calls
    /// <see cref="RaceState.RegisterLap"/> (ignored by the state once the race ended).
    /// </summary>
    public void ReportGateCrossed()
    {
        if (!m_raceStarted)
        {
            m_raceStarted = true;
            RaceStarted?.Invoke();
            return;
        }
        m_state?.RegisterLap();
    }
}