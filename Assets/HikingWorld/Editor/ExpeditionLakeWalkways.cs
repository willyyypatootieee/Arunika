using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        [MenuItem("Tools/Arunika/Art/29 Legacy lake boardwalks")]
        public static void LakeBoardwalks()
        {
            Initialize();
            if (root.Find("Lake boardwalks complete") != null)
                throw new InvalidOperationException("Boardwalks already applied");
            var group = Group("Lake boardwalks complete", root);
            var bounds = LakeFilters()
                             .Where(f => !f.name.StartsWith("Telaga"))
                             .Select(f => f.GetComponent<Renderer>().bounds)
                             .ToArray();
            float Radius(Vector3 p, Bounds b) =>
                new Vector2((p.x - b.center.x) / b.extents.x, (p.z - b.center.z) / b.extents.z).magnitude;
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                bool changed = false;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    foreach (var b in bounds)
                    {
                        float r = Radius(p, b);
                        if (r > 1.24f)
                            continue;
                        float target = b.center.y - 2.7f + 3.7f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1, r));
                        p.y = Mathf.Lerp(p.y, target, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.95f, 1.24f, r)));
                        changed = true;
                    }
                    v[i] = f.transform.InverseTransformPoint(p);
                }
                if (!changed)
                    continue;
                mesh.vertices = v;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var c = f.GetComponent<MeshCollider>();
                c.sharedMesh = null;
                c.sharedMesh = mesh;
            }
            WeldNormals(filters);
            Physics.SyncTransforms();
            var timber = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon bridge cedar.mat");
            int crossings = 0;
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (f.name.Contains("erosion"))
                    continue;
                var v = f.sharedMesh.vertices;
                var tri = f.sharedMesh.triangles;
                var keep = new List<int>();
                var boards = new List<Vector3>();
                var boardTriangles = new List<int>();
                for (int i = 0; i < tri.Length; i += 3)
                {
                    var p = f.transform.TransformPoint((v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3);
                    if (!bounds.Any(b => Radius(p, b) < 1.28f))
                    {
                        keep.AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
                        continue;
                    }
                    int n = boards.Count;
                    for (int j = 0; j < 3; j++)
                        boards.Add(f.transform.TransformPoint(v[tri[i + j]]) + Vector3.up * .025f);
                    boardTriangles.AddRange(new[] { n, n + 1, n + 2 });
                }
                if (boards.Count == 0)
                    continue;
                var mesh = new Mesh { name = f.name + " lakeside boardwalk" };
                mesh.SetVertices(boards);
                mesh.SetTriangles(boardTriangles, 0);
                mesh.SetUVs(0, boards.Select(p => new Vector2(p.x, p.z)).ToList());
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(
                    mesh, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Generated/" + mesh.name + ".asset"));
                var go = Group(mesh.name, group).gameObject;
                go.layer = 8;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = timber;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                Teleportable(go);
                // Existing route collider remains continuous through both bank approaches.
                var visible = UnityEngine.Object.Instantiate(f.sharedMesh);
                visible.name = f.sharedMesh.name + " bank approaches";
                visible.triangles = keep.ToArray();
                visible.RecalculateBounds();
                AssetDatabase.CreateAsset(
                    visible, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Generated/" + visible.name + ".asset"));
                f.sharedMesh = visible;
                for (int i = 0; i + 5 < v.Length; i += 60)
                {
                    var p = f.transform.TransformPoint((v[i] + v[i + 5]) * .5f);
                    if (!bounds.Any(b => Radius(p, b) < 1.1f))
                        continue;
                    float ground = Ground(p).y;
                    Box("Embedded boardwalk support", new Vector3(p.x, (ground + p.y) * .5f, p.z),
                        new Vector3(.16f, Mathf.Max(.1f, p.y - ground), .16f), timber, group);
                }
                crossings++;
            }
            report.Add(
                $"Removed lake-crossing earth fins; {crossings} existing routes use elevated timber boardwalks over continuous basin water.");
            Save("Lake boardwalks");
        }
    }
}
