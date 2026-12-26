using UnityEngine;

// Wave Race 86 — input abstraction boundary.
//
// Binding from openspec/changes/build-wave-race-86/specs/watercraft-control/spec.md
// ("Input action abstraction"): the game SHALL read steering, trick, pause and menu
// actions through a single IInputSource abstraction backed by Unity Input System
// actions for gamepad and keyboard. design.md Decision 7 fixes the action set:
// Steer, Trick, Pause, Navigate, Submit, Cancel, NextTab, PrevTab (no Throttle —
// acceleration is automatic per watercraft-control/spec.md "Automatic acceleration";
// see design/assumptions-log.md). Implementations: InputSystemSource (gamepad +
// keyboard, this task) and AndroidTouchSource (later phase, documented stub only).
// Gameplay code (Watercraft/, Race/, UI/) takes an IInputSource and never touches
// UnityEngine.InputSystem directly.

/// <summary>
/// One input device abstraction for the whole game. All values are per-frame
/// samples; implementations must be safe to poll headlessly (no device connected
/// yields zero/false).
/// </summary>
public interface IInputSource
{
    /// <summary>Steering axis: -1 left .. +1 right, plus vertical weight shift
    /// (forward/back lean) on the same Vector2. Gamepad: left stick or D-pad;
    /// keyboard: arrows/WASD.</summary>
    Vector2 Steer { get; }

    /// <summary>Trick action (WR64 A button): stunts/jumps. Keyboard: Space.</summary>
    bool Trick { get; }

    /// <summary>Pause request (WR64 Start). Keyboard: Escape.</summary>
    bool Pause { get; }

    /// <summary>Menu navigation axis, same device semantics as Steer.</summary>
    Vector2 Navigate { get; }

    /// <summary>Menu confirm (WR64 A). Keyboard: Enter.</summary>
    bool Submit { get; }

    /// <summary>Menu back/cancel (WR64 B). Keyboard: Escape.</summary>
    bool Cancel { get; }

    /// <summary>Next tab (WR64 R/LB-style tab switch). Gamepad: RB.</summary>
    bool NextTab { get; }

    /// <summary>Previous tab. Gamepad: LB.</summary>
    bool PrevTab { get; }
}