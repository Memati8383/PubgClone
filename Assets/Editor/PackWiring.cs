using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// Second-pass art wiring. Takes the pack drops under Assets/Art (weapons, loot props,
    /// vehicles, dressing props) and turns them into prefabs + VisualConfig slots.
    /// Run after ArtWiring (materials/character) so it can reuse the same prefab folder.
    /// </summary>
    public static class PackWiring
    {
        private const string PrefabDir = "Assets/Prefabs/Art";
        private const string VisualConfigPath = "Assets/Resources/VisualConfig.asset";

        [MenuItem("PubgClone/Wire Packs")]
        public static void Run()
        {
            Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();
            CapTextures();

            var cfg = AssetDatabase.LoadAssetAtPath<VisualConfig>(VisualConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<VisualConfig>();
                AssetDatabase.CreateAsset(cfg, VisualConfigPath);
            }

            // ---- weapons ----
            cfg.weaponSmg9Model = BuildWeapon("Assets/Art/Weapons/smg45/source/arms@smg45.fbx", 0.72f, "SMG45", "arms") ?? cfg.weaponSmg9Model;

            // ---- loot item visuals ----
            cfg.itemBandageModel = BuildProp("Assets/Art/Props/bandage/source/Bandage_LowRes.fbx", 0.14f, "ItemBandage", byHeight: false) ?? cfg.itemBandageModel;
            cfg.itemAmmoBoxModel = BuildProp("Assets/Art/Weapons/ammo_box/source/handgun_ammo_box_remake.glb", 0.16f, "ItemAmmoBox", byHeight: false) ?? cfg.itemAmmoBoxModel;
            cfg.itemMedBagModel = BuildProp("Assets/Art/Props/paramedic_bag/source/the_paramadic_bag.glb", 0.30f, "ItemMedBag", byHeight: false) ?? cfg.itemMedBagModel;
            cfg.itemBackpackModel = BuildProp("Assets/Art/Props/backpack/source/PackLP.fbx", 0.46f, "ItemBackpack", byHeight: false) ?? cfg.itemBackpackModel;
            cfg.itemVestModel = BuildProp("Assets/Art/Props/tactical_vest/source/tactical_vest.obj", 0.55f, "ItemVest", byHeight: false) ?? cfg.itemVestModel;
            cfg.itemHelmetModel = BuildProp("Assets/Art/Props/helmet/source/pubghelmet.fbx", 0.28f, "ItemHelmet", byHeight: false) ?? cfg.itemHelmetModel;

            // ---- dressing props ----
            cfg.containerModel = BuildProp("Assets/Art/Props/containers/source/container_pack.glb", 2.6f, "PropContainer", childName: "40ft_Low.005_2") ?? cfg.containerModel;
            cfg.tentModel = BuildProp("Assets/Art/Props/tent/source/Palatka_Low.fbx", 2.2f, "PropTent") ?? cfg.tentModel;
            cfg.watchtowerModel = BuildProp("Assets/Art/Props/watchtower/source/military_watchtower_1.glb", 6.0f, "PropWatchtower") ?? cfg.watchtowerModel;
            cfg.barrelModel = BuildProp("Assets/Art/Props/barrels/source/Barrels.fbx", 1.12f, "PropBarrel", childName: "Barrel_Black_01") ?? cfg.barrelModel;
            cfg.rockModel = BuildProp("Assets/Art/Nature/rocks/source/Stylised_Rock_Collection.fbx", 1.0f, "PropRock", childName: "Plain_Rock1", singleMesh: true) ?? cfg.rockModel;
            cfg.bushModel = BuildProp("Assets/Art/Nature/lilac_bush/source/Lilac_bush_pack.fbx", 1.0f, "PropBush", childName: "Lilac_bush_1", singleMesh: true) ?? cfg.bushModel;
            cfg.treeModel = BuildProp("Assets/Art/Nature/trees/source/tree_00.obj", 7.0f, "PropTree") ?? cfg.treeModel;
            cfg.treeModelB = BuildProp("Assets/Art/Nature/trees/source/tree_05.obj", 7.0f, "PropTreeB") ?? cfg.treeModelB;
            cfg.treeModelC = BuildProp("Assets/Art/Nature/trees/source/tree_10.obj", 7.0f, "PropTreeC") ?? cfg.treeModelC;

            // ---- vehicles / flight ----
            cfg.planeModel = BuildVehicle("Assets/Art/Vehicles/cargo_aircraft/source/cargo_aircraft.fbx", 30f, "CargoAircraft", yawFix: 90f) ?? cfg.planeModel;
            cfg.vehicleUazModel = BuildVehicle("Assets/Art/Vehicles/uaz/source/uaz_open.glb", 4.3f, "UAZ", dropName: "wheel") ?? cfg.vehicleUazModel;
            cfg.parachuteModel = BuildProp("Assets/Art/Props/parachute/source/canopy.obj", 5.0f, "ParachuteCanopy", byHeight: false) ?? cfg.parachuteModel;

            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PackWiring] done");
            Verify();
        }

        [MenuItem("PubgClone/Cap Pack Textures")]
        public static void CapTextures()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                if (imp.maxTextureSize > 1024)
                {
                    imp.maxTextureSize = 1024;
                    imp.SaveAndReimport();
                    n++;
                }
            }
            Debug.Log("[PackWiring] textures capped to 1024: " + n);
        }

        [MenuItem("PubgClone/Verify Pack Prefabs")]
        public static void Verify()
        {
            foreach (var f in new[] { "SMG45", "ItemBandage", "ItemAmmoBox", "ItemMedBag", "ItemBackpack", "ItemVest", "ItemHelmet",
                                      "PropContainer", "PropTent", "PropWatchtower", "PropBarrel", "PropRock", "PropBush",
                                      "PropTree", "PropTreeB", "PropTreeC", "CargoAircraft", "UAZ", "ParachuteCanopy" })
            {
                string path = PrefabDir + "/" + f + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { Debug.Log("[PackVerify] " + f + " MISSING"); continue; }
                var rs = prefab.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) { Debug.Log("[PackVerify] " + f + " NO RENDERER"); continue; }
                Bounds b = ComputeBounds(prefab);
                var mf = prefab.GetComponentInChildren<MeshFilter>(true);
                int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
                Debug.Log("[PackVerify] " + f + " renderers=" + rs.Length + " bounds=" + b.size.ToString("0.00") + " y0=" + b.min.y.ToString("0.00") + " meshTris=" + tris);
            }
        }

        // ---- geometry ----------------------------------------------------------------

        private static GameObject BuildWeapon(string assetPath, float targetLength, string name, string dropName = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) { Debug.LogWarning("[PackWiring] missing: " + assetPath); return null; }

            var instance = Object.Instantiate(src);
            instance.name = name;
            if (!string.IsNullOrEmpty(dropName))
            {
                foreach (var t in instance.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name.ToLowerInvariant().Contains(dropName)) Object.DestroyImmediate(t.gameObject);
                }
            }
            Prepare(instance);
            Normalize(instance, targetLength, alongLongest: true, addMuzzle: true);
            AssignTexturesFromSiblingDir(instance, assetPath);
            return SavePrefab(instance, name);
        }

        private static GameObject BuildProp(string assetPath, float targetSize, string name, string childName = null, bool byHeight = true, bool singleMesh = false)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) { Debug.LogWarning("[PackWiring] missing: " + assetPath); return null; }

            GameObject instance;
            if (!string.IsNullOrEmpty(childName))
            {
                Transform pick = null;
                foreach (var t in src.GetComponentsInChildren<Transform>(true))
                    if (t.name == childName) { pick = t; break; }
                if (pick == null) { Debug.LogWarning("[PackWiring] child missing: " + childName + " in " + assetPath); return null; }
                instance = Object.Instantiate(pick.gameObject);
                if (singleMesh)
                {
                    Transform pickOne = null;
                    var all = instance.GetComponentsInChildren<MeshFilter>(true);
                    foreach (var mf in all)
                    {
                        if (mf.sharedMesh == null || mf.transform == instance.transform) continue;
                        pickOne = mf.transform;
                        break;
                    }
                    if (pickOne == null && all.Length > 0) pickOne = all[0].transform;
                    if (pickOne != null)
                    {
                        var one = Object.Instantiate(pickOne.gameObject);
                        Object.DestroyImmediate(instance);
                        instance = one;
                    }
                }
            }
            else
            {
                instance = Object.Instantiate(src);
            }

            instance.name = name;
            Prepare(instance);
            Normalize(instance, targetSize, alongLongest: false, addMuzzle: false, byHeight: byHeight);
            AssignTexturesFromSiblingDir(instance, assetPath);
            return SavePrefab(instance, name);
        }

        private static GameObject BuildVehicle(string assetPath, float targetLength, string name, string dropName = null, float yawFix = 0f)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) { Debug.LogWarning("[PackWiring] missing: " + assetPath); return null; }

            var instance = Object.Instantiate(src);
            instance.name = name;
            if (!string.IsNullOrEmpty(dropName))
            {
                foreach (var t in instance.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name.ToLowerInvariant().Contains(dropName)) Object.DestroyImmediate(t.gameObject);
                }
            }
            Prepare(instance);
            Normalize(instance, targetLength, alongLongest: true, addMuzzle: false);
            AssignTexturesFromSiblingDir(instance, assetPath);
            return SavePrefab(instance, name, yawFix);
        }

        private static void Prepare(GameObject instance)
        {
            foreach (var c in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in instance.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (var a in instance.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var a in instance.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            BakeSkinned(instance);
        }

        private static void BakeSkinned(GameObject root)
        {
            var skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var smr in skinned)
            {
                if (smr == null) continue;
                Mesh baked = smr.sharedMesh;
                if (baked == null) continue;

                var go = new GameObject(smr.name + "_Baked");
                go.transform.SetParent(smr.transform.parent, false);
                go.transform.position = smr.transform.position;
                go.transform.rotation = smr.transform.rotation;
                go.transform.localScale = smr.transform.lossyScale;
                go.layer = smr.gameObject.layer;

                go.AddComponent<MeshFilter>().sharedMesh = baked;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = smr.sharedMaterials;

                Object.DestroyImmediate(smr.gameObject);
            }
        }

        private static void AssignTexturesFromSiblingDir(GameObject root, string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            if (dir.EndsWith("/source")) dir = dir.Substring(0, dir.Length - 7);
            string texDir = dir + "/textures";

            // Importer-supplied materials inside glb/fbx already carry their own textures.
            // Only override when the pack ships loose textures beside the model.
            if (!Directory.Exists(texDir)) return;
            Texture2D albedo = null, normal = null, metal = null, rough = null;
            foreach (var f in Directory.GetFiles(texDir))
            {
                string rel = f.Replace('\\', '/');
                int ai = rel.IndexOf("Assets/");
                if (ai > 0) rel = rel.Substring(ai);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rel);
                if (tex == null) continue;
                string n = Path.GetFileName(f).ToLowerInvariant();
                if (n.Contains("normal")) normal = tex;
                else if (n.Contains("metal")) metal = tex;
                else if (n.Contains("rough")) rough = tex;
                else if (n.Contains("color") || n.Contains("albedo") || n.Contains("basecolor") || n.Contains("base_color") || n.Contains("diffuse") || n.Contains("texture")) albedo = tex;
            }
            if (albedo == null && normal == null && metal == null && rough == null) return;

            var urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp == null) return;
            var mat = new Material(urp);

            string matPath = PrefabDir + "/Mat_" + root.name + ".mat";
            AssetDatabase.DeleteAsset(matPath);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (metal != null) mat.SetTexture("_MetallicGlossMap", metal);
            if (rough != null) mat.SetFloat("_Smoothness", 0.4f);

            AssetDatabase.CreateAsset(mat, matPath);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
        }

        private static void Normalize(GameObject go, float target, bool alongLongest, bool addMuzzle, bool byHeight = false)
        {
            Bounds b = ComputeBounds(go);
            Vector3 size = b.size;

            if (alongLongest)
            {
                Quaternion fix = Quaternion.identity;
                if (size.x >= size.y && size.x >= size.z) fix = Quaternion.Euler(0f, -90f, 0f);
                else if (size.y >= size.x && size.y >= size.z) fix = Quaternion.Euler(-90f, 0f, 0f);

                if (fix != Quaternion.identity)
                {
                    var holder = new GameObject("ModelRot");
                    holder.transform.SetParent(go.transform, false);
                    var kids = new List<Transform>();
                    foreach (Transform c in go.transform) if (c != holder.transform) kids.Add(c);
                    foreach (var c in kids) c.SetParent(holder.transform, true);
                    holder.transform.rotation = fix;
                }
            }

            // Three passes: glTF hierarchies settle their cached transforms after the first set.
            for (int pass = 0; pass < 3; pass++)
            {
                b = ComputeBounds(go);
                size = b.size;
                float longest = byHeight ? size.y : Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (longest < 0.00001f) return;
                float factor = target / longest;
                if (factor > 0.9999f && factor < 1.0001f) break;
                go.transform.localScale *= factor;
            }

            b = ComputeBounds(go);
            Vector3 delta = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            go.transform.position += delta;

            if (addMuzzle)
            {
                b = ComputeBounds(go);
                var muzzle = new GameObject("Muzzle");
                muzzle.transform.SetParent(go.transform, false);
                muzzle.transform.position = new Vector3(b.center.x, b.center.y, b.max.z);
                muzzle.transform.localPosition = go.transform.InverseTransformPoint(muzzle.transform.position);
            }
        }

        private static void RecalculateBounds(GameObject go, out Bounds b, out Vector3 size)
        {
            b = ComputeBounds(go);
            size = b.size;
        }

        /// <summary>Bounds from mesh local bounds x each renderer's matrix. Renderer.bounds is
        /// unreliable for glTF imports and edit-mode instances before the scene updates.</summary>
        private static Bounds ComputeBounds(GameObject go)
        {
            Bounds total = new Bounds();
            bool any = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                // Walk local TRS by hand: Unity's cached world matrices on freshly instantiated
                // glTF hierarchies are stale until the scene updates.
                Matrix4x4 m = Matrix4x4.identity;
                for (var t = mf.transform; t != null; t = t.parent)
                {
                    m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
                    if (t == go.transform) break;
                }
                Bounds lb = mesh.bounds;
                Vector3 c = lb.center, e = lb.extents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = c + new Vector3(
                        (i & 1) == 0 ? -e.x : e.x,
                        (i & 2) == 0 ? -e.y : e.y,
                        (i & 4) == 0 ? -e.z : e.z);
                    Vector3 world = m.MultiplyPoint3x4(corner);
                    if (!any) { total = new Bounds(world, Vector3.zero); any = true; }
                    else total.Encapsulate(world);
                }
            }
            return total;
        }

        /// <summary>Move the baked scale/offset onto a child so the prefab root stays identity.
        /// IslandDressing combines prefab meshes by reading the child's local matrix.</summary>
        private static GameObject FlattenRoot(GameObject root)
        {
            var t = root.transform;
            if (root.GetComponent<MeshFilter>() != null || root.GetComponent<Renderer>() != null)
            {
                // Mesh lives on the root itself: wrap it so the root can stay identity.
                var wrapper = new GameObject(root.name);
                root.name = "Content";
                root.transform.SetParent(wrapper.transform, false);
                return wrapper;
            }

            var holder = new GameObject("Content").transform;
            holder.SetParent(t, false);
            holder.localPosition = t.localPosition;
            holder.localRotation = t.localRotation;
            holder.localScale = t.localScale;

            var kids = new List<Transform>();
            foreach (Transform c in t) if (c != holder) kids.Add(c);
            foreach (var c in kids)
            {
                Vector3 lp = c.localPosition;
                Quaternion lr = c.localRotation;
                Vector3 ls = c.localScale;
                c.SetParent(holder, false);
                c.localPosition = lp;
                c.localRotation = lr;
                c.localScale = ls;
            }
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return root;
        }

        private static GameObject SavePrefab(GameObject instance, string name, float yawFix = 0f)
        {
            var flat = FlattenRoot(instance);
            if (Mathf.Abs(yawFix) > 0.01f)
            {
                var holder = flat.transform.Find("Content");
                if (holder != null)
                    holder.localRotation = Quaternion.Euler(0f, yawFix, 0f) * holder.localRotation;
                else
                    flat.transform.localRotation = Quaternion.Euler(0f, yawFix, 0f) * flat.transform.localRotation;
            }
            string path = PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(flat, path);
            Object.DestroyImmediate(flat);
            return prefab;
        }
    }
}
