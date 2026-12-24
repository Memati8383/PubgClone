using UnityEditor;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>Sea mesh from the Sea part pack: one prefab with a tiling water material.</summary>
    public static class SeaWiring
    {
        private const string SrcPath = "Assets/Art/Props/sea/source/sea.obj";
        private const string TexPath = "Assets/Art/Props/sea/textures/sea_bump.png";
        private const string PrefabPath = "Assets/Prefabs/Art/Sea.prefab";

        [MenuItem("PubgClone/Wire Sea")]
        public static void Run()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(SrcPath);
            if (src == null) { Debug.LogError("[Sea] source obj yok"); return; }

            var inst = Object.Instantiate(src);
            inst.name = "Sea";
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            var urp = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(urp) { name = "Mat_Sea" };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
            Color deep = new Color(0.045f, 0.17f, 0.27f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", deep);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", deep);
            if (tex != null)
            {
                mat.SetTexture("_BumpMap", tex);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTextureScale("_BumpMap", new Vector2(48f, 48f));
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", new Vector2(48f, 48f));
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.10f, 0.30f, 0.45f, 1f));
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.72f);
            mat.SetFloat("_Metallic", 0.05f);

            string matPath = "Assets/Prefabs/Art/Mat_Sea.mat";
            AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(mat, matPath);

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath);
            Object.DestroyImmediate(inst);

            var cfg = AssetDatabase.LoadAssetAtPath<VisualConfig>("Assets/Resources/VisualConfig.asset");
            if (cfg != null && prefab != null)
            {
                cfg.seaModel = prefab;
                EditorUtility.SetDirty(cfg);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[Sea] done prefab=" + (prefab != null));
        }
    }
}
