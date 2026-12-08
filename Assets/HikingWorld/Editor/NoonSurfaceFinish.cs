using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        [MenuItem("Tools/Arunika/Art/23 Finish lake rims and foliage")]
        public static void FinishSurfaces()
        {
            Initialize();
            if (root.Find("Natural lake rims") != null)
                throw new InvalidOperationException("Lake rims already applied.");
            var group = Group("Natural lake rims", root);
            var earth =
                Material("Noon damp shoreline earth", "Universal Render Pipeline/Lit", new Color(.25f, .29f, .19f));
            int count = 0;
            foreach (var f in GameObject.Find("WORLD/Water").GetComponentsInChildren<MeshFilter>())
            {
                var renderer = f.GetComponent<MeshRenderer>();
                if (renderer == null || f.name.Contains("stream") || renderer.sharedMaterial == null ||
                    renderer.sharedMaterial.shader.name != "Arunika/Alpine Water")
                    continue;
                var vertices = f.sharedMesh.vertices;
                var bounds = f.sharedMesh.bounds;
                var center = f.transform.TransformPoint(bounds.center);
                var edge = new Vector3[96];
                for (int i = 0; i < edge.Length; i++)
                {
                    float angle = i * Mathf.PI * 2 / edge.Length;
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float best = -1;
                    Vector3 candidate = center;
                    foreach (var v in vertices)
                    {
                        var p = f.transform.TransformPoint(v);
                        var delta = new Vector2(p.x - center.x, p.z - center.z);
                        float dot = Vector2.Dot(delta.normalized, direction);
                        float score = delta.magnitude * Mathf.Pow(Mathf.Max(0, dot), 32);
                        if (score > best)
                        {
                            best = score;
                            candidate = p;
                        }
                    }
                    edge[i] = candidate;
                }
                var v2 = new List<Vector3>();
                var triangles = new List<int>();
                for (int i = 0; i < edge.Length; i++)
                {
                    var a = edge[i];
                    var b = edge[(i + 1) % edge.Length];
                    var da = Vector3.ProjectOnPlane(a - center, Vector3.up).normalized;
                    var db = Vector3.ProjectOnPlane(b - center, Vector3.up).normalized;
                    var ia = a - da * .15f + Vector3.up * .025f;
                    var ib = b - db * .15f + Vector3.up * .025f;
                    var ma = a + da * 1.1f + Vector3.up * .14f;
                    var mb = b + db * 1.1f + Vector3.up * .14f;
                    var oa = Ground(a + da * 5);
                    var ob = Ground(b + db * 5);
                    void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s)
                    {
                        int n = v2.Count;
                        v2.AddRange(new[] { p, q, r, s });
                        triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                    }
                    Quad(ia, ma, mb, ib);
                    Quad(ma, oa, ob, mb);
                }
                var mesh = new Mesh { name = f.name + " natural rim" };
                mesh.SetVertices(v2);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Folder + "/Generated/" + mesh.name + ".asset");
                var rim = Group(mesh.name, group).gameObject;
                rim.AddComponent<MeshFilter>().sharedMesh = mesh;
                rim.AddComponent<MeshRenderer>().sharedMaterial = earth;
                // Shore dressing is visual. Existing route and terrain colliders remain authoritative.
                count++;
            }
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionalVegetation>().Where(r =>
                                                                                                        !r.groundCover))
            {
                region.drawDistance = 520;
                region.lodDistances = new Vector2(18, 62);
                EditorUtility.SetDirty(region);
            }
            foreach (var name in new[] { "Noon tree 0", "Noon tree 1" })
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/" + name + ".mat");
                mat.SetColor("_BaseColor", new Color(.78f, .83f, .76f));
                EditorUtility.SetDirty(mat);
            }
            // Use untextured cedar on the new collision decks; the imported bridge keeps its proper UV atlas.
            var cedar = Material("Noon deck timber", "Universal Render Pipeline/Lit", new Color(.28f, .20f, .115f));
            foreach (var r in GameObject.Find("Canopy bridge").GetComponentsInChildren<MeshRenderer>())
                if (r.name.Contains("walkable deck") || r.name.Contains("continuous handrail"))
                    r.sharedMaterial = cedar;
            report.Add(
                $"{count} lake rims joined to surrounding ground; distant canopy color softened; bridge deck UV stretch removed.");
            Save("Surface finish");
        }
    }
}
