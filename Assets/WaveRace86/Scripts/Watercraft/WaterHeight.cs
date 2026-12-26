// Wave Race 86 — CPU water-surface height sampling (OpenSpec task 3.2).
//
// design.md Decision 4 coupling contract: this class and `WaveRace86LowPolyWater`
// (the rendered mesh) MUST read the same `WaveSettings` asset and use the same
// sine-wave formula, so the jet ski's physics matches the visible surface
// (specs/courses-and-water/spec.md, "Low-poly water surface": the CPU sample
// equals the rendered vertex height within 0.05 m). The formula below mirrors
// `WaveRace86LowPolyWater.GenerateWaves` operation for operation with the
// design.md defaults waveHeight 0.5, waveFrequency 0.5, waveLength 15 (the
// defaults live in `WaveSettings`); any change to the formula or settings
// requires updating both sides and re-running the task 3.2 self-test.

using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// CPU query for the water-surface height at a world position. The Jetski
    /// controller (task 3.3) uses it to bob, pitch and roll the craft on the
    /// same waves the mesh renders; the headless self-test (task 3.2) asserts
    /// its values equal the deformed mesh vertices within 0.05 m.
    /// </summary>
    public static class WaterHeight
    {
        /// <summary>
        /// Wave settings shared with the rendered mesh. If no asset is assigned,
        /// the design.md defaults (0.5 m amplitude, 0.5 Hz, 15 m wavelength,
        /// origin 0,0,0) are used — the same fallback as
        /// <see cref="WaveRace86LowPolyWater.Settings"/>.
        /// </summary>
        public static WaveSettings Settings { get; set; }

        /// <summary>
        /// Returns the water-surface height in metres (world Y) at (x, z) at the
        /// given time, using the shared <see cref="Settings"/> asset. This is the
        /// signature the courses-and-water spec pins ("Wave and physics
        /// agreement" scenario).
        /// </summary>
        public static float Sample(float x, float z, float time)
        {
            return Sample(x, z, time, Settings ?? (Settings = WaveSettings.CreateDefault()));
        }

        /// <summary>
        /// Same as <see cref="Sample(float, float, float)"/> but reads the given
        /// settings asset instead of the shared one — used by the task 3.2
        /// self-test and by the wave-zone multipliers of task 4.1. The formula is
        /// identical to `WaveRace86LowPolyWater.GenerateWaves`: flatten the sample
        /// point to y = 0, measure the distance from the wave origin, wrap it by
        /// the wavelength, then scale by the amplitude and phase-shift by time.
        /// </summary>
        public static float Sample(float x, float z, float time, WaveSettings settings)
        {
            // Flatten to y = 0 so the distance matches the mesh's measure (the
            // mesh deforms the vertex's y only after measuring).
            Vector3 flat = new Vector3(x, 0f, z);
            float distance = Vector3.Distance(flat, settings.WaveOriginPosition);
            distance = (distance % settings.WaveLength) / settings.WaveLength;

            float twoPiFrequency = time * Mathf.PI * 2f * settings.WaveFrequency;
            return settings.WaveHeight *
                   Mathf.Sin(twoPiFrequency + Mathf.PI * 2f * distance);
        }
    }
}