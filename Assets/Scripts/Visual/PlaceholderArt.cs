using System.Collections.Generic;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Primitive-built stand-in visuals for weapons and characters. Materials are shared
    /// through a static colour-keyed cache, and colliders on placeholder primitives are
    /// stripped so gameplay hitboxes stay authoritative.
    /// </summary>
    public class PlaceholderArt : MonoBehaviour
    {
        private static readonly Dictionary<Color32, Material> MaterialCache = new Dictionary<Color32, Material>();
        private static Shader _litShader;

        private static readonly Color32 Steel = new Color32(52, 54, 58, 255);
        private static readonly Color32 Skin = new Color32(198, 156, 122, 255);

        /// <summary>Item tint from the static item table, white when the id is unknown.</summary>
        public static Color ItemTint(ushort itemId)
        {
            var def = Items.Get(itemId);
            return def != null ? def.Tint : Color.white;
        }

        /// <summary>
        /// Instantiate the configured weapon prefab for the item, or build a simple
        /// receiver + barrel + magazine + stock silhouette tinted with the item colour.
        /// Root origin sits at the receiver, barrel points along +Z, child "Muzzle" marks the tip.
        /// </summary>
        public static GameObject BuildWeaponVisual(ushort itemId, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var cfg = VisualConfig.Load();
            var prefab = WeaponPrefab(cfg, itemId);
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, parent);
                inst.transform.localPosition = localPos;
                inst.transform.localRotation = localRot;
                return inst;
            }

            var def = Items.Get(itemId);
            string label = def != null ? def.Name : ("Item" + itemId);

            var root = new GameObject("Weapon_" + label);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = localRot;

            Color tint = ItemTint(itemId);
            Material bodyMat = GetMaterial(tint);
            Material steelMat = GetMaterial(Steel);
            Material stockMat = GetMaterial(new Color(tint.r * 0.72f, tint.g * 0.72f, tint.b * 0.72f, 1f));

            float bodyLen, barrelLen, magLen, stockLen;
            switch (itemId)
            {
                case ItemIds.Bolt98:
                    bodyLen = 0.52f; barrelLen = 0.62f; magLen = 0.12f; stockLen = 0.34f;
                    break;
                case ItemIds.Smg9:
                    bodyLen = 0.34f; barrelLen = 0.20f; magLen = 0.24f; stockLen = 0.18f;
                    break;
                case ItemIds.Pistol92:
                    bodyLen = 0.20f; barrelLen = 0.12f; magLen = 0.16f; stockLen = 0f;
                    break;
                default:
                    bodyLen = 0.46f; barrelLen = 0.42f; magLen = 0.22f; stockLen = 0.30f;
                    break;
            }

            bool isPistol = itemId == ItemIds.Pistol92;
            float bodyH = isPistol ? 0.10f : 0.12f;

            AddPart(root.transform, PrimitiveType.Cube, "Body",
                Vector3.zero, new Vector3(0.07f, bodyH, bodyLen), bodyMat);

            float barrelZ = bodyLen * 0.5f + barrelLen * 0.5f;
            AddPart(root.transform, PrimitiveType.Cylinder, "Barrel",
                new Vector3(0f, 0.025f, barrelZ), new Vector3(0.05f, barrelLen * 0.5f, 0.05f), steelMat,
                Quaternion.Euler(90f, 0f, 0f));

            float magY = -(bodyH * 0.5f + magLen * 0.5f);
            float magZ = bodyLen * 0.10f;
            AddPart(root.transform, PrimitiveType.Cube, "Magazine",
                new Vector3(0f, magY, magZ), new Vector3(0.045f, magLen, 0.09f), steelMat,
                Quaternion.Euler(isPistol ? 0f : -8f, 0f, 0f));

            AddPart(root.transform, PrimitiveType.Cube, "Grip",
                new Vector3(0f, -(bodyH * 0.5f + 0.07f), -bodyLen * 0.28f),
                new Vector3(0.05f, 0.14f, 0.07f), stockMat, Quaternion.Euler(-12f, 0f, 0f));

            if (stockLen > 0f)
            {
                float stockZ = -(bodyLen * 0.5f + stockLen * 0.5f);
                AddPart(root.transform, PrimitiveType.Cube, "Stock",
                    new Vector3(0f, -0.01f, stockZ), new Vector3(0.055f, 0.10f, stockLen), stockMat);
            }

            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.025f, bodyLen * 0.5f + barrelLen);

            return root;
        }

        /// <summary>
        /// Instantiate the configured player/bot prefab, or build a readable primitive
        /// humanoid: capsule torso, sphere head, two cube arms, two cube legs. Root sits at the feet.
        /// </summary>
        public static GameObject BuildCharacterVisual(Transform parent, Color bodyColor, bool isBot)
        {
            var cfg = VisualConfig.Load();
            var prefab = isBot ? cfg.botModel : cfg.playerModel;
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, parent);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.name = isBot ? "BotVisual" : "PlayerVisual";
                return inst;
            }

            var root = new GameObject(isBot ? "BotPlaceholder" : "PlayerPlaceholder");
            root.transform.SetParent(parent, false);

            Material bodyMat = GetMaterial(bodyColor);
            Material skinMat = GetMaterial(Skin);
            Transform t = root.transform;

            AddPart(t, PrimitiveType.Cube, "LegL", new Vector3(-0.12f, 0.41f, 0f), new Vector3(0.16f, 0.82f, 0.18f), bodyMat);
            AddPart(t, PrimitiveType.Cube, "LegR", new Vector3(0.12f, 0.41f, 0f), new Vector3(0.16f, 0.82f, 0.18f), bodyMat);
            AddPart(t, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.20f, 0f), new Vector3(0.52f, 0.40f, 0.34f), bodyMat);
            AddPart(t, PrimitiveType.Cube, "ArmL", new Vector3(-0.325f, 1.28f, 0f), new Vector3(0.13f, 0.64f, 0.15f), bodyMat);
            AddPart(t, PrimitiveType.Cube, "ArmR", new Vector3(0.325f, 1.28f, 0f), new Vector3(0.13f, 0.64f, 0.15f), bodyMat);
            AddPart(t, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.28f, 0.30f, 0.28f), skinMat);

            return root;
        }

        private static GameObject WeaponPrefab(VisualConfig cfg, ushort itemId)
        {
            switch (itemId)
            {
                case ItemIds.Ar47: return cfg.weaponAr47Model;
                case ItemIds.Smg9: return cfg.weaponSmg9Model;
                case ItemIds.Bolt98: return cfg.weaponBolt98Model;
                case ItemIds.Pistol92: return cfg.weaponPistolModel;
                default: return null;
            }
        }

        private static GameObject AddPart(Transform parent, PrimitiveType type, string name,
            Vector3 localPos, Vector3 localScale, Material material, Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                // Never let placeholder geometry shadow gameplay hitboxes.
                col.enabled = false;
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }

            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = localRot ?? Quaternion.identity;
            t.localScale = localScale;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            return go;
        }

        private static Material GetMaterial(Color color)
        {
            Color32 key = color;
            if (MaterialCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var mat = new Material(ResolveShader());
            mat.name = "Placeholder_" + ColorUtility.ToHtmlStringRGB(color);
            Color linear = key;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", linear);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", linear);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.25f);

            MaterialCache[key] = mat;
            return mat;
        }

        private static Shader ResolveShader()
        {
            if (_litShader == null)
            {
                Material seeded = Resources.Load<Material>("DefaultLit");
                _litShader = seeded != null ? seeded.shader : Shader.Find("Universal Render Pipeline/Lit");
                if (_litShader == null) _litShader = Shader.Find("Standard");
            }
            return _litShader;
        }
    }
}
