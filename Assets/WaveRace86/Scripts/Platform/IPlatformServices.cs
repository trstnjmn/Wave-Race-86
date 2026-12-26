// Wave Race 86 — platform boundary interface.
//
// Binding from openspec/changes/build-wave-race-86/specs/build-and-release/spec.md
// ("Platform boundary"): gameplay code MUST NOT call platform-specific APIs; input
// and platform services sit behind IInputSource and IPlatformServices so Windows
// and Android/touch can be added without rewriting gameplay. design.md Decision 2
// keeps IPlatformServices in Scripts/Platform/ together with DesktopPlatformServices
// (this phase) and MobilePlatformServices (later stub).

/// <summary>
/// Everything that touches OS/platform specifics lives behind this interface.
/// Implementations: DesktopPlatformServices (Linux MVP, later Windows),
/// MobilePlatformServices (Android phase). Gameplay code (Race/, Courses/, AI/,
/// Stunt/, UI/, Audio/) takes an IPlatformServices and never calls Unity platform
/// APIs (Application.platform, Application.persistentDataPath, Screen, Application.Quit)
/// or System.IO directly — those stay inside Scripts/Platform/.
/// </summary>
public interface IPlatformServices
{
    /// <summary>
    /// Runtime platform name as reported by the engine (e.g. "LinuxPlayer",
    /// "WindowsPlayer"). Used for diagnostics and save-file naming.
    /// </summary>
    string PlatformName { get; }

    /// <summary>
    /// Absolute, writable directory for save data. SaveService (task 6.4) MUST use
    /// this instead of touching Application.persistentDataPath directly, so the
    /// platform boundary holds on every target.
    /// </summary>
    string SaveDataDirectory { get; }

    /// <summary>
    /// Request the device to vibrate/rumble for the given duration in seconds.
    /// No-op where haptics are unavailable; on desktop, gamepad rumble is driven
    /// by the Input System source (Scripts/Input/), not by platform services.
    /// </summary>
    void Vibrate(float seconds);

    /// <summary>
    /// Switch between windowed and fullscreen display mode.
    /// </summary>
    void SetFullscreen(bool fullscreen);

    /// <summary>
    /// Quit the application cleanly. Note: the pause menu's "Quit The Game"
    /// returns to the Menu scene (GameFlow.LoadMenu) per the game-shell-and-flow
    /// spec; this is the real app quit (e.g. closing the player window).
    /// </summary>
    void QuitApplication();
}