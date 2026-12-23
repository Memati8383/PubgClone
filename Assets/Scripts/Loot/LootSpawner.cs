using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    public class LootPickup : MonoBehaviour
    {
        public ushort ItemId;
        public int Amount = 1;
        public uint LootId;

        public string Label
        {
            get
            {
                var def = Items.Get(ItemId);
                return def == null ? "?" : def.Name;
            }
        }
    }

    /// <summary>
    /// Deterministic world loot. Every client rolls the same crates from the same seed, so no
    /// loot objects have to cross the wire. Taking one sends its id to the server, which keeps a
    /// set of taken ids so a second pickup of the same crate is ignored.
    /// </summary>
    public class LootSpawner : MonoBehaviour
    {
        public static LootSpawner Instance { get; private set; }
        private static readonly HashSet<uint> Taken = new HashSet<uint>();

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private Transform _root;

        private void Awake()
        {
            Instance = this;
            _root = new GameObject("LootRoot").transform;
            _root.SetParent(transform, false);
        }

        public static bool IsTaken(uint lootId) => Taken.Contains(lootId);

        public static void MarkTaken(uint lootId) => Taken.Add(lootId);

        public static void ClearTaken() => Taken.Clear();

        public void SpawnAll(int seed, List<Vector3> spots)
        {
            ClearTaken();
            for (int i = 0; i < _spawned.Count; i++)
            {
                if (_spawned[i] != null) Destroy(_spawned[i]);
            }
            _spawned.Clear();
            if (spots == null) return;

            var rng = new System.Random(seed * 7919 + 13);
            for (int i = 0; i < spots.Count; i++)
            {
                int rolls = rng.Next(1, 3);
                for (int r = 0; r < rolls; r++)
                {
                    Vector3 offset = new Vector3(
                        (float)(rng.NextDouble() - 0.5) * 1.1f,
                        0f,
                        (float)(rng.NextDouble() - 0.5) * 1.1f);
                    uint lootId = (uint)(seed * 100003 + i * 97 + r * 13 + 1);
                    SpawnOne(spots[i] + offset, RollItem(rng, out int amount), amount, lootId);
                }
            }
        }

        private static ushort RollItem(System.Random rng, out int amount)
        {
            amount = 1;
            double roll = rng.NextDouble();

            if (roll < 0.30)
            {
                ushort w = Items.WeaponPool[rng.Next(Items.WeaponPool.Length)];
                var def = Items.Get(w);
                amount = 1;
                return w;
            }

            if (roll < 0.62)
            {
                ushort ammo = rng.NextDouble() < 0.55 ? ItemIds.Ammo762 : ItemIds.Ammo9;
                amount = 15 + rng.Next(0, 15);
                return ammo;
            }

            if (roll < 0.78)
            {
                bool firstAid = rng.NextDouble() < 0.3;
                amount = 1;
                return firstAid ? ItemIds.FirstAid : ItemIds.Bandage;
            }

            if (roll < 0.86)
            {
                amount = 1;
                return ItemIds.Grenade;
            }

            // Gear: rarer tiers fall off hard.
            double tierRoll = rng.NextDouble();
            int tier = tierRoll < 0.62 ? 0 : tierRoll < 0.90 ? 1 : 2;
            bool helmet = rng.NextDouble() < 0.5;
            amount = 1;
            return helmet
                ? (ushort)(ItemIds.Helmet1 + tier)
                : (ushort)(ItemIds.Vest1 + tier);
        }

        private void SpawnOne(Vector3 position, ushort itemId, int amount, uint lootId)
        {
            var go = new GameObject("Loot_" + ItemIds.None);
            go.transform.SetParent(_root, false);
            go.transform.position = position;
            go.layer = GameInfo.LayerLoot;

            var def = Items.Get(itemId);
            bool isWeapon = def != null && def.Kind == ItemKind.Weapon;

            GameObject visual = null;
            var cfg = VisualConfig.Load();
            if (cfg != null && cfg.lootBoxModel != null)
            {
                visual = Instantiate(cfg.lootBoxModel, go.transform);
                visual.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                visual.transform.localScale = Vector3.one * 0.55f;
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.transform.SetParent(go.transform, false);
                visual.transform.localScale = isWeapon ? new Vector3(0.9f, 0.12f, 0.22f) : new Vector3(0.3f, 0.3f, 0.3f);
                visual.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                var rend = visual.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = MaterialCache.Get(def != null ? def.Tint : Color.white);
            }

            visual.layer = GameInfo.LayerLoot;
            foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Destroy(c);

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.8f, 0.8f, 0.8f);
            box.center = new Vector3(0f, 0.3f, 0f);

            var pickup = go.AddComponent<LootPickup>();
            pickup.ItemId = itemId;
            pickup.Amount = amount;
            pickup.LootId = lootId;

            _spawned.Add(go);
        }

        /// <summary>Server-side death drop. Crates the fallen player's kit near the corpse.</summary>
        public static void DropBurst(Vector3 position, ushort w0, ushort w1, int ammo762, int ammo9)
        {
            if (Instance == null) return;
            uint nextId = (uint)(4000000 + Random.Range(0, 100000));
            if (w0 != ItemIds.None) Instance.SpawnOne(position + Vector3.right * 0.7f, w0, 1, nextId++);
            if (w1 != ItemIds.None) Instance.SpawnOne(position + Vector3.left * 0.7f, w1, 1, nextId++);
            if (ammo762 > 0) Instance.SpawnOne(position + Vector3.forward * 0.7f, ItemIds.Ammo762, Mathf.Min(60, ammo762), nextId++);
            if (ammo9 > 0) Instance.SpawnOne(position + Vector3.back * 0.7f, ItemIds.Ammo9, Mathf.Min(60, ammo9), nextId++);
        }
    }

    /// <summary>Finds the closest crate in reach for the local player and takes it on Interact.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public const float Reach = 2.4f;
        private PlayerInventory _inv;
        private PlayerNet _net;
        private LootPickup _nearest;

        private void Awake()
        {
            _inv = GetComponent<PlayerInventory>();
            _net = GetComponent<PlayerNet>();
        }

        private void Update()
        {
            if (_net == null || !_net.IsOwner || _net.IsBot.Value || !_net.IsAlive) return;

            _nearest = FindNearest();
            HudSignals.SetPrompt(_nearest != null ? "E / F: " + _nearest.Label : null);

            if (_nearest != null && InputHub.InteractPressed)
            {
                if (!LootSpawner.IsTaken(_nearest.LootId))
                {
                    _inv.RequestPickup(_nearest.LootId, _nearest.ItemId, _nearest.Amount);
                }
                GameAudio.Ensure();
                if (GameAudio.Instance != null) GameAudio.Instance.PlayPickup(_nearest.transform.position);
                Destroy(_nearest.gameObject);
                _nearest = null;
                HudSignals.SetPrompt(null);
            }
        }

        private LootPickup FindNearest()
        {
            var hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.6f, Reach, GameInfo.MaskLoot, QueryTriggerInteraction.Collide);
            LootPickup best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var p = hits[i].GetComponentInParent<LootPickup>();
                if (p == null) continue;
                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = p; }
            }
            return best;
        }
    }
}
