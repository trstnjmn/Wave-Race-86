// Wave Race 86 — low-poly water surface (OpenSpec task 3.1).
//
// Rewritten from `design/asset-library/LowPoly Water/Scripts/LowPolyWater.cs`
// (read-only reference, never compiled here) into namespace `WaveRace86`, per
// design.md Decision 4: the imported `Ocean50x50W750H750` mesh is look/shape
// reference only. At runtime this component regenerates the water surface as
// 200×200 quads on the same 750 m × 750 m extent (≈3.75 m facets, ≈40k
// vertices) and deforms it every frame with the original sine-wave formula.
// All parameters come from the shared `WaveSettings` asset that
// `WaterHeight.Sample` (task 3.2) also reads, so physics matches the visible
// surface (specs/courses-and-water/spec.md, "Low-poly water surface").

using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// Builds an indexed 201×201-vertex quad grid over 750 m × 750 m once in
    /// <see cref="Awake"/> and deforms it each frame with
    /// <c>y = waveHeight * sin(time * 2π * waveFrequency + 2π * ((dist % waveLength) / waveLength))</c>,
    /// where <c>dist</c> is the distance from the vertex (y = 0) to
    /// <see cref="WaveSettings.WaveOriginPosition"/> — identical to the original
    /// <c>LowPolyWater.GenerateWaves()</c> and to the CPU sampling formula of
    /// task 3.2. Changing the formula or settings requires updating both sides
    /// and re-running the task 3.2 self-test (≤0.05 m agreement gate).
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class WaveRace86LowPolyWater : MonoBehaviour
    {
        /// <summary>Quads per side of the water grid (200×200 quads).</summary>
        public const int GridQuads = 200;

        /// <summary>
        /// Side length of the water plane in metres; matches the imported
        /// Ocean50x50W750H750 reference mesh (750 m × 750 m, centred, ±375 m).
        /// </summary>
        public const float WaterExtent = 750f;

        /// <summary>Facet size: 750 m / 200 quads = 3.75 m (design.md Decision 4).</summary>
        public const float FacetSize = WaterExtent / GridQuads;

        /// <summary>Vertices per side including the shared corner ring: 201.</summary>
        public const int VerticesPerSide = GridQuads + 1;

        /// <summary>Total vertices: 201 × 201 = 40,401 ≈ 40k (task 3.1 budget).</summary>
        public const int VertexCount = VerticesPerSide * VerticesPerSide;

        [Tooltip("Wave parameters shared with WaterHeight.Sample (task 3.2). " +
                 "If none is assigned, the design.md defaults (0.5 m / 0.5 Hz / 15 m, " +
                 "origin 0,0,0) are used.")]
        public WaveSettings Settings;

        MeshFilter meshFilter;
        Mesh mesh;
        Vector3[] vertices;
        WaveSettings fallbackSettings;

        private void Awake()
        {
            meshFilter = GetComponent<MeshFilter>();
            BuildGridMesh();
        }

        private void Update()
        {
            GenerateWaves(Time.time);
        }

        /// <summary>
        /// Builds the indexed quad grid centred on the origin: x/z run from
        /// −375 m to +375 m in 3.75 m steps, y = 0, two upward-wound triangles
        /// per quad. The mesh is dynamic because every vertex moves each frame.
        /// Public entry point for the headless self-test (task 3.2): batch mode
        /// never runs <see cref="Awake"/>, so the test builds the grid explicitly
        /// before deforming it. Runtime behaviour is unchanged.
        /// </summary>
        public void BuildGridMesh()
        {
            // Awake assigns this in play mode; batch mode (task 3.2 self-test)
            // calls BuildGridMesh directly, so resolve it lazily here.
            if (meshFilter == null)
            {
                meshFilter = GetComponent<MeshFilter>();
            }

            mesh = new Mesh { name = "WaveRace86Water" };
            vertices = new Vector3[VertexCount];

            int vertexIndex = 0;
            float min = -WaterExtent * 0.5f;
            for (int z = 0; z < VerticesPerSide; z++)
            {
                for (int x = 0; x < VerticesPerSide; x++)
                {
                    vertices[vertexIndex++] = new Vector3(
                        min + x * FacetSize,
                        0f,
                        min + z * FacetSize);
                }
            }

            int[] triangles = new int[GridQuads * GridQuads * 6];
            int triangleIndex = 0;
            for (int z = 0; z < GridQuads; z++)
            {
                for (int x = 0; x < GridQuads; x++)
                {
                    int v00 = z * VerticesPerSide + x;
                    int v10 = v00 + 1;
                    int v01 = v00 + VerticesPerSide;
                    int v11 = v01 + 1;

                    // Upward-facing winding (+Y).
                    triangles[triangleIndex++] = v00;
                    triangles[triangleIndex++] = v01;
                    triangles[triangleIndex++] = v10;
                    triangles[triangleIndex++] = v10;
                    triangles[triangleIndex++] = v01;
                    triangles[triangleIndex++] = v11;
                }
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.MarkDynamic();

            meshFilter.mesh = mesh;
        }

        /// <summary>
        /// Public entry point for the headless self-test (task 3.2): returns the
        /// mesh this component deforms and assigns to the <see cref="MeshFilter"/>
        /// every frame; the test reads its vertices to compare against
        /// <c>WaterHeight.Sample</c>. It reads this mesh directly instead of
        /// <c>meshFilter.mesh</c> because in batch mode the MeshFilter's mesh
        /// getter returns a frozen snapshot of the assigned mesh taken at first
        /// access (see design/assumptions-log.md, task 3.2); in play mode both
        /// refer to the same mesh.
        /// </summary>
        public Mesh GetWaterMesh()
        {
            return mesh;
        }

        /// <summary>
        /// Deforms the grid with the sine-wave formula from the original
        /// LowPolyWater asset: distance is measured from the wave origin to the
        /// vertex flattened to y = 0, wrapped by the wavelength, then scaled by
        /// the amplitude and phase-shifted by time. Normals are recalculated
        /// every frame, exactly as the reference script does.
        /// Public entry point for the headless self-test (task 3.2): it deforms
        /// the grid at an explicit time; <see cref="Update"/> passes
        /// <see cref="Time.time"/> every frame.
        /// </summary>
        public void GenerateWaves(float time)
        {
            WaveSettings settings = Settings != null
                ? Settings
                : fallbackSettings ?? (fallbackSettings = WaveSettings.CreateDefault());

            float twoPiFrequency = time * Mathf.PI * 2f * settings.WaveFrequency;
            Vector3 origin = settings.WaveOriginPosition;

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 v = vertices[i];

                // Initially set the wave height to 0 (also flattens the vertex
                // for the distance measure, matching the reference script).
                v.y = 0f;

                // Distance from the wave origin, wrapped into [0, 1) of a wavelength.
                float distance = Vector3.Distance(v, origin);
                distance = (distance % settings.WaveLength) / settings.WaveLength;

                // Oscillate via sine so waves radiate from the origin.
                v.y = settings.WaveHeight *
                      Mathf.Sin(twoPiFrequency + Mathf.PI * 2f * distance);

                vertices[i] = v;
            }

            mesh.vertices = vertices;
            mesh.RecalculateNormals();
        }
    }
}