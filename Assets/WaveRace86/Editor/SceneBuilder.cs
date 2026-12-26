using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WaveRace86;

// Wave Race 86 — scene builder (OpenSpec task 6.1).
//
// Generates the three game scenes from design.md Decision 2 (Scenes/Boot.unity,
// Menu.unity, Race.unity) and registers them in EditorBuildSettings in the
// spec's Boot → Menu → Race order (specs/game-shell-and-flow/spec.md "Scene
// flow and state cleanup"; GameFlow is the single source of the names).
//
// Run via:
//   unity run . --timeout 600 -- -nographics -executeMethod SceneBuilder.BuildAll
//     -logFile /tmp/opencode/wr86-scenes.log
//
// Idempotent: re-running rebuilds all three scenes from scratch (SaveScene
// overwrites) and re-authors the shared assets — task 6.7 re-runs BuildAll
// after adding the styled menu prefabs. The scene files carry only the
// wiring; MenuController builds its uGUI at runtime (plain uGUI per design.md
// Decision 10 — MenuTheme/MenuSpriteFactory screens arrive with 6.6/6.7).
//
// Wiring contract (task 6.1 + 6.3, RaceManager's serialized fields):
//   Boot.unity  — Title GO (MenuController Role.Title) under the canvas,
//                 AudioManager with the 8 recovered music tracks.
//   Menu.unity  — light/camera, animated water, decorative hull, MenuController
//                 (Role.MainMenu) + MenuNav under the canvas, AudioManager.
//   Race.unity  — light/camera, water, player jetski (tag Watercraft),
//                 RaceManager with the LapTracker start gate and the
//                 CourseOutTracker boundary wall wired into its serialized
//                 m_startGate/m_courseOut, MenuController (Role.RacePause) +
//                 MenuNav under the canvas, AudioManager, MusicZoneController
//                 (player transform wired; zones arrive with task 6.7).

/// <summary>
/// Editor generator for the Boot/Menu/Race scenes and the build scene list.
/// </summary>
public static class SceneBuilder
{
    private const string ScenesFolder = "Assets/WaveRace86/Scenes";
    private const string InputAssetPath = "Assets/WaveRace86/Settings/WaveRace86Input.inputactions";
    private const string WaveSettingsPath = "Assets/WaveRace86/Art/Water/WaveSettings.asset";
    private const string WaterMaterialPath = "Assets/WaveRace86/Art/Materials/WaterSurface.mat";
    private const string HullMaterialPath = "Assets/WaveRace86/Art/Materials/HullWhite.mat";
    private const string MeshFolder = "Assets/WaveRace86/Art/Meshes";
    private const string MusicFolder = "Assets/WaveRace86/Audio/Music";

    private static readonly string[] SceneNames = { "Boot", "Menu", "Race" };

    /// <summary>
    /// The 8 recovered music tracks (task 6.3 copy step from
    /// design/asset-library/music/), mapped to their AudioManager track ids per
    /// design/reference-index.md §6. A missing file is a build error here; at
    /// runtime a missing *clip* falls back to the procedural generator.
    /// </summary>
    private static readonly (string TrackId, string File)[] MusicTracks =
    {
        (AudioManager.TitleTrackId, "01_title_wave_racer.mp3"),
        (AudioManager.OptionsTrackId, "option.mp3"),
        (AudioManager.VictoryTrackId, "victory.mp3"),
        (AudioManager.SunnyBeachTrackId, "02_sunny_beach.mp3"),
        (AudioManager.DolphinParkTrackId, "03_dolphin_park.mp3"),
        (AudioManager.TwilightCityTrackId, "04_twilight_city.mp3"),
        (AudioManager.SunsetBayTrackId, "05_sunset_bay.mp3"),
        (AudioManager.GlacierCoastTrackId, "06_glacier_coast.mp3"),
    };

    /// <summary>
    /// Builds Boot.unity, Menu.unity and Race.unity, registers them in the build
    /// settings and verifies the result; throws (non-zero exit) when any check
    /// fails, following the WaveRace86SelfTest convention.
    /// </summary>
    public static void BuildAll()
    {
        EnsureFolder(ScenesFolder, "Assets/WaveRace86");
        EnsureFolder("Assets/WaveRace86/Art/Materials", "Assets/WaveRace86/Art");

        InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
        if (inputAsset == null)
        {
            throw new InvalidOperationException($"Missing input actions asset at {InputAssetPath}.");
        }

        WaveSettings waveSettings = EnsureWaveSettings();
        Material waterMaterial = EnsureMaterial(WaterMaterialPath, "Universal Render Pipeline/Lit",
            new Color(0.09f, 0.45f, 0.55f));
        Material hullMaterial = EnsureMaterial(HullMaterialPath, "Universal Render Pipeline/Lit",
            Color.white);

        BuildBootScene(inputAsset);
        BuildMenuScene(inputAsset, waveSettings, waterMaterial, hullMaterial);
        BuildRaceScene(inputAsset, waveSettings, waterMaterial, hullMaterial);
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Verify();
        Debug.Log("SceneBuilder.BuildAll: Boot/Menu/Race scenes built and registered.");
    }

    // --- Scene construction ---------------------------------------------------

    private static void BuildBootScene(InputActionAsset inputAsset)
    {
        NewEmptyScene();

        Canvas canvas = CreateCanvas("MenuCanvas");
        GameObject title = new GameObject("Title");
        title.transform.SetParent(canvas.transform, false);
        MenuController controller = title.AddComponent<MenuController>();
        controller.Role = MenuRole.Title;
        controller.InputAsset = inputAsset;

        CreateAudioManager(); // task 6.3: title/menu BGM + procedural fallback

        SaveActiveScene("Boot");
    }

    private static void BuildMenuScene(InputActionAsset inputAsset, WaveSettings waveSettings,
        Material waterMaterial, Material hullMaterial)
    {
        NewEmptyScene();

        CreateLight();
        CreateCamera("MainCamera", new Vector3(0f, 2.5f, -9f), Vector3.zero);
        CreateWater("Water", waveSettings, waterMaterial);

        // Decorative hull for the menu backdrop (the live 3D menu scene with
        // rider preview is task 6.7; design.md Decision 10).
        GameObject hull = CreateMeshObject("JetskiDecor", "Hull_WhiteRed", hullMaterial);
        hull.transform.position = new Vector3(-4f, 0.6f, 2f);

        Canvas canvas = CreateCanvas("MenuCanvas");
        GameObject controllerGo = new GameObject("MenuController");
        controllerGo.transform.SetParent(canvas.transform, false);
        MenuController controller = controllerGo.AddComponent<MenuController>();
        controller.Role = MenuRole.MainMenu;
        controller.InputAsset = inputAsset;
        controllerGo.AddComponent<MenuNav>();

        CreateAudioManager(); // task 6.3: title/menu BGM continues into the menu

        SaveActiveScene("Menu");
    }

    private static void BuildRaceScene(InputActionAsset inputAsset, WaveSettings waveSettings,
        Material waterMaterial, Material hullMaterial)
    {
        NewEmptyScene();

        CreateLight();
        CreateCamera("MainCamera", new Vector3(0f, 4.5f, -12f), new Vector3(18f, 0f, 0f));
        CreateWater("Water", waveSettings, waterMaterial);

        // Player watercraft: tagged Watercraft so the trigger adapters
        // (LapTracker/CourseOutTracker/BuoyPassage) recognise it.
        GameObject jetski = CreateMeshObject("PlayerJetski", "Hull_WhiteRed", hullMaterial);
        jetski.tag = Constants.WatercraftTag;
        jetski.transform.position = Vector3.zero;
        BoxCollider jetskiCollider = jetski.AddComponent<BoxCollider>();
        jetskiCollider.size = new Vector3(1.4f, 1f, 2.8f);
        jetskiCollider.center = new Vector3(0f, 0.5f, 0f);
        jetski.AddComponent<JetskiController>(); // Input assigned at runtime by MenuController

        // Race driver + the two trigger adapters it owns (task 2.4 wiring).
        GameObject raceManagerGo = new GameObject("RaceManager");
        RaceManager raceManager = raceManagerGo.AddComponent<RaceManager>();

        GameObject startGate = new GameObject("StartGate");
        CreateMeshChild(startGate, "GateVisual", "Gate_StartFinish", hullMaterial);
        LapTracker lapTracker = startGate.AddComponent<LapTracker>();
        BoxCollider gateTrigger = startGate.AddComponent<BoxCollider>();
        gateTrigger.isTrigger = true;
        gateTrigger.size = new Vector3(12f, 6f, 1f);
        gateTrigger.center = new Vector3(0f, 2f, 0f);
        startGate.transform.position = new Vector3(0f, 0f, 10f);

        // Placeholder course-out boundary: one wall-style trigger across the
        // course ahead of the start (the real pink perimeter arrives with course
        // instantiation; design/assumptions-log.md task 6.1).
        GameObject courseOut = new GameObject("CourseOutBoundary");
        courseOut.AddComponent<CourseOutTracker>();
        BoxCollider outTrigger = courseOut.AddComponent<BoxCollider>();
        outTrigger.isTrigger = true;
        outTrigger.size = new Vector3(400f, 30f, 2f);
        outTrigger.center = new Vector3(0f, 10f, 0f);
        courseOut.transform.position = new Vector3(0f, 0f, 140f);

        // Wire RaceManager's serialized trackers (private [SerializeField]).
        SerializedObject serialized = new SerializedObject(raceManager);
        serialized.FindProperty("m_startGate").objectReferenceValue = lapTracker;
        serialized.FindProperty("m_courseOut").objectReferenceValue = courseOut.GetComponent<CourseOutTracker>();
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Canvas canvas = CreateCanvas("MenuCanvas");
        GameObject controllerGo = new GameObject("RacePauseController");
        controllerGo.transform.SetParent(canvas.transform, false);
        MenuController controller = controllerGo.AddComponent<MenuController>();
        controller.Role = MenuRole.RacePause;
        controller.InputAsset = inputAsset;
        controllerGo.AddComponent<MenuNav>();

        CreateAudioManager(); // task 6.3: race BGM + engine loop + SFX
        CreateMusicZones(jetski); // task 6.3: distance zones; course zones ride 6.7

        SaveActiveScene("Race");
    }

    // --- Object helpers -------------------------------------------------------

    private static void NewEmptyScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static Canvas CreateCanvas(string name)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static void CreateLight()
    {
        GameObject go = new GameObject("Directional Light");
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
    }

    private static void CreateCamera(string name, Vector3 position, Vector3 eulerAngles)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(eulerAngles);
        go.AddComponent<Camera>();
        go.AddComponent<AudioListener>(); // scene standard; AudioManager + zones wired by task 6.3
    }

    private static GameObject CreateWater(string name, WaveSettings settings, Material material)
    {
        GameObject go = new GameObject(name);
        go.AddComponent<MeshFilter>();
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        WaveRace86LowPolyWater water = go.AddComponent<WaveRace86LowPolyWater>();
        water.Settings = settings; // same asset the CPU sampler falls back to (task 3.2 contract)
        return go;
    }

    /// <summary>
    /// Task 6.3: an AudioManager GameObject with the 8 recovered MP3s assigned
    /// to their track ids (design/reference-index.md §6). A missing file throws
    /// — the copy step is part of the task; at runtime a missing *clip* entry
    /// would fall back to the procedural generator (AudioManager.ResolveClip).
    /// </summary>
    private static void CreateAudioManager()
    {
        GameObject go = new GameObject("AudioManager");
        AudioManager audio = go.AddComponent<AudioManager>();

        SerializedObject serialized = new SerializedObject(audio);
        SerializedProperty tracks = serialized.FindProperty("m_tracks");
        foreach ((string trackId, string file) in MusicTracks)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{MusicFolder}/{file}");
            if (clip == null)
            {
                throw new InvalidOperationException(
                    $"Missing music asset {MusicFolder}/{file} (task 6.3 copy step).");
            }
            int index = tracks.arraySize;
            tracks.InsertArrayElementAtIndex(index);
            SerializedProperty entry = tracks.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("Id").stringValue = trackId;
            entry.FindPropertyRelative("Clip").objectReferenceValue = clip;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Task 6.3: distance-based BGM zones for the Race scene, wired to the
    /// player watercraft. The zone list stays empty until task 6.7 authors the
    /// per-course zones; the controller then plays its fallback track.
    /// </summary>
    private static void CreateMusicZones(GameObject playerJetski)
    {
        GameObject go = new GameObject("MusicZoneController");
        MusicZoneController zones = go.AddComponent<MusicZoneController>();
        SerializedObject serialized = new SerializedObject(zones);
        serialized.FindProperty("m_player").objectReferenceValue =
            playerJetski != null ? playerJetski.transform : null;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateMeshObject(string name, string meshName, Material material)
    {
        GameObject go = new GameObject(name);
        AssignMesh(go, meshName, material);
        return go;
    }

    private static void CreateMeshChild(GameObject parent, string name, string meshName, Material material)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        AssignMesh(go, meshName, material);
    }

    private static void AssignMesh(GameObject go, string meshName, Material material)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/{meshName}.asset");
        if (mesh == null)
        {
            throw new InvalidOperationException(
                $"Missing mesh asset {MeshFolder}/{meshName}.asset (run MeshGenerator.Build / task 5.x).");
        }
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    // --- Shared assets ----------------------------------------------------------

    private static WaveSettings EnsureWaveSettings()
    {
        WaveSettings existing = AssetDatabase.LoadAssetAtPath<WaveSettings>(WaveSettingsPath);
        if (existing != null)
        {
            return existing;
        }
        WaveSettings settings = WaveSettings.CreateDefault(); // design.md defaults 0.5/0.5/15
        AssetDatabase.CreateAsset(settings, WaveSettingsPath);
        return settings;
    }

    private static Material EnsureMaterial(string path, string shaderName, Color color)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            return existing;
        }
        Shader shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
        if (shader == null)
        {
            throw new InvalidOperationException($"No shader found for material {path}.");
        }
        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolder(string folder, string parent)
    {
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }

    // --- Build settings + verification ------------------------------------------

    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        foreach (string name in SceneNames)
        {
            scenes.Add(new EditorBuildSettingsScene($"{ScenesFolder}/{name}.unity", true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    /// <summary>
    /// Acceptance gate for task 6.1: the three scenes exist, are registered in
    /// EditorBuildSettings in Boot → Menu → Race order and contain the wiring
    /// each scene needs. Throws on the first problem so `unity run` exits
    /// non-zero (WaveRace86SelfTest convention).
    /// </summary>
    private static void Verify()
    {
        List<string> errors = new List<string>();

        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        if (buildScenes.Length != SceneNames.Length)
        {
            errors.Add($"EditorBuildSettings lists {buildScenes.Length} scenes, expected {SceneNames.Length}.");
        }
        for (int i = 0; i < SceneNames.Length && i < buildScenes.Length; i++)
        {
            string expected = $"{ScenesFolder}/{SceneNames[i]}.unity";
            if (buildScenes[i].path != expected || !buildScenes[i].enabled)
            {
                errors.Add($"EditorBuildSettings[{i}] is '{buildScenes[i].path}' (enabled={buildScenes[i].enabled}), expected '{expected}' enabled.");
            }
            if (AssetDatabase.LoadMainAssetAtPath(expected) == null)
            {
                errors.Add($"Scene asset missing on disk: {expected}");
            }
        }

        foreach (string name in SceneNames)
        {
            string path = $"{ScenesFolder}/{name}.unity";
            if (AssetDatabase.LoadMainAssetAtPath(path) == null)
            {
                continue; // already reported
            }
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (scene.name != name)
            {
                errors.Add($"Scene '{path}' internal name is '{scene.name}', expected '{name}'.");
            }
            if (UnityEngine.Object.FindFirstObjectByType<MenuController>() == null)
            {
                errors.Add($"{name}.unity has no MenuController.");
            }
            if (UnityEngine.Object.FindFirstObjectByType<Canvas>() == null)
            {
                errors.Add($"{name}.unity has no Canvas.");
            }
            if (UnityEngine.Object.FindFirstObjectByType<AudioManager>() == null)
            {
                errors.Add($"{name}.unity has no AudioManager (task 6.3).");
            }
            else
            {
                // Task 6.3: every scene's AudioManager carries all 8 tracks
                // (id + clip) — the same list in each scene keeps the
                // DontDestroyOnLoad instance consistent.
                SerializedObject audioSerialized =
                    new SerializedObject(UnityEngine.Object.FindFirstObjectByType<AudioManager>());
                SerializedProperty tracks = audioSerialized.FindProperty("m_tracks");
                if (tracks.arraySize != MusicTracks.Length)
                {
                    errors.Add($"{name}.unity AudioManager has {tracks.arraySize} track entries, expected {MusicTracks.Length}.");
                }
                else
                {
                    foreach ((string trackId, string file) in MusicTracks)
                    {
                        bool found = false;
                        for (int i = 0; i < tracks.arraySize; i++)
                        {
                            SerializedProperty entry = tracks.GetArrayElementAtIndex(i);
                            if (entry.FindPropertyRelative("Id").stringValue == trackId)
                            {
                                found = true;
                                if (entry.FindPropertyRelative("Clip").objectReferenceValue == null)
                                {
                                    errors.Add($"{name}.unity AudioManager track '{trackId}' has no clip ({file}).");
                                }
                            }
                        }
                        if (!found)
                        {
                            errors.Add($"{name}.unity AudioManager is missing track '{trackId}' ({file}).");
                        }
                    }
                }
            }
            if (name == GameFlow.RaceSceneName)
            {
                CheckWiring(errors, name, UnityEngine.Object.FindFirstObjectByType<RaceManager>() != null, "RaceManager");
                CheckWiring(errors, name, UnityEngine.Object.FindFirstObjectByType<LapTracker>() != null, "LapTracker start gate");
                CheckWiring(errors, name, UnityEngine.Object.FindFirstObjectByType<CourseOutTracker>() != null, "CourseOutTracker");
                CheckWiring(errors, name, UnityEngine.Object.FindFirstObjectByType<JetskiController>() != null, "JetskiController");
                CheckWiring(errors, name, UnityEngine.Object.FindFirstObjectByType<MusicZoneController>() != null, "MusicZoneController (task 6.3)");
                GameObject jetski = null;
                try
                {
                    jetski = GameObject.FindGameObjectWithTag(Constants.WatercraftTag);
                }
                catch (UnityException)
                {
                    jetski = null; // no object carries the tag — reported below
                }
                CheckWiring(errors, name, jetski != null, $"tagged '{Constants.WatercraftTag}' watercraft");
            }
            if (name == GameFlow.MenuSceneName)
            {
                CheckWiring(errors, name, UnityEngine.Object.FindFirstObjectByType<WaveRace86LowPolyWater>() != null, "water surface");
            }
        }

        // Task 6.3: the 8 recovered MP3s must exist on disk under
        // Assets/WaveRace86/Audio/Music/ (copied from design/asset-library/
        // music/; the procedural fallback covers a missing *clip assignment*,
        // not a missing task deliverable).
        foreach ((string trackId, string file) in MusicTracks)
        {
            string musicPath = $"{MusicFolder}/{file}";
            if (AssetDatabase.LoadMainAssetAtPath(musicPath) == null)
            {
                errors.Add($"Music asset missing on disk: {musicPath} (track '{trackId}').");
            }
        }

        if (errors.Count > 0)
        {
            foreach (string error in errors)
            {
                Debug.LogError("SceneBuilder verify: " + error);
            }
            throw new InvalidOperationException(
                $"SceneBuilder.BuildAll failed with {errors.Count} error(s); see log above.");
        }
    }

    private static void CheckWiring(List<string> errors, string sceneName, bool present, string what)
    {
        if (!present)
        {
            errors.Add($"{sceneName}.unity is missing the {what}.");
        }
    }

    private static void SaveActiveScene(string name)
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        scene.name = name;
        EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/{name}.unity");
    }
}