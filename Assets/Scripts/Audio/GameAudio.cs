using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Central sound player. Every clip is synthesised at runtime (no wav/mp3 assets),
    /// one-shot 3D sounds run through a fixed pooled AudioSource ring, and wind / zone hum
    /// are two dedicated looping 2D sources.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const int PoolSize = 10;
        private const float PoolMinDistance = 1.5f;
        private const float PoolMaxDistance = 120f;

        // Listener-distance audibility: full volume inside 60 m, linear taper to 25% at 120 m, silent past it.
        private const float HearFullDistance = 60f;
        private const float HearMaxDistance = 120f;
        private const float HearFarScale = 0.25f;

        // Separate pool for far-off gunfire: 250 m reach, fixed 0.25 volume and 0.7 pitch.
        private const int DistantPoolSize = 4;
        private const float DistantMinDistance = 10f;
        private const float DistantMaxDistance = 250f;
        private const float DistantVolume = 0.25f;
        private const float DistantPitch = 0.7f;

        public static GameAudio Instance { get; private set; }

        private static AudioClip _gunshotClip;
        private static AudioClip _gunshotSmgClip;
        private static AudioClip _gunshotPistolClip;
        private static AudioClip _gunshotBoltClip;
        private static AudioClip _footstepClip;
        private static AudioClip _stepGrassClip;
        private static AudioClip _stepConcreteClip;
        private static AudioClip _stepWoodClip;
        private static AudioClip _hitClip;
        private static AudioClip _reloadClip;
        private static AudioClip _reloadSmgClip;
        private static AudioClip _reloadPistolClip;
        private static AudioClip _reloadBoltClip;
        private static AudioClip _uiClip;
        private static AudioClip _zoneWarningClip;
        private static AudioClip _windClip;
        private static AudioClip _zoneHumClip;
        private static AudioClip _hitmarkerClip;
        private static AudioClip _armorClip;
        private static AudioClip _headshotClip;
        private static AudioClip _killClip;
        private static AudioClip _parachuteClip;
        private static AudioClip _planeLoopClip;
        private static AudioClip _pickupClip;
        private static AudioClip _bodyFallClip;
        private static AudioClip _jumpLandClip;

        private static readonly Dictionary<string, AudioClip> _bank = new Dictionary<string, AudioClip>();

        /// <summary>Asset first (Audio/*.wav under Resources), synthesiser as the fallback.</summary>
        private static AudioClip ResOrSynth(string name, System.Func<AudioClip> synth)
        {
            if (_bank.TryGetValue(name, out AudioClip cached) && cached != null) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) clip = synth();
            _bank[name] = clip;
            return clip;
        }

        private readonly List<AudioSource> _pool = new List<AudioSource>(PoolSize);
        private readonly List<AudioSource> _distantPool = new List<AudioSource>(DistantPoolSize);
        private int _poolCursor;
        private int _distantCursor;
        private AudioSource _oneShot2D;
        private Transform _listenerTf;
        private AudioSource _windSource;
        private AudioSource _zoneHumSource;
        private AudioSource _planeSource;
        private float _planeVolume;
        private float _windVolume;
        private float _zoneHumVolume;
        private bool _initialized;

        /// <summary>Find the scene's GameAudio or create one. Safe to call every frame.</summary>
        public static void Ensure()
        {
            if (Instance != null) return;

            var existing = Object.FindAnyObjectByType<GameAudio>();
            if (existing != null)
            {
                Instance = existing;
                existing.Init();
                return;
            }

            var go = new GameObject("GameAudio");
            go.AddComponent<GameAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Init();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayGunshot(Vector3 pos, float volume, bool isBolt)
        {
            if (!_initialized) Init();
            float gain = DistanceGain(pos, volume);
            if (gain <= 0f) return;
            AudioClip clip = isBolt ? _gunshotBoltClip : _gunshotClip;
            float pitch = isBolt ? Random.Range(0.94f, 1.02f) : Random.Range(0.95f, 1.05f);
            PlayAt(pos, clip, gain, pitch);
        }

        /// <summary>Far gunfire: same shot clip, thin and dull, through a 250 m pool.</summary>
        public void PlayDistantGunshot(Vector3 pos)
        {
            if (!_initialized) Init();
            if (_distantPool.Count == 0 || _gunshotClip == null) return;

            AudioSource src = _distantPool[_distantCursor];
            _distantCursor++;
            if (_distantCursor >= _distantPool.Count) _distantCursor = 0;

            src.transform.position = pos;
            if (src.clip != _gunshotClip) src.clip = _gunshotClip;
            src.volume = DistantVolume;
            src.pitch = DistantPitch;
            src.Play();
        }

        /// <summary>Surface: 0 dirt, 1 grass, 2 concrete, 3 wood.</summary>
        public void PlayFootstep(Vector3 pos, float volume, int surface)
        {
            if (!_initialized) Init();
            AudioClip clip = surface == 1 ? _stepGrassClip : surface == 2 ? _stepConcreteClip : surface == 3 ? _stepWoodClip : _footstepClip;
            PlayAt(pos, clip, volume, Random.Range(0.92f, 1.08f));
        }

        public void PlayGunshot(Vector3 pos, float volume, ushort weaponId)
        {
            if (!_initialized) Init();
            float gain = DistanceGain(pos, volume);
            if (gain <= 0f) return;
            AudioClip clip = _gunshotClip;
            if (weaponId == ItemIds.Smg9) clip = _gunshotSmgClip;
            else if (weaponId == ItemIds.Pistol92) clip = _gunshotPistolClip;
            else if (weaponId == ItemIds.Bolt98) clip = _gunshotBoltClip;
            PlayAt(pos, clip, gain, Random.Range(0.95f, 1.05f));
        }

        public void PlayReload(Vector3 pos, ushort weaponId)
        {
            if (!_initialized) Init();
            AudioClip clip = _reloadClip;
            if (weaponId == ItemIds.Smg9) clip = _reloadSmgClip;
            else if (weaponId == ItemIds.Pistol92) clip = _reloadPistolClip;
            else if (weaponId == ItemIds.Bolt98) clip = _reloadBoltClip;
            PlayAt(pos, clip, 0.85f, Random.Range(0.97f, 1.03f));
        }

        /// <summary>Short metallic ping when a round hits armour instead of flesh.</summary>
        public void PlayArmorHit(Vector3 pos)
        {
            if (!_initialized) Init();
            float gain = DistanceGain(pos, 0.9f);
            if (gain <= 0f) return;
            PlayAt(pos, _armorClip, gain, Random.Range(0.96f, 1.04f));
        }

        public void PlayHitmarker()
        {
            if (!_initialized) Init();
            if (_oneShot2D != null && _hitmarkerClip != null) _oneShot2D.PlayOneShot(_hitmarkerClip, 0.6f);
        }

        public void PlayHeadshot(Vector3 pos)
        {
            if (!_initialized) Init();
            PlayAt(pos, _headshotClip, 0.9f, 1f);
        }

        public void PlayKillConfirm()
        {
            if (!_initialized) Init();
            if (_oneShot2D != null && _killClip != null) _oneShot2D.PlayOneShot(_killClip, 0.7f);
        }

        public void PlayParachute(Vector3 pos)
        {
            if (!_initialized) Init();
            PlayAt(pos, _parachuteClip, 0.9f, 1f);
        }

        public void PlayPickup(Vector3 pos)
        {
            if (!_initialized) Init();
            PlayAt(pos, _pickupClip, 0.7f, Random.Range(0.95f, 1.05f));
        }

        public void PlayLand(Vector3 pos)
        {
            if (!_initialized) Init();
            PlayAt(pos, _jumpLandClip, 0.6f, Random.Range(0.95f, 1.05f));
        }

        public void PlayBodyFall(Vector3 pos)
        {
            if (!_initialized) Init();
            PlayAt(pos, _bodyFallClip, 0.8f, Random.Range(0.95f, 1.05f));
        }

        public void SetPlaneVolume(float v01)
        {
            if (!_initialized) Init();
            _planeVolume = Mathf.Clamp01(v01);
            if (_planeSource != null) _planeSource.volume = _planeVolume;
        }

        public void PlayFootstep(Vector3 pos, float volume)
        {
            if (!_initialized) Init();
            float gain = DistanceGain(pos, volume);
            if (gain <= 0f) return;
            PlayAt(pos, _footstepClip, gain, Random.Range(0.92f, 1.08f));
        }

        public void PlayHit(Vector3 pos)
        {
            if (!_initialized) Init();
            float gain = DistanceGain(pos, 0.9f);
            if (gain <= 0f) return;
            PlayAt(pos, _hitClip, gain, Random.Range(0.95f, 1.05f));
        }

        /// <summary>0 past 120 m, untouched under 60 m, linear down to 25% at 120 m.</summary>
        private float DistanceGain(Vector3 pos, float volume)
        {
            if (_listenerTf == null || !_listenerTf.gameObject.activeInHierarchy)
            {
                AudioListener listener = Object.FindAnyObjectByType<AudioListener>();
                if (listener != null) _listenerTf = listener.transform;
            }
            Vector3 listenerPos = _listenerTf != null ? _listenerTf.position : Vector3.zero;
            float dist = Vector3.Distance(listenerPos, pos);
            if (dist > HearMaxDistance) return 0f;
            if (dist <= HearFullDistance) return volume;
            float t = (dist - HearFullDistance) / (HearMaxDistance - HearFullDistance);
            return volume * Mathf.Lerp(1f, HearFarScale, t);
        }

        public void PlayReload(Vector3 pos)
        {
            if (!_initialized) Init();
            PlayAt(pos, _reloadClip, 0.85f, Random.Range(0.97f, 1.03f));
        }

        public void PlayUi()
        {
            if (!_initialized) Init();
            if (_oneShot2D != null && _uiClip != null) _oneShot2D.PlayOneShot(_uiClip, 0.7f);
        }

        public void PlayZoneWarning()
        {
            if (!_initialized) Init();
            if (_oneShot2D != null && _zoneWarningClip != null) _oneShot2D.PlayOneShot(_zoneWarningClip, 0.85f);
        }

        public void SetWindVolume(float v01)
        {
            _windVolume = Mathf.Clamp01(v01);
            if (_windSource != null) _windSource.volume = _windVolume;
        }

        public void SetZoneHumVolume(float v01)
        {
            _zoneHumVolume = Mathf.Clamp01(v01);
            if (_zoneHumSource != null) _zoneHumSource.volume = _zoneHumVolume;
        }

        private void Init()
        {
            if (_initialized) return;
            _initialized = true;

            EnsureClips();
            BuildPool();
            BuildDistantPool();
            BuildOneShotAndLoops();
        }

        private void BuildPool()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                var child = new GameObject("Pooled3D_" + i);
                child.transform.SetParent(transform, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = PoolMinDistance;
                src.maxDistance = PoolMaxDistance;
                src.dopplerLevel = 0f;
                src.volume = 1f;
                _pool.Add(src);
            }
        }

        private void BuildDistantPool()
        {
            for (int i = 0; i < DistantPoolSize; i++)
            {
                var child = new GameObject("DistantPooled3D_" + i);
                child.transform.SetParent(transform, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = DistantMinDistance;
                src.maxDistance = DistantMaxDistance;
                src.dopplerLevel = 0f;
                src.volume = 1f;
                _distantPool.Add(src);
            }
        }

        private void BuildOneShotAndLoops()
        {
            var oneShotGo = new GameObject("OneShot2D");
            oneShotGo.transform.SetParent(transform, false);
            _oneShot2D = oneShotGo.AddComponent<AudioSource>();
            _oneShot2D.playOnAwake = false;
            _oneShot2D.loop = false;
            _oneShot2D.spatialBlend = 0f;
            _oneShot2D.volume = 1f;

            _windSource = CreateLoopSource("WindLoop", _windClip, _windVolume);
            _zoneHumSource = CreateLoopSource("ZoneHumLoop", _zoneHumClip, _zoneHumVolume);
            _planeSource = CreateLoopSource("PlaneLoop", _planeLoopClip, _planeVolume);
        }

        private AudioSource CreateLoopSource(string name, AudioClip clip, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            if (clip != null) src.Play();
            return src;
        }

        private void PlayAt(Vector3 pos, AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _pool.Count == 0) return;
            float v = Mathf.Clamp01(volume);
            if (v <= 0f) return;

            // Ring buffer: the next slot is always the oldest started source.
            var src = _pool[_poolCursor];
            _poolCursor++;
            if (_poolCursor >= _pool.Count) _poolCursor = 0;

            src.transform.position = pos;
            if (src.clip != clip) src.clip = clip;
            src.volume = v;
            src.pitch = pitch;
            src.Play();
        }

        // ---------------------------------------------------------------- clip cache

        private static void EnsureClips()
        {
            _gunshotClip = ResOrSynth("gun_ar", () => BuildGunshot("Gunshot", 0.38f, 0.050f, 170f, 60f, 0.075f, 0.85f, 1337));
            _gunshotSmgClip = ResOrSynth("gun_smg", () => BuildGunshot("GunshotSmg", 0.30f, 0.040f, 190f, 70f, 0.055f, 0.75f, 2221));
            _gunshotPistolClip = ResOrSynth("gun_pistol", () => BuildGunshot("GunshotPistol", 0.32f, 0.042f, 185f, 68f, 0.060f, 0.78f, 3331));
            _gunshotBoltClip = ResOrSynth("gun_bolt", () => BuildGunshot("GunshotBolt", 0.65f, 0.110f, 145f, 42f, 0.140f, 1.00f, 7331));
            _footstepClip = ResOrSynth("step_dirt", BuildFootstep);
            _stepGrassClip = ResOrSynth("step_grass", BuildFootstep);
            _stepConcreteClip = ResOrSynth("step_concrete", BuildFootstep);
            _stepWoodClip = ResOrSynth("step_wood", BuildFootstep);
            _hitClip = ResOrSynth("hit_body", BuildHit);
            _reloadClip = ResOrSynth("reload_ar", BuildReload);
            _reloadSmgClip = ResOrSynth("reload_smg", BuildReload);
            _reloadPistolClip = ResOrSynth("reload_pistol", BuildReload);
            _reloadBoltClip = ResOrSynth("reload_bolt", BuildReload);
            _uiClip = ResOrSynth("ui_click", BuildUi);
            _zoneWarningClip = ResOrSynth("zone_warn", BuildZoneWarning);
            _windClip = ResOrSynth("wind", BuildWind);
            _zoneHumClip = ResOrSynth("zone_hum", BuildZoneHum);
            _hitmarkerClip = ResOrSynth("hitmarker", BuildUi);
            _armorClip = ResOrSynth("hit_armor", BuildArmor);
            _headshotClip = ResOrSynth("headshot", BuildHit);
            _killClip = ResOrSynth("kill_confirm", BuildHit);
            _parachuteClip = ResOrSynth("parachute", BuildFootstep);
            _planeLoopClip = ResOrSynth("plane_loop", BuildWind);
            _pickupClip = ResOrSynth("pickup", BuildReload);
            _bodyFallClip = ResOrSynth("body_fall", BuildHit);
            _jumpLandClip = ResOrSynth("jump_land", BuildFootstep);
        }

        // ---------------------------------------------------------------- synthesis

        private static AudioClip BuildGunshot(string name, float duration, float noiseTau,
            float thumpStart, float thumpEnd, float thumpTau, float thumpAmp, int seed)
        {
            int n = (int)(duration * SampleRate);
            var data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            float phase = 0f;
            float sweepTime = duration * 0.5f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.35f * (white - lp);

                float noiseEnv = Mathf.Exp(-t / noiseTau);
                float crackEnv = Mathf.Exp(-t / 0.004f);

                float freq = Mathf.Lerp(thumpStart, thumpEnd, Mathf.Clamp01(t / sweepTime));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t / thumpTau) * thumpAmp;

                data[i] = lp * noiseEnv * 0.9f + white * crackEnv * 0.5f * thumpAmp + thump;
            }

            Normalize(data, 0.95f);
            FadeEdges(data, 32, 256);
            return MakeClip(name, data);
        }

        private static AudioClip BuildFootstep()
        {
            int n = (int)(0.14f * SampleRate);
            var data = new float[n];
            var rng = new System.Random(4242);
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.30f * (white - lp);
                phase += 2f * Mathf.PI * 150f / SampleRate;
                data[i] = lp * Mathf.Exp(-t / 0.020f) * 1.1f
                        + Mathf.Sin(phase) * Mathf.Exp(-t / 0.012f) * 0.45f;
            }

            Normalize(data, 0.80f);
            FadeEdges(data, 16, 128);
            return MakeClip("Footstep", data);
        }

        private static AudioClip BuildArmor()
        {
            int n = (int)(0.22f * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float ping = Mathf.Sin(2f * Mathf.PI * 2050f * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * 3100f * t) * 0.35f
                           + Mathf.Sin(2f * Mathf.PI * 1420f * t) * 0.40f;
                data[i] = ping * Mathf.Exp(-t / 0.045f);
            }
            Normalize(data, 0.85f);
            FadeEdges(data, 12, 200);
            return MakeClip("ArmorHit", data);
        }

        private static AudioClip BuildHit()
        {
            int n = (int)(0.26f * SampleRate);
            var data = new float[n];
            var rng = new System.Random(9001);
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.18f * (white - lp);
                phase += 2f * Mathf.PI * 92f / SampleRate;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t / 0.060f)
                        + lp * Mathf.Exp(-t / 0.012f) * 0.50f;
            }

            Normalize(data, 0.90f);
            FadeEdges(data, 16, 256);
            return MakeClip("Hit", data);
        }

        private static AudioClip BuildReload()
        {
            const float duration = 0.56f;
            int n = (int)(duration * SampleRate);
            var data = new float[n];
            var rng = new System.Random(555);
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.25f * (white - lp);

                float sample = Click(t, 0.02f, 1250f, white);

                if (t >= 0.10f && t <= 0.26f)
                {
                    float u = (t - 0.10f) / 0.16f;
                    sample += lp * Mathf.Sin(Mathf.PI * u) * 0.25f;
                }

                sample += Click(t, 0.34f, 880f, white);
                data[i] = sample;
            }

            Normalize(data, 0.85f);
            FadeEdges(data, 16, 256);
            return MakeClip("Reload", data);
        }

        private static float Click(float t, float start, float freq, float white)
        {
            float local = t - start;
            if (local < 0f || local > 0.05f) return 0f;
            float env = Mathf.Exp(-local / 0.007f);
            return white * env * 0.55f
                 + Mathf.Sin(2f * Mathf.PI * freq * local) * Mathf.Exp(-local / 0.011f) * 0.60f;
        }

        private static AudioClip BuildUi()
        {
            int n = (int)(0.10f * SampleRate);
            var data = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t / 0.035f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 880f * t)
                         + 0.25f * Mathf.Sin(2f * Mathf.PI * 1760f * t)) * env;
            }

            Normalize(data, 0.55f);
            FadeEdges(data, 32, 128);
            return MakeClip("UiClick", data);
        }

        private static AudioClip BuildZoneWarning()
        {
            const float duration = 0.66f;
            int n = (int)(duration * SampleRate);
            var data = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = WarningTone(t, 0.00f, 0.28f, 660f)
                        + WarningTone(t, 0.34f, 0.28f, 440f);
            }

            Normalize(data, 0.65f);
            FadeEdges(data, 16, 128);
            return MakeClip("ZoneWarning", data);
        }

        private static float WarningTone(float t, float start, float length, float freq)
        {
            float local = t - start;
            if (local < 0f || local > length) return 0f;
            float window = Mathf.Sin(Mathf.PI * local / length);
            return (Mathf.Sin(2f * Mathf.PI * freq * local)
                  + 0.30f * Mathf.Sin(2f * Mathf.PI * freq * 2f * local)) * window * 0.7f;
        }

        private static AudioClip BuildWind()
        {
            const int fade = 4410;
            const int len = SampleRate * 5 / 2; // 2.5 s loop
            int total = len + fade;
            var raw = new float[total];
            var rng = new System.Random(2025);
            float lp = 0f;
            float lp2 = 0f;

            for (int i = 0; i < total; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.045f * (white - lp);
                lp2 += 0.020f * (lp - lp2);
                raw[i] = lp2 * 6f + lp * 1.5f;
            }

            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float s = raw[i];
                if (i < fade)
                {
                    // Crossfade the extra tail into the head so the loop point is seamless.
                    float a = i / (float)fade;
                    s = raw[i] * a + raw[len + i] * (1f - a);
                }
                float lfo = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 3f * i / len);
                data[i] = s * lfo;
            }

            Normalize(data, 0.70f);
            return MakeClip("WindLoop", data);
        }

        private static AudioClip BuildZoneHum()
        {
            const float duration = 2.0f;
            int n = (int)(duration * SampleRate);
            var data = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                // All partial frequencies complete an integer number of cycles in 2 s.
                float drone = 0.45f * Mathf.Sin(2f * Mathf.PI * 55f * t)
                            + 0.25f * Mathf.Sin(2f * Mathf.PI * 110f * t + 0.6f)
                            + 0.12f * Mathf.Sin(2f * Mathf.PI * 165f * t + 1.1f);
                float trem = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                data[i] = drone * trem;
            }

            Normalize(data, 0.60f);
            return MakeClip("ZoneHumLoop", data);
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float a = Mathf.Abs(data[i]);
                if (a > max) max = a;
            }
            if (max < 1e-6f) return;
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }

        private static void FadeEdges(float[] data, int fadeIn, int fadeOut)
        {
            int n = data.Length;
            int fin = Mathf.Min(fadeIn, n);
            for (int i = 0; i < fin; i++) data[i] *= i / (float)fin;

            int fout = Mathf.Min(fadeOut, n);
            for (int i = 0; i < fout; i++) data[n - 1 - i] *= i / (float)fout;
        }
    }
}
