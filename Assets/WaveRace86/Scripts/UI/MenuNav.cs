using System;
using UnityEngine;

// Wave Race 86 — menu focus navigation.
//
// Binding from openspec/changes/build-wave-race-86/specs/game-shell-and-flow/spec.md
// ("Full gamepad menu navigation"): D-pad or left stick moves focus, A accepts,
// B goes back and LB/RB switches tabs. design.md Decision 7: MenuNav uses the
// same IInputSource abstraction as gameplay (no direct Input System calls).
// This class is UI-framework agnostic: it owns the selection index and raises
// events; the group-6 UI (uGUI/IMGUI) subscribes and renders focus.

/// <summary>
/// Drives menu selection from an IInputSource. Polls once per frame (Update →
/// Tick, also callable headlessly from tests): Navigate moves the selection with
/// edge-triggered repeats, Submit/Cancel/NextTab/PrevTab fire one event per
/// press. ItemCount defines the wrap-around range.
/// </summary>
public class MenuNav : MonoBehaviour
{
    /// <summary>Raised with the new index whenever the selection moves.</summary>
    public event Action<int> SelectionChanged;

    /// <summary>Raised on Submit (A / Enter) — activate the focused item.</summary>
    public event Action Activated;

    /// <summary>Raised on Cancel (B / Escape) — go back one menu level.</summary>
    public event Action Cancelled;

    /// <summary>Raised on NextTab (RB) — switch to the next tab.</summary>
    public event Action NextTabRequested;

    /// <summary>Raised on PrevTab (LB) — switch to the previous tab.</summary>
    public event Action PrevTabRequested;

    /// <summary>Current focused index in [0, ItemCount); -1 when the list is empty.</summary>
    public int SelectedIndex { get; private set; } = -1;

    /// <summary>Number of focusable items in the current menu; set by the UI.</summary>
    public int ItemCount
    {
        get => m_itemCount;
        set
        {
            m_itemCount = Mathf.Max(0, value);
            if (SelectedIndex >= m_itemCount)
            {
                SelectedIndex = m_itemCount - 1;
            }
            if (SelectedIndex < 0 && m_itemCount > 0)
            {
                SelectedIndex = 0;
            }
        }
    }

    private IInputSource m_source;
    private int m_itemCount;
    private Vector2 m_lastDirection;

    /// <summary>Attach the input source (call before the first Tick).</summary>
    public void SetSource(IInputSource source)
    {
        m_source = source;
    }

    private void Update()
    {
        Tick();
    }

    /// <summary>One navigation step. Public so headless self-tests can drive it
    /// with a fake IInputSource without a GameObject.</summary>
    public void Tick()
    {
        if (m_source == null)
        {
            return;
        }

        Vector2 navigate = m_source.Navigate;
        // Quantize to a direction with a deadzone so analog stick drift does
        // not re-trigger moves and a released stick (zero) is clearly distinct
        // from any press. NOTE: deliberately not Mathf.Sign — Unity's
        // Mathf.Sign(0) returns 1 (not 0), which would make "released" look
        // identical to "up" and swallow the first press after a release.
        Vector2 dir = QuantizeDirection(navigate);
        // Edge-trigger: move on a fresh press or a direction change while held.
        // One held direction never spams events; release + press always moves.
        bool pressed = dir.x != 0f || dir.y != 0f;
        if (pressed && (dir.x != m_lastDirection.x || dir.y != m_lastDirection.y))
        {
            Move(dir);
        }
        m_lastDirection = dir;

        if (m_source.Submit)
        {
            Activated?.Invoke();
        }
        if (m_source.Cancel)
        {
            Cancelled?.Invoke();
        }
        if (m_source.NextTab)
        {
            NextTabRequested?.Invoke();
        }
        if (m_source.PrevTab)
        {
            PrevTabRequested?.Invoke();
        }
    }

    /// <summary>Move focus programmatically (e.g. tab switch focuses first entry).</summary>
    public void SetSelectedIndex(int index)
    {
        SelectedIndex = m_itemCount == 0 ? -1 : Mathf.Clamp(index, 0, m_itemCount - 1);
        SelectionChanged?.Invoke(SelectedIndex);
    }

    private void Move(Vector2 direction)
    {
        if (m_itemCount == 0)
        {
            return;
        }

        // Dominant axis decides: horizontal lists step by dx, vertical lists by
        // dy with the Input System convention (up = +y moves to the previous
        // item, down = -y to the next).
        int step = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? (direction.x > 0 ? 1 : -1)
            : (direction.y > 0 ? -1 : 1);

        SelectedIndex = ((SelectedIndex + step) % m_itemCount + m_itemCount) % m_itemCount;
        SelectionChanged?.Invoke(SelectedIndex);
    }

    /// <summary>
    /// Quantizes an analog direction to per-axis {-1, 0, +1} using a deadzone.
    /// Avoids Mathf.Sign (which returns 1 for 0 in Unity) and keeps a released
    /// stick (0,0) distinct from any press, so press → release → press always
    /// registers as a fresh move.
    /// </summary>
    private static Vector2 QuantizeDirection(Vector2 v)
    {
        const float deadzone = 0.01f;
        return new Vector2(
            v.x > deadzone ? 1f : (v.x < -deadzone ? -1f : 0f),
            v.y > deadzone ? 1f : (v.y < -deadzone ? -1f : 0f));
    }
}