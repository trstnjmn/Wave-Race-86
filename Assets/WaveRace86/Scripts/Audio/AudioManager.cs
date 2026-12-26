// Wave Race 86 — audio driver (OpenSpec task 6.3).
//
// Binding from openspec/changes/build-wave-race-86/specs/hud-and-feedback/
// spec.md:
//   * "Audio system": BGM loops (title/menu, race zones, options, victory), an
//     engine loop whose pitch and volume follow speed, SFX for splash/buoy/
//     trick/crash/UI, and crossfade between tracks ("Change race zone" — the
//     previous track crossfades into the new one WITHOUT a silent gap).
//   * "Sound options": Stereo/Mono/Headphones output modes and a BGM on/off
//     toggle ("Mute BGM" — music stops while engine and UI sounds keep playing).
// design.md §8: the manager works with either AudioClip assignments (the 8
// recovered MP3s in Assets/WaveRace86/Audio/Music/, wired by SceneBuilder) or
// the procedural generators in SfxLibrary — a missing clip resolves to a
// deterministic procedural loop (specs/art-assets "Audio asset reuse").
//
// Crossfade is equal-power (out = cos, in = sin over t ∈ [0,1], design/
// assumptions-log.md task 6.3): cos² + sin² = 1 at every t, so at least one
// channel is always audible — the spec's "no silent gap" holds by construction.
//
// All rules that the headless self-test checks are pure statics (crossfade
// math, speed→engine mapping, course→track resolution, output-mode mapping,
// BGM/SFX audibility); the MonoBehaviour only drives AudioSources.

using System.Collections;
using System.Collections.Generic;
using UnityEngine; // AudioSpeakerMode (AudioSettings.speakerMode) — Unity 6 name

namespace WaveRace86
{
    /// <summary>
    /// Output modes from specs/hud-and-feedback "Sound options". Headphones is
    /// mapped to Stereo until task 6.4's Options screen adds the binaural/EQ
    /// character (design/assumptions-log.md task 6.3, item 4).
    /// </summary>
    public enum SoundOutputMode
    {
        Stereo,
        Mono,
        Headphones,
    }

    /// <summary>
    /// Scene-persistent audio driver: BGM crossfade, speed-following engine
    /// loop and one-shot SFX. One instance survives scene loads
    /// (DontDestroyOnLoad); duplicate instances destroy themselves.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        /// <summary>Default BGM crossfade length (design/assumptions-log.md 6.3).</summary>
        public const float CrossfadeDurationSeconds = 2f;

        /// <summary>Normalized music level both channels share at full gain.</summary>
        public const float MusicVolume = 0.85f;

        /// <summary>Normalized one-shot level.</summary>
        public const float SfxVolume = 0.9f;

        // Track ids — one per recovered MP3 (design/reference-index.md §6).
        public const string TitleTrackId = "title";                 // 01_title_wave_racer.mp3
        public const string OptionsTrackId = "options";             // option.mp3
        public const string VictoryTrackId = "victory";             // victory.mp3
        public const string SunnyBeachTrackId = "race_sunny_beach"; // 02_sunny_beach.mp3
        public const string DolphinParkTrackId = "race_dolphin_park"; // 03_dolphin_park.mp3
        public const string TwilightCityTrackId = "race_twilight_city"; // 04_twilight_city.mp3
        public const string SunsetBayTrackId = "race_sunset_bay";   // 05_sunset_bay.mp3
        public const string GlacierCoastTrackId = "race_glacier_coast"; // 06_glacier_coast.mp3

        /// <summary>Played when no course/zone mapping exists (open area, pre-race).</summary>
        public const string DefaultRaceTrackId = SunnyBeachTrackId;

        // Engine loop mapping band (design/assumptions-log.md task 6.3, item 3;
        // WR64 research: revving engine that follows speed).
        public const float EngineMinPitch = 0.85f;
        public const float EngineMaxPitch = 2.1f;
        public const float EngineMinVolume = 0.35f;
        public const float EngineMaxVolume = 0.95f;

        /// <summary>One BGM slot: a track id and its optional assigned clip.</summary>
        [System.Serializable]
        public class TrackEntry
        {
            public string Id = string.Empty;

            /// <summary>null/missing → deterministic procedural fallback loop.</summary>
            public AudioClip Clip;
        }

        [SerializeField]
        private List<TrackEntry> m_tracks = new List<TrackEntry>();

        /// <summary>The surviving instance; null in batch/edit mode.</summary>
        public static AudioManager Instance { get; private set; }

        public bool BgmEnabled => m_bgmEnabled;
        public SoundOutputMode OutputMode => m_outputMode;
        public string CurrentTrackId => m_currentTrackId;

        private AudioSource m_musicA;
        private AudioSource m_musicB;
        private AudioSource m_engine;
        private AudioSource[] m_sfxPool;
        private int m_nextSfx;
        private Coroutine m_crossfade;
        private Coroutine m_stopFade;
        private AudioSource m_currentMusic;
        private AudioSource m_stoppingSource;
        private string m_currentTrackId;
        private string m_lastRequestedTrackId;
        private bool m_bgmEnabled = true;
        private SoundOutputMode m_outputMode = SoundOutputMode.Stereo;
        private AudioClip m_engineClip;
        private readonly Dictionary<string, AudioClip> m_proceduralCache =
            new Dictionary<string, AudioClip>();
        private readonly Dictionary<SfxKind, AudioClip> m_sfxClipCache =
            new Dictionary<SfxKind, AudioClip>();

        // --- Pure rules (headless-testable, WaveRace86SelfTest.CheckAudioFallback)

        /// <summary>
        /// Course id → race track id per the design/reference-index.md §6
        /// crosswalk (6 recovered race tracks cover the 9 courses with reuse:
        /// harbor-blue/palm-atoll share sunny_beach, fortress-reef shares
        /// twilight_city, mirror-lake/dolphin-park share dolphin_park). Unknown
        /// ids fall back to <see cref="DefaultRaceTrackId"/> — never an error
        /// (specs/art-assets: missing material degrades, it does not break).
        /// </summary>
        public static string ResolveCourseTrackId(string courseId)
        {
            switch (courseId)
            {
                case "coral-bay": return SunnyBeachTrackId;
                case "amber-bay": return SunsetBayTrackId;
                case "harbor-blue": return SunnyBeachTrackId;   // reuse
                case "neon-city": return TwilightCityTrackId;
                case "fortress-reef": return TwilightCityTrackId; // reuse
                case "mirror-lake": return DolphinParkTrackId;
                case "palm-atoll": return SunnyBeachTrackId;    // reuse
                case "frost-coast": return GlacierCoastTrackId;
                case "dolphin-park": return DolphinParkTrackId;
                default: return DefaultRaceTrackId;
            }
        }

        /// <summary>
        /// Equal-power crossfade gains at normalized progress <paramref name="t"/>
        /// (clamped to [0,1]): out = cos(t·π/2), in = sin(t·π/2). out² + in² = 1
        /// for every t, so the mix never dips to silence ("no silent gap",
        /// spec "Change race zone").
        /// </summary>
        public static (float outGain, float inGain) CrossfadeGains(float t)
        {
            float clamped = Mathf.Clamp01(t);
            float angle = clamped * 1.57079632679f; // π/2
            return (Mathf.Cos(angle), Mathf.Sin(angle));
        }

        /// <summary>
        /// Engine pitch for a speed in m/s: linear 0.85→2.1 across
        /// 0→<see cref="Constants.MaxSpeed"/>, clamped outside that band.
        /// </summary>
        public static float EnginePitchForSpeed(float speedMps)
        {
            float t = Mathf.Clamp01(speedMps / Constants.MaxSpeed);
            return Mathf.Lerp(EngineMinPitch, EngineMaxPitch, t);
        }

        /// <summary>Engine volume for a speed in m/s: linear 0.35→0.95, clamped.</summary>
        public static float EngineVolumeForSpeed(float speedMps)
        {
            float t = Mathf.Clamp01(speedMps / Constants.MaxSpeed);
            return Mathf.Lerp(EngineMinVolume, EngineMaxVolume, t);
        }

        /// <summary>
        /// Output mode → Unity speaker mode. Headphones has no native Unity
        /// mode, so it maps to Stereo until task 6.4 (assumptions-log 6.3).
        /// </summary>
        public static AudioSpeakerMode SpeakerModeFor(SoundOutputMode mode)
        {
            switch (mode)
            {
                case SoundOutputMode.Mono: return AudioSpeakerMode.Mono;
                default: return AudioSpeakerMode.Stereo; // Stereo + Headphones placeholder
            }
        }

        /// <summary>
        /// Spec "Mute BGM": with BGM off, music is inaudible; engine and UI
        /// sounds keep playing (they are not music).
        /// </summary>
        public static bool IsMusicAudible(bool bgmEnabled)
        {
            return bgmEnabled;
        }

        /// <summary>Engine/UI SFX are never muted by the BGM toggle (spec "Mute BGM").</summary>
        public static bool IsSfxAudible(bool bgmEnabled)
        {
            return true;
        }

        // --- Lifecycle ----------------------------------------------------------

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            m_musicA = CreateSource("MusicA", true);
            m_musicB = CreateSource("MusicB", true);
            m_engine = CreateSource("Engine", true);
            m_sfxPool = new AudioSource[4];
            for (int i = 0; i < m_sfxPool.Length; i++)
            {
                m_sfxPool[i] = CreateSource($"Sfx{i + 1}", false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private AudioSource CreateSource(string name, bool loop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.loop = loop;
            source.volume = 0f;
            return source;
        }

        // --- BGM ----------------------------------------------------------------

        /// <summary>
        /// Starts <paramref name="trackId"/> crossfading from the current track
        /// (or from silence). No-op when the track is already playing. With BGM
        /// off, music stops instead (spec "Mute BGM").
        /// </summary>
        public void PlayMusic(string trackId, float fadeSeconds = CrossfadeDurationSeconds)
        {
            if (string.IsNullOrEmpty(trackId) || m_musicA == null)
            {
                return;
            }
            m_lastRequestedTrackId = trackId;
            if (!m_bgmEnabled)
            {
                StopMusic();
                return;
            }
            if (trackId == m_currentTrackId && m_currentMusic != null && m_currentMusic.isPlaying)
            {
                return;
            }

            AudioClip clip = ResolveClip(trackId);
            if (clip == null)
            {
                Debug.LogWarning($"AudioManager: no clip and no procedural fallback for '{trackId}'.");
                return;
            }

            // Cancel an in-flight stop-fade, then finish any in-flight crossfade
            // instantly before starting a new one.
            if (m_stopFade != null)
            {
                StopCoroutine(m_stopFade);
                m_stopFade = null;
                if (m_stoppingSource != null)
                {
                    m_stoppingSource.Stop();
                    m_stoppingSource.volume = 0f;
                    m_stoppingSource = null;
                }
            }
            if (m_crossfade != null)
            {
                StopCoroutine(m_crossfade);
                m_crossfade = null;
                if (m_currentMusic != null)
                {
                    m_currentMusic.volume = MusicVolume;
                }
            }

            AudioSource outgoing = m_currentMusic;
            AudioSource incoming = outgoing == m_musicA ? m_musicB : m_musicA;
            m_currentMusic = incoming; // becomes current immediately; fades in below
            m_currentTrackId = trackId;

            incoming.clip = clip;
            incoming.loop = true;
            incoming.volume = 0f;
            m_crossfade = StartCoroutine(CrossfadeRoutine(outgoing, incoming, trackId, fadeSeconds));
        }

        /// <summary>Fades the current track out and stops both music sources.</summary>
        public void StopMusic(float fadeSeconds = 0.5f)
        {
            if (m_musicA == null)
            {
                return;
            }
            if (m_crossfade != null)
            {
                StopCoroutine(m_crossfade);
                m_crossfade = null;
                if (m_currentMusic != null)
                {
                    m_currentMusic.volume = MusicVolume;
                }
            }
            if (m_stopFade != null)
            {
                StopCoroutine(m_stopFade);
            }
            m_stopFade = StartCoroutine(StopMusicRoutine(fadeSeconds));
        }

        /// <summary>
        /// Spec "Sound options": toggling BGM off stops the music but leaves the
        /// engine loop and UI SFX running; toggling back on resumes the last
        /// track with a short fade.
        /// </summary>
        public void SetBgmEnabled(bool enabled)
        {
            m_bgmEnabled = enabled;
            if (!enabled)
            {
                StopMusic(0.4f);
            }
            else if (!string.IsNullOrEmpty(m_lastRequestedTrackId))
            {
                PlayMusic(m_lastRequestedTrackId, 0.5f);
            }
        }

        /// <summary>Applies an output mode; only touches AudioSettings in play mode.</summary>
        public void SetOutputMode(SoundOutputMode mode)
        {
            m_outputMode = mode;
            if (Application.isPlaying)
            {
                AudioSettings.speakerMode = SpeakerModeFor(mode);
            }
        }

        private IEnumerator CrossfadeRoutine(AudioSource from, AudioSource to,
            string trackId, float fadeSeconds)
        {
            to.Play();
            if (fadeSeconds <= 0f || from == null)
            {
                if (from != null)
                {
                    from.Stop();
                    from.volume = 0f;
                }
                to.volume = MusicVolume;
                m_crossfade = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / fadeSeconds);
                var gains = CrossfadeGains(k);
                from.volume = MusicVolume * gains.outGain;
                to.volume = MusicVolume * gains.inGain;
                yield return null;
            }

            from.Stop();
            from.volume = 0f;
            to.volume = MusicVolume;
            m_crossfade = null;
        }

        private IEnumerator StopMusicRoutine(float fadeSeconds)
        {
            AudioSource source = m_currentMusic;
            if (source == null)
            {
                m_stopFade = null;
                yield break;
            }
            m_currentMusic = null;
            m_currentTrackId = null;
            m_stoppingSource = source;

            if (fadeSeconds <= 0f)
            {
                source.Stop();
                source.volume = 0f;
                m_stoppingSource = null;
                m_stopFade = null;
                yield break;
            }

            float startVolume = source.volume;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.deltaTime;
                source.volume = startVolume * (1f - Mathf.Clamp01(elapsed / fadeSeconds));
                yield return null;
            }
            source.Stop();
            source.volume = 0f;
            m_stoppingSource = null;
            m_stopFade = null;
        }

        // --- Engine loop ----------------------------------------------------------

        /// <summary>
        /// Drives the engine loop from the craft's speed (m/s): pitch and volume
        /// follow speed per <see cref="EnginePitchForSpeed"/> /
        /// <see cref="EngineVolumeForSpeed"/> (spec "Audio system"). Called from
        /// JetskiController.Update; a no-op outside play mode.
        /// </summary>
        public void UpdateEngine(float speedMps)
        {
            if (m_engine == null)
            {
                return;
            }
            if (!m_engine.isPlaying)
            {
                if (m_engineClip == null)
                {
                    m_engineClip = SfxLibrary.ToClip(SfxLibrary.GenerateEngineLoop(), "proc_engine");
                }
                m_engine.clip = m_engineClip;
                m_engine.Play();
            }
            m_engine.pitch = EnginePitchForSpeed(speedMps);
            m_engine.volume = EngineVolumeForSpeed(speedMps);
        }

        /// <summary>Stops the engine loop (craft retired / left the race).</summary>
        public void StopEngine()
        {
            if (m_engine != null)
            {
                m_engine.Stop();
            }
        }

        // --- One-shot SFX -----------------------------------------------------------

        /// <summary>
        /// Plays a one-shot (splash, buoy, trick, crash, UI) on the next pooled
        /// source. Clips are procedural (design.md §8: SFX need no assets) and
        /// cached per kind.
        /// </summary>
        public void PlayOneShot(SfxKind kind, float volume = 1f)
        {
            if (m_sfxPool == null)
            {
                return;
            }
            AudioClip clip = ResolveSfxClip(kind);
            if (clip == null)
            {
                return;
            }
            AudioSource source = m_sfxPool[m_nextSfx];
            m_nextSfx = (m_nextSfx + 1) % m_sfxPool.Length;
            source.PlayOneShot(clip, Mathf.Clamp01(volume) * SfxVolume);
        }

        /// <summary>Convenience hook for JetskiController.LandingSplash.</summary>
        public void PlaySplash()
        {
            PlayOneShot(SfxKind.Splash);
        }

        // --- Clip resolution --------------------------------------------------------

        /// <summary>
        /// Clip for a track id: the assigned AudioClip when present, otherwise
        /// the deterministic procedural fallback (generated once, then cached).
        /// This is the specs/art-assets "Audio asset reuse" guarantee — the game
        /// stays playable with zero music files.
        /// </summary>
        public AudioClip ResolveClip(string trackId)
        {
            if (string.IsNullOrEmpty(trackId))
            {
                return null;
            }
            for (int i = 0; i < m_tracks.Count; i++)
            {
                TrackEntry entry = m_tracks[i];
                if (entry != null && entry.Id == trackId && entry.Clip != null)
                {
                    return entry.Clip;
                }
            }
            if (m_proceduralCache.TryGetValue(trackId, out AudioClip cached))
            {
                return cached;
            }
            AudioClip generated = SfxLibrary.ToClip(
                SfxLibrary.GenerateTrack(trackId), $"proc_{trackId}");
            m_proceduralCache[trackId] = generated;
            return generated;
        }

        private AudioClip ResolveSfxClip(SfxKind kind)
        {
            if (m_sfxClipCache.TryGetValue(kind, out AudioClip cached))
            {
                return cached;
            }
            AudioClip generated = SfxLibrary.ToClip(
                SfxLibrary.GenerateOneShot(kind), $"proc_{kind}");
            m_sfxClipCache[kind] = generated;
            return generated;
        }
    }
}