using UnityEngine;
using UnityEngine.InputSystem;

// Wave Race 86 — Unity Input System backed IInputSource.
//
// design.md Decision 7: InputSystemSource binds gamepad (left stick/D-pad, A, B,
// Start, LB/RB) and keyboard (arrows/WASD, Space, Escape, Enter) through
// Assets/WaveRace86/Settings/WaveRace86Input.inputactions (action map "Player").
// AndroidTouchSource (later phase) is a documented stub only, not compiled-in
// behavior; this class is the only Input System consumer in gameplay code.

/// <summary>
/// IInputSource implementation reading the WaveRace86Input action map. The asset
/// is injected (constructor) so headless tests and later scenes can share one
/// InputActionAsset; Enable/Disable control the underlying actions.
/// </summary>
public class InputSystemSource : IInputSource
{
    // Action names are binding from design.md Decision 7 and must match the
    // "Player" map in Settings/WaveRace86Input.inputactions.
    private const string MapName = "Player";

    private readonly InputAction m_steer;
    private readonly InputAction m_trick;
    private readonly InputAction m_pause;
    private readonly InputAction m_navigate;
    private readonly InputAction m_submit;
    private readonly InputAction m_cancel;
    private readonly InputAction m_nextTab;
    private readonly InputAction m_prevTab;

    /// <param name="asset">WaveRace86Input.inputactions asset; must contain the
    /// "Player" map with all eight actions.</param>
    public InputSystemSource(InputActionAsset asset)
    {
        if (asset == null)
        {
            throw new System.ArgumentNullException(nameof(asset));
        }

        InputActionMap map = asset.FindActionMap(MapName, throwIfNotFound: true);
        m_steer = Find(map, "Steer");
        m_trick = Find(map, "Trick");
        m_pause = Find(map, "Pause");
        m_navigate = Find(map, "Navigate");
        m_submit = Find(map, "Submit");
        m_cancel = Find(map, "Cancel");
        m_nextTab = Find(map, "NextTab");
        m_prevTab = Find(map, "PrevTab");
    }

    /// <summary>Enable the action map (call when the source becomes active).</summary>
    public void Enable()
    {
        SetEnabled(true);
    }

    /// <summary>Disable the action map (call when the source is torn down).</summary>
    public void Disable()
    {
        SetEnabled(false);
    }

    public Vector2 Steer => ReadVector2(m_steer);
    public Vector2 Navigate => ReadVector2(m_navigate);
    public bool Trick => ReadButton(m_trick);
    public bool Pause => ReadButton(m_pause);
    public bool Submit => ReadButton(m_submit);
    public bool Cancel => ReadButton(m_cancel);
    public bool NextTab => ReadButton(m_nextTab);
    public bool PrevTab => ReadButton(m_prevTab);

    private static InputAction Find(InputActionMap map, string actionName)
    {
        return map.FindAction(actionName, throwIfNotFound: true);
    }

    private void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            m_steer.Enable();
            m_trick.Enable();
            m_pause.Enable();
            m_navigate.Enable();
            m_submit.Enable();
            m_cancel.Enable();
            m_nextTab.Enable();
            m_prevTab.Enable();
        }
        else
        {
            m_steer.Disable();
            m_trick.Disable();
            m_pause.Disable();
            m_navigate.Disable();
            m_submit.Disable();
            m_cancel.Disable();
            m_nextTab.Disable();
            m_prevTab.Disable();
        }
    }

    // Disabled actions read as neutral so headless runs (no Input System device
    // loop, no controller) never see stale values.
    private static Vector2 ReadVector2(InputAction action)
    {
        return action.enabled ? action.ReadValue<Vector2>() : Vector2.zero;
    }

    private static bool ReadButton(InputAction action)
    {
        return action.enabled && action.IsPressed();
    }
}