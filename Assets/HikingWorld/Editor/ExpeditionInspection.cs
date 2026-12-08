using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        [MenuItem("Tools/Arunika/Testing/Inspect expedition revision")]
        public static void InspectExpedition()
        {
            Initialize();
            var lines = new List<string>();
            foreach (var t in player.landmarks)
                lines.Add($"LANDMARK {t.name}: {t.position}");
            foreach (var a in Object.FindObjectsByType<WildlifeAgent>())
                lines.Add(
                    $"ANIMAL {a.name}: {a.transform.position} animator={a.animator?.runtimeAnimatorController?.name}");
            foreach (var f in GameObject.Find("WORLD/Water").GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<Renderer>();
                if (r == null || r.sharedMaterial == null || r.sharedMaterial.shader.name != "Arunika/Alpine Water")
                    continue;
                lines.Add($"WATER {f.name}: {r.bounds} verts={f.sharedMesh.vertexCount}");
                if (f.name.Contains("stream"))
                    lines.Add(string.Join("\n", f.sharedMesh.vertices.Take(24).Select(
                                                    v => f.transform.TransformPoint(v).ToString("F2"))));
            }
            for (int z = 500; z <= 640; z += 20)
                lines.Add("GROUND " + z + ": " +
                          string.Join(" / ", Enumerable.Range(0, 8).Select(
                                                 i => $"{220+i*20}:{Ground(new Vector3(220+i*20,0,z)).y:F1}")));
            File.WriteAllLines(Folder + "/Reports/ExpeditionInspection.txt", lines);
        }
    }
}
