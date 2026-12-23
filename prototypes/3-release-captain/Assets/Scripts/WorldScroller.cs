using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>
    /// The cockpit never moves. Instead the world slides past, sinks and tilts,
    /// which keeps the controls steady and the numbers small.
    /// </summary>
    public class WorldScroller : MonoBehaviour
    {
        public FlightDirector director;
        [Tooltip("Placed at the pilot's eye. Tilts the whole landscape.")]
        public Transform tiltPivot;
        [Tooltip("Moves down as we climb. Parent of tiles, airport and fair-weather clouds.")]
        public Transform ground;
        public Transform[] tiles;
        public float tileLength = 4000f;
        public Transform airport;
        public CabinAmbience ambience;
        public Transform[] fairClouds;
        public Transform[] stormClouds;
        public float eyeHeight = 4.4f;
        public Vector2 fairCloudRange = new Vector2(-1500f, 9000f);
        public Vector2 stormCloudRange = new Vector2(20f, 900f);

        static readonly int HazeId = Shader.PropertyToID("_RC_Haze");
        static readonly int StormId = Shader.PropertyToID("_RC_Storm");
        static readonly int GroundYId = Shader.PropertyToID("_RC_GroundY");

        float scrolled, pitch, roll, storm;

        void OnDisable()
        {
            // Leave the editor's scene view clear when play stops.
            Shader.SetGlobalFloat(HazeId, 0);
            Shader.SetGlobalFloat(StormId, 0);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime, speed = director.GroundSpeed, alt = director.AltitudeMeters;
            float turbulence = director.Service.Turbulence;
            float airborne = Mathf.Clamp01(alt / 30f);

            // Tilt: nose up in a climb, nose slightly down on the way in, wandering roll in rough air.
            float rate = director.Phase == FlightPhase.Report ? 0f : director.Service.changeRate;
            float wantedPitch = airborne * Mathf.Clamp(rate, -3.5f, 5f) * (rate > 0 ? 1.1f : 0.55f);
            float wantedRoll = airborne * ((Mathf.PerlinNoise(Time.time * 0.13f, 5f) - 0.5f) * 3f
                             + (Mathf.PerlinNoise(Time.time * 0.6f, 8f) - 0.5f) * 14f * turbulence);
            float k = 1f - Mathf.Exp(-dt * 1.6f);
            pitch = Mathf.Lerp(pitch, wantedPitch, k);
            roll = Mathf.Lerp(roll, wantedRoll, k);
            tiltPivot.localRotation = Quaternion.Euler(pitch, 0, roll);

            ground.localPosition = new Vector3(0, -eyeHeight - alt, 0);

            float move = speed * dt;
            scrolled = Mathf.Repeat(scrolled + move, tileLength);
            for (int i = 0; i < tiles.Length; i++)
                tiles[i].localPosition = new Vector3(0, 0, (i - 1) * tileLength - scrolled);

            airport.localPosition = new Vector3(0, 0, director.AirportZ);
            bool show = director.AirportZ > -4500f && director.AirportZ < 9000f;
            if (airport.gameObject.activeSelf != show) airport.gameObject.SetActive(show);

            Scroll(fairClouds, move * 0.9f, fairCloudRange);
            Scroll(stormClouds, Mathf.Max(speed, 60f * airborne) * dt * 1.2f, stormCloudRange);

            storm = Mathf.Lerp(storm, turbulence * airborne, 1f - Mathf.Exp(-dt * 0.8f));
            Shader.SetGlobalFloat(StormId, Mathf.Clamp01(storm * 1.6f));
            Shader.SetGlobalFloat(HazeId, Mathf.Clamp01(storm * 1.1f));
            ambience.Apply(Mathf.Clamp01(storm * 1.3f));
            Shader.SetGlobalFloat(GroundYId, -eyeHeight - alt + tiltPivot.position.y);

            SoundBoard.SetFlight(Mathf.Clamp01(speed / 110f), director.Service.rollout / 100f, turbulence);
        }

        static void Scroll(Transform[] items, float move, Vector2 range)
        {
            foreach (var t in items)
            {
                var p = t.localPosition;
                p.z -= move;
                if (p.z < range.x) p.z += range.y - range.x;
                t.localPosition = p;
            }
        }
    }
}
