using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        [MenuItem("Tools/Arunika/Art/28 Close legacy lake banks")]
        public static void CloseLegacyBanks()
        {
            Initialize();
            IndexRoutes();
            if (root.Find("Legacy banks closed") != null)
                throw new InvalidOperationException("Legacy banks already closed");
            var lakes = LakeFilters().Where(f => !f.name.StartsWith("Telaga")).ToArray();
            var bounds = lakes.Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            float Radius(Vector3 p, Bounds b)
            {
                float x = (p.x - b.center.x) / b.extents.x, z = (p.z - b.center.z) / b.extents.z;
                float a = Mathf.Atan2(z, x);
                return new Vector2(x, z).magnitude / (1 + .045f * Mathf.Sin(a * 3 + .7f));
            }
            foreach (var f in filters)
            {
                var v = f.sharedMesh.vertices;
                bool changed = false;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    foreach (var b in bounds)
                    {
                        float r = Radius(p, b);
                        if (r > 1.7f)
                            continue;
                        float water = b.center.y - 2;
                        float target = water - 2.8f + 4.1f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .98f, r));
                        float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 1.7f, r));
                        // Route pins form raised dry promontories; water is buried beneath those pins.
                        weight *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.3f, 3.2f, RouteDistance(p)));
                        p.y = Mathf.Lerp(p.y, target, weight);
                        changed = true;
                    }
                    v[i] = f.transform.InverseTransformPoint(p);
                }
                if (!changed)
                    continue;
                f.sharedMesh.vertices = v;
                f.sharedMesh.RecalculateBounds();
                EditorUtility.SetDirty(f.sharedMesh);
                var c = f.GetComponent<MeshCollider>();
                c.sharedMesh = null;
                c.sharedMesh = f.sharedMesh;
            }
            WeldNormals(filters);
            Physics.SyncTransforms();
            for (int k = 0; k < lakes.Length; k++)
            {
                var f = lakes[k];
                var b = bounds[k];
                var center = b.center - Vector3.up * 2;
                var v = new List<Vector3> { f.transform.InverseTransformPoint(center) };
                var colors = new List<Color> { Color.white };
                var tri = new List<int>();
                const int sides = 128;
                for (int ring = 1; ring <= 8; ring++)
                    for (int j = 0; j < sides; j++)
                    {
                        float a = j * Mathf.PI * 2 / sides, r = ring / 8f * .96f,
                              shape = 1 + .045f * Mathf.Sin(a * 3 + .7f);
                        var p =
                            center + new Vector3(Mathf.Cos(a) * b.extents.x, 0, Mathf.Sin(a) * b.extents.z) * r *shape;
                        v.Add(f.transform.InverseTransformPoint(p));
                        colors.Add(new Color(1, 1, 1, Mathf.Clamp01((center.y - Ground(p).y) / 1.8f)));
                        int n = 1 + (ring - 1) * sides + j, next = 1 + (ring - 1) * sides + (j + 1) % sides;
                        if (ring == 1)
                            tri.AddRange(new[] { 0, next, n });
                        else
                            tri.AddRange(new[] { n - sides, next - sides, next, n - sides, next, n });
                    }
                f.sharedMesh.Clear();
                f.sharedMesh.SetVertices(v);
                f.sharedMesh.SetColors(colors);
                f.sharedMesh.SetTriangles(tri, 0);
                f.sharedMesh.normals = Enumerable.Repeat(Vector3.up, v.Count).ToArray();
                f.sharedMesh.RecalculateBounds();
                EditorUtility.SetDirty(f.sharedMesh);
                var sediment = root.Find("Contour shores complete/" + f.name + " sediment contour");
                if (sediment != null)
                    sediment.gameObject.SetActive(false);
            }
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches == null || region.batches.Length == 0)
                    continue;
                var source = region.batches[0];
                var matrices = new List<Matrix4x4>();
                foreach (var m in source.matrices)
                {
                    Vector3 p = m.GetColumn(3);
                    if (!bounds.Any(b => Radius(p, b) < 1.8f))
                    {
                        matrices.Add(m);
                        continue;
                    }
                    if (bounds.Any(b => Radius(p, b) < .95f))
                        continue;
                    p.y = Ground(p).y - .035f;
                    var n = m;
                    n.SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                    matrices.Add(n);
                }
                foreach (var batch in region.batches)
                    batch.matrices = matrices.ToArray();
                EditorUtility.SetDirty(region);
            }
            // Submerge stream vertices within the newly lowered lake interiors.
            var stream = GameObject.Find("WORLD/Water")
                             .GetComponentsInChildren<MeshFilter>()
                             .First(f => f.name.Contains("descending mountain stream"));
            var sv = stream.sharedMesh.vertices;
            for (int i = 0; i < sv.Length; i++)
            {
                var p = stream.transform.TransformPoint(sv[i]);
                foreach (var b in bounds)
                {
                    float r = Radius(p, b);
                    if (r < 1.2f)
                        p.y = Mathf.Lerp(p.y, b.center.y - 2.03f,
                                         1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.82f, 1.2f, r)));
                }
                sv[i] = stream.transform.InverseTransformPoint(p);
            }
            stream.sharedMesh.vertices = sv;
            stream.sharedMesh.RecalculateNormals();
            stream.sharedMesh.RecalculateBounds();
            EditorUtility.SetDirty(stream.sharedMesh);
            Group("Legacy banks closed", root);
            report.Add(
                "Four legacy lakes lowered into closed collidable banks; inset water perimeter buried under shore " +
                "terrain, route promontories retained.");
            Save("Legacy banks closed");
        }
    }
}
