using UnityEngine;

namespace PubgClone
{
    /// <summary>Naming and layer contract shared by every module. Layers are created by the Editor bootstrap.</summary>
    public static class GameInfo
    {
        public const string Title = "PubgClone";

        // Match shape (decided at design lock).
        public const int MaxPlayers = 20;
        public const int SquadSize = 4;
        public const float MapSizeMeters = 600f;    // 600 m x 600 m
        public const int ZonePhaseCount = 5;

        // Layer indices — mirrored in ProjectSettings/TagManager.asset by PubgBootstrap.
        public const int LayerPlayerRoot = 8;
        public const int LayerHitbox = 9;      // damageable colliders only (head/torso/limbs)
        public const int LayerWorld = 10;      // terrain + structures
        public const int LayerLoot = 11;       // pickup triggers, containers

        public const string LayerNamePlayerRoot = "PlayerRoot";
        public const string LayerNameHitbox = "Hitbox";
        public const string LayerNameWorld = "World";
        public const string LayerNameLoot = "Loot";

        // Masks resolved from the layer names, falling back to the indices above if the
        // bootstrap has not run yet (a fresh checkout in a runner, for instance).
        private static int _maskPlayerRoot, _maskHitbox, _maskWorld, _maskLoot, _masksReady;

        public static int MaskPlayerRoot { get { EnsureMasks(); return _maskPlayerRoot; } }
        public static int MaskHitbox { get { EnsureMasks(); return _maskHitbox; } }
        public static int MaskWorld { get { EnsureMasks(); return _maskWorld; } }
        public static int MaskLoot { get { EnsureMasks(); return _maskLoot; } }

        private static void EnsureMasks()
        {
            if (_masksReady != 0) return;
            _maskPlayerRoot = 1 << Resolve(LayerNamePlayerRoot, LayerPlayerRoot);
            _maskHitbox = 1 << Resolve(LayerNameHitbox, LayerHitbox);
            _maskWorld = 1 << Resolve(LayerNameWorld, LayerWorld);
            _maskLoot = 1 << Resolve(LayerNameLoot, LayerLoot);
            _masksReady = 1;
        }

        /// <summary>What a bullet can hit: world geometry plus character hitboxes.</summary>
        public static int ShotMask => MaskWorld | MaskHitbox;

        /// <summary>Line-of-sight and spawn-ground probes: world geometry only.</summary>
        public static int SightMask => MaskWorld;

        /// <summary>Interaction probe: loot, containers and world.</summary>
        public static int InteractMask => MaskLoot | MaskWorld;

        private static int Resolve(string layerName, int fallback)
        {
            int layer = LayerMask.NameToLayer(layerName);
            return layer >= 0 ? layer : fallback;
        }

        public static int LayerOf(GameObject go, int configuredLayer)
        {
            return go != null ? go.layer : configuredLayer;
        }
    }
}
