using System;
using System.Collections.Generic;
using UnityEngine;

// Wave Race 86 — MonoBehaviour race driver.
//
// design.md Decision 3: RaceManager owns the pure RaceState instances and only feeds
// trigger events / renders results — all rules stay in RaceState (task 2.1), the
// adapters (task 2.3) and Scoring (task 2.2). This driver adds the race shell around
// them (tasks.md 2.4):
//   - start grid: follows the previous race's finishing order; the player starts from
//     pole in the first race (specs/race-rules "Laps and start position");
//   - countdown: "3, 2, 1, GO" start signal (research-log 2.4; duration is an
//     assumption, design/assumptions-log.md task 2.4);
//   - finish/RETIRE result: the race ends when the PLAYER's outcome leaves Racing —
//     Finished → finishing position and championship points, Retired (5th miss or
//     Course Out) → RETIRE result with 0 points.
// Update drives Tick per frame; WaveRace86SelfTest drives Tick with synthetic deltas
// headlessly (batch mode never runs Update, so all logic lives in Tick).

/// <summary>Life-cycle phase of one race as seen by <see cref="RaceManager"/>.</summary>
public enum RacePhase
{
    /// <summary>No race set up yet (or an invalid setup); nothing runs.</summary>
    NotStarted,

    /// <summary>Start countdown running ("3, 2, 1"); racing begins at GO.</summary>
    Countdown,

    /// <summary>Race live: laps, buoy passes and the Course Out count apply.</summary>
    Racing,

    /// <summary>Player completed all laps; the finish order was applied.</summary>
    Finished,

    /// <summary>Player disqualified (5th Miss) or retired (Course Out): 0 points.</summary>
    Retired,
}

/// <summary>
/// Race driver for one race: builds the start grid from the previous finish order,
/// runs the start countdown, binds the trigger adapters to the player's
/// <see cref="RaceState"/> and produces the finish/RETIRE result when the player's
/// race ends. Pure rules stay in <see cref="RaceState"/>; this class only feeds
/// events and renders results (design.md Decision 3).
/// </summary>
public class RaceManager : MonoBehaviour
{
    /// <summary>Default start countdown length in seconds ("3, 2, 1, GO"); the spec
    /// fixes no duration, so 3 s is an assumption (design/assumptions-log.md 2.4).</summary>
    public const float DefaultCountdownSeconds = 3f;

    /// <summary>Tolerance for the countdown end: frame deltas accumulate float error,
    /// so the timer can land a few 1e-7 above zero instead of exactly zero.</summary>
    private const float CountdownEpsilon = 1e-4f;

    [SerializeField] private float m_countdownSeconds = DefaultCountdownSeconds;

    // Optional scene wiring (task 6.1 SceneBuilder assigns these; bind methods also
    // work). The trackers must be fresh per race — a scene load provides them.
    [SerializeField] private LapTracker m_startGate;
    [SerializeField] private CourseOutTracker m_courseOut;

    private readonly List<int> m_grid = new List<int>();
    private readonly Dictionary<int, RaceState> m_states = new Dictionary<int, RaceState>();
    private readonly List<int> m_finishOrder = new List<int>();
    private RaceState m_playerState;
    private float m_countdownTimer;
    private int m_shownCountdown = -1;
    private RacePhase m_phase = RacePhase.NotStarted;

    /// <summary>Fires with the whole seconds still shown during the countdown:
    /// 3, 2, 1 (HUD/lap display syncs with it — task 6.2).</summary>
    public event Action<int> CountdownChanged;

    /// <summary>Fires once at GO: the countdown ended and the race is live.</summary>
    public event Action CountdownFinished;

    /// <summary>Fires once when the player's race ends: the final phase
    /// (<see cref="RacePhase.Finished"/> or <see cref="RacePhase.Retired"/>) and the
    /// player's position in the applied finish order (retired riders still get a
    /// position but score 0 points).</summary>
    public event Action<RacePhase, int> RaceEnded;

    /// <summary>Current phase of this race.</summary>
    public RacePhase Phase => m_phase;

    /// <summary>Start countdown length in seconds (inspector-settable, min 0).</summary>
    public float CountdownSeconds
    {
        get => m_countdownSeconds;
        set => m_countdownSeconds = Mathf.Max(0f, value);
    }

    /// <summary>The player's race state (rules owner); null until a valid setup.</summary>
    public RaceState PlayerState => m_playerState;

    /// <summary>Racer IDs in start-grid order (index 0 = pole position).</summary>
    public IReadOnlyList<int> GridOrder => m_grid;

    /// <summary>Final finish order (index 0 = first); empty until the race ended.</summary>
    public int[] FinishOrder => m_finishOrder.ToArray();

    /// <summary>Player's finishing position (1-based); 0 until the order is applied.</summary>
    public int PlayerFinishPosition => m_playerState != null ? m_playerState.FinishPosition : 0;

    /// <summary>Player's championship points for this race (0 until Finished, and
    /// always 0 for RETIRE — <see cref="RaceState.ComputePoints"/>).</summary>
    public int PlayerPoints => m_playerState != null ? m_playerState.ComputePoints() : 0;

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    /// <summary>
    /// Sets up one race and starts the countdown.
    /// </summary>
    /// <param name="roster">All racer IDs taking part; duplicates are ignored.</param>
    /// <param name="playerRacerId">The player's ID; must be in <paramref name="roster"/>.</param>
    /// <param name="previousFinishOrder">Finishing order of the previous race
    /// (<see cref="RaceManager.FinishOrder"/>); null/empty means the first race,
    /// where the player starts from pole (spec: "Laps and start position"). Riders
    /// missing from a previous order (should not happen — the driver always lists
    /// the full roster) go to the back of the grid in roster order.</param>
    /// <param name="laps">Laps for this race; default <see cref="Constants.LapCount"/>
    /// (3), configurable to 4 or more per the spec.</param>
    public void SetupRace(int[] roster, int playerRacerId, int[] previousFinishOrder = null,
        int laps = Constants.LapCount)
    {
        // Reset any previous race.
        m_grid.Clear();
        m_states.Clear();
        m_finishOrder.Clear();
        m_playerState = null;
        m_shownCountdown = -1;
        m_phase = RacePhase.NotStarted;

        if (roster == null || roster.Length == 0
            || Array.IndexOf(roster, playerRacerId) < 0)
        {
            Debug.LogWarning(
                $"RaceManager.SetupRace: roster must contain the player (id {playerRacerId}); race not started.");
            return;
        }

        // Grid order: previous finish order first (spec: "the starting grid SHALL
        // follow the previous race's finishing order"); the player is forced to pole
        // only in the first race (no previous order).
        List<int> grid = new List<int>();
        if (previousFinishOrder != null)
        {
            foreach (int id in previousFinishOrder)
            {
                if (!grid.Contains(id) && Array.IndexOf(roster, id) >= 0)
                {
                    grid.Add(id);
                }
            }
        }
        if (grid.Count == 0)
        {
            grid.Insert(0, playerRacerId); // first race: player from pole
        }
        foreach (int id in roster)
        {
            if (!grid.Contains(id))
            {
                grid.Add(id); // missing riders to the back, roster order
            }
        }
        m_grid.AddRange(grid);

        // One pure state per racer; the player's is bound to the trigger adapters.
        foreach (int id in m_grid)
        {
            RaceState state = new RaceState(laps);
            state.RacerId = id;
            m_states.Add(id, state);
        }
        m_playerState = m_states[playerRacerId];
        if (m_startGate != null)
        {
            m_startGate.Bind(m_playerState);
        }
        if (m_courseOut != null)
        {
            m_courseOut.Bind(m_playerState);
        }

        // Start the countdown; the first Tick shows ceil(CountdownSeconds).
        m_countdownTimer = m_countdownSeconds;
        m_phase = RacePhase.Countdown;
    }

    /// <summary>The state of one racer, or null when the ID takes no part.</summary>
    public RaceState RacerState(int racerId)
    {
        return m_states.TryGetValue(racerId, out RaceState state) ? state : null;
    }

    /// <summary>Binds a buoy trigger to the player's state (the course builder —
    /// task 4.1 — calls this per route buoy). Ignored when no race is set up.</summary>
    public void BindBuoy(BuoyPassage buoy)
    {
        if (buoy != null && m_playerState != null)
        {
            buoy.Bind(m_playerState);
        }
    }

    /// <summary>
    /// Advances the race (Update calls this per frame; the self-test drives it with
    /// synthetic deltas): countdown ticks, then finished racers are collected until
    /// the player's outcome ends the race with the finish/RETIRE result.
    /// </summary>
    public void Tick(float deltaTime)
    {
        switch (m_phase)
        {
            case RacePhase.Countdown:
                TickCountdown(deltaTime);
                break;
            case RacePhase.Racing:
                TickRacing();
                break;
        }
    }

    private void TickCountdown(float deltaTime)
    {
        m_countdownTimer -= deltaTime;
        if (m_countdownTimer <= CountdownEpsilon)
        {
            m_phase = RacePhase.Racing;
            CountdownFinished?.Invoke(); // GO: only this event marks the end
            return;
        }
        int seconds = Mathf.CeilToInt(m_countdownTimer);
        if (seconds != m_shownCountdown)
        {
            m_shownCountdown = seconds;
            CountdownChanged?.Invoke(seconds);
        }
    }

    private void TickRacing()
    {
        // Collect finishers in grid order (deterministic; a rider enters the order
        // once, when its state first reports Finished).
        foreach (int id in m_grid)
        {
            if (m_states[id].Outcome == RaceOutcome.Finished && !m_finishOrder.Contains(id))
            {
                m_finishOrder.Add(id);
            }
        }

        // The race ends for the driver when the PLAYER's outcome leaves Racing
        // (assumptions-log 2.4: real AI progress tracking is task 4.4).
        if (m_playerState.Outcome != RaceOutcome.Racing)
        {
            EndRace();
        }
    }

    /// <summary>
    /// Ends the race: builds the final order (finishers by completion, then riders
    /// still racing, then retired riders — each group in grid order), applies it to
    /// every state and fires <see cref="RaceEnded"/>. The applied order seeds the
    /// next race's start grid via <see cref="SetupRace"/>.
    /// </summary>
    private void EndRace()
    {
        AppendRemaining(m_grid, outcome => outcome == RaceOutcome.Racing);
        AppendRemaining(m_grid, outcome => outcome == RaceOutcome.Retired);

        int[] order = m_finishOrder.ToArray();
        foreach (RaceState state in m_states.Values)
        {
            state.ApplyFinishOrder(order);
        }

        m_phase = m_playerState.Outcome == RaceOutcome.Finished
            ? RacePhase.Finished
            : RacePhase.Retired;
        RaceEnded?.Invoke(m_phase, m_playerState.FinishPosition);
    }

    /// <summary>Appends the not-yet-listed riders whose state matches
    /// <paramref name="matches"/>, in grid order.</summary>
    private void AppendRemaining(List<int> grid, Func<RaceOutcome, bool> matches)
    {
        foreach (int id in grid)
        {
            if (!m_finishOrder.Contains(id) && matches(m_states[id].Outcome))
            {
                m_finishOrder.Add(id);
            }
        }
    }
}