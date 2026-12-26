// Wave Race 86 — rider statistics (OpenSpec task 3.4).
//
// Binding requirement (specs/watercraft-control/spec.md "Rider statistics"):
// "The game SHALL provide 4 selectable riders with Handling, Grip, Collision
// Stability, Maximum Speed and Acceleration ratings from 1 to 5, and these
// ratings MUST affect control behavior." The five axes and the 1–5 range match
// the Wave Race 64 manual's "JET SKI WATERCRAFT PERFORMANCE" tables
// (research-log 3.4); the rider names are original, never Wave Race 64
// characters (menu-visual-design spec "Original derivation").
//
// design.md Decision 2 keeps rider data as ScriptableObjects ("editable and
// diffable"); the four default riders below are created in code and serve as
// the headless-testable source of truth until the art tasks (5.1) and the
// Watercraft Select screen (6.7) author .asset files under
// Assets/WaveRace86/Resources/Riders/. Assumptions (roster values, names,
// RiderId-as-watercraft-id) are logged in design/assumptions-log.md (3.4).

using System.Collections.Generic;
using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// One selectable rider: display name plus the five 1–5 ratings that scale
    /// watercraft control (see <see cref="JetskiController.ApplyRider"/>).
    /// <see cref="RiderId"/> is the stable 1-based identifier and doubles as
    /// the watercraft id used for tuning persistence (1:1 rider↔watercraft
    /// pairing per the Watercraft Select layout).
    /// </summary>
    public class RiderDefinition : ScriptableObject
    {
        /// <summary>Number of selectable riders (spec "Rider statistics").</summary>
        public const int RiderCount = 4;

        /// <summary>Lowest legal rating value.</summary>
        public const int MinRating = 1;

        /// <summary>Highest legal rating value.</summary>
        public const int MaxRating = 5;

        /// <summary>Stable 1-based rider id; doubles as the watercraft id for
        /// tuning persistence. Unique across the roster.</summary>
        public int RiderId;

        /// <summary>Player-facing name shown in the rider preview panel
        /// (original name, English, per the menu-visual-design spec).</summary>
        public string DisplayName = "Rider";

        [Tooltip("How sharply the craft turns (yaw rate scaling).")]
        [Range(MinRating, MaxRating)] public int Handling = 3;

        [Tooltip("How firmly the craft holds a line (lateral drift reduction).")]
        [Range(MinRating, MaxRating)] public int Grip = 3;

        [Tooltip("How little a collision perturbs the craft (collision reactions, " +
                 "tasks 4.4/6.x — carried here, consumed there).")]
        [Range(MinRating, MaxRating)] public int CollisionStability = 3;

        [Tooltip("Speed band scaling: shifts the cruise→max-power band (capped at " +
                 "Constants.MaxSpeed, race-rules spec).")]
        [Range(MinRating, MaxRating)] public int MaxSpeed = 3;

        [Tooltip("How quickly the craft reaches its target speed.")]
        [Range(MinRating, MaxRating)] public int Acceleration = 3;

        /// <summary>Clamps any rating to the legal 1–5 range.</summary>
        public static int ClampRating(int rating)
        {
            return Mathf.Clamp(rating, MinRating, MaxRating);
        }

        private static List<RiderDefinition> s_roster;

        /// <summary>
        /// The four default riders (created once per process via
        /// ScriptableObject.CreateInstance, headless-safe). Order: ids 1–4.
        /// </summary>
        public static IReadOnlyList<RiderDefinition> DefaultRoster
        {
            get
            {
                if (s_roster == null)
                {
                    s_roster = new List<RiderDefinition>
                    {
                        // Kai — all-rounder (pairs with the white/red hull).
                        Create(1, "Kai", 3, 3, 3, 3, 3),
                        // Mira — cornerer: sharp handling, loose and slow (blue/purple).
                        Create(2, "Mira", 5, 4, 2, 2, 3),
                        // Rex — speed brawler: slow to turn, stable and fast (dark/checkered).
                        Create(3, "Rex", 1, 2, 5, 5, 3),
                        // Sunny — grip technician: planted cornering, lazy acceleration (red/yellow).
                        Create(4, "Sunny", 4, 5, 3, 3, 2),
                    };
                }
                return s_roster;
            }
        }

        /// <summary>Returns the default rider with the given 1-based id, or
        /// null when the id is outside the roster.</summary>
        public static RiderDefinition GetDefaultRider(int riderId)
        {
            foreach (RiderDefinition rider in DefaultRoster)
            {
                if (rider.RiderId == riderId)
                {
                    return rider;
                }
            }
            return null;
        }

        private static RiderDefinition Create(int id, string name, int handling, int grip,
            int collisionStability, int maxSpeed, int acceleration)
        {
            RiderDefinition rider = CreateInstance<RiderDefinition>();
            rider.RiderId = id;
            rider.DisplayName = name;
            rider.Handling = handling;
            rider.Grip = grip;
            rider.CollisionStability = collisionStability;
            rider.MaxSpeed = maxSpeed;
            rider.Acceleration = acceleration;
            return rider;
        }
    }
}