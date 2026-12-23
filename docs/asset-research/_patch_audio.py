import io

p = 'Assets/Scripts/Audio/GameAudio.cs'
s = io.open(p, encoding='utf-8').read()

old_fields = """        private static AudioClip _gunshotClip;
        private static AudioClip _gunshotBoltClip;
        private static AudioClip _footstepClip;
        private static AudioClip _hitClip;
        private static AudioClip _reloadClip;
        private static AudioClip _uiClip;
        private static AudioClip _zoneWarningClip;
        private static AudioClip _windClip;
        private static AudioClip _zoneHumClip;"""

new_fields = """        private static AudioClip _gunshotClip;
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
        }"""

assert old_fields in s
s = s.replace(old_fields, new_fields)

old_ensure = """            if (_gunshotClip == null) _gunshotClip = BuildGunshot("Gunshot", 0.38f, 0.050f, 170f, 60f, 0.075f, 0.85f, 1337);
            if (_gunshotBoltClip == null) _gunshotBoltClip = BuildGunshot("GunshotBolt", 0.65f, 0.110f, 145f, 42f, 0.140f, 1.00f, 7331);
            if (_footstepClip == null) _footstepClip = BuildFootstep();
            if (_hitClip == null) _hitClip = BuildHit();
            if (_reloadClip == null) _reloadClip = BuildReload();
            if (_uiClip == null) _uiClip = BuildUi();
            if (_zoneWarningClip == null) _zoneWarningClip = BuildZoneWarning();
            if (_windClip == null) _windClip = BuildWind();
            if (_zoneHumClip == null) _zoneHumClip = BuildZoneHum();"""

new_ensure = """            _gunshotClip = ResOrSynth("gun_ar", () => BuildGunshot("Gunshot", 0.38f, 0.050f, 170f, 60f, 0.075f, 0.85f, 1337));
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
            _headshotClip = ResOrSynth("headshot", BuildHit);
            _killClip = ResOrSynth("kill_confirm", BuildHit);
            _parachuteClip = ResOrSynth("parachute", BuildFootstep);
            _planeLoopClip = ResOrSynth("plane_loop", BuildWind);
            _pickupClip = ResOrSynth("pickup", BuildReload);
            _bodyFallClip = ResOrSynth("body_fall", BuildHit);
            _jumpLandClip = ResOrSynth("jump_land", BuildFootstep);"""

assert old_ensure in s
s = s.replace(old_ensure, new_ensure)

anchor = "        public void PlayFootstep(Vector3 pos, float volume)"

extra = """        /// <summary>Surface: 0 dirt, 1 grass, 2 concrete, 3 wood.</summary>
        public void PlayFootstep(Vector3 pos, float volume, int surface)
        {
            if (!_initialized) Init();
            AudioClip clip = surface == 1 ? _stepGrassClip : surface == 2 ? _stepConcreteClip : surface == 3 ? _stepWoodClip : _footstepClip;
            PlayAt(pos, clip, volume, Random.Range(0.92f, 1.08f));
        }

        public void PlayGunshot(Vector3 pos, float volume, ushort weaponId)
        {
            if (!_initialized) Init();
            AudioClip clip = _gunshotClip;
            if (weaponId == ItemIds.Smg9) clip = _gunshotSmgClip;
            else if (weaponId == ItemIds.Pistol92) clip = _gunshotPistolClip;
            else if (weaponId == ItemIds.Bolt98) clip = _gunshotBoltClip;
            PlayAt(pos, clip, volume, Random.Range(0.95f, 1.05f));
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

"""

assert anchor in s
s = s.replace(anchor, extra + anchor, 1)

s = s.replace("        private AudioSource _zoneHumSource;",
              "        private AudioSource _zoneHumSource;\n        private AudioSource _planeSource;\n        private float _planeVolume;", 1)

old_loops = """            _windSource = CreateLoopSource("WindLoop", _windClip, _windVolume);
            _zoneHumSource = CreateLoopSource("ZoneHumLoop", _zoneHumClip, _zoneHumVolume);"""
new_loops = """            _windSource = CreateLoopSource("WindLoop", _windClip, _windVolume);
            _zoneHumSource = CreateLoopSource("ZoneHumLoop", _zoneHumClip, _zoneHumVolume);
            _planeSource = CreateLoopSource("PlaneLoop", _planeLoopClip, _planeVolume);"""
assert old_loops in s
s = s.replace(old_loops, new_loops)

io.open(p, 'w', encoding='utf-8').write(s)
print('audio patched')
