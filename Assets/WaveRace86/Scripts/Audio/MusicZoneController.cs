// Wave Race 86 — per-course BGM zones (OpenSpec task 6.3).
//
// design.md §8: "Music zones crossfade by distance/lap" — this controller owns
// the distance part: a list of radius zones, each bound to a track id, and the
// player's current zone decides which BGM plays. specs/hud-and-feedback
// "Audio system" requires the zone change to crossfade without a silent gap;
// the fade itself lives in AudioManager.PlayMusic (equal-power crossfade), so
// this controller only decides *which* track and *when* to ask for it.
//
// Zone authoring per course arrives with task 6.7 (course instantiation); the
// controller already works with zero zones by falling back to
// AudioManager.DefaultRaceTrackId, so the Race scene plays BGM from the first
// frame. The selection rule below is a pure static so the headless self-test
// can verify it without Play Mode (nearest zone within its radius wins, ties
// and out-of-range fall back — never an error).

using System.Collections.Generic;
using UnityEngine;

namespace WaveRace86
{
    /// <summary>
    /// Distance-based BGM zone driver: polls the player's position on a throttle
    /// and crossfades to the track of the zone it is inside.
    /// </summary>
    public class MusicZoneController : MonoBehaviour
    {
        /// <summary>A circular BGM zone: track id + center + radius (metres).</summary>
        [System.Serializable]
        public class MusicZone
        {
            public string TrackId = string.Empty;
            public Vector3 Center;
            public float Radius = 60f;
        }

        [SerializeField]
        private List<MusicZone> m_zones = new List<MusicZone>();

        /// <summary>Player transform; resolved by Watercraft tag when unassigned.</summary>
        [SerializeField]
        private Transform m_player;

        /// <summary>Zone re-check interval (seconds); cheap distance maths, throttled.</summary>
        [SerializeField]
        private float m_checkIntervalSeconds = 0.25f;

        /// <summary>Track played when the player is outside every zone.</summary>
        [SerializeField]
        private string m_fallbackTrackId = AudioManager.DefaultRaceTrackId;

        private string m_currentTrackId;
        private float m_nextCheckTime;

        /// <summary>
        /// Pure zone selection: the track id of the nearest zone whose radius
        /// contains <paramref name="playerPosition"/> (boundary inclusive);
        /// <paramref name="fallbackTrackId"/> when no zone matches, the list is
        /// null/empty or a zone has no track id. Zones with equal distance keep
        /// the first one (stable iteration order).
        /// </summary>
        public static string SelectTrackId(Vector3 playerPosition,
            IReadOnlyList<MusicZone> zones, string fallbackTrackId)
        {
            if (zones == null)
            {
                return fallbackTrackId;
            }

            string best = null;
            float bestDistanceSq = float.MaxValue;
            for (int i = 0; i < zones.Count; i++)
            {
                MusicZone zone = zones[i];
                if (zone == null || string.IsNullOrEmpty(zone.TrackId))
                {
                    continue;
                }
                float radius = Mathf.Max(0f, zone.Radius);
                float distanceSq = (playerPosition - zone.Center).sqrMagnitude;
                if (distanceSq <= radius * radius && distanceSq < bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    best = zone.TrackId;
                }
            }
            return best ?? fallbackTrackId;
        }

        private void Start()
        {
            if (m_player == null)
            {
                try
                {
                    GameObject watercraft = GameObject.FindGameObjectWithTag(Constants.WatercraftTag);
                    m_player = watercraft != null ? watercraft.transform : null;
                }
                catch (UnityException)
                {
                    m_player = null; // no tagged craft this frame — fall back below
                }
            }
        }

        private void Update()
        {
            if (Time.time < m_nextCheckTime)
            {
                return;
            }
            m_nextCheckTime = Time.time + m_checkIntervalSeconds;

            Vector3 position = m_player != null ? m_player.position : transform.position;
            string trackId = SelectTrackId(position, m_zones, m_fallbackTrackId);
            if (trackId == m_currentTrackId)
            {
                return;
            }
            m_currentTrackId = trackId;
            AudioManager.Instance?.PlayMusic(trackId);
        }
    }
}