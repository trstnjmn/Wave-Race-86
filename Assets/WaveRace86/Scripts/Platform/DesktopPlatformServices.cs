using UnityEngine;

// Wave Race 86 — desktop platform services (Linux MVP, later Windows).
//
// This file is the ONLY place (besides Scripts/Platform/ in general) where Unity
// platform APIs and OS-specific behaviour are allowed, per task 1.4 acceptance
// ("no platform API appears outside Platform/") and design.md Decision 2.
// MobilePlatformServices (Android phase) will implement the same interface.

/// <summary>
/// Desktop implementation of <see cref="IPlatformServices"/>. A plain class so it
/// is constructible in headless batch mode (see Editor/WaveRace86SelfTest.cs);
/// side-effecting members (SetFullscreen, QuitApplication) are not invoked there.
/// </summary>
public class DesktopPlatformServices : IPlatformServices
{
    /// <inheritdoc />
    public string PlatformName => Application.platform.ToString();

    /// <inheritdoc />
    public string SaveDataDirectory => Application.persistentDataPath;

    /// <inheritdoc />
    /// <remarks>
    /// Desktop gamepad rumble is handled by the Input System source
    /// (Scripts/Input/InputSystemSource.cs, task 1.5) via gamepad motor actions;
    /// the desktop platform layer adds no haptic API in phase 1, so this is a
    /// documented no-op. Android will override it in MobilePlatformServices.
    /// </remarks>
    public void Vibrate(float seconds)
    {
        // Intentionally empty on desktop (see remarks).
    }

    /// <inheritdoc />
    public void SetFullscreen(bool fullscreen)
    {
        Screen.fullScreenMode = fullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;
    }

    /// <inheritdoc />
    public void QuitApplication()
    {
        Application.Quit();
    }
}