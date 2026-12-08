using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static class NoonSceneInspection
    {
        [MenuItem("Tools/Arunika/Testing/Inspect noon revision sources")]
        public static void Inspect()
        {
            var text = new StringBuilder();
            foreach (var root in new[] { "WORLD/Water", "WORLD/Terrain", "WORLD/DistantWorld" })
            {
                var go = GameObject.Find(root);
                if (go == null)
                    continue;
                foreach (var f in go.GetComponentsInChildren<MeshFilter>().Take(root.Contains("Water") ? 100 : 3))
                    text.AppendLine(
                        $"{root}: {f.name} vertices={f.sharedMesh.vertexCount} bounds={f.GetComponent<Renderer>().bounds} mesh={AssetDatabase.GetAssetPath(f.sharedMesh)}");
            }
            foreach (var path in new[] { "Assets/Holotna/Mountain/Prefabs/Bridge01.prefab",
                                         "Assets/Harpia Games/Camping Pack/Prefabs/Nature/Pine tree 4.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true).Where(
                             f => f.GetComponent<Renderer>() != null))
                    text.AppendLine(
                        $"ASSET {path}: {f.name} {f.sharedMesh.bounds} tris={f.sharedMesh.triangles.Length / 3} materials={string.Join(",", f.GetComponent<Renderer>().sharedMaterials.Select(m => m.name))}");
            }
            foreach (var light in Object.FindObjectsByType<Light>())
                text.AppendLine($"LIGHT {light.name} {light.type} {light.intensity} {light.transform.eulerAngles}");
            var p = Object.FindAnyObjectByType<MountainPlayer>();
            foreach (var pipeline in p.GetComponent<MountainQuality>().pipelines)
                text.AppendLine(
                    $"PIPELINE {pipeline.name} scale={pipeline.renderScale} shadow={pipeline.shadowDistance} MSAA={pipeline.msaaSampleCount}");
            File.WriteAllText("Assets/HikingWorld/Reports/NoonSources.txt", text.ToString());
        }
    }
}
