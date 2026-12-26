// Wave Race 86 — procedural audio bank (OpenSpec task 6.3).
//
// Binding from openspec/changes/build-wave-race-86/design.md §8: "SFX (engine,
// splash, buoy, trick, crash, UI) are procedural so no extra assets are needed"
// and `AudioManager` must work with either AudioClip assignments OR procedural
// tone/loop generators. specs/art-assets "Audio asset reuse" makes the
// procedural fallback the shippable guarantee: every track slot whose clip is
// null/missing resolves to a deterministic procedural loop here.
//
// Pure C# only (no MonoBehaviour, no AudioSettings): every generator is a
// deterministic function of its inputs so WaveRace86SelfTest.CheckAudioFallback
// can exercise the fallback headlessly (batch mode has no sound card). The
// seeded xorshift32 RNG avoids System.Random so samples are identical across
// runs and platforms.
//
// Loop seamlessness (specs/hud-and-feedback "Change race zone" — crossfade
// without a silent gap, but also no click at the loop seam):
//   * Music loops are 8 bars of 4/4 at 128 BPM = exactly 15.0 s; every note
//     envelope starts and ends on a beat boundary and ramps to silence, so the
//     first and last sample are ~0 and the wrap is inaudible.
//   * The engine loop uses integer-cycle tone stacks (75/150/225/300 Hz over a
//     2.0 s loop = 150/300/450/600 cycles) plus an 11 Hz (22-cycle) AM
//     "sputter" and a spray-noise layer whose envelope is sin(π·t/T), i.e.
//     exactly zero at both loop ends.

using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// One-shot SFX categories from specs/hud-and-feedback "Audio system":
    /// splash, buoy, trick, crash and UI navigation. The engine is a loop and
    /// lives in <see cref="SfxLibrary.GenerateEngineLoop"/> instead.
    /// </summary>
    public enum SfxKind
    {
        Splash,
        Buoy,
        Trick,
        Crash,
        Ui,
    }

    /// <summary>
    /// Deterministic procedural generators for BGM loops, the engine loop and
    /// the SFX one-shots. Static + pure: safe to call from the headless
    /// self-test; <see cref="ToClip"/> wraps a buffer into an AudioClip for
    /// runtime playback (AudioClip.Create works in batch mode).
    /// </summary>
    public static class SfxLibrary
    {
        /// <summary>Generation rate for every buffer in this library.</summary>
        public const int SampleRate = 44100;

        // --- Music loop geometry: 8 bars × 4 beats at 128 BPM = 15.0 s -------
        public const int TrackBars = 8;
        public const int TrackBeatsPerBar = 4;
        public const float TrackBpm = 128f;
        public const float TrackLoopSeconds =
            TrackBars * TrackBeatsPerBar * 60f / TrackBpm; // 15 s

        /// <summary>Engine loop length; all tone cycles are integers over it.</summary>
        public const float EngineLoopSeconds = 2f;

        // One-shot durations in seconds.
        public const float SplashSeconds = 0.45f;
        public const float BuoySeconds = 0.4f;
        public const float TrickSeconds = 0.55f;
        public const float CrashSeconds = 0.8f;
        public const float UiSeconds = 0.12f;

        /// <summary>
        /// Deterministic procedural BGM loop for a track id (e.g. "title",
        /// "race_sunny_beach"). Same id → identical samples everywhere;
        /// different ids → different music (seeded root, chord and arpeggio
        /// choices). Seamless: first/last samples are silence.
        /// </summary>
        public static float[] GenerateTrack(string trackId)
        {
            return GenerateTrack(trackId, SampleRate);
        }

        /// <summary>See <see cref="GenerateTrack(string)"/> at a custom rate.</summary>
        public static float[] GenerateTrack(string trackId, int sampleRate)
        {
            int totalSamples = Mathf.RoundToInt(TrackLoopSeconds * sampleRate);
            float[] buffer = new float[totalSamples];
            Rng rng = new Rng(Fnv1a(trackId ?? string.Empty));

            float samplesPerBeat = (60f / TrackBpm) * sampleRate;
            int beatsPerLoop = TrackBars * TrackBeatsPerBar;

            // Seeded root (A2..A3) and a minor-pentatonic palette for the
            // arpeggio; the chord progression i–VI–III–VII repeats every 4 bars.
            int rootMidi = 45 + (int)(rng.NextUint() % 13u);
            int[] pentatonic = { 0, 3, 5, 7, 10 };
            int[] chordRoots = { 0, 8, 3, 10 };
            int arpOffset = (int)(rng.NextUint() % 5u);

            for (int bar = 0; bar < TrackBars; bar++)
            {
                int barStartBeat = bar * TrackBeatsPerBar;
                int chordRoot = rootMidi + chordRoots[(bar / 2) % 4];

                // Bass: root on every beat, 0.9-beat decay, sine + octave.
                for (int beat = 0; beat < TrackBeatsPerBar; beat++)
                {
                    AddNote(buffer, sampleRate,
                        (barStartBeat + beat) * samplesPerBeat,
                        0.9f * samplesPerBeat,
                        MidiToHz(chordRoot - 12), 0.30f, 2, rng);
                }

                // Arpeggio: eighth notes walking the pentatonic palette.
                for (int eighth = 0; eighth < TrackBeatsPerBar * 2; eighth++)
                {
                    int degree = pentatonic[(arpOffset + eighth) % pentatonic.Length];
                    int octave = (eighth / 4) % 2 == 1 ? 12 : 0;
                    AddNote(buffer, sampleRate,
                        (barStartBeat + eighth * 0.5f) * samplesPerBeat,
                        0.45f * samplesPerBeat,
                        MidiToHz(chordRoot + degree + octave), 0.14f, 2, rng);
                }

                // Pad: chord triad across the whole bar, detuned pair per note.
                int[] padIntervals = { 0, 3, 7 };
                foreach (int interval in padIntervals)
                {
                    AddNote(buffer, sampleRate,
                        barStartBeat * samplesPerBeat,
                        TrackBeatsPerBar * samplesPerBeat,
                        MidiToHz(chordRoot + interval), 0.07f, 1, rng);
                    AddNote(buffer, sampleRate,
                        barStartBeat * samplesPerBeat,
                        TrackBeatsPerBar * samplesPerBeat,
                        MidiToHz(chordRoot + interval) * 1.003f, 0.07f, 1, rng);
                }
            }

            Normalize(buffer, 0.85f);
            return buffer;
        }

        /// <summary>
        /// Deterministic procedural jetski engine loop (2.0 s, seamless).
        /// Integer-cycle harmonic stack + 11 Hz sputter AM + spray-noise layer
        /// that envelopes to silence at both loop ends. Playback pitch/volume
        /// follow speed via <see cref="AudioManager.EnginePitchForSpeed"/>.
        /// </summary>
        public static float[] GenerateEngineLoop()
        {
            return GenerateEngineLoop(SampleRate);
        }

        /// <summary>See <see cref="GenerateEngineLoop()"/> at a custom rate.</summary>
        public static float[] GenerateEngineLoop(int sampleRate)
        {
            int totalSamples = Mathf.RoundToInt(EngineLoopSeconds * sampleRate);
            float[] buffer = new float[totalSamples];
            Rng rng = new Rng(0x0e417a65); // fixed seed: the engine never varies

            const float fundamentalHz = 75f; // 150 cycles over 2.0 s
            const float amHz = 11f;          // 22 cycles over 2.0 s
            const float twoPi = 6.28318530718f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)sampleRate;

                float stack =
                    0.50f * Mathf.Sin(twoPi * fundamentalHz * t) +
                    0.25f * Mathf.Sin(twoPi * fundamentalHz * 2f * t) +
                    0.15f * Mathf.Sin(twoPi * fundamentalHz * 3f * t) +
                    0.10f * Mathf.Sin(twoPi * fundamentalHz * 4f * t);

                // Sputter: AM dips to 0.7 at the LFO trough, 1.0 at the peak.
                float am = 1f - 0.15f * (1f - Mathf.Cos(twoPi * amHz * t));

                // Spray noise: envelope sin(π·t/T) is exactly 0 at both ends.
                float sprayEnvelope = Mathf.Sin(Mathf.PI * t / EngineLoopSeconds);
                float spray = rng.NextSymmetric() * 0.08f * sprayEnvelope;

                buffer[i] = stack * am + spray;
            }

            Normalize(buffer, 0.9f);
            return buffer;
        }

        /// <summary>
        /// Deterministic one-shot for a SFX kind, generated from a seeded
        /// noise+tone recipe (see file header). Durations:
        /// <see cref="SplashSeconds"/>/<see cref="BuoySeconds"/>/
        /// <see cref="TrickSeconds"/>/<see cref="CrashSeconds"/>/
        /// <see cref="UiSeconds"/>.
        /// </summary>
        public static float[] GenerateOneShot(SfxKind kind)
        {
            return GenerateOneShot(kind, SampleRate);
        }

        /// <summary>See <see cref="GenerateOneShot(SfxKind)"/> at a custom rate.</summary>
        public static float[] GenerateOneShot(SfxKind kind, int sampleRate)
        {
            float seconds = DurationFor(kind);
            int totalSamples = Mathf.RoundToInt(seconds * sampleRate);
            float[] buffer = new float[totalSamples];
            Rng rng = new Rng(Fnv1a(kind.ToString()) ^ 0x5bd1e995u);

            switch (kind)
            {
                case SfxKind.Splash:
                    GenerateSplash(buffer, sampleRate, rng);
                    break;
                case SfxKind.Buoy:
                    GenerateBuoy(buffer, sampleRate, rng);
                    break;
                case SfxKind.Trick:
                    GenerateTrick(buffer, sampleRate, rng);
                    break;
                case SfxKind.Crash:
                    GenerateCrash(buffer, sampleRate, rng);
                    break;
                case SfxKind.Ui:
                    GenerateUi(buffer, sampleRate, rng);
                    break;
            }

            Normalize(buffer, 0.9f);
            return buffer;
        }

        /// <summary>One-shot duration in seconds for a kind.</summary>
        public static float DurationFor(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.Splash: return SplashSeconds;
                case SfxKind.Buoy: return BuoySeconds;
                case SfxKind.Trick: return TrickSeconds;
                case SfxKind.Crash: return CrashSeconds;
                case SfxKind.Ui: return UiSeconds;
                default: return UiSeconds;
            }
        }

        /// <summary>
        /// Wraps a generated buffer into a mono AudioClip at
        /// <see cref="SampleRate"/>. AudioClip.Create works in batch mode
        /// (no sound device required), so the self-test can build clips too.
        /// </summary>
        public static AudioClip ToClip(float[] samples, string name)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // --- Recipes ----------------------------------------------------------

        private static void GenerateSplash(float[] buffer, int sampleRate, Rng rng)
        {
            int total = buffer.Length;
            float lowPass = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sampleRate;
                float noise = rng.NextSymmetric();

                // One-pole low-passed noise = the water body.
                lowPass += (noise - lowPass) * 0.15f;

                // Bright spray: raw noise with a fast exponential decay.
                float spray = noise * Mathf.Exp(-t / 0.10f);

                // Low thump of the craft hitting the water.
                float thump = Mathf.Sin(2f * Mathf.PI * 85f * t) * Mathf.Exp(-t / 0.12f);

                buffer[i] = lowPass * 0.55f + spray * 0.35f + thump * 0.45f;
            }
        }

        private static void GenerateBuoy(float[] buffer, int sampleRate, Rng rng)
        {
            // Bell chime: fundamental + 1.5× + 2.5× partials, exponential decay.
            for (int i = 0; i < buffer.Length; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t / 0.12f) * Attack(i, buffer.Length, sampleRate);
                float bell =
                    Mathf.Sin(2f * Mathf.PI * 880f * t) +
                    0.6f * Mathf.Sin(2f * Mathf.PI * 1318f * t) +
                    0.3f * Mathf.Sin(2f * Mathf.PI * 2217f * t);
                buffer[i] = bell * envelope * 0.4f + rng.NextSymmetric() * 0.02f * envelope;
            }
        }

        private static void GenerateTrick(float[] buffer, int sampleRate, Rng rng)
        {
            // Rising three-note flourish + a noise whoosh peaking mid-shot.
            float[] notes = { 440f, 554.37f, 659.25f };
            float noteLength = 0.12f;
            for (int i = 0; i < buffer.Length; i++)
            {
                float t = i / (float)sampleRate;
                int noteIndex = Mathf.Min((int)(t / noteLength), notes.Length - 1);
                float noteT = t - noteIndex * noteLength;
                float noteEnvelope = Mathf.Exp(-noteT / 0.06f) *
                    (noteIndex == notes.Length - 1 ? TailFade(t, buffer.Length, sampleRate) : 1f);
                float tone = Mathf.Sin(2f * Mathf.PI * notes[noteIndex] * t) +
                    0.4f * Mathf.Sin(4f * Mathf.PI * notes[noteIndex] * t);

                float whooshEnvelope = Mathf.Sin(Mathf.PI * t / (buffer.Length / (float)sampleRate));
                float whoosh = rng.NextSymmetric() * 0.12f * whooshEnvelope;

                buffer[i] = tone * noteEnvelope * 0.35f + whoosh;
            }
        }

        private static void GenerateCrash(float[] buffer, int sampleRate, Rng rng)
        {
            // Noise burst + low boom + fast metallic ring.
            for (int i = 0; i < buffer.Length; i++)
            {
                float t = i / (float)sampleRate;
                float noise = rng.NextSymmetric();
                float burst = noise * Mathf.Exp(-t / 0.22f);
                float boom = Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t / 0.28f);
                float ring =
                    (Mathf.Sin(2f * Mathf.PI * 2400f * t) +
                     Mathf.Sin(2f * Mathf.PI * 2950f * t)) * Mathf.Exp(-t / 0.08f);
                buffer[i] = burst * 0.5f + boom * 0.55f + ring * 0.12f;
            }
        }

        private static void GenerateUi(float[] buffer, int sampleRate, Rng rng)
        {
            // Short navigation blip: 620→930 Hz glide with a soft envelope.
            for (int i = 0; i < buffer.Length; i++)
            {
                float t = i / (float)sampleRate;
                float total = buffer.Length / (float)sampleRate;
                float glideHz = Mathf.Lerp(620f, 930f, t / total);
                float envelope = Attack(i, buffer.Length, sampleRate) *
                    TailFade(t, buffer.Length, sampleRate);
                buffer[i] = Mathf.Sin(2f * Mathf.PI * glideHz * t) * envelope * 0.6f;
            }
        }

        // --- Shared helpers ----------------------------------------------------

        /// <summary>
        /// Adds one synthesized note: additive harmonics, linear attack over the
        /// first ~10% (starting from silence so sample 0 stays clean) and an
        /// exponential decay ramped to exactly zero over the last 5% so every
        /// note ends silently on its beat boundary (seamless loops).
        /// </summary>
        private static void AddNote(float[] buffer, int sampleRate, float startSample,
            float lengthSamples, float frequencyHz, float amplitude, int harmonics, Rng rng)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt(startSample));
            int length = Mathf.Max(1, Mathf.RoundToInt(lengthSamples));
            int attack = Mathf.Max(1, length / 10);
            int release = Mathf.Max(1, length / 20);
            int end = Mathf.Min(buffer.Length, start + length);

            float twoPi = 6.28318530718f;
            for (int i = start; i < end; i++)
            {
                int local = i - start;
                float t = local / (float)sampleRate;

                float envelope;
                if (local < attack)
                {
                    envelope = local / (float)attack;
                }
                else if (local > length - release)
                {
                    envelope = (length - local) / (float)release * Mathf.Exp(-4f * local / length);
                }
                else
                {
                    envelope = Mathf.Exp(-4f * local / length);
                }

                float sample = 0f;
                for (int h = 1; h <= harmonics; h++)
                {
                    sample += Mathf.Sin(twoPi * frequencyHz * h * t) / h;
                }

                // A touch of seeded detune keeps repeated notes from phasing.
                sample += rng.NextSymmetric() * 0.01f;
                buffer[i] += sample * envelope * amplitude;
            }
        }

        /// <summary>Linear attack ramp over the first 2% of a one-shot (from 0).</summary>
        private static float Attack(int sampleIndex, int totalSamples, int sampleRate)
        {
            int attackSamples = Mathf.Max(1, sampleRate / 50); // ~20 ms
            return Mathf.Clamp01(sampleIndex / (float)attackSamples);
        }

        /// <summary>Linear fade to zero over the last 5% of a one-shot.</summary>
        private static float TailFade(float timeSeconds, int totalSamples, int sampleRate)
        {
            float total = totalSamples / (float)sampleRate;
            float fadeStart = total * 0.95f;
            return timeSeconds <= fadeStart ? 1f : Mathf.Clamp01((total - timeSeconds) / (total * 0.05f));
        }

        /// <summary>Scales the buffer so its peak amplitude is at most <paramref name="target"/>.</summary>
        private static void Normalize(float[] buffer, float target)
        {
            float peak = 0f;
            for (int i = 0; i < buffer.Length; i++)
            {
                float abs = Mathf.Abs(buffer[i]);
                if (abs > peak)
                {
                    peak = abs;
                }
            }
            if (peak > target && peak > 0f)
            {
                float scale = target / peak;
                for (int i = 0; i < buffer.Length; i++)
                {
                    buffer[i] *= scale;
                }
            }
        }

        private static float MidiToHz(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }

        /// <summary>FNV-1a string hash used as the deterministic RNG seed.</summary>
        private static uint Fnv1a(string text)
        {
            uint hash = 2166136261u;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619u;
            }
            return hash;
        }

        /// <summary>
        /// xorshift32 RNG — fully deterministic for a given seed on every
        /// platform (unlike platform-dependent float formatting), which is what
        /// the headless fallback test relies on.
        /// </summary>
        private sealed class Rng
        {
            private uint m_state;

            public Rng(uint seed)
            {
                m_state = seed == 0 ? 0x9e3779b9u : seed;
            }

            public uint NextUint()
            {
                m_state ^= m_state << 13;
                m_state ^= m_state >> 17;
                m_state ^= m_state << 5;
                return m_state;
            }

            /// <summary>Uniform float in [0, 1).</summary>
            public float NextUnit()
            {
                return (NextUint() >> 8) / 16777216f;
            }

            /// <summary>Uniform float in [-1, 1).</summary>
            public float NextSymmetric()
            {
                return NextUnit() * 2f - 1f;
            }
        }
    }
}