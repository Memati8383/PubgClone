using UnityEngine;

namespace PubgClone
{
    /// <summary>Finds the closest crate in reach for the local player and takes it on Interact.</summary>
    [DefaultExecutionOrder(-60)]   // lowest interact priority: crate after revive, vehicle, airdrop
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

            if (_nearest != null && InputHub.ConsumeInteract())
            {
                TryTake(_nearest);
            }
        }

        /// <summary>Takes a world loot object through the same path as the interact key.</summary>
        public bool TryTake(LootPickup target)
        {
            if (target == null || _inv == null) return false;
            if (!LootSpawner.IsTaken(target.LootId))
            {
                _inv.RequestPickup(target.LootId, target.ItemId, target.Amount);
            }
            // The object is destroyed by the server's LootTakenEverywhereRpc once the pickup is accepted;
            // destroying it here would lose the crate locally if the inventory is full.
            if (_nearest == target) _nearest = null;
            HudSignals.SetPrompt(null);
            return true;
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
