using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// Takes the raw Sketchfab imports under Assets/Art and turns them into game-ready prefabs:
    /// URP materials, unit scale, muzzle on +Z, Animator controller for the soldier. Run after
    /// importing new art, then wire the results into Resources/VisualConfig.asset.
    /// </summary>
    public static class ArtWiring
    {
        private const string PrefabDir = "Assets/Prefabs/Art";
        private const string VisualConfigPath = "Assets/Resources/VisualConfig.asset";
        private const string XBotPath = "Assets/Art/Characters/anim_rifle_pack/X Bot.fbx";
        private const string MeshyGlbPath = "Assets/Art/Characters/meshy/Character_output.glb";
        private const string MeshyAvatarPath = PrefabDir + "/MeshyHuman.asset";
        private const string RiflePackDir = "Assets/Art/Characters/anim_rifle_pack";
        private const string PistolPackDir = "Assets/Art/Characters/anim_pistol_pack";

        // Humanoid states the Meshy character drives. Clips come from the rifle pack,
        // retargeted onto the X Bot avatar and played through the Meshy humanoid avatar.
        private static readonly string[] MeshyHumanoidStates =
        {
            "idle", "idle aiming", "idle crouching", "walk forward", "run forward",
            "sprint forward", "walk crouching forward", "jump up", "jump loop", "death from front",
        };

        private static readonly string[] MeshyLoopStates =
        {
            "idle", "idle aiming", "idle crouching", "walk forward", "run forward",
            "sprint forward", "walk crouching forward", "jump loop",
        };

        [MenuItem("PubgClone/Wire Art")]
        public static void Run()
        {
            Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();

            ConvertMaterials();

            var ar = BuildWeapon("Assets/Art/Weapons/ak47/source/ak47-animated.fbx", 0.95f, "AR47");
            var bolt = BuildKar98k("Bolt98");
            var pistol = BuildWeapon("Assets/Art/Weapons/p92/source/arms@beretta.fbx", 0.40f, "P92", dropName: "armsmesh");
            var crate = BuildProp("Assets/Art/Props/supply_crate/source/Open Lid.fbx", 0.9f, "LootCrate");
            var soldier = BuildSoldier();
            SetupHumanoidAvatars();
            var character = BuildMeshyCharacter() ?? BuildCharacter();

            WireVisualConfig(ar, bolt, pistol, crate, character ?? soldier);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArtWiring] done");
        }

        // ---- materials ---------------------------------------------------------------

        private static void ConvertMaterials()
        {
            var urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp == null) { Debug.LogError("[ArtWiring] URP/Lit yok"); return; }

            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                if (mat.shader == urp) { FixChannels(mat); continue; }

                mat.shader = urp;
                FixChannels(mat);
                EditorUtility.SetDirty(mat);
            }
        }

        private static void FixChannels(Material m)
        {
            if (m.HasProperty("_BaseColor") && m.HasProperty("_Color"))
            {
                var c = m.GetColor("_Color");
                if (c.a > 0f) m.SetColor("_BaseColor", c);
            }
            if (m.HasProperty("_MainTex") && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == null)
            {
                var t = m.GetTexture("_MainTex");
                if (t != null) m.SetTexture("_BaseMap", t);
            }
        }

        // ---- geometry ----------------------------------------------------------------

        private static GameObject BuildWeapon(string assetPath, float targetLength, string name, string dropName = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) { Debug.LogWarning("[ArtWiring] yok: " + assetPath); return null; }

            var instance = Object.Instantiate(src);
            instance.name = name;
            if (!string.IsNullOrEmpty(dropName))
            {
                // FPS rigs ship their own arms; a weapon held by the world character must not carry them.
                foreach (var t in instance.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name.ToLowerInvariant().Contains(dropName)) Object.DestroyImmediate(t.gameObject);
                }
            }
            StripAnimator(instance);
            StripPhysics(instance);
            BakeSkinned(instance);
            Normalize(instance, targetLength, alongLongest: true, addMuzzle: true);
            string texDir = Path.GetDirectoryName(assetPath).Replace(System.IO.Path.DirectorySeparatorChar, '/');
            if (texDir.EndsWith("/source")) texDir = texDir.Substring(0, texDir.Length - 7);
            AssignTextures(instance, texDir + "/textures", null);
            return SavePrefab(instance, name);
        }

        /// <summary>The Kar98k arrived as 13 separate OBJ parts — assemble them under one root.</summary>
        private static GameObject BuildKar98k(string name)
        {
            string dir = "Assets/Art/Weapons/kar98k";
            if (!Directory.Exists(dir)) { Debug.LogWarning("[ArtWiring] kar98k klasoru yok"); return null; }

            var root = new GameObject(name);
            var files = Directory.GetFiles(dir, "model_*.obj");
            System.Array.Sort(files);
            int added = 0;
            foreach (var f in files)
            {
                string p = f.Replace(System.IO.Path.DirectorySeparatorChar, '/');
                var part = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (part == null) continue;
                var inst = Object.Instantiate(part, root.transform);
                inst.name = Path.GetFileNameWithoutExtension(p);
                added++;
            }
            if (added == 0) { Object.DestroyImmediate(root); return null; }
            StripPhysics(root);

            Normalize(root, 1.05f, alongLongest: true, addMuzzle: true);
            return SavePrefab(root, name);
        }

        private static GameObject BuildProp(string assetPath, float targetHeight, string name)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) { Debug.LogWarning("[ArtWiring] yok: " + assetPath); return null; }

            var instance = Object.Instantiate(src);
            instance.name = name;
            StripPhysics(instance);
            BakeSkinned(instance);
            Normalize(instance, targetHeight, alongLongest: false, addMuzzle: false);
            string texDir = Path.GetDirectoryName(assetPath).Replace(System.IO.Path.DirectorySeparatorChar, '/');
            if (texDir.EndsWith("/source")) texDir = texDir.Substring(0, texDir.Length - 7);
            AssignTextures(instance, texDir + "/textures", null);
            return SavePrefab(instance, name);
        }

        private static GameObject BuildSoldier()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/tactical_soldier/source/soldier.glb");
            if (src == null) { Debug.LogWarning("[ArtWiring] soldier.glb yok"); return null; }

            var instance = Object.Instantiate(src);
            instance.name = "Soldier";
            StripPhysics(instance);
            Normalize(instance, 1.80f, alongLongest: false, addMuzzle: false);

            // Animator controller with every imported clip as a state.
            var clips = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Characters/tactical_soldier/source/soldier.glb"))
            {
                if (o is AnimationClip c && !c.name.StartsWith("__")) clips.Add(c);
            }

            string ctrlPath = PrefabDir + "/Soldier.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = controller.layers[0].stateMachine;
            foreach (var c in clips)
            {
                var st = sm.AddState(c.name);
                st.motion = c;
            }

            var animator = instance.GetComponentInChildren<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var driver = instance.GetComponent<SoldierAnimator>();
            if (driver == null) driver = instance.AddComponent<SoldierAnimator>();

            return SavePrefab(instance, "Soldier");
        }

        /// <summary>
        /// A skinned weapon has no animator in the world: bones sit at their prefab pose and the
        /// skinned bounds do not match the geometry, which puts the magazine beside the gun.
        /// Freeze the bind pose into a plain MeshRenderer once and the weapon is geometry again.
        /// </summary>
        private static void BakeSkinned(GameObject root)
        {
            var skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var smr in skinned)
            {
                if (smr == null) continue;
                // BakeMesh only works in play mode; the bind-pose mesh in sharedMesh is exactly
                // what a static weapon needs.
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

        /// <summary>Bind the loose PBR textures that ship next to the model.</summary>
        private static void AssignTextures(GameObject root, string texDir, string partName)
        {
            if (!Directory.Exists(texDir)) { Debug.LogWarning("[ArtWiring] texdir yok: " + texDir); return; }
            string[] files = Directory.GetFiles(texDir);
            Texture2D albedo = null, normal = null, metal = null, rough = null;

            foreach (var f in files)
            {
                string n = Path.GetFileName(f).ToLowerInvariant();
                bool match = string.IsNullOrEmpty(partName) || n.Contains(partName.ToLowerInvariant());
                if (!match) continue;
                string rel = f.Replace(System.IO.Path.DirectorySeparatorChar, '/');
                int ai = rel.IndexOf("Assets/");
                if (ai > 0) rel = rel.Substring(ai);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(rel);
                if (tex == null) continue;
                if (n.Contains("normal") || n.EndsWith("_n.png")) normal = tex;
                else if (n.Contains("metal")) metal = tex;
                else if (n.Contains("rough")) rough = tex;
                else if (n.Contains("color") || n.Contains("albedo") || n.Contains("basecolor") || n.Contains("base_color")) albedo = tex;
            }

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            // A runtime Material does not survive prefab serialisation — it has to be an asset.
            string matPath = PrefabDir + "/Mat_" + root.name + ".mat";
            AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(mat, matPath);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (metal != null) mat.SetTexture("_MetallicGlossMap", metal);
            if (rough != null && rough != null) mat.SetFloat("_Smoothness", 0.4f);

            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
        }

        /// <summary>Imported GLB/FBX bring their own colliders; ours would fight the CharacterController.</summary>
        private static readonly string[] RiflePackLoops =
        {
            "idle", "idle aiming", "idle crouching", "idle crouching aiming",
            "walk forward", "walk forward left", "walk forward right", "walk left", "walk right",
            "walk backward", "walk backward left", "walk backward right",
            "walk crouching forward", "walk crouching left", "walk crouching right",
            "walk crouching backward", "run forward", "run backward", "run left", "run right",
            "sprint forward", "sprint left", "sprint right", "sprint backward",
            "jump loop",
        };

        /// <summary>
        /// Mixamo packs arrive generic and with their own avatars. X Bot is the skeleton the clips
        /// were authored on, so it gets a humanoid avatar built from itself; every clip fbx copies
        /// that avatar, which is what makes the clips retarget to any other humanoid rig.
        /// </summary>
        public static Avatar SetupHumanoidAvatars()
        {
            var xbotImporter = AssetImporter.GetAtPath(XBotPath) as ModelImporter;
            if (xbotImporter == null) { Debug.LogWarning("[ArtWiring] X Bot.fbx importer yok"); return null; }

            xbotImporter.animationType = ModelImporterAnimationType.Human;
            xbotImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            xbotImporter.SaveAndReimport();

            Avatar xbotAvatar = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(XBotPath))
            {
                if (o is Avatar a && a.isHuman) { xbotAvatar = a; break; }
            }
            if (xbotAvatar == null) { Debug.LogError("[ArtWiring] X Bot humanoid avatar uretilemedi"); return null; }
            Debug.Log("[ArtWiring] X Bot avatar: " + xbotAvatar.name + " human=" + xbotAvatar.isHuman + " valid=" + xbotAvatar.isValid);

            foreach (var dir in new[] { RiflePackDir, PistolPackDir })
            {
                if (!Directory.Exists(dir)) continue;
                int retargeted = 0;
                foreach (var f in Directory.GetFiles(dir, "*.fbx"))
                {
                    string name = Path.GetFileNameWithoutExtension(f);
                    if (name == "X Bot") continue;
                    string assetPath = dir + "/" + Path.GetFileName(f);
                    var imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                    if (imp == null) continue;
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    imp.sourceAvatar = xbotAvatar;
                    imp.SaveAndReimport();
                    retargeted++;
                }
                Debug.Log("[ArtWiring] humanoid clips wired (" + dir + "): " + retargeted);
            }
            return xbotAvatar;
        }

        /// <summary>
        /// glTFast imports the Meshy glb without a ModelImporter, so no avatar is generated for it.
        /// Build the humanoid avatar by hand from the rig hierarchy; bone names are Mixamo-style.
        /// </summary>
        private static Avatar BuildMeshyHumanoidAvatar(GameObject instance)
        {
            var map = new Dictionary<string, string>
            {
                { "Hips", "Hips" }, { "Spine", "Spine02" }, { "Chest", "Spine01" }, { "UpperChest", "Spine" },
                { "Neck", "neck" }, { "Head", "Head" },
                { "LeftShoulder", "LeftShoulder" }, { "LeftUpperArm", "LeftArm" }, { "LeftLowerArm", "LeftForeArm" }, { "LeftHand", "LeftHand" },
                { "RightShoulder", "RightShoulder" }, { "RightUpperArm", "RightArm" }, { "RightLowerArm", "RightForeArm" }, { "RightHand", "RightHand" },
                { "LeftUpperLeg", "LeftUpLeg" }, { "LeftLowerLeg", "LeftLeg" }, { "LeftFoot", "LeftFoot" }, { "LeftToes", "LeftToeBase" },
                { "RightUpperLeg", "RightUpLeg" }, { "RightLowerLeg", "RightLeg" }, { "RightFoot", "RightFoot" }, { "RightToes", "RightToeBase" },
                { "Left Thumb Proximal", "LeftHandThumb1" }, { "Left Thumb Intermediate", "LeftHandThumb2" }, { "Left Thumb Distal", "LeftHandThumb3" },
                { "Left Index Proximal", "LeftHandIndex1" }, { "Left Index Intermediate", "LeftHandIndex2" }, { "Left Index Distal", "LeftHandIndex3" },
                { "Left Middle Proximal", "LeftHandMiddle1" }, { "Left Middle Intermediate", "LeftHandMiddle2" }, { "Left Middle Distal", "LeftHandMiddle3" },
                { "Left Ring Proximal", "LeftHandRing1" }, { "Left Ring Intermediate", "LeftHandRing2" }, { "Left Ring Distal", "LeftHandRing3" },
                { "Left Little Proximal", "LeftHandPinky1" }, { "Left Little Intermediate", "LeftHandPinky2" }, { "Left Little Distal", "LeftHandPinky3" },
                { "Right Thumb Proximal", "RightHandThumb1" }, { "Right Thumb Intermediate", "RightHandThumb2" }, { "Right Thumb Distal", "RightHandThumb3" },
                { "Right Index Proximal", "RightHandIndex1" }, { "Right Index Intermediate", "RightHandIndex2" }, { "Right Index Distal", "RightHandIndex3" },
                { "Right Middle Proximal", "RightHandMiddle1" }, { "Right Middle Intermediate", "RightHandMiddle2" }, { "Right Middle Distal", "RightHandMiddle3" },
                { "Right Ring Proximal", "RightHandRing1" }, { "Right Ring Intermediate", "RightHandRing2" }, { "Right Ring Distal", "RightHandRing3" },
                { "Right Little Proximal", "RightHandPinky1" }, { "Right Little Intermediate", "RightHandPinky2" }, { "Right Little Distal", "RightHandPinky3" },
            };

            var byName = new Dictionary<string, Transform>();
            var skeleton = new List<SkeletonBone>();
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t == instance.transform) continue;
                if (!byName.ContainsKey(t.name)) byName[t.name] = t;
                skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
            }

            var human = new List<HumanBone>();
            foreach (var kv in map)
            {
                if (!byName.ContainsKey(kv.Value))
                {
                    Debug.LogWarning("[ArtWiring] Meshy riginde kemik yok: " + kv.Value);
                    continue;
                }
                human.Add(new HumanBone { humanName = kv.Key, boneName = kv.Value, limit = new HumanLimit { useDefaultValues = true } });
            }

            var desc = new HumanDescription
            {
                human = human.ToArray(),
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
            };

            var avatar = AvatarBuilder.BuildHumanAvatar(instance, desc);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError("[ArtWiring] Meshy humanoid avatar gecersiz: " + (avatar == null ? "null" : "valid=" + avatar.isValid + " human=" + avatar.isHuman));
                return null;
            }
            avatar.name = "MeshyHuman";
            AssetDatabase.DeleteAsset(MeshyAvatarPath);
            AssetDatabase.CreateAsset(avatar, MeshyAvatarPath);
            return avatar;
        }

        /// <summary>Meshy soldier: its own rig plus the walk/run cycles from the same export family.</summary>
        private static GameObject BuildMeshyCharacter()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyGlbPath);
            if (src == null) return null;

            var instance = Object.Instantiate(src);
            instance.name = "CharacterMeshy";
            StripPhysics(instance);
            StripAnimator(instance);
            Normalize(instance, 1.80f, alongLongest: false, addMuzzle: false);

            var meshyAvatar = BuildMeshyHumanoidAvatar(instance);

            string ctrlPath = PrefabDir + "/MeshyCharacter.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = controller.layers[0].stateMachine;
            var stateByName = new Dictionary<string, AnimatorState>();
            var clipPathByState = new Dictionary<string, string>();
            AnimatorState idleState = null;
            int humanoidAdded = 0;

            foreach (var stateName in MeshyHumanoidStates)
            {
                // The pack ships the death take as "death from the front.fbx".
                string fileName = stateName == "death from front" ? "death from the front" : stateName;
                string clipPath = RiflePackDir + "/" + fileName + ".fbx";
                AnimationClip clip = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(clipPath))
                {
                    if (o is AnimationClip c && !c.name.StartsWith("__")) { clip = c; break; }
                }
                if (clip == null) { Debug.LogWarning("[ArtWiring] klip yok: " + clipPath); continue; }
                bool loop = System.Array.IndexOf(MeshyLoopStates, stateName) >= 0;
                clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
                var st = sm.AddState(stateName);
                st.motion = clip;
                clipPathByState[stateName] = clipPath;
                stateByName[stateName] = st;
                if (stateName == "idle") idleState = st;
                humanoidAdded++;
            }
            if (idleState != null) sm.defaultState = idleState;

            int backupAdded = 0;
            foreach (var file in new[] { "Animation_Walking_withSkin.glb", "Animation_Running_withSkin.glb" })
            {
                string clipPath = "Assets/Art/Characters/meshy/" + file;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(clipPath))
                {
                    if (!(o is AnimationClip c) || c.name.StartsWith("__")) continue;
                    c.wrapMode = WrapMode.Loop;
                    string state = file.Contains("Running") ? "meshy_run" : "meshy_walk";
                    var st = sm.AddState(state);
                    st.motion = c;
                    stateByName[state] = st;
                    clipPathByState[state] = clipPath;
                    backupAdded++;
                    break;
                }
            }

            Debug.Log("[ArtWiring] meshy states: " + (humanoidAdded + backupAdded) + " (humanoid=" + humanoidAdded + ", backup=" + backupAdded + ")");
            foreach (var kv in stateByName)
            {
                var clip = kv.Value.motion as AnimationClip;
                string clipPath;
                clipPathByState.TryGetValue(kv.Key, out clipPath);
                var imp = clipPath != null ? AssetImporter.GetAtPath(clipPath) as ModelImporter : null;
                string avatarName = imp == null ? "gltf" : (imp.sourceAvatar != null ? imp.sourceAvatar.name : (imp.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel ? "self" : "none"));
                Debug.Log("[ArtWiring] meshy state '" + kv.Key + "' clip='" + (clip != null ? clip.name : "null") + "' human=" + (clip != null && clip.isHumanMotion) + " sourceAvatar=" + avatarName);
            }

            // Materials inside an imported model are read-only; build our own asset and bind it.
            Texture2D albedo = null;
            var glbData = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Characters/meshy/Character_output.glb");
            foreach (var o in glbData) if (o is Texture2D t) { albedo = t; break; }

            var urp = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(urp);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            string matPath = PrefabDir + "/Mat_CharacterMeshy.mat";
            AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(mat, matPath);

            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }

            var animator = instance.GetComponentInChildren<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = meshyAvatar;
            animator.applyRootMotion = false;
            Debug.Log("[ArtWiring] meshy prefab avatar=" + (meshyAvatar != null ? meshyAvatar.name + " human=" + meshyAvatar.isHuman + " valid=" + meshyAvatar.isValid : "NULL"));
            if (instance.GetComponent<MeshyAnimator>() == null) instance.AddComponent<MeshyAnimator>();

            return SavePrefab(instance, "CharacterMeshy");
        }

        /// <summary>X Bot from the locomotion packs: same rig the clips were authored on.</summary>
        private static GameObject BuildCharacter()
        {
            // Soldier mesh; fall back to X Bot if the soldier is missing.
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/tactical_soldier/source/soldier.glb");
            if (src == null) src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/anim_rifle_pack/X Bot.fbx");
            if (src == null) { Debug.LogWarning("[ArtWiring] X Bot.fbx yok"); return null; }

            var instance = Object.Instantiate(src);
            instance.name = "Character";
            StripPhysics(instance);
            StripAnimator(instance);
            Normalize(instance, 1.80f, alongLongest: false, addMuzzle: false);

            string ctrlPath = PrefabDir + "/Character.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = controller.layers[0].stateMachine;

            // Rifle-pack clips live on the X Bot skeleton; the soldier has its own 23 clips on its
            // own rig, so the source determines which set drives the controller.
            bool soldierRig = src.name.ToLowerInvariant().Contains("soldier");
            string packDir = soldierRig ? "Assets/Art/Characters/tactical_soldier/source" : "Assets/Art/Characters/anim_rifle_pack";
            string packFilter = soldierRig ? "*.glb" : "*.fbx";
            int added = 0;
            foreach (var f in Directory.GetFiles(packDir, packFilter))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (name == "X Bot") continue;

                string assetPath = packDir + "/" + Path.GetFileName(f);
                if (soldierRig) continue;   // handled below: all clips come from the single glb
                AnimationClip clip = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                {
                    if (o is AnimationClip c && !c.name.StartsWith("__")) { clip = c; break; }
                }
                if (clip == null) continue;

                bool loop = System.Array.IndexOf(RiflePackLoops, name) >= 0;
                clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;

                var st = sm.AddState(name);
                st.motion = clip;
                added++;
            }
            if (soldierRig)
            {
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(packDir + "/soldier.glb"))
                {
                    if (!(o is AnimationClip c) || c.name.StartsWith("__")) continue;
                    c.wrapMode = (c.name.Contains("idle") || c.name.Contains("walk") || c.name.Contains("run") || c.name.Contains("pron") || c.name.Contains("crouch") || c.name.Contains("jump")) ? WrapMode.Loop : WrapMode.ClampForever;
                    var st = sm.AddState(c.name);
                    st.motion = c;
                    added++;
                }
            }
            Debug.Log("[ArtWiring] character states: " + added);

            var animator = instance.GetComponentInChildren<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            if (soldierRig)
            {
                if (instance.GetComponent<SoldierAnimator>() == null) instance.AddComponent<SoldierAnimator>();
            }
            else if (instance.GetComponent<LocomotionAnimator>() == null) instance.AddComponent<LocomotionAnimator>();

            return SavePrefab(instance, "Character");
        }

        private static void StripPhysics(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
        }

        private static void StripAnimator(GameObject go)
        {
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach (var a in go.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
        }

        /// <summary>Scale to a target size, put the long axis on +Z (weapons) and drop the base to y=0.</summary>
        private static void Normalize(GameObject go, float target, bool alongLongest, bool addMuzzle)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

            Vector3 size = b.size;
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (longest < 0.0001f) return;

            if (alongLongest)
            {
                // Rotate the CONTENT, never the root: gameplay code overwrites the root rotation
                // every frame (aim direction), which would undo a root-level fixup.
                Quaternion fix = Quaternion.identity;
                if (size.x >= size.y && size.x >= size.z) fix = Quaternion.Euler(0f, -90f, 0f);
                else if (size.y >= size.x && size.y >= size.z) fix = Quaternion.Euler(-90f, 0f, 0f);

                if (fix != Quaternion.identity)
                {
                    var holder = new GameObject("Model");
                    holder.transform.SetParent(go.transform, false);
                    var kids = new System.Collections.Generic.List<Transform>();
                    foreach (Transform c in go.transform) if (c != holder.transform) kids.Add(c);
                    foreach (var c in kids) c.SetParent(holder.transform, true);
                    holder.transform.rotation = fix;
                }
                RecalculateBounds(go, out b, out size);
                longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            }

            float scale = target / longest;
            go.transform.localScale = Vector3.one * scale;

            RecalculateBounds(go, out b, out size);
            Vector3 delta = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            go.transform.position += delta;

            if (addMuzzle)
            {
                RecalculateBounds(go, out b, out size);
                var muzzle = new GameObject("Muzzle");
                muzzle.transform.SetParent(go.transform, false);
                muzzle.transform.position = new Vector3(b.center.x, b.center.y, b.max.z);
                muzzle.transform.localPosition = go.transform.InverseTransformPoint(muzzle.transform.position);
            }
        }

        private static void RecalculateBounds(GameObject go, out Bounds b, out Vector3 size)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            size = b.size;
        }

        private static GameObject SavePrefab(GameObject instance, string name)
        {
            string path = PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        // ---- config ------------------------------------------------------------------

        private static void WireVisualConfig(GameObject ar, GameObject bolt, GameObject pistol, GameObject crate, GameObject soldier)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<VisualConfig>(VisualConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<VisualConfig>();
                AssetDatabase.CreateAsset(cfg, VisualConfigPath);
            }

            if (ar != null) cfg.weaponAr47Model = ar;
            if (bolt != null) cfg.weaponBolt98Model = bolt;
            if (pistol != null) cfg.weaponPistolModel = pistol;
            if (crate != null) cfg.lootBoxModel = crate;
            if (soldier != null) { cfg.playerModel = soldier; cfg.botModel = soldier; }

            EditorUtility.SetDirty(cfg);
        }
    }
}
