using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>Reports what the imported art under Assets/Art actually contains: meshes,
    /// bounds, clips, texture sizes. Run before wiring anything into VisualConfig.</summary>
    public static class ArtProbe
    {
        [MenuItem("PubgClone/Art Probe")]
        public static void Run()
        {
            var sb = new StringBuilder();
            string[] guids = AssetDatabase.FindAssets("", new[] { "Assets/Art" });
            var byRoot = new Dictionary<string, List<string>>();

            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Directory.Exists(path)) continue;

                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".fbx" && ext != ".glb" && ext != ".gltf" && ext != ".obj") continue;

                var objs = AssetDatabase.LoadAllAssetsAtPath(path);
                int meshes = 0, clips = 0, skins = 0;
                float maxY = 0f, minY = 0f, size = 0f;
                string clipNames = "";

                foreach (var o in objs)
                {
                    if (o is Mesh m) { meshes++; size = Mathf.Max(size, m.bounds.size.magnitude); }
                    else if (o is AnimationClip c) { if (!c.name.StartsWith("__")) { clips++; clipNames += c.name + ","; } }
                    else if (o is GameObject g && g.GetComponentInChildren<SkinnedMeshRenderer>() != null) { skins++; }
                }

                var root = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
                if (root != null)
                {
                    var rs = root.GetComponentsInChildren<Renderer>(true);
                    if (rs.Length > 0)
                    {
                        Bounds b = rs[0].bounds;
                        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                        maxY = b.size.y; minY = b.min.y; size = b.size.magnitude;
                    }
                }

                sb.AppendLine(string.Format("{0} | meshes={1} skins={2} clips={3} height={4:0.00} base={5:0.00}",
                    path.Replace("Assets/Art/", ""), meshes, skins, clips, maxY, minY));
                if (clips > 0) sb.AppendLine("    clips: " + clipNames.TrimEnd(','));
            }

            File.WriteAllText("Logs/artprobe.txt", sb.ToString());
            Debug.Log("[ArtProbe]\n" + sb);
        }
    }
}
