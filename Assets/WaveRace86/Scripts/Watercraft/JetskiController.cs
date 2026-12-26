// Wave Race 86 — player watercraft control (OpenSpec task 3.3).
//
// Binding requirements (specs/watercraft-control/spec.md):
// - "Automatic acceleration": the craft accelerates on its own to the 18 m/s
//   cruise speed within 2 s and MUST NOT need a held throttle button (the input
//   abstraction has no Throttle action — design.md Decision 7).
// - "Steering and grip": yaw is proportional to the steering axis, scales with
//   the rider's Handling/Grip ratings and is capped at 90°/s; loose grip adds
//   lateral drift.
// - Power-based top speed: engine power level 0–5 lifts the speed cap from the
//   18 m/s cruise (Constants.CruiseSpeed) to the 26 m/s MAX POWER speed
//   (Constants.MaxSpeed), linearly between (task 3.3; power levels come from
//   RaceState, task 2.1).
// - "Water surface coupling": pitch and roll match the local wave normal sampled
//   through WaterHeight.Sample (task 3.2, design.md Decision 4 coupling
//   contract), and a wave crest at least LaunchHeightThreshold (1.5 m) above the
//   ride height launches the craft; it keeps its velocity and lands with a
//   splash (LandingSplash event — the splash FX/audio hook arrives with task 6.3).
//
// - Task 3.4 (RiderDefinition/TuningPreset): ApplyRider copies the rider's
//   1–5 ratings; the MaxSpeed rating scales the cruise→top-speed band (the top
//   endpoint hard-capped at 26 m/s, race-rules spec), the Acceleration rating
//   scales the acceleration, and the active TuningPreset multiplies yaw (still
//   capped at 90°/s), acceleration, top speed and drift. Everything is neutral
//   (factor 1.0) at rating 3 / the NORMAL preset, so the task 3.3 baseline and
//   the spec's 18/26 m/s anchors hold for the default rider.
//
// Headless-testable (design/autonomous-run.md): batch mode never runs Update, so
// every transition lives in the public Tick(dt) entry point (same pattern as
// RaceManager, task 2.4). Movement is kinematic (no Rigidbody): deterministic and
// physics-independent; the race trigger adapters (task 2.3) live on their own
// colliders. Assumptions are logged in design/assumptions-log.md (tasks 3.3/3.4).

using System;
using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// Drives the player's jetski: automatic acceleration, proportional yaw,
    /// power-scaled top speed, wave pitch/roll coupling and airborne/landing
    /// transitions. <see cref="Update"/> feeds <see cref="Tick(float)"/> in play
    /// mode; the headless self-test drives Tick directly.
    /// </summary>
    public class JetskiController : MonoBehaviour
    {
        /// <summary>Hard cap on the yaw rate (spec "Steering and grip").</summary>
        public const float MaxYawRateDegPerSec = 90f;

        /// <summary>Height difference between the ride surface and the surface
        /// ahead that launches the craft (spec scenario "Ride a big wave").</summary>
        public const float LaunchHeightThreshold = 1.5f;

        /// <summary>Gravity used for the airborne ballistic phase (m/s²).</summary>
        public const float Gravity = 9.81f;

        /// <summary>Peak lateral drift speed at Grip rating 0 (m/s); the actual
        /// drift scales with (1 - GripRating/5) and the steering input.</summary>
        public const float MaxDriftSpeed = 4f;

        /// <summary>Upward speed given at launch; horizontal velocity is kept
        /// (spec: the craft "keeps its velocity" while airborne).</summary>
        public const float LaunchVerticalSpeed = 6f;

        /// <summary>Half-distance of the finite differences used for the wave
        /// normal (≈ half a 3.75 m mesh facet, design.md Decision 4).</summary>
        public const float WaterSampleOffset = 0.75f;

        [Tooltip("Forward acceleration in m/s². 10 m/s² reaches the 18 m/s cruise " +
                 "speed in 1.8 s — inside the spec's 2 s window.")]
        [SerializeField] private float acceleration = 10f;

        [Tooltip("How far ahead (metres) the controller looks for a wave crest " +
                 "that would launch the craft. Course wave zones (task 4.1) may " +
                 "tune this per watercraft.")]
        public float LaunchLookAhead = 3f;

        [Tooltip("Rider Handling rating 1–5 (RiderDefinition, task 3.4). Default 3.")]
        [Range(1, 5)] public int HandlingRating = 3;

        [Tooltip("Rider Grip rating 1–5 (RiderDefinition, task 3.4). Default 3.")]
        [Range(1, 5)] public int GripRating = 3;

        [Tooltip("Rider MaxSpeed rating 1–5 (RiderDefinition, task 3.4). Scales the " +
                 "cruise→top-speed band; neutral 3 keeps the spec's 18/26 m/s.")]
        [Range(1, 5)] public int MaxSpeedRating = 3;

        [Tooltip("Rider Acceleration rating 1–5 (RiderDefinition, task 3.4). Neutral 3 " +
                 "keeps the base acceleration.")]
        [Range(1, 5)] public int AccelerationRating = 3;

        [Tooltip("Rider Collision Stability rating 1–5 (RiderDefinition, task 3.4). " +
                 "Carried for the collision reactions of tasks 4.4/6.x — no collision " +
                 "code exists in group 3 yet (assumptions-log 3.4).")]
        [Range(1, 5)] public int CollisionStabilityRating = 3;

        [Tooltip("Input abstraction (IInputSource, task 1.5). Null reads neutral " +
                 "steering — the craft still accelerates automatically.")]
        public IInputSource Input;

        private TuningPreset tuning = TuningPreset.Normal;

        private int powerLevel;
        private float verticalVelocity;

        /// <summary>Current engine power level 0–<see cref="Constants.MaxPower"/>,
        /// set by the race logic (RaceState.Power, task 2.1); out-of-range values
        /// are clamped.</summary>
        public int PowerLevel
        {
            get => powerLevel;
            set => powerLevel = Mathf.Clamp(value, 0, Constants.MaxPower);
        }

        /// <summary>Current forward speed in m/s (horizontal, along the heading).</summary>
        public float Speed { get; private set; }

        /// <summary>Simulation clock in seconds used for the water samples;
        /// advanced by <see cref="Tick(float)"/> (Time.time in play mode).</summary>
        public float SimTime { get; private set; }

        /// <summary>True while the craft is launched off a wave crest.</summary>
        public bool IsAirborne { get; private set; }

        /// <summary>Current lateral drift speed (m/s, positive = right). Loose
        /// grip drifts more; it is the outward slide of a turn.</summary>
        public float CurrentDriftSpeed { get; private set; }

        /// <summary>Water-coupling pitch in degrees (positive = nose up the slope).</summary>
        public float WaterPitchDegrees { get; private set; }

        /// <summary>Water-coupling roll in degrees (positive = right side up).</summary>
        public float WaterRollDegrees { get; private set; }

        /// <summary>Fires once when a wave launches the craft (stunt/trick hooks,
        /// task 6.5).</summary>
        public event Action Launched;

        /// <summary>Fires once when the craft lands back on the water — the splash
        /// effect/sound hook (audio arrives with task 6.3).</summary>
        public event Action LandingSplash;

        /// <summary>
        /// Top speed for an engine power level: 18 m/s at power 0 (cruise),
        /// 26 m/s at MAX power (5), linear in between (task 3.3). Neutral
        /// baseline for the default rider rating 3 / the NORMAL tuning.
        /// </summary>
        public static float TopSpeedForPower(int power)
        {
            float t = Mathf.Clamp01(power / (float)Constants.MaxPower);
            return Mathf.Lerp(Constants.CruiseSpeed, Constants.MaxSpeed, t);
        }

        /// <summary>
        /// Copies a rider's 1–5 ratings onto this controller (task 3.4). Ratings
        /// are clamped to the legal range. Collision Stability is carried for the
        /// collision reactions of tasks 4.4/6.x (no collision code in group 3).
        /// </summary>
        public void ApplyRider(RiderDefinition rider)
        {
            if (rider == null)
            {
                return;
            }
            HandlingRating = RiderDefinition.ClampRating(rider.Handling);
            GripRating = RiderDefinition.ClampRating(rider.Grip);
            CollisionStabilityRating = RiderDefinition.ClampRating(rider.CollisionStability);
            MaxSpeedRating = RiderDefinition.ClampRating(rider.MaxSpeed);
            AccelerationRating = RiderDefinition.ClampRating(rider.Acceleration);
        }

        /// <summary>
        /// Sets the active watercraft tuning (task 3.4). Null falls back to the
        /// NORMAL preset, so the craft is never left without a tuning.
        /// </summary>
        public void ApplyTuning(TuningPreset preset)
        {
            tuning = preset ?? TuningPreset.Normal;
        }

        /// <summary>The active tuning preset (read-only; set via
        /// <see cref="ApplyTuning"/>).</summary>
        public TuningPreset Tuning => tuning;

        /// <summary>Rider MaxSpeed rating scaling of the whole cruise→top-speed
        /// band: 0.92 / 1.00 / 1.08 for ratings 1 / 3 / 5 (assumptions-log 3.4).
        /// Neutral 3 keeps the spec's 18/26 m/s anchors exactly.</summary>
        private float RiderSpeedBandFactor => 1f + (MaxSpeedRating - 3) * 0.04f;

        /// <summary>Rider Acceleration rating scaling: 0.8–1.2 for ratings 1–5
        /// (±0.1 per rating step from the neutral 3).</summary>
        private float RiderAccelerationFactor => 1f + (AccelerationRating - 3) * 0.1f;

        /// <summary>
        /// Target speed for the current power level and rider: the 18→26 m/s band
        /// scaled by the MaxSpeed rating (the top endpoint hard-capped at
        /// Constants.MaxSpeed, race-rules spec) and the tuning's TopSpeedFactor
        /// (assumptions-log 3.4).
        /// </summary>
        public float CurrentTargetSpeed => CurrentTargetSpeedAt(powerLevel);

        /// <summary>
        /// Target speed for an explicit engine power level (self-test helper for
        /// the rider/tuning speed model; same computation as
        /// <see cref="CurrentTargetSpeed"/>). The 18→26 m/s power band is scaled
        /// uniformly by the rider's MaxSpeed rating and the tuning's
        /// TopSpeedFactor, so the neutral rider/NORMAL tuning reproduces
        /// <see cref="TopSpeedForPower"/> exactly; the MAX endpoint is hard-capped
        /// at Constants.MaxSpeed (race-rules spec), which is why Top End/Loose
        /// speed gains show below MAX power.
        /// </summary>
        public float CurrentTargetSpeedAt(int power)
        {
            return Mathf.Min(
                Constants.MaxSpeed,
                TopSpeedForPower(power) * RiderSpeedBandFactor * tuning.TopSpeedFactor);
        }

        private void OnEnable()
        {
            // Task 6.3: the landing splash fires the SFX hook (spec "Audio
            // system"); subscription is self-contained so headless Tick-driven
            // tests never touch audio (AudioManager.Instance is null there).
            LandingSplash += HandleLandingSplash;
        }

        private void OnDisable()
        {
            LandingSplash -= HandleLandingSplash;
        }

        private void HandleLandingSplash()
        {
            AudioManager.Instance?.PlayOneShot(SfxKind.Splash);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
            // Task 6.3: engine loop pitch/volume follow the craft's speed
            // (specs/hud-and-feedback "Audio system"); no-op outside play mode.
            AudioManager.Instance?.UpdateEngine(Speed);
        }

        /// <summary>
        /// Advances the craft by <paramref name="dt"/> seconds: yaw, speed,
        /// position, water coupling and the airborne/landing transition. Public so
        /// the headless self-test can drive it without Play Mode.
        /// </summary>
        public void Tick(float dt)
        {
            if (dt <= 0f)
            {
                return;
            }
            SimTime += dt;

            Vector2 steer = Input != null
                ? Vector2.ClampMagnitude(Input.Steer, 1f)
                : Vector2.zero;

            // --- Yaw: proportional to steering, scaled by Handling+Grip and the
            // tuning's handling axis (Light turns sharper), capped at 90°/s ---
            float ratingFactor = Mathf.Clamp((HandlingRating + GripRating) / 6f, 0.2f, 1f);
            float yawRate = Mathf.Min(
                MaxYawRateDegPerSec * Mathf.Abs(steer.x) * ratingFactor * tuning.YawFactor,
                MaxYawRateDegPerSec);
            if (yawRate > 0f)
            {
                transform.Rotate(0f, yawRate * dt * Mathf.Sign(steer.x), 0f, Space.World);
            }

            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 1e-6f)
            {
                flatForward = Vector3.forward;
            }
            Vector3 flatRight = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;

            Vector3 pos = transform.position;

            if (!IsAirborne)
            {
                // --- Automatic acceleration toward the power/rider/tuning target ---
                float targetSpeed = CurrentTargetSpeed;
                float accel = acceleration * RiderAccelerationFactor * tuning.AccelerationFactor;
                Speed = Mathf.MoveTowards(Speed, targetSpeed, accel * dt);

                // --- Lateral drift: loose grip slides outward in a turn; the
                // tuning's grip axis scales the slide (Loose slips more) ---
                CurrentDriftSpeed = -steer.x * MaxDriftSpeed *
                                    (1f - Mathf.Clamp01(GripRating / 5f)) * tuning.DriftFactor;
                pos += flatForward * (Speed * dt) + flatRight * (CurrentDriftSpeed * dt);

                // --- Ride the visible surface (WaterHeight, design.md §4) ---
                float surface = WaterHeight.Sample(pos.x, pos.z, SimTime);
                pos.y = surface;
                ApplyWaterTilt(flatForward, flatRight, pos);

                // --- Big-wave launch: crest ahead >= threshold above ride height ---
                float aheadHeight = WaterHeight.Sample(
                    pos.x + flatForward.x * LaunchLookAhead,
                    pos.z + flatForward.z * LaunchLookAhead,
                    SimTime);
                if (aheadHeight - surface >= LaunchHeightThreshold)
                {
                    IsAirborne = true;
                    verticalVelocity = LaunchVerticalSpeed;
                    Launched?.Invoke();
                }
            }
            else
            {
                // --- Ballistic flight: keep the horizontal velocity, gravity pulls ---
                CurrentDriftSpeed = 0f;
                pos += flatForward * (Speed * dt);
                verticalVelocity -= Gravity * dt; // semi-implicit Euler
                pos.y += verticalVelocity * dt;

                float surface = WaterHeight.Sample(pos.x, pos.z, SimTime);
                if (verticalVelocity <= 0f && pos.y <= surface)
                {
                    pos.y = surface;
                    IsAirborne = false;
                    verticalVelocity = 0f;
                    LandingSplash?.Invoke();
                }
            }

            transform.position = pos;
        }

        /// <summary>
        /// Sets pitch/roll from the local wave normal (finite differences of
        /// <see cref="WaterHeight.Sample"/>) and orients the craft so its up axis
        /// matches the normal — the "pitch and roll MUST match the local wave
        /// normal" requirement of the water-surface-coupling spec.
        /// </summary>
        private void ApplyWaterTilt(Vector3 flatForward, Vector3 flatRight, Vector3 pos)
        {
            float off = WaterSampleOffset;
            float gradX = (WaterHeight.Sample(pos.x + off, pos.z, SimTime) -
                           WaterHeight.Sample(pos.x - off, pos.z, SimTime)) / (2f * off);
            float gradZ = (WaterHeight.Sample(pos.x, pos.z + off, SimTime) -
                           WaterHeight.Sample(pos.x, pos.z - off, SimTime)) / (2f * off);

            // Slope along the craft's own axes (forward/back lean, left/right tilt).
            WaterPitchDegrees = Mathf.Atan(gradX * flatForward.x + gradZ * flatForward.z) *
                                Mathf.Rad2Deg;
            WaterRollDegrees = Mathf.Atan(gradX * flatRight.x + gradZ * flatRight.z) *
                               Mathf.Rad2Deg;

            Vector3 normal = new Vector3(-gradX, 1f, -gradZ).normalized;
            transform.rotation = Quaternion.LookRotation(flatForward, normal);
        }
    }
}
