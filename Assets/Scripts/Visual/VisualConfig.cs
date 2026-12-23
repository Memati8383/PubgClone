using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Optional model slots. Every slot is null by default; PlaceholderArt falls back to
    /// primitive-built visuals whenever a slot is empty. Drop an asset at
    /// Resources/VisualConfig to override any slot without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "VisualConfig", menuName = "PubgClone/VisualConfig")]
    public class VisualConfig : ScriptableObject
    {
        public GameObject weaponAr47Model, weaponSmg9Model, weaponBolt98Model, weaponPistolModel;
        public GameObject playerModel, botModel, lootBoxModel, containerModel;

        private static VisualConfig _cached;

        public static VisualConfig Load()
        {
            if (_cached != null) return _cached;

            _cached = Resources.Load<VisualConfig>("VisualConfig");
            if (_cached == null)
            {
                // Runtime-only fallback so callers never have to null-check the config.
                _cached = CreateInstance<VisualConfig>();
                _cached.hideFlags = HideFlags.HideAndDontSave;
            }

            return _cached;
        }
    }
}
