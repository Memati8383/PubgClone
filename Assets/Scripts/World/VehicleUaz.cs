using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Parked UAZ at each POI. The local player enters/exits with the Interact key (F / AL) and
    /// drives with the movement stick: y = throttle, x = steering. Local-only, no network state.
    /// </summary>
    public class VehicleUaz : MonoBehaviour
    {
        private const float MaxSpeed = 9f;
        private const float ReverseSpeed = 4f;
        private const float TurnRate = 70f;
        private const float EnterRadius = 3.4f;
        private const float HeightOffset = 0.05f;

        private const float FuelDrainPerMeter = 0.10f;

        private static bool _driving;
        private static VehicleUaz _active;

        private PlayerNet _driver;
        private float _fuel = 100f;
        private AudioSource _engine;
        private bool _fuelWarned;

        public static bool IsDriving => _driving;

        /// <summary>World-tap hook from the touch look pad.</summary>
        public void TapBy(PlayerNet lp)
        {
            if (_driving)
            {
                if (_driver == lp) ExitDriver();
                return;
            }
            if (lp == null || !lp.IsAlive) return;
            if ((lp.transform.position - transform.position).sqrMagnitude <= EnterRadius * EnterRadius * 2.2f)
            {
                _driving = true;
                _active = this;
                _driver = lp;
            }
        }

        public static void SpawnAll(Transform parent, List<PoiInfo> pois, System.Func<float, float, float> sampleHeight)
        {
            var cfg = VisualConfig.Load();
            if (cfg == null || cfg.vehicleUazModel == null || pois == null) return;

            for (int i = 0; i < pois.Count; i++)
            {
                PoiInfo poi = pois[i];
                // Park at ~0.65 of the POI radius, offset from the building spiral.
                float angle = i * 1.7f + 0.6f;
                float r = poi.Radius * 0.65f;
                float x = poi.Center.x + Mathf.Cos(angle) * r;
                float z = poi.Center.z + Mathf.Sin(angle) * r;
                float y = sampleHeight != null ? sampleHeight(x, z) : poi.Center.y;

                var go = Object.Instantiate(cfg.vehicleUazModel, parent);
                go.name = "VehicleUaz_" + i;
                go.transform.position = new Vector3(x, y + HeightOffset, z);
                go.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, 0f);
                go.layer = GameInfo.LayerWorld;

                // Tap target: the visual is collider-free, so give the car one trigger box.
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3(0f, 1.0f, 0f);
                box.size = new Vector3(2.1f, 2.1f, 4.5f);

                go.AddComponent<VehicleUaz>();
            }
        }

        private void Awake()
        {
            // Simple engine loop: low sine + noise, pitch follows speed.
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.loop = true;
            _engine.spatialBlend = 1f;
            _engine.minDistance = 3f;
            _engine.maxDistance = 40f;
            _engine.volume = 0f;
            _engine.clip = BuildEngineClip();
            _engine.Play();
        }

        private static AudioClip BuildEngineClip()
        {
            int n = 22050;
            var data = new float[n];
            var rng = new System.Random(4242);
            for (int i = 0; i < n; i++)
            {
                float t = i / 22050f;
                data[i] = Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.5f
                        + Mathf.Sin(2f * Mathf.PI * 96f * t) * 0.2f
                        + (float)(rng.NextDouble() * 2 - 1) * 0.08f;
            }
            var clip = AudioClip.Create("uaz_engine", n, 1, 22050, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void Update()
        {
            var d = MatchDirector.Instance;
            var lp = d != null ? d.LocalPlayer : null;
            if (lp == null || !lp.IsOwner || lp.IsBot.Value || !lp.IsAlive)
            {
                if (_driver != null) ExitDriver();
                return;
            }

            if (!_driving)
            {
                float sq = (lp.transform.position - transform.position).sqrMagnitude;
                if (sq <= EnterRadius * EnterRadius && InputHub.InteractPressed)
                {
                    _driving = true;
                    _active = this;
                    _driver = lp;
                }
                return;
            }

            if (_driver != lp || InputHub.InteractPressed)
            {
                ExitDriver();
                return;
            }

            float throttle = InputHub.Move.y;
            float steer = InputHub.Move.x;
            float speed = throttle >= 0f ? throttle * MaxSpeed : throttle * ReverseSpeed;

            if (_fuel <= 0f)
            {
                speed = 0f;
                if (!_fuelWarned) { _fuelWarned = true; HudSignals.Say("YAKIT BİTTİ"); }
            }
            else
            {
                _fuel = Mathf.Max(0f, _fuel - Mathf.Abs(speed) * Time.deltaTime * FuelDrainPerMeter);
            }

            if (_engine != null)
            {
                _engine.pitch = 0.7f + Mathf.Abs(speed) * 0.06f;
                _engine.volume = Mathf.MoveTowards(_engine.volume, Mathf.Abs(throttle) > 0.05f ? 0.55f : 0.18f, Time.deltaTime * 2f);
            }

            transform.Rotate(0f, steer * TurnRate * Time.deltaTime, 0f, Space.World);

            Vector3 pos = transform.position + transform.forward * (speed * Time.deltaTime);
            float ground = IslandGenerator.Instance != null
                ? IslandGenerator.Instance.SampleHeight(pos.x, pos.z)
                : transform.position.y;
            pos.y = ground + HeightOffset;
            transform.position = pos;

            Vector3 seat = transform.position + transform.right * 0.42f + Vector3.up * 0.25f;
            if (lp.Motor != null) lp.Motor.Teleport(seat, transform.eulerAngles.y);
        }

        private void ExitDriver()
        {
            if (_engine != null) _engine.volume = 0f;
            var driver = _driver;
            _driver = null;
            if (_driving && _active == this) { _driving = false; _active = null; }
            if (driver != null && driver.Motor != null)
            {
                Vector3 side = transform.position - transform.right * 1.6f;
                float ground = IslandGenerator.Instance != null
                    ? IslandGenerator.Instance.SampleHeight(side.x, side.z)
                    : side.y;
                side.y = ground + 1.1f;
                driver.Motor.Teleport(side, transform.eulerAngles.y);
            }
        }

        private void OnDestroy()
        {
            if (_active == this) { _driving = false; _active = null; _driver = null; }
        }
    }
}
