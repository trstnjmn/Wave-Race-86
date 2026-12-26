// Wave Race 86 — procedural jetski hull, rider body and course-prop meshes
// (OpenSpec tasks 5.1 and 5.2).
//
// Builds 4 faceted jetski hulls (white/red, blue/purple, dark/checkered,
// red/yellow), 4 rider bodies (distinct helmets/suit colors/poses) and the
// course props of task 5.2 — route buoys, perimeter buoys, Start/Finish gate,
// island, ramp and one obstacle mesh per ObstacleKind — from primitive polygon
// meshes and saves them as .asset meshes under Assets/WaveRace86/Art/Meshes/
// (specs/art-assets/spec.md "Procedural mesh generation", "Reference-image-
// based jetskis and riders", "Buoy and gate markers").
//
// Task 5.2 prop semantics follow design/references/boje links.png (yellow "L"
// buoy, left arrow) and boje_rechts.png (red "R" buoy, right arrow): the route
// buoys carry their pass-side letter as black block letters on the head front,
// a yellow/black striped tail cone in travel direction and a flat arrow fin
// (cream = left, red = right); the perimeter buoy is a small plain pink sphere
// (manual: pink buoys surround the course perimeter); the Start/Finish gate is
// two checkered pillars with a checkered banner and a direction arrow.
//
// Design inputs are the reference images in design/references/:
//   stunts.jpg            — soundtrack sticker sheet (PCCG-00425) with 8 rider
//                           stickers: poses (standing/leaning/crouching/trick)
//                           and rider color blocking;
//   n64_waverace_label.jpg — cartridge label: green-helmet/orange-suit rider.
// The soundtrack-stickers file named in tasks.md 5.1 is absent on disk;
// stunts.jpg fills that role (design/assumptions-log.md 5.1). Only silhouettes
// and color blocking are derived — no logos, decals or copyrighted artwork.
//
// Hull↔rider pairing follows RiderDefinition.DefaultRoster (ids 1–4):
//   1 Kai  — white/red hull,   green helmet + orange suit, upright stance
//   2 Mira — blue/purple hull, teal helmet + purple suit,  forward lean
//   3 Rex  — dark/checkered,   checkered helmet + green suit, crouch
//   4 Sunny— red/yellow hull,  yellow helmet + red suit,    standing
//
// Meshes are flat-shaded (every triangle carries its own vertices, so
// RecalculateNormals yields per-facet normals) and bake the color blocking as
// vertex colors; separate materials/art-bible follow in tasks 5.3/5.4.
//
// Run via:
//   unity run . --timeout 600 -- -nographics -executeMethod MeshGenerator.Build \
//       -logFile /tmp/opencode/wr86-meshes.log
// Idempotent: re-running overwrites the eight assets.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor generator for the low-poly jetski hull and rider body meshes.
/// </summary>
public static class MeshGenerator
{
    private const string MeshFolder = "Assets/WaveRace86/Art/Meshes";

    // --- Palette (readable saturated colors, spec "Low-poly semi-realistic
    // style"; values sampled from the reference stickers/label, original RGBs) ---
    private static readonly Color32 White  = new Color32(238, 238, 240, 255);
    private static readonly Color32 Red    = new Color32(198, 32, 42, 255);
    private static readonly Color32 Blue   = new Color32(38, 78, 198, 255);
    private static readonly Color32 Purple = new Color32(112, 52, 190, 255);
    private static readonly Color32 Dark   = new Color32(34, 37, 44, 255);
    private static readonly Color32 Black  = new Color32(16, 16, 19, 255);
    private static readonly Color32 Yellow = new Color32(248, 198, 32, 255);
    private static readonly Color32 Green  = new Color32(62, 158, 72, 255);
    private static readonly Color32 Teal   = new Color32(42, 168, 160, 255);
    private static readonly Color32 Orange = new Color32(238, 122, 32, 255);
    // Task 5.2 prop palette (sampled from boje links.png / boje_rechts.png).
    private static readonly Color32 Pink   = new Color32(222, 116, 186, 255);
    private static readonly Color32 Cream  = new Color32(240, 234, 208, 255);
    private static readonly Color32 IceBlue = new Color32(168, 216, 238, 255);
    private static readonly Color32 IceWhite = new Color32(224, 242, 250, 255);
    private static readonly Color32 RockGray = new Color32(128, 124, 118, 255);
    private static readonly Color32 RockDark = new Color32(92, 90, 86, 255);
    private static readonly Color32 Sand   = new Color32(226, 196, 132, 255);
    private static readonly Color32 Brown  = new Color32(150, 102, 56, 255);

    /// <summary>Hull asset names, paired with the rider ids in
    /// RiderDefinition.DefaultRoster.</summary>
    public static readonly string[] HullNames =
    {
        "Hull_WhiteRed",
        "Hull_BluePurple",
        "Hull_DarkCheckered",
        "Hull_RedYellow",
    };

    /// <summary>Rider body asset names (roster order, ids 1–4).</summary>
    public static readonly string[] RiderNames =
    {
        "Rider_Kai",
        "Rider_Mira",
        "Rider_Rex",
        "Rider_Sunny",
    };

    /// <summary>Course buoy asset names (task 5.2): red "R" (pass right),
    /// yellow "L" (pass left) and the small pink perimeter buoy.</summary>
    public static readonly string[] BuoyNames =
    {
        "Buoy_RedR",
        "Buoy_YellowL",
        "Buoy_PinkPerimeter",
    };

    /// <summary>Course prop asset names (task 5.2): Start/Finish gate, island,
    /// ramp and one obstacle mesh per <c>ObstacleKind</c>.</summary>
    public static readonly string[] PropNames =
    {
        "Gate_StartFinish",
        "Island_Mound",
        "Ramp_Jump",
        "Obstacle_Rock",
        "Obstacle_Mine",
        "Obstacle_IceBlock",
        "Obstacle_Crate",
    };

    /// <summary>Builds all hull, rider and course-prop meshes and writes them
    /// as .asset files.</summary>
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(MeshFolder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/WaveRace86/Art"))
            {
                AssetDatabase.CreateFolder("Assets/WaveRace86", "Art");
            }
            AssetDatabase.CreateFolder("Assets/WaveRace86/Art", "Meshes");
        }

        List<string> written = new List<string>();

        written.Add(BuildHull(HullNames[0], White, Red,  Dark));   // Kai
        written.Add(BuildHull(HullNames[1], Blue, Purple, Dark));  // Mira
        written.Add(BuildHull(HullNames[2], Dark,  Dark,  Black)); // Rex (checker sides)
        written.Add(BuildHull(HullNames[3], Red,  Yellow, Dark));  // Sunny

        written.Add(BuildRider(RiderNames[0], Green, Orange, Blue,   HelmetKind.Round,   Pose.Upright));
        written.Add(BuildRider(RiderNames[1], Teal,  Purple, Purple, HelmetKind.Angular, Pose.Leaning));
        written.Add(BuildRider(RiderNames[2], White,  Green,  Dark,  HelmetKind.FullFace, Pose.Crouching));
        written.Add(BuildRider(RiderNames[3], Yellow, Red,   Yellow, HelmetKind.OpenFace, Pose.Standing));

        // Task 5.2 course props: buoys, gate, island, ramp, obstacles.
        written.Add(BuildRouteBuoy(BuoyNames[0], Red,    passRight: true));  // "R", pass right
        written.Add(BuildRouteBuoy(BuoyNames[1], Yellow, passRight: false)); // "L", pass left
        written.Add(BuildPerimeterBuoy(BuoyNames[2]));
        written.Add(BuildGate(PropNames[0]));
        written.Add(BuildIsland(PropNames[1]));
        written.Add(BuildRamp(PropNames[2]));
        written.Add(BuildObstacle(PropNames[3]));
        written.Add(BuildObstacle(PropNames[4]));
        written.Add(BuildObstacle(PropNames[5]));
        written.Add(BuildObstacle(PropNames[6]));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Acceptance gate: every expected asset must exist on disk as a Mesh.
        foreach (string name in written)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshFolder + "/" + name + ".asset");
            if (mesh == null)
            {
                throw new System.Exception("MeshGenerator: missing mesh asset " + name);
            }
            Debug.Log($"MeshGenerator: {name}.asset verts={mesh.vertexCount} tris={mesh.triangles.Length / 3}");
        }
        Debug.Log($"MeshGenerator: wrote {written.Count} meshes under {MeshFolder}");
    }

    // ------------------------------------------------------------------ hulls

    private enum CheckerSide { Off, On }

    private static string BuildHull(string name, Color32 body, Color32 deck, Color32 accent)
    {
        // Dark/checkered scheme: checker sides instead of a second tone.
        CheckerSide checker = name == "Hull_DarkCheckered" ? CheckerSide.On : CheckerSide.Off;

        Builder b = new Builder();

        // Lofted faceted hull: 8-point rings from the bow blade to the stern.
        // z runs bow (+) to stern (-); w = half beam; bottom/top = keel/deck y.
        Vector3[][] rings =
        {
            Ring( 1.50f, 0.06f, 0.10f, 0.30f),
            Ring( 1.05f, 0.34f, 0.02f, 0.38f),
            Ring( 0.30f, 0.52f, -0.04f, 0.42f),
            Ring(-0.55f, 0.58f, -0.06f, 0.44f),
            Ring(-1.30f, 0.50f,  0.00f, 0.46f),
        };

        int hullTris = 0;
        // Side segments of the ring (k -> k+1 mod 8): 1 and 5 are the flanks.
        for (int i = 0; i < rings.Length - 1; i++)
        {
            Vector3[] a = rings[i];
            Vector3[] c = rings[i + 1];
            for (int k = 0; k < 8; k++)
            {
                int k2 = (k + 1) % 8;
                Color32 col;
                if (k == 3) col = deck;                       // deck top
                else if (k == 1 || k == 5)                    // flanks
                {
                    col = checker == CheckerSide.On
                        ? (((i + k) % 2) == 0 ? White : Black)
                        : body;
                }
                else col = body;
                b.AddQuad(a[k], a[k2], c[k2], c[k], col);
                hullTris += 2;
            }
        }
        // Cap bow and stern with a fan.
        hullTris += CapFan(b, rings[0], body);
        hullTris += CapFan(b, rings[rings.Length - 1], body);
        b.OrientOutward(new Vector3(0f, 0.25f, 0f), hullTris);

        // Deck furniture: seat, hump, handlebars, nose stripe, windscreen.
        b.AddBox(new Vector3(0f, 0.52f, -0.55f), new Vector3(0.46f, 0.14f, 0.85f),
            Quaternion.identity, accent);                                   // seat
        b.AddBox(new Vector3(0f, 0.50f, -1.05f), new Vector3(0.56f, 0.12f, 0.45f),
            Quaternion.identity, body);                                    // rear hump
        b.AddBox(new Vector3(0f, 0.60f,  0.15f), new Vector3(0.10f, 0.30f, 0.10f),
            Quaternion.identity, Dark);                                   // bar post
        b.AddBox(new Vector3(0f, 0.74f,  0.15f), new Vector3(0.52f, 0.07f, 0.07f),
            Quaternion.identity, Dark);                                   // handlebar
        b.AddBox(new Vector3(0f, 0.34f,  1.00f), new Vector3(0.22f, 0.10f, 0.50f),
            Quaternion.identity, deck);                                   // nose stripe
        b.AddBox(new Vector3(0f, 0.52f,  0.60f), new Vector3(0.30f, 0.05f, 0.26f),
            Quaternion.Euler(-30f, 0f, 0f), Dark);                        // windscreen

        return WriteMesh(name, b.ToMesh(name));
    }

    /// <summary>One 8-point hull cross-section (keel L, chine L, beam L,
    /// deck L, deck R, beam R, chine R, keel R).</summary>
    private static Vector3[] Ring(float z, float w, float bottom, float top)
    {
        return new[]
        {
            new Vector3(-w * 0.35f, bottom,           z),
            new Vector3(-w,         bottom + 0.10f,   z),
            new Vector3(-w,         top - 0.18f,      z),
            new Vector3(-w * 0.72f, top,              z),
            new Vector3( w * 0.72f, top,              z),
            new Vector3( w,         top - 0.18f,      z),
            new Vector3( w,         bottom + 0.10f,   z),
            new Vector3( w * 0.35f, bottom,           z),
        };
    }

    /// <summary>Fan-caps a ring around its centroid; returns triangle count.</summary>
    private static int CapFan(Builder b, Vector3[] ring, Color32 col)
    {
        Vector3 center = Vector3.zero;
        foreach (Vector3 p in ring) center += p;
        center /= ring.Length;
        for (int k = 0; k < ring.Length; k++)
        {
            b.AddTri(center, ring[k], ring[(k + 1) % ring.Length], col);
        }
        return ring.Length;
    }

    // ----------------------------------------------------------------- riders

    private enum HelmetKind { Round, Angular, FullFace, OpenFace }

    private enum Pose { Upright, Leaning, Crouching, Standing }

    private static string BuildRider(string name, Color32 helmet, Color32 suit,
        Color32 pants, HelmetKind kind, Pose pose)
    {
        Builder b = new Builder();

        // Joint layout per pose (metres, +Z forward, Y up; feet at ~0).
        float hipY, shoulderZ, headZ, kneeZ, handZ;
        switch (pose)
        {
            case Pose.Upright:  hipY = 0.62f; shoulderZ = 0.06f; headZ = 0.10f; kneeZ = 0.02f; handZ = 0.30f; break;
            case Pose.Leaning:  hipY = 0.60f; shoulderZ = 0.28f; headZ = 0.38f; kneeZ = 0.16f; handZ = 0.55f; break;
            case Pose.Crouching:hipY = 0.46f; shoulderZ = 0.32f; headZ = 0.44f; kneeZ = 0.26f; handZ = 0.50f; break;
            default:            hipY = 0.66f; shoulderZ = 0.02f; headZ = 0.02f; kneeZ = 0.00f; handZ = 0.06f; break; // Standing
        }

        // Legs: thigh + shin as oriented limbs, feet splayed slightly.
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip   = new Vector3(s * 0.11f, hipY, 0f);
            Vector3 knee  = new Vector3(s * 0.12f, hipY * 0.55f, kneeZ);
            Vector3 foot  = new Vector3(s * 0.13f, 0.05f, kneeZ * 0.2f - 0.04f);
            b.AddLimb(hip, knee, 0.15f, 0.16f, pants);
            b.AddLimb(knee, foot, 0.13f, 0.14f, pants);
            b.AddBox(foot + new Vector3(0f, -0.01f, 0.05f), new Vector3(0.12f, 0.08f, 0.24f),
                Quaternion.identity, Dark); // boot
        }

        // Torso: pelvis + chest box pitched by the pose lean.
        float lean = pose == Pose.Crouching ? 40f : pose == Pose.Leaning ? 25f : 8f;
        Vector3 chest = new Vector3(0f, hipY + 0.24f, shoulderZ * 0.6f);
        b.AddBox(new Vector3(0f, hipY + 0.02f, 0f), new Vector3(0.30f, 0.16f, 0.20f),
            Quaternion.identity, pants);
        b.AddBox(chest, new Vector3(0.34f, 0.40f, 0.22f), Quaternion.Euler(lean, 0f, 0f), suit);

        // Arms: shoulder → elbow → hand. Standing pose spreads the arms.
        float spread = pose == Pose.Standing ? 0.16f : 0.05f;
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 shoulder = new Vector3(s * 0.19f, hipY + 0.38f, shoulderZ * 0.7f);
            Vector3 elbow    = new Vector3(s * (0.24f + spread), hipY + 0.18f, shoulderZ * 0.7f + handZ * 0.4f);
            Vector3 hand     = new Vector3(s * (0.22f + spread * 0.6f), hipY + 0.06f, handZ);
            b.AddLimb(shoulder, elbow, 0.10f, 0.10f, suit);
            b.AddLimb(elbow, hand, 0.09f, 0.09f, suit);
        }

        // Head + distinct helmet shapes (spec "Distinct rider silhouettes").
        Vector3 head = new Vector3(0f, hipY + 0.56f, headZ);
        b.AddLimb(new Vector3(0f, hipY + 0.42f, shoulderZ * 0.8f), head, 0.10f, 0.10f, suit); // neck
        switch (kind)
        {
            case HelmetKind.Round: // Kai: rounded dome (stretched octahedron)
                b.AddOcta(head, new Vector3(0.15f, 0.14f, 0.17f), helmet);
                b.AddBox(head + new Vector3(0f, -0.01f, 0.13f), new Vector3(0.14f, 0.07f, 0.06f),
                    Quaternion.identity, Dark); // visor
                break;
            case HelmetKind.Angular: // Mira: faceted wedge box
                b.AddBox(head, new Vector3(0.20f, 0.19f, 0.25f), Quaternion.Euler(-10f, 0f, 0f), helmet);
                b.AddBox(head + new Vector3(0f, -0.02f, 0.12f), new Vector3(0.15f, 0.08f, 0.06f),
                    Quaternion.Euler(-10f, 0f, 0f), Dark);
                break;
            case HelmetKind.FullFace: // Rex: full-face box with checker band
                b.AddBox(head, new Vector3(0.22f, 0.22f, 0.25f), Quaternion.identity, helmet);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.AddBox(head + new Vector3(s * 0.115f, 0.02f, 0f), new Vector3(0.02f, 0.08f, 0.20f),
                        Quaternion.identity, Black);
                }
                b.AddBox(head + new Vector3(0f, -0.02f, 0.12f), new Vector3(0.16f, 0.09f, 0.05f),
                    Quaternion.identity, Dark);
                break;
            default: // Sunny: open-face cap + face plate
                b.AddBox(head + new Vector3(0f, 0.05f, -0.02f), new Vector3(0.20f, 0.12f, 0.22f),
                    Quaternion.identity, helmet);
                b.AddBox(head + new Vector3(0f, -0.05f, 0.06f), new Vector3(0.16f, 0.12f, 0.14f),
                    Quaternion.identity, Dark);
                break;
        }

        return WriteMesh(name, b.ToMesh(name));
    }

    // ------------------------------------------------------- course props (5.2)

    /// <summary>
    /// Route buoy per boje links.png / boje_rechts.png: faceted head with the
    /// pass-side letter (black block letters on the -Z face, toward the
    /// approaching craft), a yellow/black striped tail cone in travel direction
    /// (+Z) and a flat arrow fin above the tail pointing the pass side
    /// (right = +X for red "R", left = -X for yellow "L").
    /// </summary>
    private static string BuildRouteBuoy(string name, Color32 head, bool passRight)
    {
        Builder b = new Builder();
        const float headY = 0.60f;   // head center above the waterline
        const float headR = 0.55f;   // head radius

        // Head: faceted sphere (stretched octahedron).
        b.AddOcta(new Vector3(0f, headY, 0f), new Vector3(headR, headR, headR), head);

        // Pass-side letter as black block letters on the front (-Z) face.
        AddLetter(b, passRight ? 'R' : 'L', Black);

        // Striped tail cone from the head toward +Z (travel direction).
        float z0 = 0.30f, z1 = 1.50f;
        const int segments = 4;
        const int stripes = 4;
        for (int s = 0; s < stripes; s++)
        {
            float t0 = s / (float)stripes;
            float t1 = (s + 1) / (float)stripes;
            Color32 col = (s % 2 == 0) ? Yellow : Black;
            AddTailFrustum(b, headY,
                Mathf.Lerp(z0, z1, t0), Mathf.Lerp(z0, z1, t1),
                Mathf.Lerp(headR * 0.62f, 0.06f, t0),
                Mathf.Lerp(headR * 0.62f, 0.06f, t1),
                segments, col);
        }

        // Arrow fin above the tail: shaft + triangular head prism, pointing
        // the pass side (cream for left/"L", red for right/"R").
        Color32 arrow = passRight ? Red : Cream;
        float dir = passRight ? 1f : -1f;
        float finY = headY + headR + 0.28f;
        float finZ = 0.90f;
        b.AddBox(new Vector3(dir * 0.45f, finY, finZ),
            new Vector3(0.55f, 0.07f, 0.20f), Quaternion.identity, arrow);
        Vector2 tip  = new Vector2(dir * 1.05f, finZ);
        Vector2 baseA = new Vector2(dir * 0.62f, finZ - 0.24f);
        Vector2 baseB = new Vector2(dir * 0.62f, finZ + 0.24f);
        b.AddTriPrism(tip, baseA, baseB, finY - 0.05f, finY + 0.05f, arrow);

        return WriteMesh(name, b.ToMesh(name));
    }

    /// <summary>Black block letter centered on the buoy head front (-Z) face.</summary>
    private static void AddLetter(Builder b, char letter, Color col)
    {
        const float z = -0.50f;   // protrudes through the head facets
        const float d = 0.12f;    // letter box depth
        if (letter == 'L')
        {
            b.AddBox(new Vector3(-0.10f, 0.66f, z), new Vector3(0.09f, 0.36f, d),
                Quaternion.identity, col);                       // stem
            b.AddBox(new Vector3( 0.02f, 0.50f, z), new Vector3(0.28f, 0.09f, d),
                Quaternion.identity, col);                       // foot
        }
        else // 'R'
        {
            b.AddBox(new Vector3(-0.12f, 0.64f, z), new Vector3(0.09f, 0.40f, d),
                Quaternion.identity, col);                       // stem
            b.AddBox(new Vector3(-0.01f, 0.80f, z), new Vector3(0.26f, 0.09f, d),
                Quaternion.identity, col);                       // top bowl
            b.AddBox(new Vector3(-0.01f, 0.64f, z), new Vector3(0.26f, 0.09f, d),
                Quaternion.identity, col);                       // mid bowl
            b.AddBox(new Vector3( 0.10f, 0.50f, z), new Vector3(0.09f, 0.26f, d),
                Quaternion.Euler(0f, 0f, 30f), col);             // leg
        }
    }

    /// <summary>One frustum segment of the tail cone along +Z at height y.</summary>
    private static void AddTailFrustum(Builder b, float y, float z0, float z1,
        float r0, float r1, int segments, Color col)
    {
        Vector3[] a = TailRing(y, z0, r0, segments);
        Vector3[] c = TailRing(y, z1, r1, segments);
        int tris = 0;
        for (int k = 0; k < segments; k++)
        {
            int k2 = (k + 1) % segments;
            b.AddQuad(a[k], a[k2], c[k2], c[k], col);
            tris += 2;
        }
        Vector3 center = new Vector3(0f, y, (z0 + z1) * 0.5f);
        b.OrientOutward(center, tris);
    }

    private static Vector3[] TailRing(float y, float z, float r, int segments)
    {
        Vector3[] ring = new Vector3[segments];
        for (int k = 0; k < segments; k++)
        {
            float ang = Mathf.PI * 2f * k / segments;
            ring[k] = new Vector3(Mathf.Cos(ang) * r, y + Mathf.Sin(ang) * r, z);
        }
        return ring;
    }

    /// <summary>Small plain pink sphere marking the Course Out perimeter
    /// (manual: pink buoys surround the course perimeter).</summary>
    private static string BuildPerimeterBuoy(string name)
    {
        Builder b = new Builder();
        b.AddOcta(new Vector3(0f, 0.26f, 0f), new Vector3(0.28f, 0.28f, 0.28f), Pink);
        return WriteMesh(name, b.ToMesh(name));
    }

    /// <summary>Checkered Start/Finish gate: two checkered pillars, a checkered
    /// banner and a cream direction arrow on top pointing along local +Z (the
    /// race direction; CourseValidator aligns the gate with the first leg).</summary>
    private static string BuildGate(string name)
    {
        Builder b = new Builder();
        const float pillarX = 3.5f;
        const float block = 0.5f;

        // Pillars: alternating white/black blocks from the waterline up.
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < 10; i++)
            {
                b.AddBox(new Vector3(s * pillarX, block * 0.5f + block * i, 0f),
                    new Vector3(block, block, block), Quaternion.identity,
                    (i % 2 == 0) ? White : Black);
            }
        }

        // Banner: checkered strip spanning the pillars.
        const int bannerSegs = 12;
        const float segW = 0.62f;
        float x0 = -segW * bannerSegs * 0.5f;
        for (int i = 0; i < bannerSegs; i++)
        {
            b.AddBox(new Vector3(x0 + segW * (i + 0.5f), 5.35f, 0f),
                new Vector3(segW, 0.7f, 0.4f), Quaternion.identity,
                (i % 2 == 0) ? White : Black);
        }

        // Direction arrow on top of the banner, pointing +Z (race direction).
        b.AddBox(new Vector3(0f, 5.74f, -0.35f), new Vector3(0.22f, 0.08f, 0.8f),
            Quaternion.identity, Cream);
        b.AddTriPrism(new Vector2(0f, 0.55f), new Vector2(-0.32f, 0.05f),
            new Vector2(0.32f, 0.05f), 5.70f, 5.78f, Cream);

        return WriteMesh(name, b.ToMesh(name));
    }

    /// <summary>Low-poly island: faceted rock mound with a sand top, built from
    /// three jittered rings and an apex (deterministic jitter, no randomness).</summary>
    private static string BuildIsland(string name)
    {
        Builder b = new Builder();
        float[] mul = { 1.0f, 0.85f, 1.1f, 0.9f, 1.05f, 0.8f, 0.95f, 1.15f };
        Vector3[] baseRing = IslandRing(5.5f, mul, -0.3f);
        Vector3[] midRing  = IslandRing(3.4f, mul, 1.0f);
        Vector3[] topRing  = IslandRing(1.4f, mul, 1.9f);
        Vector3 apex = new Vector3(0.2f, 2.5f, -0.1f);

        AddBand(b, baseRing, midRing, RockDark);
        AddBand(b, midRing, topRing, RockGray);
        // Sand cap: fan from the top ring to the apex.
        int tris = 0;
        for (int k = 0; k < topRing.Length; k++)
        {
            b.AddTri(topRing[k], topRing[(k + 1) % topRing.Length], apex, Sand);
            tris++;
        }
        b.OrientOutward(new Vector3(0f, 2.2f, 0f), tris);
        return WriteMesh(name, b.ToMesh(name));
    }

    private static Vector3[] IslandRing(float radius, float[] mul, float y)
    {
        Vector3[] ring = new Vector3[mul.Length];
        for (int k = 0; k < mul.Length; k++)
        {
            float ang = Mathf.PI * 2f * k / mul.Length;
            ring[k] = new Vector3(Mathf.Cos(ang) * radius * mul[k], y,
                                  Mathf.Sin(ang) * radius * mul[k]);
        }
        return ring;
    }

    /// <summary>Side quads between two equal-length rings, oriented outward.</summary>
    private static void AddBand(Builder b, Vector3[] lower, Vector3[] upper, Color col)
    {
        Vector3 center = Vector3.zero;
        int n = lower.Length;
        for (int k = 0; k < n; k++)
        {
            int k2 = (k + 1) % n;
            b.AddQuad(lower[k], lower[k2], upper[k2], upper[k], col);
            center += lower[k] + lower[k2] + upper[k2] + upper[k];
        }
        center /= n * 4f;
        b.OrientOutward(center, n * 2);
    }

    /// <summary>Kick ramp: wedge with the low edge at -Z and the launch lip at
    /// +Z, yellow slope, dark sides and a black lip stripe.</summary>
    private static string BuildRamp(string name)
    {
        Builder b = new Builder();
        // Footprint x -1.5..1.5, z -2..2; slope rises from 0.15 m to 1.3 m.
        Vector3 A = new Vector3(-1.5f, 0f, -2f), B = new Vector3(1.5f, 0f, -2f);
        Vector3 C = new Vector3( 1.5f, 0f,  2f), D = new Vector3(-1.5f, 0f,  2f);
        Vector3 E = new Vector3(-1.5f, 0.15f, -2f), F = new Vector3(1.5f, 0.15f, -2f);
        Vector3 G = new Vector3( 1.5f, 1.3f,  2f), H = new Vector3(-1.5f, 1.3f,  2f);

        b.AddQuad(E, F, G, H, Yellow);   // slope (launch surface)
        b.AddQuad(A, B, F, E, Dark);     // low back edge
        b.AddQuad(D, C, G, H, Dark);     // high front face
        b.AddQuad(A, E, H, D, Dark);     // left side
        b.AddQuad(B, C, G, F, Dark);     // right side
        b.AddQuad(A, D, C, B, Dark);     // bottom
        b.OrientOutward(new Vector3(0f, 0.6f, 0f), 12);

        // Black lip stripe along the launch edge + support block underneath.
        b.AddBox(new Vector3(0f, 1.32f, 1.9f), new Vector3(3.0f, 0.08f, 0.3f),
            Quaternion.identity, Black);
        b.AddBox(new Vector3(0f, 0.5f, 1.6f), new Vector3(2.2f, 1.0f, 0.5f),
            Quaternion.identity, RockDark);
        return WriteMesh(name, b.ToMesh(name));
    }

    /// <summary>One obstacle mesh per ObstacleKind (Rock, Mine, IceBlock,
    /// Crate); names in PropNames order.</summary>
    private static string BuildObstacle(string name)
    {
        Builder b = new Builder();
        switch (name)
        {
            case "Obstacle_Rock":
                b.AddOcta(new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 1.1f), RockGray);
                b.AddOcta(new Vector3(0.5f, 0.22f, 0.35f), new Vector3(0.42f, 0.36f, 0.46f), RockDark);
                break;
            case "Obstacle_Mine":
                b.AddOcta(new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, 0.45f, 0.45f), Dark);
                foreach (Vector3 dir in new[]
                {
                    Vector3.right, Vector3.left, Vector3.up, Vector3.down,
                    Vector3.forward, Vector3.back,
                })
                {
                    Vector3 start = new Vector3(0f, 0.5f, 0f) + dir * 0.35f;
                    Vector3 end   = new Vector3(0f, 0.5f, 0f) + dir * 0.72f;
                    b.AddLimb(start, end, 0.10f, 0.10f, Black);
                    b.AddBox(end, new Vector3(0.14f, 0.14f, 0.14f),
                        Quaternion.identity, Red);   // red primer tip
                }
                break;
            case "Obstacle_IceBlock":
                b.AddBox(new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1.0f, 1.6f),
                    Quaternion.identity, IceBlue);
                b.AddBox(new Vector3(0f, 1.05f, 0f), new Vector3(1.2f, 0.25f, 1.2f),
                    Quaternion.identity, IceWhite);
                break;
            default: // Obstacle_Crate
                b.AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(1.4f, 1.2f, 1.4f),
                    Quaternion.identity, Brown);
                b.AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(1.44f, 0.18f, 1.44f),
                    Quaternion.identity, Dark);      // horizontal strap
                b.AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(0.18f, 1.24f, 1.44f),
                    Quaternion.identity, Dark);      // vertical strap
                break;
        }
        return WriteMesh(name, b.ToMesh(name));
    }

    // ------------------------------------------------------------------ output

    private static string WriteMesh(string name, Mesh mesh)
    {
        string path = MeshFolder + "/" + name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            AssetDatabase.DeleteAsset(path);
        }
        AssetDatabase.CreateAsset(mesh, path);
        return name;
    }

    // ---------------------------------------------------------------- builder

    /// <summary>Accumulates unshared-vertex triangles (flat facets) with
    /// per-vertex colors.</summary>
    private sealed class Builder
    {
        private readonly List<Vector3> m_verts = new List<Vector3>();
        private readonly List<Color> m_colors = new List<Color>();
        private readonly List<int> m_tris = new List<int>();

        public void AddTri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            int i = m_verts.Count;
            m_verts.Add(a);
            m_verts.Add(b);
            m_verts.Add(c);
            m_colors.Add(col);
            m_colors.Add(col);
            m_colors.Add(col);
            m_tris.Add(i);
            m_tris.Add(i + 1);
            m_tris.Add(i + 2);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            AddTri(a, b, c, col);
            AddTri(a, c, d, col);
        }

        /// <summary>Oriented box from center/size/rotation; each face oriented
        /// outward against the box center (convex, so exact).</summary>
        public void AddBox(Vector3 center, Vector3 size, Quaternion rot, Color col)
        {
            Vector3 h = size * 0.5f;
            Vector3[] p = new Vector3[8];
            int n = 0;
            foreach (Vector3 s in SignCorners)
            {
                p[n++] = center + rot * Vector3.Scale(s, h);
            }
            // Corner order: 0(-,-,-) 1(+,-,-) 2(-,+,-) 3(+,+,-)
            //               4(-,-,+) 5(+,-,+) 6(-,+,+) 7(+,+,+)
            AddQuad(p[4], p[5], p[7], p[6], col); // +Z
            AddQuad(p[1], p[0], p[2], p[3], col); // -Z
            AddQuad(p[5], p[1], p[3], p[7], col); // +X
            AddQuad(p[0], p[4], p[6], p[2], col); // -X
            AddQuad(p[6], p[7], p[3], p[2], col); // +Y
            AddQuad(p[0], p[1], p[5], p[4], col); // -Y
            OrientOutward(center, 12);
        }

        /// <summary>Box stretched from start to end (limbs).</summary>
        public void AddLimb(Vector3 start, Vector3 end, float width, float depth, Color col)
        {
            Vector3 dir = end - start;
            float len = dir.magnitude;
            if (len < 1e-4f) return;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir / len);
            AddBox((start + end) * 0.5f, new Vector3(width, len, depth), rot, col);
        }

        /// <summary>Low-poly dome (stretched octahedron), 8 facets.</summary>
        public void AddOcta(Vector3 center, Vector3 scale, Color col)
        {
            Vector3 px = center + new Vector3( scale.x, 0f, 0f);
            Vector3 nx = center + new Vector3(-scale.x, 0f, 0f);
            Vector3 py = center + new Vector3(0f,  scale.y, 0f);
            Vector3 ny = center + new Vector3(0f, -scale.y, 0f);
            Vector3 pz = center + new Vector3(0f, 0f,  scale.z);
            Vector3 nz = center + new Vector3(0f, 0f, -scale.z);
            AddTri(px, py, pz, col); AddTri(pz, py, nx, col);
            AddTri(nx, py, nz, col); AddTri(nz, py, px, col);
            AddTri(py, px, pz, col); AddTri(pz, px, ny, col);
            AddTri(px, ny, nz, col); AddTri(nz, ny, pz, col);
            OrientOutward(center, 8);
        }

        /// <summary>Triangular prism between heights y0..y1 over an XZ-plane
        /// triangle; used for the buoy arrow fins and the gate arrow.</summary>
        public void AddTriPrism(Vector2 a, Vector2 b, Vector2 c, float y0, float y1, Color col)
        {
            Vector3 A0 = new Vector3(a.x, y0, a.y);
            Vector3 B0 = new Vector3(b.x, y0, b.y);
            Vector3 C0 = new Vector3(c.x, y0, c.y);
            Vector3 A1 = new Vector3(a.x, y1, a.y);
            Vector3 B1 = new Vector3(b.x, y1, b.y);
            Vector3 C1 = new Vector3(c.x, y1, c.y);
            AddTri(A1, B1, C1, col);   // top
            AddTri(A0, C0, B0, col);   // bottom
            AddQuad(A0, B0, B1, A1, col);
            AddQuad(B0, C0, C1, B1, col);
            AddQuad(C0, A0, A1, C1, col);
            Vector3 center = (A0 + B0 + C0 + A1 + B1 + C1) / 6f;
            OrientOutward(center, 8);
        }

        /// <summary>Flips the last `triCount` triangles (in insertion order)
        /// so their normals point away from `center`.</summary>
        public void OrientOutward(Vector3 center, int triCount)
        {
            int start = m_tris.Count - triCount * 3;
            for (int t = start; t < m_tris.Count; t += 3)
            {
                Vector3 a = m_verts[m_tris[t]];
                Vector3 bb = m_verts[m_tris[t + 1]];
                Vector3 c = m_verts[m_tris[t + 2]];
                Vector3 n = Vector3.Cross(bb - a, c - a);
                Vector3 mid = (a + bb + c) / 3f - center;
                if (Vector3.Dot(n, mid) < 0f)
                {
                    (m_tris[t + 1], m_tris[t + 2]) = (m_tris[t + 2], m_tris[t + 1]);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.vertices = m_verts.ToArray();
            mesh.colors = m_colors.ToArray();
            mesh.triangles = m_tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static readonly Vector3[] SignCorners =
        {
            new Vector3(-1f, -1f, -1f), new Vector3(1f, -1f, -1f),
            new Vector3(-1f, 1f, -1f),  new Vector3(1f, 1f, -1f),
            new Vector3(-1f, -1f, 1f),  new Vector3(1f, -1f, 1f),
            new Vector3(-1f, 1f, 1f),   new Vector3(1f, 1f, 1f),
        };
    }
}