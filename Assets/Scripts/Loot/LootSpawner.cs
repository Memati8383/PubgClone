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
        private static readonly Dictionary<uint, ushort> CatalogItem = new Dictionary<uint, ushort>();
        private static readonly Dictionary<uint, LootPickup> Active = new Dictionary<uint, LootPickup>();

        /// <summary>Removes the loot object on every client once the server confirms the pickup.</summary>
        public static void RemoveLocal(uint lootId)
        {
            if (Active.TryGetValue(lootId, out var p))
            {
                Active.Remove(lootId);
                if (p != null) Object.Destroy(p.gameObject);
            }
        }
        private static readonly Dictionary<uint, int> CatalogAmount = new Dictionary<uint, int>();

        /// <summary>Server-side truth for a loot id: clients never get to name the item or amount.</summary>
        public static bool TryResolve(uint lootId, out ushort itemId, out int amount)
        {
            itemId = 0; amount = 0;
            if (!CatalogItem.TryGetValue(lootId, out itemId)) return false;
            CatalogAmount.TryGetValue(lootId, out amount);
            return true;
        }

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

        public static void ClearTaken()
        {
            Taken.Clear();
            CatalogItem.Clear();
            CatalogAmount.Clear();
            Active.Clear();
        }

        /// <summary>
        /// Spawns a crate from server-broadcast data on every peer. The lobby drop and the death
        /// drop never come from the deterministic seed, so each client is told exactly which id
        /// sits where. Idempotent: a second delivery of the same id is ignored.
        /// </summary>
        public static void SpawnSynced(uint lootId, ushort itemId, int amount, Vector3 position)
        {
            if (Instance == null) return;
            if (Active.ContainsKey(lootId) || Taken.Contains(lootId)) return;
            Instance.SpawnOne(position, itemId, amount, lootId);
        }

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
            amount = 1;

            // Backpacks roll inside the same gear slice; without this the 50/51/52 items were
            // defined but unreachable, so the 300 -> 500 ammo ceiling never moved.
            if (rng.NextDouble() < 0.22)
            {
                return (ushort)(ItemIds.Backpack1 + tier);
            }

            bool helmet = rng.NextDouble() < 0.5;
            return helmet
                ? (ushort)(ItemIds.Helmet1 + tier)
                : (ushort)(ItemIds.Vest1 + tier);
        }

        private static GameObject ItemModel(VisualConfig cfg, ushort itemId)
        {
            switch (itemId)
            {
                case ItemIds.Bandage: return cfg.itemBandageModel;
                case ItemIds.FirstAid: return cfg.itemMedBagModel;
                case ItemIds.Ammo762:
                case ItemIds.Ammo9: return cfg.itemAmmoBoxModel;
                case ItemIds.Helmet1:
                case ItemIds.Helmet2:
                case ItemIds.Helmet3: return cfg.itemHelmetModel;
                case ItemIds.Vest1:
                case ItemIds.Vest2:
                case ItemIds.Vest3: return cfg.itemVestModel;
                case ItemIds.Backpack1:
                case ItemIds.Backpack2:
                case ItemIds.Backpack3: return cfg.itemBackpackModel;
                default: return null;
            }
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
            GameObject itemModel = cfg != null ? ItemModel(cfg, itemId) : null;
            if (itemModel != null)
            {
                visual = Instantiate(itemModel, go.transform);
                visual.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                visual.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                visual.transform.localScale = Vector3.one;
            }
            else if (cfg != null && cfg.lootBoxModel != null)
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

            CatalogItem[lootId] = itemId;
            CatalogAmount[lootId] = amount;
            Active[lootId] = pickup;

            _spawned.Add(go);
        }

        // Monotonic counter so every dropped crate gets an id no seed crate can collide with.
        private static uint _dropIdCursor = 4000000u;

        public static uint NextDropId() => _dropIdCursor++;

        /// <summary>
        /// Server-side death drop. The server picks the ids and broadcasts each crate through
        /// MatchDirector so every client shows the same drop at the same corner of the corpse.
        /// </summary>
        public static void DropBurst(Vector3 position, ushort w0, ushort w1, int ammo762, int ammo9)
        {
            if (Instance == null) return;
            var director = MatchDirector.Instance;
            if (w0 != ItemIds.None) EmitDrop(director, position + Vector3.right * 0.7f, w0, 1);
            if (w1 != ItemIds.None) EmitDrop(director, position + Vector3.left * 0.7f, w1, 1);
            if (ammo762 > 0) EmitDrop(director, position + Vector3.forward * 0.7f, ItemIds.Ammo762, Mathf.Min(60, ammo762));
            if (ammo9 > 0) EmitDrop(director, position + Vector3.back * 0.7f, ItemIds.Ammo9, Mathf.Min(60, ammo9));
        }

        private static void EmitDrop(MatchDirector director, Vector3 position, ushort itemId, int amount)
        {
            uint lootId = NextDropId();
            if (director != null && director.IsServer)
            {
                director.DropLootEverywhereRpc(lootId, itemId, amount, position);
            }
            else
            {
                SpawnSynced(lootId, itemId, amount, position);
            }
        }
    }
}
