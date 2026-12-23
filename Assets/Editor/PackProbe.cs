using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PubgClone.EditorTools
{
    public static class PackProbe
    {
        [MenuItem("PubgClone/Pack Probe")]
        public static void Run()
        {
            var sb = new StringBuilder();
            foreach (var dir in new[] { "Assets/Art/Characters/anim_rifle_pack", "Assets/Art/Characters/anim_pistol_pack" })
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*.fbx"))
                {
                    string p = f.Replace(System.IO.Path.DirectorySeparatorChar, '/');
                    var objs = AssetDatabase.LoadAllAssetsAtPath(p);
                    string line = Path.GetFileName(p) + ": ";
                    foreach (var o in objs)
                    {
                        if (o is Avatar av) line += "Avatar(human=" + av.isHuman + ",valid=" + av.isValid + ") ";
                        else if (o is AnimationClip c && !c.name.StartsWith("__")) line += "Clip(" + c.name + "," + c.length.ToString("0.0") + "s) ";
                    }
                    var root = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (root != null)
                    {
                        var rs = root.GetComponentsInChildren<Renderer>(true);
                        line += "r=" + rs.Length;
                        if (rs.Length > 0)
                        {
                            var b = rs[0].bounds;
                            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                            line += " size=" + b.size.ToString("0.00") + " y0=" + b.min.y.ToString("0.00");
                        }
                        var an = root.GetComponentInChildren<Animator>();
                        line += " animator=" + (an != null);
                    }
                    sb.AppendLine(line);
                }
            }
            File.WriteAllText("Logs/packprobe.txt", sb.ToString());
        }
    }
}
