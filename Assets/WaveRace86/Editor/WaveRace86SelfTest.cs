using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Headless self-test entry point (specs/build-and-release/spec.md:
/// "Headless self-test"). Runs in Unity batch mode without Play Mode:
///
///   unity run . --timeout 300 -- -nographics -executeMethod WaveRace86SelfTest.Run
///
/// The run logs the failure count and exits 0 only when every check passes;
/// a non-zero failure count throws so the command exits non-zero.
/// Later tasks extend Run() with race-rule, course, scoring and persistence cases.
/// </summary>
public static class WaveRace86SelfTest
{
    private static int s_failures;

    public static void Run()
    {
        s_failures = 0;

        // Task 1.3: constants match the race-rules spec and design.md.
        Check("VersionString is non-empty", !string.IsNullOrEmpty(Constants.VersionString));
        Check("VersionCode is positive", Constants.VersionCode > 0);
        Check("LapCount == 3", Constants.LapCount == 3);
        Check("MaxPower == 5", Constants.MaxPower == 5);
        Check("MissLimit == 5", Constants.MissLimit == 5);
        Check("CourseOutCount == 5", Constants.CourseOutCount == 5);
        Check("CruiseSpeed == 18 m/s", Mathf.Approximately(Constants.CruiseSpeed, 18f));
        Check("MaxSpeed == 26 m/s", Mathf.Approximately(Constants.MaxSpeed, 26f));
        CheckPointsTable();

        // Task 1.4: scene-flow names and the platform boundary.
        CheckGameFlow();
        CheckPlatformServices();

        // Task 1.5: the input action asset loads and the abstraction is wired.
        CheckInputAsset();

        if (s_failures > 0)
        {
            throw new Exception(
                $"WaveRace86SelfTest: {s_failures} failure(s) — see errors above.");
        }

        Debug.Log($"WaveRace86SelfTest: {s_failures} failures (version {Constants.VersionString}+{Constants.VersionCode})");
    }

    private static void CheckPointsTable()
    {
        int[] expected = { 7, 4, 2, 1, 0 }; // 1st, 2nd, 3rd, 4th, retire/DQ
        if (Constants.PointsTable.Length != expected.Length)
        {
            Fail($"PointsTable length == {expected.Length} (was {Constants.PointsTable.Length})");
            return;
        }
        for (int i = 0; i < expected.Length; i++)
        {
            Check($"PointsTable[{i}] == {expected[i]}", Constants.PointsTable[i] == expected[i]);
        }
        Check("PointsForPosition(1) == 7", Constants.PointsForPosition(1) == 7);
        Check("PointsForPosition(4) == 1", Constants.PointsForPosition(4) == 1);
        Check("PointsForPosition(5) == 0 (retire)", Constants.PointsForPosition(5) == 0);
        Check("PointsForPosition(0) == 0 (invalid)", Constants.PointsForPosition(0) == 0);
    }

    private static void CheckGameFlow()
    {
        // Scene names are binding from specs/game-shell-and-flow/spec.md and
        // design.md Decision 2 (Scenes/Boot.unity, Menu.unity, Race.unity).
        Check("GameFlow.BootSceneName == \"Boot\"", GameFlow.BootSceneName == "Boot");
        Check("GameFlow.MenuSceneName == \"Menu\"", GameFlow.MenuSceneName == "Menu");
        Check("GameFlow.RaceSceneName == \"Race\"", GameFlow.RaceSceneName == "Race");
    }

    private static void CheckPlatformServices()
    {
        // Platform boundary: DesktopPlatformServices implements IPlatformServices
        // and its pure members work headlessly. Side-effecting members
        // (Vibrate, SetFullscreen, QuitApplication) are not invoked in batch mode.
        Check("DesktopPlatformServices implements IPlatformServices",
            typeof(IPlatformServices).IsAssignableFrom(typeof(DesktopPlatformServices)));

        IPlatformServices services = new DesktopPlatformServices();
        Check("PlatformName is non-empty", !string.IsNullOrEmpty(services.PlatformName));
        Check("SaveDataDirectory is non-empty", !string.IsNullOrEmpty(services.SaveDataDirectory));
    }

    private static void CheckInputAsset()
    {
        // design.md Decision 7: the asset must exist, open without errors and
        // define exactly the eight actions on the "Player" map.
        const string path = "Assets/WaveRace86/Settings/WaveRace86Input.inputactions";
        InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        Check("WaveRace86Input.inputactions loads", asset != null);
        if (asset == null)
        {
            return;
        }

        InputActionMap map = asset.FindActionMap("Player", throwIfNotFound: false);
        Check("Action map \"Player\" exists", map != null);
        if (map == null)
        {
            return;
        }

        Check("Action count == 8", map.actions.Count == 8);
        Check("Steer is a Vector2 value action",
            map.FindAction("Steer", throwIfNotFound: false)?.expectedControlType == "Vector2");
        Check("Navigate is a Vector2 value action",
            map.FindAction("Navigate", throwIfNotFound: false)?.expectedControlType == "Vector2");
        string[] buttonActions = { "Trick", "Pause", "Submit", "Cancel", "NextTab", "PrevTab" };
        foreach (string name in buttonActions)
        {
            InputAction action = map.FindAction(name, throwIfNotFound: false);
            Check($"{name} is a button action",
                action != null && action.type == InputActionType.Button);
        }

        // Gamepad + keyboard bindings (design.md Decision 7; watercraft-control
        // spec: same steering from stick/D-pad and arrow keys).
        InputAction steer = map.FindAction("Steer", throwIfNotFound: false);
        Check("Steer has a gamepad binding",
            steer != null && steer.bindings.Any(b => b.path.Contains("<Gamepad>")));
        Check("Steer has a keyboard binding",
            steer != null && steer.bindings.Any(b => b.path.Contains("<Keyboard>")));

        // InputSystemSource implements the abstraction and reads neutral values
        // while disabled (headless-safe, no device needed).
        Check("InputSystemSource implements IInputSource",
            typeof(IInputSource).IsAssignableFrom(typeof(InputSystemSource)));
        IInputSource source = new InputSystemSource(asset);
        Check("Disabled source reads neutral Steer", source.Steer == Vector2.zero);
        Check("Disabled source reads neutral Navigate", source.Navigate == Vector2.zero);
        Check("Disabled source reads no buttons",
            !source.Trick && !source.Pause && !source.Submit && !source.Cancel
            && !source.NextTab && !source.PrevTab);

        // MenuNav focus logic with a fake source (game-shell-and-flow spec:
        // D-pad/stick moves focus, wrap-around at list ends).
        GameObject navGO = new GameObject("MenuNavSelfTest");
        try
        {
            MenuNav nav = navGO.AddComponent<MenuNav>();
            FakeInputSource fake = new FakeInputSource();
            nav.SetSource(fake);
            nav.ItemCount = 3;
            Check("MenuNav starts on first item", nav.SelectedIndex == 0);
            fake.Navigate = new Vector2(0, -1); // down
            nav.Tick();
            Check("MenuNav moves down", nav.SelectedIndex == 1);
            nav.Tick(); // same direction held: no second move (edge-triggered)
            Check("MenuNav does not repeat on held direction", nav.SelectedIndex == 1);
            fake.Navigate = Vector2.zero;
            nav.Tick();
            fake.Navigate = new Vector2(0, -1);
            nav.Tick();
            Check($"MenuNav moves down after release (got {nav.SelectedIndex})", nav.SelectedIndex == 2);
            fake.Navigate = Vector2.zero;
            nav.Tick();
            fake.Navigate = new Vector2(0, -1);
            nav.Tick();
            Check($"MenuNav wraps to first item (got {nav.SelectedIndex})", nav.SelectedIndex == 0);
            fake.Navigate = Vector2.zero;
            nav.Tick();
            fake.Navigate = new Vector2(0, 1); // up from first wraps to last
            nav.Tick();
            Check($"MenuNav wraps backwards to last item (got {nav.SelectedIndex})", nav.SelectedIndex == 2);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(navGO);
        }
    }

    /// <summary>Headless fake input source for MenuNav logic tests.</summary>
    private sealed class FakeInputSource : IInputSource
    {
        public Vector2 Steer { get; set; }
        public Vector2 Navigate { get; set; }
        public bool Trick { get; set; }
        public bool Pause { get; set; }
        public bool Submit { get; set; }
        public bool Cancel { get; set; }
        public bool NextTab { get; set; }
        public bool PrevTab { get; set; }
    }

    private static void Check(string description, bool condition)
    {
        if (!condition)
        {
            Fail(description);
        }
    }

    private static void Fail(string description)
    {
        s_failures++;
        Debug.LogError($"WaveRace86SelfTest FAIL: {description}");
    }
}