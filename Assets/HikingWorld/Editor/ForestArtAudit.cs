using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static class ForestArtAudit
    {
        [MenuItem("Tools/Arunika/Art/Audit source assets")]
        public static void Audit()
        {
            var report = new StringBuilder();
            foreach (string path in new[] {
                         "Assets/Holotna/Mountain/Prefabs/Tree01A.prefab",
                         "Assets/Holotna/Mountain/Prefabs/Tree01B.prefab",
                         "Assets/URP GanzSe Free Camping Props/Prefabs/FCP__Tree_Type1_Color1.prefab",
                         "Assets/InnerverseInteractive/Ultimate Nature – " +
                             "Starter/Environment/Trees/Fir/Prefabs/UNS_Spruce_01.prefab"
                     })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                report.AppendLine(path);
                if (prefab == null)
                    continue;
                foreach (var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var m = r.GetComponent<MeshFilter>().sharedMesh;
                    report.AppendLine(
                        $"  {r.name}: {m.vertexCount} vertices; {m.triangles.Length/3} triangles; bounds {m.bounds}; local {r.transform.localScale}");
                    foreach (var mat in r.sharedMaterials)
                        report.AppendLine(
                            $"    {AssetDatabase.GetAssetPath(mat)} shader={mat.shader.name} texture={AssetDatabase.GetAssetPath(mat.mainTexture)}");
                }
            }
            foreach (var r in GameObject.Find("WORLD/Water").GetComponentsInChildren<Renderer>())
                report.AppendLine(
                    $"WATER {r.name} bounds {r.bounds} materials {string.Join(",",r.sharedMaterials.Select(m=>AssetDatabase.GetAssetPath(m)))}");
            foreach (var v in Object.FindObjectsByType<RegionalVegetation>().Take(6))
                foreach (var b in v.batches)
                    report.AppendLine(
                        $"VEGETATION {v.name} L{b.level} mesh={AssetDatabase.GetAssetPath(b.mesh)}:{b.mesh.name} count={b.matrices.Length} mats={string.Join(",",b.materials.Select(m=>AssetDatabase.GetAssetPath(m)))}");
            File.WriteAllText("Assets/HikingWorld/Reports/ForestArtAudit.txt", report.ToString());
            Debug.Log("Forest art audit saved");
        }
    }
}
