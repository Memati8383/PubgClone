using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// One-time importer for the Mixamo action set downloaded for the Ch15 character.
    /// Each FBX is imported as Humanoid, its animation clip is lifted into an .anim asset
    /// under Assets/Prefabs/Art/ActionClips, then the 115 MB FBX (mesh copy) is deleted.
    /// Safe to re-run: existing .anim clips are kept.
    /// </summary>
    public static class DownloadedAnimWiring
    {
        private const string DownloadDir = "C:/Users/USER/Downloads";
        private const string StageDir = "Assets/Art/Characters/anim_missing";
        private const string ClipDir = "Assets/Prefabs/Art/ActionClips";

        // source file -> (clip slug, loop?)
        private static readonly Dictionary<string, (string Slug, bool Loop)> Map = new Dictionary<string, (string, bool)>
        {
            { "Throw Grenade.fbx", ("throw grenade", false) },
            { "Hit Reaction.fbx", ("hit heavy", false) },
            { "Hit Reaction (1).fbx", ("hit medium", false) },
            { "Hit Reaction (2).fbx", ("hit short", false) },
            { "Walking Hit Reaction.fbx", ("hit walking", false) },
            { "Rifle Prone Hit Reaction.fbx", ("hit prone", false) },
            { "Prone Idle.fbx", ("prone idle", true) },
            { "Crouch To Prone.fbx", ("crouch to prone", false) },
            { "Prone To Crouch Transition.fbx", ("prone to crouch", false) },
            { "Prone Forward Stop.fbx", ("prone forward stop", false) },
            { "Prone Backwards Start.fbx", ("prone backwards start", false) },
            { "Prone Backwards Stop.fbx", ("prone backwards stop", false) },
            { "Prone Left Turn.fbx", ("prone left turn", false) },
            { "Prone Right Turn.fbx", ("prone right turn", false) },
            { "Prone Reloading.fbx", ("prone reloading", true) },
            { "Prone Firing Rifle.fbx", ("prone firing", true) },
            { "Prone Death.fbx", ("prone death", false) },
        };

        [MenuItem("PubgClone/Wire Downloaded Animations")]
        public static void Run()
        {
            Directory.CreateDirectory(ClipDir);
            if (!AssetDatabase.IsValidFolder(StageDir)) AssetDatabase.CreateFolder("Assets/Art/Characters", "anim_missing");

            int imported = 0, skipped = 0;
            foreach (var kv in Map)
            {
                string slug = kv.Value.Slug;
                string assetPath = ClipDir + "/Anim_" + slug.Replace(" ", "_") + ".anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null) { skipped++; continue; }

                string source = DownloadDir + "/" + kv.Key;
                if (!File.Exists(source))
                {
                    Debug.LogWarning("[DownloadedAnim] kaynak yok: " + source);
                    continue;
                }

                string staged = StageDir + "/" + kv.Key;
                File.Copy(source, staged, true);
                AssetDatabase.ImportAsset(staged, ImportAssetOptions.ForceUpdate);

                string assetPathForward = staged.Replace((char)92, '/');
                var importer = AssetImporter.GetAtPath(assetPathForward) as ModelImporter;
                if (importer != null)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.importAnimation = true;
                    importer.SaveAndReimport();
                }

                AnimationClip found = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(assetPathForward))
                {
                    if (o is AnimationClip c && !c.name.StartsWith("__")) { found = c; break; }
                }
                if (found == null)
                {
                    Debug.LogWarning("[DownloadedAnim] klip yok: " + kv.Key);
                    AssetDatabase.DeleteAsset(assetPathForward);
                    continue;
                }

                var copy = Object.Instantiate(found);
                copy.name = slug;
                copy.wrapMode = kv.Value.Loop ? WrapMode.Loop : WrapMode.ClampForever;
                var settings = AnimationUtility.GetAnimationClipSettings(copy);
                settings.loopTime = kv.Value.Loop;
                AnimationUtility.SetAnimationClipSettings(copy, settings);
                AssetDatabase.CreateAsset(copy, assetPath);
                EditorUtility.SetDirty(copy);

                AssetDatabase.DeleteAsset(assetPathForward);
                imported++;
                Debug.Log("[DownloadedAnim] " + kv.Key + " -> " + assetPath + " len=" + copy.length.ToString("0.00") + " human=" + copy.isHumanMotion);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DownloadedAnim] bitti: imported=" + imported + " skipped=" + skipped);
        }
    }
}
