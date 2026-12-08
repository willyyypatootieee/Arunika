using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HikingWorld.Editor
{
    public static class CavePortalFinish
    {
        [MenuItem("Tools/Arunika/Art/13 Seal cave portal")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required");
            var cave = GameObject.Find("Gua Embun · winding cavern");
            if (cave.transform.Find("Rock portal thickness") != null)
                return;
            var mesh = cave.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices.ToList();
            var triangles = mesh.triangles.ToList();
            // Join inner and outer shells at both ends. Open edge strips exposed the backfaces in the review view.
            for (int end = 0; end < 2; end++)
                for (int side = 0; side < 12; side++)
                {
                    int row = end == 0 ? 0 : 23;
                    int k = (row * 12 + side) * 8;
                    int offset = end == 0 ? 0 : 3;
                    Vector3 a = vertices[k + offset], b = vertices[k + (end == 0 ? 1 : 2)],
                            c = vertices[k + 4 + (end == 0 ? 1 : 2)], d = vertices[k + 4 + offset];
                    int start = vertices.Count;
                    vertices.AddRange(new[] { a, b, c, d });
                    triangles.AddRange(end == 0 ? new[] { start, start + 1, start + 2, start, start + 2, start + 3 }
                                                : new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            cave.GetComponent<MeshCollider>().sharedMesh = null;
            cave.GetComponent<MeshCollider>().sharedMesh = mesh;
            EditorUtility.SetDirty(mesh);
            new GameObject("Rock portal thickness").transform.SetParent(cave.transform, false);
            foreach (Transform t in cave.transform)
                if (t.name == "Cave mouth buttress")
                    t.position -= Vector3.up * 1.5f;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
    }
}
