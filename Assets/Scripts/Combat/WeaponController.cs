using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Local-owner weapon driver: fire rate, magazine, reload, recoil and ADS. The server keeps
    /// the ammo numbers in PlayerInventory; this only asks, never decides.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        private PlayerNet _player;
        private PlayerInventory _inv;
        private PlayerMotor _motor;
        private PlayerCamera _cam;

        private float _cooldown;
        private float _reloadTimer;
        private float _lastFireTime = -10f;
        private float _spread;
        private GameObject _visual;
        private ushort _visualWeapon;
        private bool _visualFirstPerson;
        private Transform _muzzle;
        private Vector3 _baseScale = Vector3.one;

        public float CurrentSpread => _spread;
        public bool IsReloading => _reloadTimer > 0f;
        public bool IsFiring => Time.time - _lastFireTime < 0.18f;
        /// <summary>Weapon visual root for other systems (left-hand IK, muzzle-based effects).</summary>
        public Transform VisualTransform => _visual != null ? _visual.transform : null;

        private void Awake()
        {
            _player = GetComponent<PlayerNet>();
            _inv = GetComponent<PlayerInventory>();
            _motor = GetComponent<PlayerMotor>();
            _cam = GetComponent<PlayerCamera>();
        }

        private Transform _hand;

        /// <summary>Weapon glued to the right hand bone for every peer; local aim follows the camera.</summary>
        private void LateUpdate()
        {
            if (_visual == null || _player == null || !_player.IsSpawned) return;
            bool local = IsLocalPlayer();
            if (local && _cam != null && _cam.FirstPerson) return;

            if (_hand == null) _hand = FindHand();

            if (local && _cam != null)
            {
                if (_hand == null) return;
                _visual.transform.position = _hand.position;
                _visual.transform.rotation = _cam.AimRotation;
                return;
            }

            // Remote body: hand bone when the rig has one, otherwise a chest-height fallback so
            // the gun never floats at the feet.
            Vector3 fallback = transform.position + Vector3.up * 1.20f + transform.forward * 0.28f;
            _visual.transform.position = _hand != null ? _hand.position : fallback;
            _visual.transform.rotation = transform.rotation;
        }

        private Transform FindHand()
        {
            var visual = GetComponent<CharacterVisual>();
            Transform root = visual != null ? visual.transform : transform;
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name.ToLowerInvariant();
                if (n.Contains("righthand") && !n.Contains("index") && !n.Contains("middle") && !n.Contains("pinky") && !n.Contains("ring") && !n.Contains("thumb"))
                    return all[i];
            }
            return null;
        }

        private void Update()
        {
            TickFlashPool();
            if (!IsLocalPlayer())
            {
                TickRemoteVisual();
                return;
            }
            if (_player == null || !_player.IsAlive)
            {
                if (_cam != null) _cam.AdsFovOverride = -1f;
                return;
            }
            // No shooting/reloading in the air or while downed.
            if (_player.Deploy.Value != PlayerFlight.ModeGround || _player.Down.Value)
            {
                if (_cam != null) { _cam.IsAiming = false; _cam.AdsFovOverride = -1f; }
                if (_motor != null) _motor.IsAds = false;
                return;
            }

            RefreshVisual();

            var def = Items.Get(_inv.ActiveWeaponId);
            if (def == null)
            {
                _cam.IsAiming = false;
                _motor.IsAds = false;
                _cam.AdsFovOverride = -1f;
                return;
            }

            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            if (_reloadTimer > 0f)
            {
                _reloadTimer -= Time.deltaTime;
                if (_reloadTimer <= 0f) CompleteReload(def);
            }

            bool ads = InputHub.AdsHeld && !IsReloading;
            _cam.IsAiming = ads;
            _motor.IsAds = ads;
            _cam.AdsFovOverride = ads && _inv.ActiveWeaponId == ItemIds.Bolt98 ? 28f : -1f;

            _spread = Mathf.MoveTowards(_spread, ads ? def.SpreadDeg * 0.35f : def.SpreadDeg, Time.deltaTime * (ads ? 9f : 6f));

            if (InputHub.ReloadPressed && !IsReloading && _inv.ActiveMag < def.MagSize) StartReload(def);
            if (InputHub.DropPressed) _inv.SwitchSlotServerRpc();

            bool wantFire = def.Auto ? InputHub.FireHeld : InputHub.FirePressed;
            if (wantFire && !IsReloading && _cooldown <= 0f)
            {
                if (_inv.ActiveMag > 0) Fire(def);
                else StartReload(def);
            }
        }

        // Bots are host-owned as well, so IsOwner alone would let the local input drive them.
        private bool IsLocalPlayer() => _player != null && _player.IsSpawned && _player.IsOwner && !_player.IsBot.Value;

        private void RefreshVisual()
        {
            ushort id = _inv.ActiveWeaponId;
            bool firstPerson = _cam != null && _cam.FirstPerson;
            bool unchanged = id == _visualWeapon && firstPerson == _visualFirstPerson
                && (id == ItemIds.None ? _visual == null : _visual != null);
            if (unchanged) return;

            if (id != _visualWeapon) _reloadTimer = 0f;   // switching weapons cancels an in-flight reload
            _visualWeapon = id;
            _visualFirstPerson = firstPerson;

            if (_visual != null) Destroy(_visual);
            _visual = null;
            _muzzle = null;
            if (id == ItemIds.None) return;

            Transform hold = firstPerson && _cam.Cam != null ? _cam.Cam.transform : transform;
            Vector3 localPos = firstPerson ? new Vector3(0.22f, -0.22f, 0.45f) : Vector3.zero;
            _visual = PlaceholderArt.BuildWeaponVisual(id, hold, localPos, Quaternion.identity);
            if (_visual != null)
            {
                // Prefab root scale carries the normalisation from ArtWiring — never overwrite it.
                _baseScale = _visual.transform.localScale;
                _visual.transform.localPosition = localPos;
                _visual.transform.localRotation = firstPerson ? Quaternion.Euler(2f, -4f, 0f) : Quaternion.identity;
                _visual.transform.localScale = _baseScale * (firstPerson ? 0.62f : 1f);
                _muzzle = FindDeep(_visual.transform, "Muzzle") ?? _visual.transform;
            }
        }

        /// <summary>Third-person weapon for bodies this client does not own (other players and bots).</summary>
        private void TickRemoteVisual()
        {
            if (_inv == null || _player == null || !_player.IsSpawned) return;

            if (!_player.IsAlive || _player.Deploy.Value != PlayerFlight.ModeGround)
            {
                if (_visual != null) Destroy(_visual);
                _visual = null;
                _muzzle = null;
                _visualWeapon = ItemIds.None;
                return;
            }

            ushort id = _inv.ActiveWeaponId;
            if (id == _visualWeapon) return;
            _visualWeapon = id;

            if (_visual != null) Destroy(_visual);
            _visual = null;
            _muzzle = null;
            if (id == ItemIds.None) return;

            _visual = PlaceholderArt.BuildWeaponVisual(id, transform, Vector3.zero, Quaternion.identity);
            if (_visual != null)
            {
                _baseScale = _visual.transform.localScale;
                _visual.transform.localPosition = Vector3.zero;
                _visual.transform.localRotation = Quaternion.identity;
                _visual.transform.localScale = _baseScale;
                _muzzle = FindDeep(_visual.transform, "Muzzle") ?? _visual.transform;
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private void StartReload(ItemDef def)
        {
            if (def == null) return;
            if (_inv.AmmoFor(def.AmmoId) <= 0 && _inv.ActiveMag > 0) return;
            _reloadTimer = def.ReloadSeconds;
            GameAudio.Ensure();
            if (GameAudio.Instance != null) GameAudio.Instance.PlayReload(transform.position, def.Id);
        }

        private void CompleteReload(ItemDef def)
        {
            int need = def.MagSize - _inv.ActiveMag;
            int have = _inv.AmmoFor(def.AmmoId);
            int take = Mathf.Min(need, have);
            if (take <= 0) return;

            if (_inv.IsServer)
            {
                _inv.ChangeAmmo(def.AmmoId, -take);
                _inv.SetActiveMag(_inv.ActiveMag + take);
            }
            else
            {
                _inv.ReloadServerRpc(take);
            }
            _reloadTimer = 0f;
        }

        private void Fire(ItemDef def)
        {
            ProjectileSystem.Ensure();
            if (ProjectileSystem.Instance == null) return;

            _cooldown = 60f / Mathf.Max(1f, def.Rpm);
            _lastFireTime = Time.time;

            Vector3 origin;
            Vector3 dir;
            Quaternion aim = _cam.AimRotation;

            if (_cam.FirstPerson && _cam.Cam != null)
            {
                origin = _cam.Cam.transform.position + aim * new Vector3(0.12f, -0.1f, 0.3f);
                dir = aim * Quaternion.Euler(RandomCone(), RandomCone(), 0f) * Vector3.forward;
            }
            else
            {
                origin = _cam.AimOrigin(_motor);
                dir = aim * Quaternion.Euler(RandomCone(), RandomCone(), 0f) * Vector3.forward;
            }

            ProjectileSystem.Instance.Fire(origin, dir, def, _player, _player.NetId);
            _player.NotifyGunshot(origin, dir, def.Id);

            // Recoil kicks the real aim, so the player has to pull back down.
            float adsScale = _cam.IsAiming ? 0.72f : 1f;
            _cam.Kick(def.RecoilPitch * adsScale, Random.Range(-def.RecoilYaw, def.RecoilYaw) * adsScale);
            _spread = Mathf.Min(_spread + def.SpreadDeg * 0.9f, def.SpreadDeg * 3.2f);

            if (_muzzle != null) MuzzleFlash(_muzzle.position);

            if (_inv.IsServer)
            {
                _inv.SetActiveMag(Mathf.Max(0, _inv.ActiveMag - 1));
            }
            else
            {
                _inv.ConsumeAmmoServerRpc();
            }

            GameAudio.Ensure();
            if (GameAudio.Instance != null) GameAudio.Instance.PlayGunshot(origin, 0.85f, def.Id);
        }

        private float RandomCone() => Random.Range(-_spread, _spread);

        // Muzzle flash is pooled: at 750 RPM the old per-shot GameObject + Light pair allocated
        // fifty objects a second and forced a GC pause on a phone mid-firefight.
        private const int FlashPoolSize = 6;
        private const float FlashLife = 0.05f;

        private struct FlashSlot
        {
            public GameObject Go;
            public Light Light;
            public float HideAt;
        }

        private FlashSlot[] _flashSlots;
        private int _flashCursor;

        private void EnsureFlashPool()
        {
            if (_flashSlots != null) return;
            _flashSlots = new FlashSlot[FlashPoolSize];
            for (int i = 0; i < FlashPoolSize; i++)
            {
                var go = new GameObject("Flash" + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = FlashSprite;
                sr.color = new Color(1f, 0.85f, 0.4f, 1f);
                sr.sortingOrder = 120;

                var lgo = new GameObject("FlashLight" + i);
                lgo.transform.SetParent(go.transform, false);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 7f;
                l.intensity = 3.2f;
                l.color = new Color(1f, 0.8f, 0.45f);

                go.SetActive(false);
                _flashSlots[i] = new FlashSlot { Go = go, Light = l, HideAt = -1f };
            }
        }

        private void TickFlashPool()
        {
            if (_flashSlots == null) return;
            float now = Time.time;
            for (int i = 0; i < _flashSlots.Length; i++)
            {
                if (_flashSlots[i].Go != null && _flashSlots[i].Go.activeSelf && now >= _flashSlots[i].HideAt)
                    _flashSlots[i].Go.SetActive(false);
            }
        }

        private void MuzzleFlash(Vector3 pos)
        {
            EnsureFlashPool();
            _flashCursor = (_flashCursor + 1) % FlashPoolSize;
            var slot = _flashSlots[_flashCursor];
            if (slot.Go == null) return;

            slot.Go.transform.position = pos;
            slot.Go.transform.rotation = Quaternion.LookRotation(_cam != null ? _cam.AimRotation * Vector3.forward : Vector3.forward);
            slot.Go.transform.localScale = Vector3.one * 1.5f;
            if (slot.Light != null) slot.Light.transform.position = pos;
            slot.Go.SetActive(true);
            slot.HideAt = Time.time + FlashLife;
            _flashSlots[_flashCursor] = slot;
        }

        private static Sprite _flashSprite;
        private static Sprite FlashSprite
        {
            get
            {
                if (_flashSprite != null) return _flashSprite;
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                var px = new Color[64];
                for (int i = 0; i < 64; i++)
                {
                    float d = Vector2.Distance(new Vector2(i % 8, i / 8), new Vector2(3.5f, 3.5f)) / 4f;
                    px[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d));
                }
                tex.SetPixels(px);
                tex.Apply();
                _flashSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
                return _flashSprite;
            }
        }
    }
}
