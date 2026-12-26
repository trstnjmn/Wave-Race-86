using UnityEngine.SceneManagement;

// Wave Race 86 — scene flow driver.
//
// Scene order Boot → Menu → Race is binding from
// openspec/changes/build-wave-race-86/specs/game-shell-and-flow/spec.md
// ("Scene flow and state cleanup") and design.md Decision 2 (Core/ folder).
// Scene names match Scenes/Boot.unity, Menu.unity and Race.unity created by
// Editor/SceneBuilder.cs (task 6.1); this class is the single source of truth
// so the names cannot drift between GameFlow, SceneBuilder and build settings.

/// <summary>
/// Scene-name constants and scene transitions for the whole game. Pure static
/// helpers; the constants are headless-testable (see Editor/WaveRace86SelfTest.cs).
/// </summary>
public static class GameFlow
{
    /// <summary>Title-screen scene; the AppImage player starts here.</summary>
    public const string BootSceneName = "Boot";

    /// <summary>Main menu / mode setup scene (Title → Main Menu → Mode Setup).</summary>
    public const string MenuSceneName = "Menu";

    /// <summary>Race scene used by every race mode (Championship, Time Trials,
    /// Stunt Mode, 2P VS).</summary>
    public const string RaceSceneName = "Race";

    /// <summary>Load the Race scene (mode-setup confirm or warm-up start).</summary>
    public static void LoadRace()
    {
        SceneManager.LoadScene(RaceSceneName);
    }

    /// <summary>Load the Menu scene. Per the game-shell-and-flow spec, returning
    /// to the menu abandons any in-progress championship circuit: race and circuit
    /// state live in the unloaded Race scene and are not restored on the next
    /// race start (RaceManager/ChampionshipCircuit, tasks 2.4/6.4).</summary>
    public static void LoadMenu()
    {
        SceneManager.LoadScene(MenuSceneName);
    }
}