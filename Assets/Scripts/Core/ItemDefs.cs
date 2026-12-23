using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    public enum ItemKind { Weapon, Ammo, Helmet, Vest, Backpack, Med, Grenade }

    public enum Rarity { Common, Rare, Epic }

    public static class ItemIds
    {
        public const ushort None = 0;
        public const ushort Ar47 = 1;
        public const ushort Smg9 = 2;
        public const ushort Bolt98 = 3;
        public const ushort Pistol92 = 4;
        public const ushort Ammo762 = 10;
        public const ushort Ammo9 = 11;
        public const ushort Bandage = 20;
        public const ushort FirstAid = 21;
        public const ushort Helmet1 = 30;
        public const ushort Helmet2 = 31;
        public const ushort Helmet3 = 32;
        public const ushort Vest1 = 40;
        public const ushort Vest2 = 41;
        public const ushort Vest3 = 42;
        public const ushort Backpack1 = 50;
        public const ushort Backpack2 = 51;
        public const ushort Backpack3 = 52;
        public const ushort Grenade = 60;
    }

    public class ItemDef
    {
        public ushort Id;
        public string Name;
        public ItemKind Kind;
        public Rarity Rarity;
        public int StackSize = 1;
        public bool IsWeapon => Kind == ItemKind.Weapon;
        public Color Tint = Color.gray;

        // Weapon block. Unused for non-weapons.
        public float Damage;
        public float Rpm;
        public int MagSize;
        public float MuzzleVelocity;
        public float MaxRange;
        public bool Auto;
        public float ReloadSeconds;
        public float SpreadDeg;
        public float RecoilPitch;
        public float RecoilYaw;
        public ushort AmmoId;

        // Medical block.
        public float HealAmount;
        public float HealSeconds;

        // Armour block. Level drives DamageRules.
        public ArmorTier Tier;
    }

    /// <summary>Static item table. One source of truth for loot, inventory and the HUD.</summary>
    public static class Items
    {
        private static readonly Dictionary<ushort, ItemDef> _byId = new Dictionary<ushort, ItemDef>();
        private static readonly List<ItemDef> _all = new List<ItemDef>();

        public static IReadOnlyList<ItemDef> All => _all;

        public static ItemDef Get(ushort id)
        {
            return _byId.TryGetValue(id, out var def) ? def : null;
        }

        static Items()
        {
            // ---- Weapons ----
            Add(new ItemDef
            {
                Id = ItemIds.Ar47, Name = "AR-47", Kind = ItemKind.Weapon, Rarity = Rarity.Common,
                Damage = 41f, Rpm = 600f, MagSize = 30, MuzzleVelocity = 715f, MaxRange = 450f,
                Auto = true, ReloadSeconds = 3.0f, SpreadDeg = 1.1f, RecoilPitch = 1.05f, RecoilYaw = 0.55f,
                AmmoId = ItemIds.Ammo762, Tint = new Color(0.45f, 0.30f, 0.15f)
            });
            Add(new ItemDef
            {
                Id = ItemIds.Smg9, Name = "SMG-9", Kind = ItemKind.Weapon, Rarity = Rarity.Rare,
                Damage = 29f, Rpm = 750f, MagSize = 30, MuzzleVelocity = 380f, MaxRange = 180f,
                Auto = true, ReloadSeconds = 2.6f, SpreadDeg = 1.6f, RecoilPitch = 0.72f, RecoilYaw = 0.70f,
                AmmoId = ItemIds.Ammo9, Tint = new Color(0.25f, 0.25f, 0.28f)
            });
            Add(new ItemDef
            {
                Id = ItemIds.Bolt98, Name = "BOLT-98", Kind = ItemKind.Weapon, Rarity = Rarity.Epic,
                Damage = 96f, Rpm = 45f, MagSize = 5, MuzzleVelocity = 760f, MaxRange = 800f,
                Auto = false, ReloadSeconds = 3.8f, SpreadDeg = 0.25f, RecoilPitch = 2.6f, RecoilYaw = 0.9f,
                AmmoId = ItemIds.Ammo762, Tint = new Color(0.20f, 0.18f, 0.15f)
            });
            Add(new ItemDef
            {
                Id = ItemIds.Pistol92, Name = "P92", Kind = ItemKind.Weapon, Rarity = Rarity.Common,
                Damage = 35f, Rpm = 450f, MagSize = 15, MuzzleVelocity = 380f, MaxRange = 120f,
                Auto = false, ReloadSeconds = 2.2f, SpreadDeg = 1.2f, RecoilPitch = 0.8f, RecoilYaw = 0.5f,
                AmmoId = ItemIds.Ammo9, Tint = new Color(0.35f, 0.35f, 0.38f)
            });

            // ---- Ammo ----
            Add(new ItemDef { Id = ItemIds.Ammo762, Name = "7.62mm", Kind = ItemKind.Ammo, Rarity = Rarity.Common, StackSize = 30, Tint = new Color(0.65f, 0.5f, 0.2f) });
            Add(new ItemDef { Id = ItemIds.Ammo9, Name = "9mm", Kind = ItemKind.Ammo, Rarity = Rarity.Common, StackSize = 30, Tint = new Color(0.7f, 0.7f, 0.3f) });

            // ---- Medical ----
            Add(new ItemDef { Id = ItemIds.Bandage, Name = "Bandage", Kind = ItemKind.Med, Rarity = Rarity.Common, StackSize = 5, HealAmount = 15f, HealSeconds = 3f, Tint = new Color(0.9f, 0.9f, 0.85f) });
            Add(new ItemDef { Id = ItemIds.FirstAid, Name = "First Aid Kit", Kind = ItemKind.Med, Rarity = Rarity.Rare, StackSize = 2, HealAmount = 55f, HealSeconds = 6f, Tint = new Color(1f, 0.35f, 0.35f) });

            // ---- Helmet ----
            Add(new ItemDef { Id = ItemIds.Helmet1, Name = "Helmet L1", Kind = ItemKind.Helmet, Rarity = Rarity.Common, Tier = ArmorTier.L1, Tint = new Color(0.55f, 0.55f, 0.5f) });
            Add(new ItemDef { Id = ItemIds.Helmet2, Name = "Helmet L2", Kind = ItemKind.Helmet, Rarity = Rarity.Rare, Tier = ArmorTier.L2, Tint = new Color(0.4f, 0.45f, 0.4f) });
            Add(new ItemDef { Id = ItemIds.Helmet3, Name = "Helmet L3", Kind = ItemKind.Helmet, Rarity = Rarity.Epic, Tier = ArmorTier.L3, Tint = new Color(0.2f, 0.25f, 0.2f) });

            // ---- Vest ----
            Add(new ItemDef { Id = ItemIds.Vest1, Name = "Vest L1", Kind = ItemKind.Vest, Rarity = Rarity.Common, Tier = ArmorTier.L1, Tint = new Color(0.5f, 0.45f, 0.3f) });
            Add(new ItemDef { Id = ItemIds.Vest2, Name = "Vest L2", Kind = ItemKind.Vest, Rarity = Rarity.Rare, Tier = ArmorTier.L2, Tint = new Color(0.35f, 0.35f, 0.25f) });
            Add(new ItemDef { Id = ItemIds.Vest3, Name = "Vest L3", Kind = ItemKind.Vest, Rarity = Rarity.Epic, Tier = ArmorTier.L3, Tint = new Color(0.2f, 0.2f, 0.18f) });

            // ---- Backpack ----
            Add(new ItemDef { Id = ItemIds.Backpack1, Name = "Backpack L1", Kind = ItemKind.Backpack, Rarity = Rarity.Common, Tint = new Color(0.45f, 0.4f, 0.3f) });
            Add(new ItemDef { Id = ItemIds.Backpack2, Name = "Backpack L2", Kind = ItemKind.Backpack, Rarity = Rarity.Rare, Tint = new Color(0.35f, 0.4f, 0.3f) });
            Add(new ItemDef { Id = ItemIds.Backpack3, Name = "Backpack L3", Kind = ItemKind.Backpack, Rarity = Rarity.Epic, Tint = new Color(0.22f, 0.25f, 0.2f) });

            // ---- Grenade ----
            Add(new ItemDef { Id = ItemIds.Grenade, Name = "El Bombasi", Kind = ItemKind.Grenade, Rarity = Rarity.Common, StackSize = 3, Tint = new Color(0.14f, 0.24f, 0.12f) });
        }

        private static void Add(ItemDef def)
        {
            _byId[def.Id] = def;
            _all.Add(def);
        }

        public static Color RarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return new Color(0.35f, 0.62f, 1f);
                case Rarity.Epic: return new Color(0.75f, 0.45f, 1f);
                default: return new Color(0.82f, 0.82f, 0.82f);
            }
        }

        /// <summary>Pickup pool weighted by rarity. Used by the loot spawner.</summary>
        public static List<ItemDef> Pool(Rarity maxRarity)
        {
            var list = new List<ItemDef>();
            foreach (var def in _all)
            {
                if (def.Kind == ItemKind.Weapon) continue; // weapons roll separately
                if (def.Rarity <= maxRarity) list.Add(def);
            }
            return list;
        }

        public static readonly ushort[] WeaponPool =
        {
            ItemIds.Ar47, ItemIds.Smg9, ItemIds.Bolt98, ItemIds.Pistol92
        };
    }
}
