// Wave Race 86 — shared wave parameters (OpenSpec task 3.1).
//
// design.md Decision 4 coupling contract: `WaveRace86LowPolyWater` (the rendered
// mesh) and `WaterHeight.Sample` (CPU physics, task 3.2) MUST read the same
// WaveSettings asset so physics matches the visible surface. Defaults are the
// design.md Normal values. The Calm/Normal/Wild amplitude/frequency values are
// implemented in `Scripts/Courses/WaveConditions.cs` (task 4.3) and per-course
// wave zones live in `CourseDefinition.WaveZones` (task 4.1); this asset carries
// the single shared parameter set both sides read.

using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// ScriptableObject holding the wave parameters shared by the GPU water mesh
    /// and the CPU height sampling: edit the asset once, both sides follow.
    /// </summary>
    [CreateAssetMenu(menuName = "Wave Race 86/Wave Settings", fileName = "WaveSettings", order = 1)]
    public class WaveSettings : ScriptableObject
    {
        [Tooltip("Point the waves radiate from. Both the mesh deformation and " +
                 "WaterHeight.Sample measure the distance from this position.")]
        public Vector3 WaveOriginPosition = Vector3.zero;

        [Tooltip("Wave amplitude in metres. Normal default 0.5; Calm (0.25) and " +
                 "Wild (0.9) scale this value (task 4.3).")]
        [Min(0f)]
        public float WaveHeight = 0.5f;

        [Tooltip("Wave frequency in Hz. Normal default 0.5; Calm (0.35) and " +
                 "Wild (0.75) scale this value (task 4.3).")]
        [Min(0f)]
        public float WaveFrequency = 0.5f;

        [Tooltip("Wavelength in metres. design.md Decision 4: 15 m — the imported " +
                 "asset's 0.75 m wavelength aliases on any playable facet size.")]
        [Min(0.01f)]
        public float WaveLength = 15f;

        /// <summary>
        /// Creates a detached instance holding the design.md defaults
        /// (0.5 m amplitude, 0.5 Hz, 15 m wavelength, origin 0,0,0). Used when no
        /// asset is assigned, e.g. in headless tests or prototype scenes.
        /// </summary>
        public static WaveSettings CreateDefault()
        {
            return CreateInstance<WaveSettings>();
        }
    }
}