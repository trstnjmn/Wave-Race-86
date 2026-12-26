using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WaveRace86;

// Wave Race 86 — menu shell and race pause controller (OpenSpec task 6.1).
//
// Binding from openspec/changes/build-wave-race-86/specs/game-shell-and-flow/
// spec.md: "Title screen and main menu" (boot to a title screen, A shows the
// five-entry main menu), "Full gamepad menu navigation" (D-pad/stick moves
// focus, A accepts, B goes back, LB/RB switches tabs), "Menu hierarchy"
// (Title → Main Menu → Mode Setup → Race with watercraft/course selection),
// "Pause menu" (Start offers Continue, Retire, Start From Beginning, Quit The
// Game — the exact WR64 entries, research-log 6.1) and "Scene flow and state
// cleanup" (Boot → Menu → Race; returning to the menu abandons the circuit).
// design.md Decision 10 keeps the menus plain uGUI (UnityEngine.UI.Text, no
// TMP); the styled plates/sliders/thumbnails of design/menu-style.md arrive
// with tasks 6.6/6.7 (MenuTheme, MenuSpriteFactory, visual screens) — this
// controller owns the flow and focus, not the final look.
//
// One class serves all three scenes through the serialized `Role` field that
// Editor/SceneBuilder.cs assigns (design/assumptions-log.md task 6.1):
//   Title    (Boot.unity)  — title screen; A/Start loads the Menu scene.
//   MainMenu (Menu.unity)  — Main Menu → Mode Setup wizard → Race.
//   RacePause(Race.unity)  — sets up the race from RaceSelection and owns the
//                            Start-button pause menu.
// Navigation focus lives in MenuNav (selection index, edge-triggered repeats);
// button presses are edge-detected here so a held A never skips wizard steps.
// LB/RB are wired but inert until 6.7 adds the NORMAL/CUSTOM tabbed screen.

/// <summary>Which screen family a <see cref="MenuController"/> instance drives.</summary>
public enum MenuRole
{
    /// <summary>Boot.unity: the title screen shown at launch.</summary>
    Title,

    /// <summary>Menu.unity: Main Menu → Mode Setup → start race.</summary>
    MainMenu,

    /// <summary>Race.unity: race setup + the Start-button pause menu.</summary>
    RacePause,
}

/// <summary>The five main-menu game modes (menu-style.md Screen 1; WR64's
/// three single-player modes plus the multiplayer entry, research-log 6.1).</summary>
public enum GameMode
{
    Championship,
    TimeTrials,
    StuntMode,
    TwoPlayerVs,
    Options,
}

/// <summary>
/// One-shot carrier for the mode-setup selections: <see cref="MenuController"/>
/// (MainMenu role) fills it in before <see cref="GameFlow.LoadRace"/> and the
/// Race scene's controller reads it to apply rider + race setup. Static because
/// the selection crosses a scene boundary and no save state exists yet (the
/// real SaveService of task 6.4 persists records/tuning, not in-flight setup).
/// </summary>
public static class RaceSelection
{
    /// <summary>Mode confirmed on the main menu.</summary>
    public static GameMode Mode = GameMode.Championship;

    /// <summary>Difficulty confirmed in the wizard (championship/time trials/2P).</summary>
    public static RaceDifficulty Difficulty = RaceDifficulty.Normal;

    /// <summary>Selected watercraft/rider id (1-based, <see cref="RiderDefinition"/>).</summary>
    public static int RiderId = 1;

    /// <summary>Selected course slug id (see <see cref="CourseLibrary"/>).</summary>
    public static string CourseId = "coral-bay";
}

/// <summary>
/// Drives one menu screen family from an <see cref="IInputSource"/>: the title
/// screen, the Main Menu → Mode Setup → Race flow, and the race pause menu.
/// Builds its uGUI in code (SceneBuilder only places the canvas + this
/// component), keeps focus in <see cref="MenuNav"/> and restores the previous
/// selection when B steps back (spec "Navigate backwards").
/// </summary>
public class MenuController : MonoBehaviour
{
    // Accent/foreground colors from design/menu-style.md "Palette" (the full
    // MenuTheme ScriptableObject arrives with task 6.6).
    private static readonly Color AccentLime = new Color(0.714f, 0.898f, 0.165f); // #B6E52A
    private static readonly Color TextWhite = new Color(0.910f, 1.000f, 1.000f);  // #E8FFFF
    private static readonly Color DimWhite = new Color(0.750f, 0.800f, 0.800f);

    [Tooltip("Which screens this instance drives; assigned by Editor/SceneBuilder.")]
    public MenuRole Role = MenuRole.MainMenu;

    [Tooltip("WaveRace86Input action map asset (Settings/); assigned by SceneBuilder.")]
    public InputActionAsset InputAsset;

    private MenuNav m_nav;
    private InputSystemSource m_source;
    private RectTransform m_screenRoot; // rebuilt on every screen change
    private readonly List<Text> m_entryTexts = new List<Text>();

    // MainMenu-role wizard state.
    private enum MenuScreen { Main, Difficulty, Watercraft, Course }

    private MenuScreen m_screen = MenuScreen.Main;
    private GameMode m_mode = GameMode.Championship;
    private RaceDifficulty m_difficulty = RaceDifficulty.Normal;
    private int m_savedMainIndex;
    private int m_savedDifficultyIndex;
    private int m_savedWatercraftIndex;
    private IReadOnlyList<string> m_courseIds = System.Array.Empty<string>();

    // RacePause-role state.
    private RaceManager m_raceManager;
    private CourseOutTracker m_courseOut;
    private JetskiController m_jetski;
    private GameObject m_pauseOverlay;
    private bool m_racePaused;
    private int[] m_roster = { 1, 2, 3, 4 };

    // Button edge detectors (IInputSource buttons read as held state).
    private bool m_prevSubmit;
    private bool m_prevCancel;
    private bool m_prevPause;

    private static Font s_font;

    private void Awake()
    {
        m_nav = GetComponent<MenuNav>() ?? gameObject.AddComponent<MenuNav>();

        if (InputAsset == null)
        {
            Debug.LogError(
                "MenuController: no InputActionAsset assigned (SceneBuilder wires " +
                "Settings/WaveRace86Input.inputactions); menus disabled.");
            enabled = false;
            return;
        }

        m_source = new InputSystemSource(InputAsset);
        m_nav.SetSource(m_source);
        m_nav.SelectionChanged += OnSelectionChanged;

        BuildScreen();

        if (Role == MenuRole.RacePause)
        {
            BuildPauseOverlay();
        }
    }

    private void OnEnable()
    {
        m_source?.Enable();
    }

    private void OnDisable()
    {
        m_source?.Disable();
    }

    private void Start()
    {
        // Task 6.3: title and main menu share the title/menu track (design/
        // reference-index.md §6 "Global tracks": 01_title_wave_racer.mp3 →
        // title/menu). Options (task 6.4) and victory (task 6.7) trigger their
        // own tracks when those screens arrive; race BGM is driven by
        // MusicZoneController in the Race scene.
        if (Role != MenuRole.RacePause)
        {
            AudioManager.Instance?.PlayMusic(AudioManager.TitleTrackId);
        }

        if (Role == MenuRole.RacePause)
        {
            SetupRaceFromSelection();
        }
    }

    private void Update()
    {
        if (m_source == null)
        {
            return;
        }

        bool submit = Pressed(m_source.Submit, ref m_prevSubmit);
        bool cancel = Pressed(m_source.Cancel, ref m_prevCancel);
        bool pause = Pressed(m_source.Pause, ref m_prevPause);
        // LB/RB tab events are consumed here but inert until task 6.7 adds the
        // first tabbed screen (NORMAL/CUSTOM watercraft tuning); MenuNav still
        // raises them so the wiring is testable headlessly.
        Pressed(m_source.NextTab, ref m_prevTabUnused);
        Pressed(m_source.PrevTab, ref m_prevPrevTabUnused);

        switch (Role)
        {
            case MenuRole.Title:
                // Spec: "on Start or A, show a main menu" — the main menu is the
                // Menu scene (GameFlow.BootSceneName is the title-screen scene).
                if (submit || pause)
                {
                    GameFlow.LoadMenu();
                }
                break;

            case MenuRole.MainMenu:
                if (submit)
                {
                    OnMenuSubmit();
                }
                if (cancel)
                {
                    OnMenuBack();
                }
                break;

            case MenuRole.RacePause:
                if (pause)
                {
                    TogglePause();
                }
                if (m_racePaused && submit)
                {
                    ActivatePauseEntry(m_nav.SelectedIndex);
                }
                break;
        }
    }

    private bool m_prevTabUnused;
    private bool m_prevPrevTabUnused;

    // --- MainMenu role: Title → Main Menu → Mode Setup → Race ----------------

    private void OnMenuSubmit()
    {
        switch (m_screen)
        {
            case MenuScreen.Main:
                m_mode = MainModes()[m_nav.SelectedIndex];
                m_savedMainIndex = m_nav.SelectedIndex;
                if (m_mode == GameMode.Options)
                {
                    // The options screen (Name Change, See Records, ...) is
                    // task 6.4; until then the entry stays put.
                    break;
                }
                // Stunt Mode has no difficulty step (WR64 stunt runs are single
                // open areas); every other mode picks a difficulty first.
                ShowScreen(m_mode == GameMode.StuntMode
                    ? MenuScreen.Watercraft
                    : MenuScreen.Difficulty);
                break;

            case MenuScreen.Difficulty:
                m_difficulty = Difficulties()[m_nav.SelectedIndex];
                m_savedDifficultyIndex = m_nav.SelectedIndex;
                ShowScreen(MenuScreen.Watercraft);
                break;

            case MenuScreen.Watercraft:
                RiderDefinition rider = Riders()[m_nav.SelectedIndex];
                RaceSelection.RiderId = rider != null ? rider.RiderId : 1;
                m_savedWatercraftIndex = m_nav.SelectedIndex;
                m_courseIds = CourseIdsFor(m_mode, m_difficulty);
                ShowScreen(MenuScreen.Course);
                break;

            case MenuScreen.Course:
                if (m_nav.SelectedIndex >= 0 && m_nav.SelectedIndex < m_courseIds.Count)
                {
                    RaceSelection.Mode = m_mode;
                    RaceSelection.Difficulty = m_difficulty;
                    RaceSelection.CourseId = m_courseIds[m_nav.SelectedIndex];
                }
                GameFlow.LoadRace();
                break;
        }
    }

    private void OnMenuBack()
    {
        // Spec "Navigate backwards": the previous menu returns with the
        // previously selected entry focused.
        switch (m_screen)
        {
            case MenuScreen.Difficulty:
                ShowScreen(MenuScreen.Main, m_savedMainIndex);
                break;
            case MenuScreen.Watercraft:
                if (m_mode == GameMode.StuntMode)
                {
                    ShowScreen(MenuScreen.Main, m_savedMainIndex);
                }
                else
                {
                    ShowScreen(MenuScreen.Difficulty, m_savedDifficultyIndex);
                }
                break;
            case MenuScreen.Course:
                ShowScreen(MenuScreen.Watercraft, m_savedWatercraftIndex);
                break;
            case MenuScreen.Main:
            default:
                break; // nothing behind the main menu (the title lives in Boot)
        }
    }

    private void ShowScreen(MenuScreen screen, int focusIndex = 0)
    {
        m_screen = screen;
        BuildScreen();
        if (m_nav.ItemCount > 0)
        {
            m_nav.SetSelectedIndex(Mathf.Clamp(focusIndex, 0, m_nav.ItemCount - 1));
        }
    }

    private static GameMode[] MainModes()
    {
        return new[]
        {
            GameMode.Championship,
            GameMode.TimeTrials,
            GameMode.StuntMode,
            GameMode.TwoPlayerVs,
            GameMode.Options,
        };
    }

    private static RaceDifficulty[] Difficulties()
    {
        return new[] { RaceDifficulty.Normal, RaceDifficulty.Hard, RaceDifficulty.Expert };
    }

    private static IReadOnlyList<RiderDefinition> Riders()
    {
        return RiderDefinition.DefaultRoster;
    }

    private static string ModeLabel(GameMode mode)
    {
        switch (mode)
        {
            case GameMode.TimeTrials: return "TIME TRIALS";
            case GameMode.StuntMode: return "STUNT MODE";
            case GameMode.TwoPlayerVs: return "2P VS.";
            case GameMode.Options: return "OPTIONS";
            default: return "CHAMPIONSHIP";
        }
    }

    /// <summary>
    /// Courses offered in the wizard's last step: championship circuits follow
    /// the selected difficulty (Normal 6 / Hard 7 / Expert 8,
    /// CourseLibrary), Time Trials opens every lap course, Stunt Mode adds the
    /// open dolphin-park practice area.
    /// </summary>
    private static IReadOnlyList<string> CourseIdsFor(GameMode mode, RaceDifficulty difficulty)
    {
        switch (mode)
        {
            case GameMode.Championship:
            case GameMode.TwoPlayerVs:
                if (difficulty == RaceDifficulty.Hard)
                {
                    return CourseLibrary.HardCircuit;
                }
                if (difficulty == RaceDifficulty.Expert)
                {
                    return CourseLibrary.ExpertCircuit;
                }
                return CourseLibrary.NormalCircuit;

            case GameMode.TimeTrials:
            case GameMode.StuntMode:
            default:
                List<string> ids = new List<string>();
                foreach (CourseDefinition course in CourseLibrary.All)
                {
                    if (mode == GameMode.StuntMode || course.IsLapCourse)
                    {
                        ids.Add(course.CourseId);
                    }
                }
                return ids;
        }
    }

    // --- Screen construction (plain uGUI; styled screens arrive with 6.7) ----

    private void BuildScreen()
    {
        if (m_screenRoot != null)
        {
            Destroy(m_screenRoot.gameObject);
        }
        m_entryTexts.Clear();
        m_nav.ItemCount = 0;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("MenuController: no Canvas in parents; menu UI not built.");
            return;
        }

        RectTransform root = new GameObject("Screen").AddComponent<RectTransform>();
        root.SetParent(canvas.transform, false);
        m_screenRoot = root;
        Stretch(root);

        switch (Role)
        {
            case MenuRole.Title:
                BuildTitleScreen();
                break;
            case MenuRole.MainMenu:
                BuildMenuScreen();
                break;
            case MenuRole.RacePause:
                // The race scene shows no menu screen; the pause overlay is
                // built once and toggled (BuildPauseOverlay).
                break;
        }
    }

    private void BuildTitleScreen()
    {
        CreateText("Title", "WAVE RACE 86", 96, TextWhite,
            new Vector2(0.5f, 0.58f), TextAnchor.MiddleCenter);
        CreateText("PressStart", "PRESS  A  /  START", 36, AccentLime,
            new Vector2(0.5f, 0.40f), TextAnchor.MiddleCenter);
        CreateText("Hints", "(A) ENTER", 24, DimWhite,
            new Vector2(0.5f, 0.08f), TextAnchor.MiddleCenter);
    }

    private void BuildMenuScreen()
    {
        switch (m_screen)
        {
            case MenuScreen.Main:
                CreateText("TitleBar", "WAVE RACE 86", 44, TextWhite,
                    new Vector2(0.5f, 0.92f), TextAnchor.MiddleCenter);
                CreateText("Hints", "(A) ENTER    (B) GO BACK", 22, DimWhite,
                    new Vector2(0.5f, 0.06f), TextAnchor.MiddleCenter);
                AddEntries(ModeEntryLabels(), 0.72f, 0.10f, 40);
                break;

            case MenuScreen.Difficulty:
                CreateText("TitleBar", ModeLabel(m_mode) + "  —  DIFFICULTY", 40, TextWhite,
                    new Vector2(0.5f, 0.92f), TextAnchor.MiddleCenter);
                CreateText("Hints", "(A) ENTER    (B) GO BACK", 22, DimWhite,
                    new Vector2(0.5f, 0.06f), TextAnchor.MiddleCenter);
                AddEntries(new[] { "NORMAL", "HARD", "EXPERT" }, 0.66f, 0.12f, 38);
                break;

            case MenuScreen.Watercraft:
                CreateText("TitleBar", "WATERCRAFT SELECT", 40, TextWhite,
                    new Vector2(0.5f, 0.92f), TextAnchor.MiddleCenter);
                CreateText("Hints", "(A) ENTER    (B) GO BACK", 22, DimWhite,
                    new Vector2(0.5f, 0.06f), TextAnchor.MiddleCenter);
                List<string> riderLabels = new List<string>();
                foreach (RiderDefinition rider in Riders())
                {
                    riderLabels.Add(rider.DisplayName.ToUpperInvariant());
                }
                AddEntries(riderLabels, 0.66f, 0.12f, 38);
                break;

            case MenuScreen.Course:
                CreateText("TitleBar", "COURSE SELECT", 40, TextWhite,
                    new Vector2(0.5f, 0.92f), TextAnchor.MiddleCenter);
                CreateText("Hints", "(A) ENTER    (B) GO BACK", 22, DimWhite,
                    new Vector2(0.5f, 0.06f), TextAnchor.MiddleCenter);
                List<string> courseLabels = new List<string>();
                foreach (string courseId in m_courseIds)
                {
                    courseLabels.Add(CourseLibrary.DisplayName(courseId).ToUpperInvariant());
                }
                if (courseLabels.Count == 0)
                {
                    courseLabels.Add("NO COURSES FOUND");
                }
                AddEntries(courseLabels, 0.78f, 0.085f, 30);
                break;
        }
    }

    private static string[] ModeEntryLabels()
    {
        return new[] { "CHAMPIONSHIP", "TIME TRIALS", "STUNT MODE", "2P VS.", "OPTIONS" };
    }

    /// <summary>
    /// Adds a centered vertical stack of focusable entry texts covering
    /// [centerY - span/2, centerY + span/2] and registers them with MenuNav.
    /// </summary>
    private void AddEntries(IReadOnlyList<string> labels, float centerY, float span, float size)
    {
        for (int i = 0; i < labels.Count; i++)
        {
            float t = labels.Count == 1 ? 0.5f : (float)i / (labels.Count - 1);
            float y = centerY + span * (0.5f - t);
            m_entryTexts.Add(CreateText(
                "Entry" + i, labels[i], size, TextWhite,
                new Vector2(0.5f, y), TextAnchor.MiddleCenter));
        }
        m_nav.ItemCount = m_entryTexts.Count;
        if (m_nav.ItemCount > 0)
        {
            m_nav.SetSelectedIndex(0);
        }
    }

    private void OnSelectionChanged(int index)
    {
        for (int i = 0; i < m_entryTexts.Count; i++)
        {
            if (m_entryTexts[i] != null)
            {
                m_entryTexts[i].color = i == index ? AccentLime : TextWhite;
            }
        }
    }

    // --- RacePause role: race setup + pause menu -----------------------------

    private void SetupRaceFromSelection()
    {
        m_raceManager = FindFirstObjectByType<RaceManager>();
        m_courseOut = FindFirstObjectByType<CourseOutTracker>();
        m_jetski = FindFirstObjectByType<JetskiController>();

        if (m_jetski != null)
        {
            // Steering reads the same input abstraction as the menus
            // (design.md Decision 7); the rider's ratings scale the control.
            m_jetski.Input = m_source;
            RiderDefinition rider = RiderDefinition.GetDefaultRider(RaceSelection.RiderId);
            if (rider != null)
            {
                m_jetski.ApplyRider(rider);
            }
        }

        if (m_raceManager != null)
        {
            // Full 4-rider roster (player + the three default rider ids); the
            // AI watercraft objects arrive with course instantiation.
            m_raceManager.SetupRace(m_roster, RaceSelection.RiderId);
        }
        else
        {
            Debug.LogWarning("MenuController: no RaceManager in the Race scene; race not set up.");
        }
    }

    private void BuildPauseOverlay()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("MenuController: no Canvas in parents; pause overlay not built.");
            return;
        }

        GameObject overlay = new GameObject("PauseOverlay");
        overlay.transform.SetParent(canvas.transform, false);
        m_pauseOverlay = overlay;

        RectTransform rect = overlay.AddComponent<RectTransform>();
        Stretch(rect);

        // Dim the race view behind the menu (menu-style.md plates come with 6.6).
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);

        RectTransform content = new GameObject("Content").AddComponent<RectTransform>();
        content.SetParent(overlay.transform, false);
        content.anchorMin = new Vector2(0.5f, 0.5f);
        content.anchorMax = new Vector2(0.5f, 0.5f);
        content.sizeDelta = new Vector2(600f, 500f);

        CreateTextIn(content, "PauseTitle", "PAUSED", 48, TextWhite,
            new Vector2(0.5f, 0.92f), TextAnchor.MiddleCenter);
        CreateTextIn(content, "Hints", "(A) ENTER", 22, DimWhite,
            new Vector2(0.5f, 0.05f), TextAnchor.MiddleCenter);

        // The four WR64 pause entries (research-log 6.1 / spec "Pause menu").
        string[] labels = { "CONTINUE", "RETIRE", "START FROM BEGINNING", "QUIT THE GAME" };
        for (int i = 0; i < labels.Length; i++)
        {
            float y = 0.72f - i * 0.17f;
            Text text = CreateTextIn(content, "Entry" + i, labels[i], 34, TextWhite,
                new Vector2(0.5f, y), TextAnchor.MiddleCenter);
            m_entryTexts.Add(text);
        }

        overlay.SetActive(false);
    }

    private void TogglePause()
    {
        if (m_racePaused)
        {
            ResumeRace();
        }
        else if (m_raceManager != null)
        {
            OpenPauseMenu();
        }
    }

    private void OpenPauseMenu()
    {
        m_racePaused = true;

        // Freeze the race: RaceManager, the Course Out counter and the jetski
        // all self-drive through Update; disabling them keeps state, position
        // and countdown untouched so Continue resumes exactly here (spec
        // "Pause and continue").
        if (m_raceManager != null)
        {
            m_raceManager.enabled = false;
        }
        if (m_courseOut != null)
        {
            m_courseOut.enabled = false;
        }
        if (m_jetski != null)
        {
            m_jetski.enabled = false;
        }

        m_pauseOverlay.SetActive(true);
        m_nav.ItemCount = 4;
        m_nav.SetSelectedIndex(0);
    }

    private void ResumeRace()
    {
        m_racePaused = false;
        m_pauseOverlay.SetActive(false);
        m_nav.ItemCount = 0;

        if (m_raceManager != null)
        {
            m_raceManager.enabled = true;
        }
        if (m_courseOut != null)
        {
            m_courseOut.enabled = true;
        }
        if (m_jetski != null)
        {
            m_jetski.enabled = true;
        }
    }

    private void ActivatePauseEntry(int index)
    {
        switch (index)
        {
            case 0: // CONTINUE — resume from the same position and elapsed time.
                ResumeRace();
                break;

            case 1: // RETIRE — quit the race with zero points (WR64 manual).
                RetirePlayer();
                ResumeRace();
                break;

            case 2: // START FROM BEGINNING — same watercraft, same difficulty.
                if (m_raceManager != null)
                {
                    m_raceManager.SetupRace(m_roster, RaceSelection.RiderId);
                }
                ResumeRace();
                break;

            case 3: // QUIT THE GAME — back to the menu; the circuit is abandoned.
                GameFlow.LoadMenu();
                break;
        }
    }

    /// <summary>
    /// Retires the player through the existing public Course Out API: leaving
    /// the perimeter and ticking the counter to <see cref="Constants.CourseOutCount"/>
    /// makes <see cref="RaceState"/> retire the racer (0 points), which ends the
    /// race on the next RaceManager tick. No new public method is added to the
    /// pure rules code (design/assumptions-log.md task 6.1).
    /// </summary>
    private void RetirePlayer()
    {
        if (m_courseOut == null)
        {
            Debug.LogWarning("MenuController: no CourseOutTracker wired; cannot retire.");
            return;
        }

        m_courseOut.ReportOutside();
        float interval = m_courseOut.CountInterval;
        for (int i = 0; i < Constants.CourseOutCount; i++)
        {
            m_courseOut.Tick(interval);
            if (m_raceManager != null && m_raceManager.PlayerState != null
                && m_raceManager.PlayerState.Outcome != RaceOutcome.Racing)
            {
                break;
            }
        }
    }

    // --- uGUI helpers ---------------------------------------------------------

    private static Font MenuFont()
    {
        // Unity 6 built-in font (Liberation Sans based, design.md §10 "Fonts
        // are built-in"); cached because GetBuiltinResource allocates.
        if (s_font == null)
        {
            s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        return s_font;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private Text CreateText(string name, string content, float size, Color color,
        Vector2 anchoredPosition, TextAnchor anchor)
    {
        return CreateTextIn(m_screenRoot, name, content, size, color, anchoredPosition, anchor);
    }

    private Text CreateTextIn(RectTransform parent, string name, string content, float size,
        Color color, Vector2 anchoredPosition, TextAnchor anchor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        Text text = go.AddComponent<Text>();
        text.font = MenuFont();
        text.fontSize = Mathf.RoundToInt(size);
        text.color = color;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = content;

        // Dark outline for readability (menu-style.md "Typography"); uGUI does
        // this with an Outline component, not a Text property.
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(size * 0.03f, -size * 0.03f);

        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = anchoredPosition;
        rect.sizeDelta = new Vector2(0f, size * 1.6f);
        rect.anchoredPosition = Vector2.zero;
        return text;
    }

    private static bool Pressed(bool now, ref bool wasPressed)
    {
        bool pressed = now && !wasPressed;
        wasPressed = now;
        return pressed;
    }
}