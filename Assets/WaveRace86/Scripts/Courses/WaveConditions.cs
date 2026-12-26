// Wave Race 86 — global wave conditions (OpenSpec task 4.3).
//
// specs/courses-and-water/spec.md "Wave conditions": the game SHALL offer Calm,
// Normal and Wild wave conditions; only times set under the default wave
// condition MUST be recorded as ranked records. design.md Decision 4 fixes the
// values: Calm/Normal/Wild scale waveHeight (0.25/0.5/0.9) and frequency
// (0.35/0.5/0.75). The WR64 manual tags records by the setting they were run
// under ("N" for Normal, "C" for custom — research-log 4.3), which this class
// mirrors with `IsRanked`.
//
// The values are absolute metres/Hz, not multipliers on the base: Normal
// equals the design.md default WaveSettings (0.5 m, 0.5 Hz), so applying a
// condition replaces WaveHeight/WaveFrequency while WaveLength and the origin
// stay untouched. Per-course wave zones (BIG/SMALL/RAMP `AmplitudeScale`) then
// multiply the amplitude locally on top (design/course-layouts.md "Common
// model": "Global WaveConditions scale amplitude/frequency on top of the
// zones"). See design/assumptions-log.md (task 4.3) for the decision record.

namespace WaveRace86
{
    /// <summary>
    /// Player-selectable global wave condition. <see cref="Normal"/> is the
    /// default; it is the only condition whose times count as ranked records.
    /// </summary>
    public enum WaveCondition
    {
        Calm,
        Normal,
        Wild,
    }

    /// <summary>
    /// Wave-condition rules shared by the water scene, the records system and
    /// the headless self-test. Pure data + rules: no Unity state, so every
    /// check runs headlessly (AGENTS.md guardrail).
    /// </summary>
    public static class WaveConditions
    {
        /// <summary>The default condition; only its times are ranked records.</summary>
        public const WaveCondition Default = WaveCondition.Normal;

        // design.md Decision 4 / course-layouts.md "Common model":
        // amplitude (metres) / frequency (Hz) per condition.
        public const float CalmAmplitude = 0.25f;
        public const float CalmFrequency = 0.35f;
        public const float NormalAmplitude = 0.5f;
        public const float NormalFrequency = 0.5f;
        public const float WildAmplitude = 0.9f;
        public const float WildFrequency = 0.75f;

        /// <summary>Wave amplitude in metres for a condition (design.md §4).</summary>
        public static float Amplitude(WaveCondition condition)
        {
            switch (condition)
            {
                case WaveCondition.Calm: return CalmAmplitude;
                case WaveCondition.Wild: return WildAmplitude;
                default: return NormalAmplitude;
            }
        }

        /// <summary>Wave frequency in Hz for a condition (design.md §4).</summary>
        public static float Frequency(WaveCondition condition)
        {
            switch (condition)
            {
                case WaveCondition.Calm: return CalmFrequency;
                case WaveCondition.Wild: return WildFrequency;
                default: return NormalFrequency;
            }
        }

        /// <summary>
        /// True when times set under this condition are recorded as ranked
        /// records. Spec "Wave conditions": only the default (Normal) condition
        /// ranks; WR64 flagged custom-setting runs with "C" instead of "N".
        /// </summary>
        public static bool IsRanked(WaveCondition condition)
        {
            return condition == Default;
        }

        /// <summary>
        /// Applies a condition to a shared <see cref="WaveSettings"/> asset:
        /// replaces WaveHeight/WaveFrequency with the condition's amplitude/
        /// frequency and leaves WaveLength and WaveOriginPosition untouched,
        /// so the CPU sample and the rendered mesh keep sharing one parameter
        /// set (design.md Decision 4 coupling contract). Returns the settings
        /// for chaining.
        /// </summary>
        public static WaveSettings Apply(WaveCondition condition, WaveSettings settings)
        {
            if (settings == null)
            {
                throw new System.ArgumentNullException(nameof(settings));
            }
            settings.WaveHeight = Amplitude(condition);
            settings.WaveFrequency = Frequency(condition);
            return settings;
        }
    }
}