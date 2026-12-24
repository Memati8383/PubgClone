using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// The three unarmed FBX files each carry a full 115 MB copy of the character. Lift their
    /// clips into .anim assets once, point the controller at them, then drop the FBX sources.
    /// </summary>
    public static class UnarmedOptimize
    {
        private const string Dir = "Assets/Art/Characters/pro_rifle/unarmed";
        private const string CtrlPath = "Assets/Prefabs/Art/CharacterCh15.controller";
        private const string ClipDir = "Assets/Prefabs/Art";

        [MenuItem("PubgClone/Optimize Unarmed Clips")]
        public static void Run()
        {
            if (!Directory.Exists(Dir)) { Debug.Log("[Unarmed] dir yok"); return; }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
            if (controller == null) { Debug.LogError("[Unarmed] controller yok"); return; }

            var clips = new Dictionary<string, AnimationClip>();
            var toDelete = new List<string>();
            foreach (var f in Directory.GetFiles(Dir, "*.fbx"))
            {
                string fp = f.Replace((char)92, '/');
                string key = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                AnimationClip found = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fp))
                    if (o is AnimationClip c && !c.name.StartsWith("__")) { found = c; break; }
                if (found == null) continue;

                var copy = Object.Instantiate(found);
                copy.name = "Anim_Unarmed_" + key.Replace(" ", "_");
                string assetPath = ClipDir + "/" + copy.name + ".anim";
                AssetDatabase.DeleteAsset(assetPath);
                AssetDatabase.CreateAsset(copy, assetPath);
                clips[key] = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
                toDelete.Add(fp);
                Debug.Log("[Unarmed] clip " + key + " -> " + assetPath + " len=" + copy.length.ToString("0.00"));
            }

            var sm = controller.layers[0].stateMachine;
            foreach (var st in sm.states)
            {
                foreach (var kv in clips)
                {
                    if (st.state.name == "unarmed " + kv.Key)
                    {
                        st.state.motion = kv.Value;
                        Debug.Log("[Unarmed] state '" + st.state.name + "' bound to asset clip");
                    }
                }
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            foreach (var fp in toDelete) AssetDatabase.DeleteAsset(fp);
            AssetDatabase.Refresh();
            Debug.Log("[Unarmed] deleted " + toDelete.Count + " fbx sources");
        }
    }
}
