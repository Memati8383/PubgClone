using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Frag grenade visual and manual ballistic step. Every client spawns the same throw from the
    /// server broadcast; only the server-side ApplyDamageServer actually changes health.
    /// </summary>
    public class GrenadeSim : MonoBehaviour
    {
        private const float FuseSeconds = 2.5f;
        private const float MaxLifeSeconds = 3f;
        private const float Gravity = -18f;
        private const float BlastRadius = 6f;
        private const float MaxDamage = 120f;
        /// <summary>Peak frag damage; PlayerNet's sanity cap reads this so the server agrees with the sim.</summary>
        public const float MaxDamageServer = 120f;
        private const float MinDamage = 10f;
        private const float BodyRadius = 0.06f;

        private Vector3 _velocity;
        private int _instigatorId;
        private float _age;
        private bool _exploded;

        private static Sprite _puffSprite;

        public static void Spawn(Vector3 origin, Vector3 direction, int instigatorId)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Grenade";
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * 0.12f;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = MaterialCache.Get(new Color(0.14f, 0.24f, 0.12f));

            var sim = go.AddComponent<GrenadeSim>();
            sim._instigatorId = instigatorId;
            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            sim._velocity = dir * 14f + Vector3.up * 4f;
        }

        private void Update()
        {
            if (_exploded) return;

            float dt = Time.deltaTime;
            _age += dt;

            if (_age >= FuseSeconds || _age >= MaxLifeSeconds)
            {
                Explode();
                return;
            }

            _velocity.y += Gravity * dt;
            Vector3 p = transform.position + _velocity * dt;

            float ground = IslandGenerator.Instance != null
                ? IslandGenerator.Instance.SampleHeight(p.x, p.z)
                : 0f;
            float floor = ground + BodyRadius;

            if (p.y <= floor)
            {
                p.y = floor;
                if (_velocity.y < -2f)
                {
                    _velocity.y = -_velocity.y * 0.3f;
                    _velocity.x *= 0.55f;
                    _velocity.z *= 0.55f;
                }
                else
                {
                    _velocity = Vector3.zero;
                }
            }

            transform.position = p;
        }

        private void Explode()
        {
            _exploded = true;
            Vector3 pos = transform.position;

            MiniPuff.Spawn(pos, new Color(1f, 0.55f, 0.15f, 0.95f), PuffSprite);

            GameAudio.Ensure();
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.PlayHit(pos);
                GameAudio.Instance.PlayBodyFall(pos);
            }

            int mask = GameInfo.MaskHitbox | GameInfo.MaskPlayerRoot;
            Collider[] hits = Physics.OverlapSphere(pos, BlastRadius, mask, QueryTriggerInteraction.Collide);
            var damaged = new HashSet<PlayerNet>();
            for (int i = 0; i < hits.Length; i++)
            {
                PlayerNet p = hits[i] != null ? hits[i].GetComponentInParent<PlayerNet>() : null;
                if (p == null || !p.IsAlive || !damaged.Add(p)) continue;

                float dist = Vector3.Distance(pos, p.transform.position);
                if (dist > BlastRadius) continue;
                Vector3 chest = p.transform.position + Vector3.up * 1.0f;
                if (Physics.Linecast(pos, chest, GameInfo.MaskWorld, QueryTriggerInteraction.Ignore)) continue;   // wall blocks blast

                float t = Mathf.Clamp01(dist / BlastRadius);
                float amount = Mathf.Lerp(MaxDamage, MinDamage, t);
                Vector3 dir = (p.transform.position - pos).sqrMagnitude > 0.0001f
                    ? (p.transform.position - pos).normalized
                    : Vector3.up;
                p.ApplyDamageServer(new DamageInfo(amount, _instigatorId, HitZone.Torso, p.transform.position + Vector3.up, dir, ItemIds.Grenade));
            }

            Destroy(gameObject);
        }

        private static Sprite PuffSprite
        {
            get
            {
                if (_puffSprite != null) return _puffSprite;

                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var px = new Color[256];
                for (int i = 0; i < px.Length; i++)
                {
                    float d = Vector2.Distance(new Vector2(i % 16, i / 16), new Vector2(7.5f, 7.5f)) / 8f;
                    px[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d));
                }
                tex.SetPixels(px);
                tex.Apply();
                _puffSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
                return _puffSprite;
            }
        }
    }
}
