using UnityEngine;

namespace PubgClone
{
    public enum HitZone { Head = 0, Torso = 1, Limb = 2 }

    public enum ArmorTier { None = 0, L1 = 1, L2 = 2, L3 = 3 }

    public enum TeamMode { Solo = 1, Duo = 2, Squad = 4 }

    /// <summary>One resolved hit, already multiplied by zone. </summary>
    public struct DamageInfo
    {
        public float Amount;
        public int InstigatorId;
        public HitZone Zone;
        public Vector3 Point;
        public Vector3 Direction;
        public ushort WeaponId;

        public DamageInfo(float amount, int instigatorId, HitZone zone, Vector3 point, Vector3 direction, ushort weaponId = 0)
        {
            Amount = amount;
            InstigatorId = instigatorId;
            Zone = zone;
            Point = point;
            Direction = direction;
            WeaponId = weaponId;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform Transform { get; }
        void ApplyDamage(in DamageInfo info);
    }

    /// <summary>Hitbox multipliers and armour absorption maths in one place, so server and client agree.</summary>
    public static class DamageRules
    {
        public const float HeadMultiplier = 2.0f;
        public const float LimbMultiplier = 0.75f;

        public static float ZoneMultiplier(HitZone zone)
        {
            switch (zone)
            {
                case HitZone.Head: return HeadMultiplier;
                case HitZone.Limb: return LimbMultiplier;
                default: return 1f;
            }
        }

        /// <summary>Fraction of incoming damage the armour soaks. PUBG-ish curve.</summary>
        public static float ArmorAbsorption(ArmorTier tier, bool headshot)
        {
            // A helmet sits over the skull and soaks a little more than a plate over the chest.
            switch (tier)
            {
                case ArmorTier.L1: return headshot ? 0.35f : 0.30f;
                case ArmorTier.L2: return headshot ? 0.45f : 0.40f;
                case ArmorTier.L3: return headshot ? 0.60f : 0.55f;
                default: return 0f;
            }
        }

        /// <summary>Armour durability lost per absorbed hit, as a fraction of the raw damage.</summary>
        public const float ArmorWearPerDamage = 0.6f;
    }
}
