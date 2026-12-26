// Wave Race 86 — watercraft tuning (OpenSpec task 3.4).
//
// Binding requirement (specs/watercraft-control/spec.md "Watercraft tuning"):
// "The game SHALL offer three tuning axes (Handling Light↔Heavy, Engine
// Dash↔Top End, Grip Loose↔Tight) with NORMAL and CUSTOM presets, and the
// CUSTOM preset MUST persist between sessions." Scenario "Save custom tuning":
// set Engine to Top End, save CUSTOM, restart and select the same watercraft →
// the Top End setting is restored. The axis directions follow the Wave Race 64
// manual's "Watercraft Setting" text (research-log 3.4): Dash accelerates
// quickly for a lower top speed, Top End accelerates slowly for a higher top
// speed, Loose grip slips more (and is slightly faster), Tight grip slips less
// (and is slightly slower), Light handling turns with less stick.
//
// Persistence seam: TuningStore writes through ISaveService (Scripts/Core/
// SaveServiceStub.cs). Task 6.4 swaps the stub for the real JSON SaveService;
// the CUSTOM preset then truly survives restarts — the stub simulates the
// saved file within one process (assumptions-log 3.4). Top speed stays capped
// at Constants.MaxSpeed (race-rules spec "up to 26 m/s at MAX"), so the Top
// End/Loose speed gains apply below the cap.

using System;
using System.Globalization;
using UnityEngine;

namespace WaveRace86
{
    /// <summary> NORMAL = the standard middle setting, CUSTOM = player tuning. </summary>
    public enum TuningPresetMode
    {
        Normal,
        Custom,
    }

    /// <summary>
    /// One watercraft's tuning: three 0..1 axes (0 = Light/Dash/Loose end,
    /// 1 = Heavy/Tight/Top End end) plus the NORMAL/CUSTOM mode. The NORMAL
    /// preset puts every axis at the neutral middle (0.5), which makes all
    /// effect factors exactly 1.0 — the task 3.3 baseline behaviour. Axis
    /// values are clamped to 0..1 on assignment.
    /// </summary>
    [Serializable]
    public sealed class TuningPreset
    {
        private float handling = 0.5f;
        private float engine = 0.5f;
        private float grip = 0.5f;
        private TuningPresetMode mode = TuningPresetMode.Normal;

        /// <summary>The standard preset: every axis neutral, mode NORMAL.</summary>
        public static TuningPreset Normal => new TuningPreset();

        /// <summary>Handling axis: 0 = Light (turns easily), 1 = Heavy
        /// (needs the stick far off center). Neutral 0.5.</summary>
        public float HandlingLightHeavy
        {
            get => handling;
            set => handling = Mathf.Clamp01(value);
        }

        /// <summary>Engine axis: 0 = Dash (quick starts, lower top speed),
        /// 1 = Top End (slow acceleration, higher top speed). Neutral 0.5.</summary>
        public float EngineDashTopEnd
        {
            get => engine;
            set => engine = Mathf.Clamp01(value);
        }

        /// <summary>Grip axis: 0 = Loose (slips when turning, slightly faster),
        /// 1 = Tight (holds the line, slightly slower). Neutral 0.5.</summary>
        public float GripLooseTight
        {
            get => grip;
            set => grip = Mathf.Clamp01(value);
        }

        /// <summary>NORMAL or CUSTOM.</summary>
        public TuningPresetMode Mode
        {
            get => mode;
            set => mode = value;
        }

        /// <summary>True when this is a player CUSTOM tuning.</summary>
        public bool IsCustom => mode == TuningPresetMode.Custom;

        /// <summary>True when every axis sits at the neutral middle.</summary>
        public bool IsNeutral =>
            Mathf.Approximately(handling, 0.5f)
            && Mathf.Approximately(engine, 0.5f)
            && Mathf.Approximately(grip, 0.5f);

        // --- Effect factors (pure; all exactly 1.0 at the NORMAL preset) ---

        /// <summary>Yaw-rate multiplier: Light handling turns sharper
        /// (manual: "Turn easily by pushing the Control Stick a small
        /// amount"). Stays capped by the 90°/s spec maximum downstream.</summary>
        public float YawFactor => Mathf.Lerp(1.2f, 0.8f, handling);

        /// <summary>Acceleration multiplier: Dash accelerates quicker
        /// (manual: "Accelerate quickly – enables quick starts").</summary>
        public float AccelerationFactor => Mathf.Lerp(1.2f, 0.8f, engine);

        /// <summary>Top-speed multiplier: Top End and Loose raise it, Dash
        /// and Tight lower it (manual/FAQ). Applied below the 26 m/s cap.</summary>
        public float TopSpeedFactor =>
            Mathf.Lerp(0.85f, 1.15f, engine) * Mathf.Lerp(1.03f, 0.97f, grip);

        /// <summary>Lateral-drift multiplier: Loose grip slips more, Tight
        /// grip holds the line (manual: grip = water resistance).</summary>
        public float DriftFactor => Mathf.Lerp(1.3f, 0.7f, grip);

        // --- Persistence format (assumptions-log 3.4) ---

        /// <summary>Serializes to the stub/SaveService string form:
        /// "NORMAL" or "CUSTOM|&lt;handling&gt;|&lt;engine&gt;|&lt;grip&gt;"
        /// (invariant culture, 3 decimals).</summary>
        public string ToStorageString()
        {
            if (mode != TuningPresetMode.Custom)
            {
                return "NORMAL";
            }
            return string.Join("|", new[]
            {
                "CUSTOM",
                handling.ToString("F3", CultureInfo.InvariantCulture),
                engine.ToString("F3", CultureInfo.InvariantCulture),
                grip.ToString("F3", CultureInfo.InvariantCulture),
            });
        }

        /// <summary>Parses <see cref="ToStorageString"/> output. Anything
        /// missing or corrupt falls back to the NORMAL preset (defensive: a
        /// bad save file must never crash or silently mis-tune the craft).</summary>
        public static TuningPreset FromStorageString(string text)
        {
            if (string.IsNullOrWhiteSpace(text)
                || text.StartsWith("NORMAL", StringComparison.Ordinal))
            {
                return Normal;
            }

            string[] parts = text.Split('|');
            if (parts.Length != 4 || parts[0] != "CUSTOM")
            {
                return Normal;
            }

            TuningPreset preset = new TuningPreset();
            if (float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float h)
                && float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float e)
                && float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float g))
            {
                preset.handling = Mathf.Clamp01(h);
                preset.engine = Mathf.Clamp01(e);
                preset.grip = Mathf.Clamp01(g);
                preset.mode = TuningPresetMode.Custom;
            }
            return preset;
        }
    }

    /// <summary>
    /// Loads/saves one watercraft's CUSTOM tuning through an <see cref="ISaveService"/>
    /// (task 3.4 stub now, the real JSON SaveService from task 6.4 later). Keys are
    /// per watercraft id (1:1 with RiderDefinition.RiderId); missing or corrupt data
    /// reads as NORMAL, so the spec scenario "Save custom tuning" restores exactly
    /// what was saved.
    /// </summary>
    public sealed class TuningStore
    {
        /// <summary>Key prefix for per-watercraft tuning entries.</summary>
        public const string KeyPrefix = "tuning/watercraft-";

        private readonly ISaveService save;

        public TuningStore(ISaveService saveService)
        {
            this.save = saveService
                ?? throw new ArgumentNullException(nameof(saveService));
        }

        /// <summary>Storage key for the given watercraft id.</summary>
        public static string KeyFor(int watercraftId)
        {
            return KeyPrefix + watercraftId.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The saved preset for a watercraft; NORMAL when nothing
        /// valid is stored yet.</summary>
        public TuningPreset Load(int watercraftId)
        {
            return TuningPreset.FromStorageString(save.Load(KeyFor(watercraftId)));
        }

        /// <summary>Persists <paramref name="preset"/> (null saves NORMAL)
        /// for the watercraft.</summary>
        public void Save(int watercraftId, TuningPreset preset)
        {
            save.Save(KeyFor(watercraftId), (preset ?? TuningPreset.Normal).ToStorageString());
        }

        /// <summary>Deletes the stored tuning so the watercraft reads NORMAL
        /// again.</summary>
        public void ResetToNormal(int watercraftId)
        {
            save.Delete(KeyFor(watercraftId));
        }
    }
}