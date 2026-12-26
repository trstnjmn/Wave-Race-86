// Wave Race 86 — one AI opponent (OpenSpec task 4.4).
//
// specs/ai-opponents/spec.md requirements implemented here:
//   - "Four racers per race": AiRacer.OpponentCount == 3 AI bots beside the
//     player (Wave Race 64 manual: "three computer controlled opponents").
//   - "Waypoint and buoy following": movement aims through
//     WaypointFollower.TargetPoint (center-line waypoints + correct-side buoy
//     pass points); buoy/lap events feed the bot's own RaceState.
//   - "Difficulty scaling": base target speeds Normal 20 / Hard 23 / Expert
//     26 m/s and per-difficulty steering-mistake rates (Expert fewest) —
//     design/assumptions-log.md 4.4 (values not fixed by any spec).
//   - "Collision stability": ApplyCollisionImpact scales the heading/speed
//     disturbance by the bot's CollisionStabilityRating (1–5, higher = steadier);
//     a hit never changes Power.
//   - "Fair rubberbanding": ComputeTargetSpeed adds at most +2 m/s once the
//     player is >100 m ahead (linear ramp, full bonus at 200 m) and the result
//     is hard-clamped to Constants.MaxSpeed (26). Position only ever advances by
//     Speed·dt along the heading, so teleporting is impossible by construction.
//
// Kinematics mirror JetskiController (task 3.3) on the map plane: same 90°/s
// yaw cap and 10 m/s² acceleration; y is untouched until scene tasks couple the
// water surface. Headless-testable: WaveRace86SelfTest.CheckAiRacers drives
// Tick(dt) in batch mode.

using System.Collections.Generic;
using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// One computer-controlled racer: kinematic map-plane movement toward
    /// <see cref="WaypointFollower"/>'s aim point, difficulty-driven target
    /// speed with fair rubberbanding, stability-scaled collision reactions and
    /// a seeded steering-mistake (wander) model. Progress (buoy passes, laps)
    /// is registered into the bot's <see cref="RaceState"/>.
    /// </summary>
    public class AiRacer : MonoBehaviour
    {
        /// <summary>Number of AI opponents per race (specs/ai-opponents
        /// "Four racers per race" = player + 3 bots; Wave Race 64 manual).</summary>
        public const int OpponentCount = 3;

        /// <summary>Base target speed (m/s) per difficulty — the manual:
        /// "As the difficulty level increases, your opponent's speed will
        /// increase". Values are assumptions (design/assumptions-log.md 4.4).</summary>
        public const float NormalTargetSpeed = 20f;
        public const float HardTargetSpeed = 23f;
        public const float ExpertTargetSpeed = Constants.MaxSpeed; // 26 m/s

        /// <summary>Rubberband bounds (specs/ai-opponents "Fair rubberbanding").</summary>
        public const float RubberbandGapStartMeters = 100f; // no bonus at/below this gap
        public const float RubberbandGapFullMeters = 200f;  // full bonus from this gap on
        public const float RubberbandMaxBonus = 2f;         // m/s, never more

        /// <summary>Steering-mistake (wander) rates per second, strictly ordered
        /// Normal &gt; Hard &gt; Expert ("the fewest steering mistakes", FAQ/wiki).</summary>
        public const float MistakeRateNormalPerSec = 0.4f;
        public const float MistakeRateHardPerSec = 0.12f;
        public const float MistakeRateExpertPerSec = 0.02f;

        /// <summary>Wander shape: lateral aim-point offset (m) and duration (s).
        /// The offset stays below <see cref="WaypointFollower.BuoyPassClearance"/>
        /// (4 m), so a mistake can never flip a buoy-pass side.</summary>
        public const float WanderMagnitudeMeters = 2.5f;
        public const float WanderDurationSec = 0.6f;

        /// <summary>Movement model — same numbers as JetskiController so bots
        /// feel like the player craft (task 3.3).</summary>
        public const float AccelerationMetersPerSqSec = 10f;
        public const float MaxYawRateDegPerSec = 90f;

        [SerializeField] private RaceDifficulty m_difficulty = RaceDifficulty.Normal;
        [SerializeField] private int m_racerId = 1;
        [SerializeField] private int m_seed = 20261226;
        [SerializeField, Range(1, 5)] private int m_collisionStabilityRating = 3;

        private CourseDefinition m_course;
        private WaypointFollower m_follower;
        private RaceState m_state;
        private System.Random m_random;
        private float m_speed;
        private float m_yawDegrees;
        private Vector3 m_position;
        private float m_playerGapMeters = float.MaxValue; // no bonus until known
        private float m_wanderTimer;
        private float m_wanderOffset;

        /// <summary>Racer id used by RaceManager rosters (set via <see cref="Configure"/>).</summary>
        public int RacerId => m_racerId;

        /// <summary>Difficulty this bot drives at.</summary>
        public RaceDifficulty Difficulty => m_difficulty;

        /// <summary>Collision stability rating 1–5 (higher = steadier under hits);
        /// settable for tests and the scene builder.</summary>
        public int CollisionStabilityRating
        {
            get => m_collisionStabilityRating;
            set => m_collisionStabilityRating = Mathf.Clamp(value, 1, 5);
        }

        /// <summary>Current speed (m/s) along the heading.</summary>
        public float Speed => m_speed;

        /// <summary>Heading in degrees (0 = +Z/north, 90 = +X/east), map plane.</summary>
        public float YawDegrees => m_yawDegrees;

        /// <summary>Map-plane position (x, y, z); y is the untouched start height.</summary>
        public Vector3 Position => m_position;

        /// <summary>Current target speed (m/s): difficulty base + rubberband bonus,
        /// clamped to <see cref="Constants.MaxSpeed"/>. Includes any active bonus.</summary>
        public float TargetSpeed { get; private set; }

        /// <summary>This bot's race state (buoy passes, power, laps, outcome).</summary>
        public RaceState State => m_state;

        /// <summary>The pure course follower (aim point, waypoint/buoy progress).</summary>
        public WaypointFollower Follower => m_follower;

        /// <summary>True while a steering-mistake wander is active (tests count
        /// wander starts to compare the per-difficulty mistake rates).</summary>
        public bool WanderActive => m_wanderTimer > 0f;

        /// <summary>
        /// Base target speed for a difficulty, before rubberbanding (always
        /// ≤ <see cref="Constants.MaxSpeed"/>).
        /// </summary>
        public static float BaseTargetSpeed(RaceDifficulty difficulty)
        {
            switch (difficulty)
            {
                case RaceDifficulty.Hard: return HardTargetSpeed;
                case RaceDifficulty.Expert: return ExpertTargetSpeed;
                default: return NormalTargetSpeed;
            }
        }

        /// <summary>
        /// Rubberband bonus (m/s) for the player's lead: 0 while the gap is at or
        /// below <see cref="RubberbandGapStartMeters"/>, linear ramp to
        /// <see cref="RubberbandMaxBonus"/> at <see cref="RubberbandGapFullMeters"/>
        /// and constant beyond. Never negative, never above the cap.
        /// </summary>
        public static float RubberbandBonus(float playerGapMeters)
        {
            if (playerGapMeters <= RubberbandGapStartMeters)
            {
                return 0f;
            }
            float t = (playerGapMeters - RubberbandGapStartMeters) /
                      (RubberbandGapFullMeters - RubberbandGapStartMeters);
            return Mathf.Clamp(t, 0f, 1f) * RubberbandMaxBonus;
        }

        /// <summary>
        /// Effective target speed (m/s) for a difficulty with the given player
        /// lead: base + rubberband bonus, hard-clamped to
        /// <see cref="Constants.MaxSpeed"/> (26 m/s) — the spec's "never above
        /// 26 m/s" bound, so Expert + full bonus still stays at 26.
        /// </summary>
        public static float ComputeTargetSpeed(RaceDifficulty difficulty, float playerGapMeters)
        {
            float target = BaseTargetSpeed(difficulty) + RubberbandBonus(playerGapMeters);
            return Mathf.Min(target, Constants.MaxSpeed);
        }

        /// <summary>
        /// Configure the bot: course to follow, difficulty, roster id, RNG seed
        /// and an optional external <see cref="RaceState"/> (one is created when
        /// null). Places the craft at the course start gate, or at
        /// <paramref name="startPosition"/> when given (grid slots). Call before
        /// Tick.
        /// </summary>
        public void Configure(CourseDefinition course, RaceDifficulty difficulty,
            int racerId, int seed, RaceState state = null, Vector2? startPosition = null)
        {
            m_course = course;
            m_difficulty = difficulty;
            m_racerId = racerId;
            m_seed = seed;
            m_random = new System.Random(seed);
            m_state = state != null ? state : new RaceState();
            m_state.RacerId = racerId;
            m_follower = new WaypointFollower(course);
            m_follower.BuoyPassed += OnBuoyPassed;
            m_follower.LapCompleted += OnLapCompleted;

            m_speed = 0f;
            m_wanderTimer = 0f;
            m_wanderOffset = 0f;
            m_playerGapMeters = float.MaxValue;
            TargetSpeed = BaseTargetSpeed(difficulty);

            Vector2 gate = course != null ? course.StartGatePosition : Vector2.zero;
            Vector2 gateDir = course != null ? course.StartGateDirection : Vector2.up;
            Vector2 start = startPosition ?? gate;
            m_position = new Vector3(start.x, 0f, start.y);
            m_yawDegrees = MapPlaneYawDegrees(gateDir);
            transform.position = m_position;
            transform.rotation = Quaternion.Euler(0f, m_yawDegrees, 0f);
        }

        /// <summary>
        /// Feed the player's course distance ahead of this bot (meters) for the
        /// rubberband term; values ≤ 0 or huge are treated as "no data" (no
        /// bonus). The driver (RaceManager, task 6.x) calls this each tick.
        /// </summary>
        public void UpdatePlayerGap(float playerGapMeters)
        {
            m_playerGapMeters = playerGapMeters;
        }

        /// <summary>
        /// Advance the bot one step: follower progress → aim point (+ wander
        /// offset) → yaw toward it (≤ 90°/s) → accelerate toward the difficulty/
        /// rubberband target speed (≤ 10 m/s²) → move by Speed·dt. Returns the
        /// distance moved (tests assert it never exceeds Speed·dt: no teleporting).
        /// </summary>
        public float Tick(float dt)
        {
            if (dt <= 0f || m_follower == null)
            {
                return 0f;
            }

            // 1) Course progress + aim point.
            Vector2 position2D = new Vector2(m_position.x, m_position.z);
            m_follower.Update(position2D);
            Vector2 target = m_follower.TargetPoint;

            // 2) Steering mistakes: a seeded wander shifts the aim point laterally
            //    (≤ 2.5 m < 4 m pass clearance, so pass sides never flip).
            target += SteeredWanderOffset(target, dt);

            // 3) Yaw toward the aim point, capped at 90°/s.
            Vector2 toTarget = target - position2D;
            if (toTarget.sqrMagnitude > 1e-6f)
            {
                float desiredYaw = MapPlaneYawDegrees(toTarget.normalized);
                float delta = Mathf.DeltaAngle(m_yawDegrees, desiredYaw);
                float maxDelta = MaxYawRateDegPerSec * dt;
                m_yawDegrees += Mathf.Clamp(delta, -maxDelta, maxDelta);
                if (m_yawDegrees > 180f || m_yawDegrees < -180f)
                {
                    m_yawDegrees = Mathf.Repeat(m_yawDegrees + 180f, 360f) - 180f;
                }
            }

            // 4) Speed toward the target (difficulty base + rubberband, ≤ 26).
            TargetSpeed = ComputeTargetSpeed(m_difficulty, m_playerGapMeters);
            float speedDelta = TargetSpeed - m_speed;
            m_speed += Mathf.Clamp(speedDelta,
                -AccelerationMetersPerSqSec * dt, AccelerationMetersPerSqSec * dt);
            m_speed = Mathf.Clamp(m_speed, 0f, Constants.MaxSpeed);

            // 5) Move: position advances only along the heading by Speed·dt.
            Vector2 forward = MapPlaneForward(m_yawDegrees);
            Vector2 step = forward * (m_speed * dt);
            m_position += new Vector3(step.x, 0f, step.y);
            transform.position = m_position;
            transform.rotation = Quaternion.Euler(0f, m_yawDegrees, 0f);
            return step.magnitude;
        }

        /// <summary>
        /// Collision reaction (task 4.4 "collision stability"): a hit disturbs the
        /// heading and bleeds speed, scaled DOWN by the collision stability
        /// rating (1 = fully disturbed, 5 = barely felt). Power is never
        /// changed by a collision. Pure and headless-testable.
        /// </summary>
        public void ApplyCollisionImpact(Vector2 direction, float impulse)
        {
            float scale = DisturbanceScale(m_collisionStabilityRating);
            if (direction.sqrMagnitude > 1e-8f)
            {
                Vector2 dir = direction.normalized;
                // Heading kick proportional to the sideways component of the hit.
                Vector2 forward = MapPlaneForward(m_yawDegrees);
                float sideways = dir.x * forward.y - dir.y * forward.x; // cross product z
                m_yawDegrees += sideways * impulse * scale * 4f;
                if (m_yawDegrees > 180f || m_yawDegrees < -180f)
                {
                    m_yawDegrees = Mathf.Repeat(m_yawDegrees + 180f, 360f) - 180f;
                }
            }
            m_speed = Mathf.Max(0f, m_speed - impulse * scale);
        }

        /// <summary>
        /// Disturbance multiplier for a collision stability rating 1–5: rating 1
        /// takes the full impulse, rating 5 only a fifth of it.
        /// </summary>
        public static float DisturbanceScale(int collisionStabilityRating)
        {
            return 1f / Mathf.Clamp(collisionStabilityRating, 1, 5);
        }

        /// <summary>
        /// Build the three AI opponents for a race: one GameObject per bot with
        /// the Watercraft tag (buoy triggers detect them), staggered behind the
        /// start gate, each with its own seed and RaceState.
        /// </summary>
        public static List<AiRacer> CreateRoster(CourseDefinition course,
            RaceDifficulty difficulty, int firstRacerId = 1, int seed = 20261226)
        {
            List<AiRacer> roster = new List<AiRacer>(OpponentCount);
            Vector2 gate = course != null ? course.StartGatePosition : Vector2.zero;
            Vector2 gateDir = course != null ? course.StartGateDirection : Vector2.up;
            Vector2 right = WaypointFollower.RightOf(gateDir);
            for (int i = 0; i < OpponentCount; i++)
            {
                GameObject go = new GameObject($"AiRacer_{firstRacerId + i}");
                go.tag = Constants.WatercraftTag;
                AiRacer racer = go.AddComponent<AiRacer>();
                // Stagger: alternating left/right offsets behind the gate line.
                float lateral = (i % 2 == 0 ? 1f : -1f) * (4f + i * 2f);
                Vector2 start = gate - gateDir.normalized * (6f * (i + 1)) + right * lateral;
                racer.Configure(course, difficulty, firstRacerId + i, seed + i * 977,
                    null, start);
                roster.Add(racer);
            }
            return roster;
        }

        private Vector2 SteeredWanderOffset(Vector2 target, float dt)
        {
            if (m_wanderTimer > 0f)
            {
                m_wanderTimer -= dt;
            }
            else if (m_random.NextDouble() < MistakeRate(m_difficulty) * dt)
            {
                m_wanderTimer = WanderDurationSec;
                m_wanderOffset = (float)(m_random.NextDouble() * 2.0 - 1.0) * WanderMagnitudeMeters;
            }
            if (m_wanderTimer <= 0f)
            {
                m_wanderOffset = 0f;
                return Vector2.zero;
            }
            Vector2 forward = MapPlaneForward(m_yawDegrees);
            return WaypointFollower.RightOf(forward) * m_wanderOffset;
        }

        private static float MistakeRate(RaceDifficulty difficulty)
        {
            switch (difficulty)
            {
                case RaceDifficulty.Hard: return MistakeRateHardPerSec;
                case RaceDifficulty.Expert: return MistakeRateExpertPerSec;
                default: return MistakeRateNormalPerSec;
            }
        }

        private void OnBuoyPassed(BuoyKind kind, BuoySide side)
        {
            // Correct passes raise Power (RaceState.RegisterBuoyPass); wrong-side
            // passes count as misses — the same rules the player is held to.
            m_state?.RegisterBuoyPass(kind, side);
        }

        private void OnLapCompleted()
        {
            m_state?.RegisterLap();
        }

        /// <summary>Unity yaw degrees for a map-plane direction (0 = +Z, 90 = +X),
        /// matching Unity's transform.forward convention on the XZ plane.</summary>
        public static float MapPlaneYawDegrees(Vector2 direction)
        {
            return Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        }

        /// <summary>Map-plane forward vector for a Unity yaw (0 = +Z, 90 = +X).</summary>
        public static Vector2 MapPlaneForward(float yawDegrees)
        {
            float rad = yawDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
        }
    }
}
