using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// Wires the Pro Rifle Pack character (Ch15) as the player/bot model: humanoid avatar from
    /// its own rig, every clip from the rifle pack in the controller, MeshyAnimator driving it.
    /// </summary>
    public static class ProRifleWiring
    {
        private const string FbxPath = "Assets/Art/Characters/pro_rifle/source/Ch15_nonPBR.fbx";
        private const string PrefabDir = "Assets/Prefabs/Art";
        private const string PackDir = "Assets/Art/Characters/anim_rifle_pack";
        private const string PrefabName = "CharacterCh15";
        private const string TexDir = "Assets/Art/Characters/pro_rifle/textures";
        private const string UnarmedDir = "Assets/Art/Characters/pro_rifle/unarmed";
        private const string XBotPath = "Assets/Art/Characters/anim_rifle_pack/X Bot.fbx";

        [MenuItem("PubgClone/Wire Pro Rifle Character")]
        public static void Run()
        {
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null) { Debug.LogError("[ProRifle] importer yok: " + FbxPath); return; }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            try
            {
                if (!Directory.Exists(TexDir)) Directory.CreateDirectory(TexDir);
                importer.ExtractTextures(TexDir);
                AssetDatabase.Refresh();
            }
            catch (System.Exception e) { Debug.LogWarning("[ProRifle] ExtractTextures: " + e.Message); }
            var files = Directory.Exists(TexDir) ? Directory.GetFiles(TexDir, "*_Diffuse.png") : new string[0];
            var normals = Directory.Exists(TexDir) ? Directory.GetFiles(TexDir, "*_Normal.png") : new string[0];
            System.Array.Sort(files);
            System.Array.Sort(normals);
            Debug.Log("[ProRifle] extracted diffuse=" + files.Length + " normal=" + normals.Length);

            Avatar avatar = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FbxPath))
                if (o is Avatar a && a.isHuman) { avatar = a; break; }
            Debug.Log("[ProRifle] avatar=" + (avatar != null ? avatar.name + " valid=" + avatar.isValid : "NULL"));

            var src = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (src == null) { Debug.LogError("[ProRifle] fbx yuklenemedi"); return; }

            var instance = Object.Instantiate(src);
            instance.name = PrefabName;

            foreach (var c in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in instance.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (var a in instance.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var a in instance.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);

            // Embedded FBX textures → URP Lit material(s), otherwise the character renders white.
            var texs = new List<Texture2D>();
            foreach (var f in files)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace((char)92, '/'));
                if (t != null) texs.Add(t);
            }
            var rdr = instance.GetComponentInChildren<Renderer>(true);
            var srcMats = rdr.sharedMaterials;
            var urp = Shader.Find("Universal Render Pipeline/Lit");
            var newMats = new Material[srcMats.Length];
            for (int mi = 0; mi < srcMats.Length; mi++)
            {
                string mname = srcMats[mi] != null ? srcMats[mi].name : "Ch15_" + mi;
                string tag = mname.Replace(" (Instance)", "");
                Texture2D diffuse = mi < texs.Count ? texs[mi] : null;
                Texture2D normal = mi < normals.Length
                    ? AssetDatabase.LoadAssetAtPath<Texture2D>(normals[mi].Replace((char)92, '/'))
                    : null;
                var m = new Material(urp != null ? urp : srcMats[mi].shader);
                if (diffuse != null) m.SetTexture("_BaseMap", diffuse);
                if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                string matPath = PrefabDir + "/Mat_Ch15_" + mi + ".mat";
                AssetDatabase.DeleteAsset(matPath);
                AssetDatabase.CreateAsset(m, matPath);
                newMats[mi] = m;
                Debug.Log("[ProRifle] mat " + mi + " '" + mname + "' diffuse=" + (diffuse != null ? diffuse.name : "null"));
            }
            rdr.sharedMaterials = newMats;

            var rs = instance.GetComponentsInChildren<Renderer>(true);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float scale = 1.80f / Mathf.Max(0.001f, b.size.y);
            instance.transform.localScale = Vector3.one * scale;
            Debug.Log("[ProRifle] pre-scale bounds=" + b.size.ToString("0.00") + " scale=" + scale.ToString("0.000")
                + " renderers=" + rs.Length + " bones=" + instance.GetComponentsInChildren<Transform>(true).Length);

            // Unarmed clips (Breathing Idle / Walking / Running): humanoid, retargeted off X Bot's avatar.
            Avatar xbotAvatar = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(XBotPath))
                if (o is Avatar a && a.isHuman) { xbotAvatar = a; break; }
            var unarmed = new Dictionary<string, AnimationClip>();
            if (xbotAvatar != null)
            {
                foreach (var f in Directory.GetFiles(UnarmedDir, "*.fbx"))
                {
                    string fp = f.Replace((char)92, '/');
                    var imp = AssetImporter.GetAtPath(fp) as ModelImporter;
                    if (imp == null) continue;
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    imp.sourceAvatar = xbotAvatar;
                    imp.materialImportMode = ModelImporterMaterialImportMode.None;
                    imp.SaveAndReimport();
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fp))
                    {
                        if (o is AnimationClip c && !c.name.StartsWith("__"))
                        {
                            string key = Path.GetFileNameWithoutExtension(f).ToLowerInvariant()
                                .Replace("breathing idle", "breathing idle").Replace("walking", "walking").Replace("running", "running");
                            unarmed[key] = c;
                            break;
                        }
                    }
                }
                Debug.Log("[ProRifle] unarmed clips=" + unarmed.Count);
            }

            // Animator controller with every rifle-pack clip as a state (state name = source file).
            string ctrlPath = PrefabDir + "/CharacterCh15.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = controller.layers[0].stateMachine;
            int added = 0;
            foreach (var f in Directory.GetFiles(PackDir, "*.fbx"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (name == "X Bot") continue;
                AnimationClip clip = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(PackDir + "/" + Path.GetFileName(f)))
                {
                    if (o is AnimationClip c && !c.name.StartsWith("__")) { clip = c; break; }
                }
                if (clip == null) continue;
                // MeshyAnimator expects "death from front"; the pack file is "death from the front".
                string stateName = name == "death from the front" ? "death from front" : name;
                var st = sm.AddState(stateName);
                st.motion = clip;
                added++;
            }
            foreach (var kv in unarmed)
            {
                var st = sm.AddState("unarmed " + kv.Key);
                st.motion = kv.Value;
                added++;
            }
            if (sm.states.Length > 0) sm.defaultState = sm.states[0].state;
            Debug.Log("[ProRifle] states=" + added);
            var mf = instance.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                Debug.Log("[ProRifle] mesh verts=" + mf.sharedMesh.vertexCount + " tris=" + (mf.sharedMesh.triangles.Length / 3)
                    + " mats=" + instance.GetComponentInChildren<Renderer>().sharedMaterials.Length);

            var animator = instance.GetComponentInChildren<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            if (instance.GetComponent<MeshyAnimator>() == null) instance.AddComponent<MeshyAnimator>();

            // Save prefab
            var flat = instance;
            var prefabPath = PrefabDir + "/" + PrefabName + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(flat, prefabPath);
            Object.DestroyImmediate(instance);
            Debug.Log("[ProRifle] prefab=" + prefabPath + " saved=" + (prefab != null));

            // Point VisualConfig at the new character.
            var cfg = AssetDatabase.LoadAssetAtPath<VisualConfig>("Assets/Resources/VisualConfig.asset");
            if (cfg != null && prefab != null)
            {
                cfg.playerModel = prefab;
                cfg.botModel = prefab;
                EditorUtility.SetDirty(cfg);
                AssetDatabase.SaveAssets();
                Debug.Log("[ProRifle] VisualConfig updated");
            }
        }
    }
}
