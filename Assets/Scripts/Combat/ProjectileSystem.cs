using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Pooled projectile simulation. Bullets fly, drop, and do a segment raycast each step so a
    /// fast round can never tunnel through a wall. Local-authority: the shooter simulates, then
    /// asks the victim's PlayerNet to apply damage.
    /// </summary>
    public class ProjectileSystem : MonoBehaviour
    {
        public static ProjectileSystem Instance { get; private set; }

        private const int PoolSize = 96;
        private const float GravityScale = 0.55f;
        private const float StepTime = 0.02f;

        private class Bullet
        {
            public bool Active;
            public Vector3 Pos;
            public Vector3 Vel;
            public float Damage;
            public float Remaining;
            public float Accumulator;
            public ushort WeaponId;
            public int OwnerId;
            public PlayerNet Shooter;
            public TrailRenderer Trail;
            public Transform Tf;
        }

        private readonly Bullet[] _bullets = new Bullet[PoolSize];
        private int _cursor;
        private Transform _root;

        private void Awake()
        {
            Instance = this;
            var rootGo = new GameObject("Projectiles");
            _root = rootGo.transform;
            _root.SetParent(transform, false);

            var mat = MaterialCache.Get(new Color(1f, 0.55f, 0.15f));
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("B" + i);
                go.transform.SetParent(_root, false);
                var trail = go.AddComponent<TrailRenderer>();
                trail.time = 0.06f;
                trail.startWidth = 0.06f;
                trail.endWidth = 0.0f;
                trail.startColor = new Color(1f, 0.62f, 0.2f, 1f);
                trail.endColor = new Color(1f, 0.35f, 0.08f, 0f);
                trail.material = mat;
                trail.minVertexDistance = 0.3f;
                trail.emitting = false;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;

                _bullets[i] = new Bullet { Tf = go.transform, Trail = trail };
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("ProjectileSystem");
            go.AddComponent<ProjectileSystem>();
        }

        public void Fire(Vector3 origin, Vector3 direction, ItemDef weapon, PlayerNet shooter, int ownerId)
        {
            if (weapon == null) return;
            Fire(origin, direction, weapon.MuzzleVelocity, weapon.Damage, weapon.MaxRange, weapon.Id, shooter, ownerId);
        }

        public void Fire(Vector3 origin, Vector3 direction, float speed, float damage, float range, ushort weaponId, PlayerNet shooter, int ownerId)
        {
            Bullet b = null;
            for (int i = 0; i < PoolSize; i++)
            {
                _cursor = (_cursor + 1) % PoolSize;
                if (!_bullets[_cursor].Active) { b = _bullets[_cursor]; break; }
            }
            if (b == null) { b = _bullets[_cursor]; }

            b.Active = true;
            b.Pos = origin;
            b.Vel = direction.normalized * speed;
            b.Damage = damage;
            b.Remaining = range / speed;
            b.Accumulator = 0f;
            b.WeaponId = weaponId;
            b.OwnerId = ownerId;
            b.Shooter = shooter;
            b.Tf.gameObject.SetActive(true);
            b.Tf.position = origin;
            b.Trail.Clear();
            b.Trail.emitting = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < PoolSize; i++)
            {
                var b = _bullets[i];
                if (!b.Active) continue;
                Simulate(b, dt);
            }
        }

        private void Simulate(Bullet b, float dt)
        {
            float remaining = dt;
            b.Remaining -= dt;

            while (remaining > 0f && b.Active)
            {
                float step = Mathf.Min(StepTime, remaining);
                remaining -= step;

                Vector3 vel = b.Vel;
                vel.y -= 9.81f * GravityScale * step;
                Vector3 delta = vel * step;

                if (Physics.Raycast(b.Pos, delta.normalized, out RaycastHit hit, delta.magnitude,
                        GameInfo.ShotMask, QueryTriggerInteraction.Collide))
                {
                    ResolveHit(b, hit);
                    return;
                }

                b.Pos += delta;
                b.Vel = vel;
                b.Tf.position = b.Pos;
            }

            if (b.Remaining <= 0f) { Deactivate(b); }
        }

        private void ResolveHit(Bullet b, RaycastHit hit)
        {
            var hitbox = hit.collider.GetComponent<Hitbox>();
            if (hitbox != null && hitbox.Owner != null && hitbox.Owner != b.Shooter)
            {
                var def = Items.Get(b.WeaponId);
                float damage = b.Damage * DamageRules.ZoneMultiplier(hitbox.Zone);
                var info = new DamageInfo(damage, b.OwnerId, hitbox.Zone, hit.point, b.Vel.normalized, b.WeaponId);
                hitbox.Owner.RequestDamage(info);
                ImpactFx(hit.point, hit.normal, true);

                // Feedback only for the shooter's own hits.
                var local = MatchDirector.Instance != null ? MatchDirector.Instance.LocalPlayer : null;
                if (local != null && local.NetId == b.OwnerId)
                {
                    bool head = hitbox.Zone == HitZone.Head;
                    bool armored = (hitbox.Zone == HitZone.Head && hitbox.Owner.HelmetTier.Value != ArmorTier.None)
                        || (hitbox.Zone == HitZone.Torso && hitbox.Owner.VestTier.Value != ArmorTier.None);
                    HudSignals.ConfirmHit(head);
                    GameAudio.Ensure();
                    if (GameAudio.Instance != null)
                    {
                        if (armored) GameAudio.Instance.PlayArmorHit(hit.point);
                        else if (head) GameAudio.Instance.PlayHeadshot(hit.point);
                        else GameAudio.Instance.PlayHitmarker();
                    }
                }
            }
            else
            {
                ImpactFx(hit.point, hit.normal, false);
            }
            Deactivate(b);
        }

        private void Deactivate(Bullet b)
        {
            b.Active = false;
            b.Trail.emitting = false;
            b.Tf.gameObject.SetActive(false);
        }

        /// <summary>Three-quad puff: grows for 0.1 s, fades for 0.15 s, self-destructs.</summary>
        private void ImpactFx(Vector3 point, Vector3 normal, bool flesh)
        {
            Color color = flesh
                ? new Color(0.75f, 0.1f, 0.1f, 0.9f)
                : new Color(0.85f, 0.8f, 0.65f, 0.8f);
            MiniPuff.Spawn(point + normal * 0.02f, color, DummySprite);
        }

        private static Sprite _dummySprite;
        private static Sprite DummySprite
        {
            get
            {
                if (_dummySprite != null) return _dummySprite;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = Color.white;
                tex.SetPixels(px);
                tex.Apply();
                _dummySprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                return _dummySprite;
            }
        }
    }

    /// <summary>Shared runtime materials so placeholder art never allocates a new material per object.</summary>
    public static class MaterialCache
    {
        private static readonly Dictionary<Color32, Material> _cache = new Dictionary<Color32, Material>();
        private static Shader _shader;

        public static Material Get(Color color)
        {
            Color32 key = color;
            if (_cache.TryGetValue(key, out var mat) && mat != null) return mat;

            if (_shader == null)
            {
                // Resources asset first: it drags URP/Lit into the player build.
                var seeded = Resources.Load<Material>("DefaultLit");
                if (seeded != null) _shader = seeded.shader;
                if (_shader == null) _shader = Shader.Find("Universal Render Pipeline/Lit");
                if (_shader == null) _shader = Shader.Find("Standard");
                if (_shader == null) _shader = Shader.Find("Sprites/Default");
                if (_shader == null) _shader = Shader.Find("UI/Default");
            }

            mat = _shader != null ? new Material(_shader) { color = color } : null;
            if (mat == null) return null;
            _cache[key] = mat;
            return mat;
        }
    }
}
