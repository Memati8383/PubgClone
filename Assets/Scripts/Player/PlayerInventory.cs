using Unity.Netcode;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Two weapon slots, ammo pools and medical stock. The server owns every number; the owner
    /// client sends pickup and use requests.
    /// </summary>
    public class PlayerInventory : NetworkBehaviour
    {
        public NetworkVariable<ushort> Weapon0 = new NetworkVariable<ushort>(ItemIds.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<ushort> Weapon1 = new NetworkVariable<ushort>(ItemIds.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Mag0 = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Mag1 = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Ammo762 = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Ammo9 = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Bandages = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> FirstAids = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> Grenades = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<int> ActiveSlot = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>0 none, 1 L1, 2 L2, 3 L3 — drives the ammo pool ceiling.</summary>
        public NetworkVariable<int> BackpackTier = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private PlayerNet _player;

        private void Awake() => _player = GetComponent<PlayerNet>();

        public ushort ActiveWeaponId => ActiveSlot.Value == 0 ? Weapon0.Value : Weapon1.Value;
        public int ActiveMag => ActiveSlot.Value == 0 ? Mag0.Value : Mag1.Value;

        public void SetActiveMag(int value)
        {
            if (!IsServer) return;
            if (ActiveSlot.Value == 0) Mag0.Value = value; else Mag1.Value = value;
        }

        public int AmmoFor(ushort ammoId)
        {
            if (ammoId == ItemIds.Ammo762) return Ammo762.Value;
            if (ammoId == ItemIds.Ammo9) return Ammo9.Value;
            return 0;
        }

        /// <summary>Reserve ammo ceiling: 300 bare, +60 per backpack level up to 500.</summary>
        public int AmmoCapacity
        {
            get
            {
                switch (BackpackTier.Value)
                {
                    case 3: return 500;
                    case 2: return 420;
                    case 1: return 360;
                    default: return 300;
                }
            }
        }

        public void ChangeAmmo(ushort ammoId, int delta)
        {
            if (!IsServer) return;
            int current = AmmoFor(ammoId) + delta;
            current = Mathf.Clamp(current, 0, AmmoCapacity);
            if (ammoId == ItemIds.Ammo762) Ammo762.Value = current;
            else if (ammoId == ItemIds.Ammo9) Ammo9.Value = current;
        }

        public void SwitchSlot()
        {
            if (!IsServer) return;
            int next = ActiveSlot.Value == 0 ? 1 : 0;
            ushort target = next == 0 ? Weapon0.Value : Weapon1.Value;
            if (target == ItemIds.None) return;
            ActiveSlot.Value = next;
        }

        /// <summary>Server-side pickup: applies an item definition to this player.</summary>
        public bool ApplyItemServer(ushort itemId, int amount)
        {
            if (!IsServer) return false;
            var def = Items.Get(itemId);
            if (def == null) return false;

            switch (def.Kind)
            {
                case ItemKind.Weapon:
                    if (Weapon0.Value == ItemIds.None)
                    {
                        Weapon0.Value = itemId;
                        Mag0.Value = def.MagSize;
                        return true;
                    }
                    if (Weapon1.Value == ItemIds.None)
                    {
                        Weapon1.Value = itemId;
                        Mag1.Value = def.MagSize;
                        return true;
                    }
                    // Both slots full: swap the weapon in hand onto the ground and take the new one.
                    // The dropped gun is broadcast so every client sees it.
                    {
                        bool slot0 = ActiveSlot.Value == 0;
                        ushort oldId = slot0 ? Weapon0.Value : Weapon1.Value;
                        var oldDef = Items.Get(oldId);
                        var director = MatchDirector.Instance;
                        if (oldDef != null && director != null && director.IsServer)
                        {
                            Vector3 dropAt = transform.position + transform.forward * 0.6f + Vector3.up * 0.3f;
                            director.DropLootEverywhereRpc(LootSpawner.NextDropId(), oldId, 1, dropAt);
                        }
                        if (slot0) { Weapon0.Value = itemId; Mag0.Value = def.MagSize; }
                        else { Weapon1.Value = itemId; Mag1.Value = def.MagSize; }
                        return true;
                    }
                case ItemKind.Ammo:
                {
                    int before = AmmoFor(itemId);
                    ChangeAmmo(itemId, amount);
                    return AmmoFor(itemId) > before;
                }
                case ItemKind.Med:
                {
                    int before = itemId == ItemIds.Bandage ? Bandages.Value : FirstAids.Value;
                    if (itemId == ItemIds.Bandage) Bandages.Value = Mathf.Min(8, Bandages.Value + amount);
                    else FirstAids.Value = Mathf.Min(4, FirstAids.Value + amount);
                    return (itemId == ItemIds.Bandage ? Bandages.Value : FirstAids.Value) > before;
                }
                case ItemKind.Grenade:
                {
                    int before = Grenades.Value;
                    Grenades.Value = Mathf.Min(4, Grenades.Value + amount);
                    return Grenades.Value > before;
                }
                case ItemKind.Helmet:
                    if (_player != null && def.Tier > _player.HelmetTier.Value)
                    {
                        _player.HelmetTier.Value = def.Tier;
                        _player.HelmetDur.Value = 100f;
                        return true;
                    }
                    return false;
                case ItemKind.Vest:
                    if (_player != null && def.Tier > _player.VestTier.Value)
                    {
                        _player.VestTier.Value = def.Tier;
                        _player.VestDur.Value = 100f;
                        return true;
                    }
                    return false;
                case ItemKind.Backpack:
                {
                    int tier = itemId == ItemIds.Backpack3 ? 3 : itemId == ItemIds.Backpack2 ? 2 : 1;
                    if (tier <= BackpackTier.Value) return false;
                    BackpackTier.Value = tier;
                    return true;
                }
                default:
                    return false;
            }
        }

        /// <summary>World crate pickup. The server resolves item and amount from the loot id itself.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void PickupLootServerRpc(uint lootId, ushort itemId, int amount)
        {
            if (LootSpawner.IsTaken(lootId)) return;
            if (!LootSpawner.TryResolve(lootId, out ushort realItem, out int realAmount)) return;
            if (ApplyItemServer(realItem, realAmount))
            {
                var director = MatchDirector.Instance;
                if (director != null) director.LootTakenEverywhereRpc(lootId);
                LootSpawner.MarkTaken(lootId);
                LootSpawner.RemoveLocal(lootId);
            }
        }

        public void RequestPickup(uint lootId, ushort itemId, int amount)
        {
            PickupLootServerRpc(lootId, itemId, amount);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SwitchSlotServerRpc()
        {
            SwitchSlot();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ReloadServerRpc(int take)
        {
            var def = Items.Get(ActiveWeaponId);
            if (def == null) return;
            int allowed = Mathf.Min(take, AmmoFor(def.AmmoId));
            allowed = Mathf.Min(allowed, def.MagSize - ActiveMag);
            if (allowed <= 0) return;
            ChangeAmmo(def.AmmoId, -allowed);
            SetActiveMag(ActiveMag + allowed);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ConsumeAmmoServerRpc()
        {
            if (ActiveMag > 0) SetActiveMag(ActiveMag - 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void UseMedServerRpc(bool firstAid)
        {
            if (_player == null || !_player.CanHealServer) return;
            ItemDef def = Items.Get(firstAid ? ItemIds.FirstAid : ItemIds.Bandage);
            if (def == null) return;
            if (firstAid)
            {
                if (FirstAids.Value <= 0) return;
                FirstAids.Value--;
            }
            else
            {
                if (Bandages.Value <= 0) return;
                Bandages.Value--;
            }
            // Heal runs over the item's HealSeconds on the server; downtime is the cost.
            _player.StartHealServer(def.HealAmount, def.HealSeconds);
        }

        public void DropAllServer()
        {
            if (!IsServer) return;
            LootSpawner.DropBurst(transform.position + Vector3.up * 0.6f, Weapon0.Value, Weapon1.Value, Ammo762.Value, Ammo9.Value);
            Weapon0.Value = ItemIds.None;
            Weapon1.Value = ItemIds.None;
            Mag0.Value = 0;
            Mag1.Value = 0;
            Ammo762.Value = 0;
            Ammo9.Value = 0;
        }
    }
}
