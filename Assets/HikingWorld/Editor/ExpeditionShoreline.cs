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
        [MenuItem("Tools/Arunika/Art/27 Fit water to shore contours")]
        public static void FitShoreContours()
        {
            Initialize();
            IndexRoutes();
            if (root.Find("Contour shores complete") != null)
                throw new InvalidOperationException("Contour shores already applied.");
            var lakes = LakeFilters();
            var lakeBounds = lakes.Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            // Cut a shallow bed underneath the stream so water cannot z-fight with terrain triangles.
            var stream = GameObject.Find("WORLD/Water")
                             .GetComponentsInChildren<MeshFilter>()
                             .First(f => f.name.Contains("descending mountain stream"));
            var source = stream.sharedMesh.vertices.Select(v => stream.transform.TransformPoint(v)).ToArray();
            var rows = source.GroupBy(p => Mathf.Round(p.z * 2) / 2)
                           .OrderBy(g => g.Key)
                           .Select(g => new Vector3(g.Average(p => p.x), 0, g.Key))
                           .ToArray();
            var levels = new float[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                levels[i] = Ground(rows[i]).y + .16f;
                foreach (var b in lakeBounds)
                    if (new Vector2((rows[i].x - b.center.x) / b.extents.x, (rows[i].z - b.center.z) / b.extents.z)
                            .magnitude < 1.06f)
                        levels[i] = b.center.y - .035f;
            }
            for (int pass = 0; pass < 3; pass++)
            {
                var next = levels.ToArray();
                for (int i = 1; i < rows.Length - 1; i++)
                    next[i] = (levels[i - 1] + levels[i] * 2 + levels[i + 1]) * .25f;
                levels = next;
            }
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            foreach (var f in filters)
            {
                var v = f.sharedMesh.vertices;
                bool changed = false;
                for (int j = 0; j < v.Length; j++)
                {
                    var p = f.transform.TransformPoint(v[j]);
                    int index = Mathf.RoundToInt((p.z - rows[0].z) * 2);
                    if (index < 0 || index >= rows.Length)
                        continue;
                    float d = Mathf.Abs(p.x - rows[index].x);
                    if (d > 5)
                        continue;
                    float target = levels[index] - .8f;
                    float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.5f, 5, d));
                    if (RouteDistance(p) < 1.5f)
                        weight *= .4f;
                    p.y = Mathf.Lerp(p.y, Mathf.Min(p.y, target), weight);
                    v[j] = f.transform.InverseTransformPoint(p);
                    changed = true;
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
            var streamVertices = new List<Vector3>();
            var streamTriangles = new List<int>();
            var streamColors = new List<Color>();
            for (int i = 0; i < rows.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var p = rows[i] + Vector3.right * side * (1.25f + .18f * Mathf.PerlinNoise(0, rows[i].z * .07f));
                    p.y = levels[i];
                    streamVertices.Add(stream.transform.InverseTransformPoint(p));
                    streamColors.Add(new Color(1, 1, 1, .65f));
                }
                if (i == 0)
                    continue;
                int n = i * 2;
                streamTriangles.AddRange(new[] { n - 2, n, n - 1, n - 1, n, n + 1 });
            }
            var sm = stream.sharedMesh;
            sm.Clear();
            sm.SetVertices(streamVertices);
            sm.SetColors(streamColors);
            sm.SetTriangles(streamTriangles, 0);
            sm.RecalculateNormals();
            sm.RecalculateBounds();
            EditorUtility.SetDirty(sm);
            var group = Group("Contour shores complete", root);
            var shore = Material("Expedition shoreline sediment", "Universal Render Pipeline/Lit",
                                 new Color(.23f, .245f, .16f));
            shore.SetFloat("_Smoothness", .08f);
            for (int lakeIndex = 0; lakeIndex < lakes.Length; lakeIndex++)
            {
                var f = lakes[lakeIndex];
                var b = lakeBounds[lakeIndex];
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                var colors = new List<Color>();
                var sandVertices = new List<Vector3>();
                var sandTriangles = new List<int>();
                // March over the actual collidable terrain. Clip triangles at the water elevation;
                // this yields a continuous contour instead of an unrelated ellipse hovering on a mound.
                float step = f.name == "Telaga Arunika" ? 1.5f : 1;
                float minX = b.min.x - 2, maxX = b.max.x + 2, minZ = b.min.z - 2, maxZ = b.max.z + 2;
                for (float z = minZ; z < maxZ; z += step)
                    for (float x = minX; x < maxX; x += step)
                    {
                        var p0 = Ground(new Vector3(x, 0, z));
                        var p1 = Ground(new Vector3(x, 0, z + step));
                        var p2 = Ground(new Vector3(x + step, 0, z + step));
                        var p3 = Ground(new Vector3(x + step, 0, z));
                        foreach (var tri in new[] { new[] { p0, p1, p2 }, new[] { p0, p2, p3 } })
                        {
                            var center = (tri[0] + tri[1] + tri[2]) / 3;
                            bool inside = f.name == "Telaga Arunika"
                                              ? LakeRadius(center) < 1.12f
                                              : new Vector2((center.x - b.center.x) / b.extents.x,
                                                            (center.z - b.center.z) / b.extents.z)
                                                        .magnitude < 1.07f;
                            if (!inside)
                                continue;
                            var clipped = ClipAtHeight(tri.ToList(), b.center.y, true);
                            if (clipped.Count >= 3)
                            {
                                int start = vertices.Count;
                                foreach (var p in clipped)
                                {
                                    vertices.Add(f.transform.InverseTransformPoint(new Vector3(p.x, b.center.y, p.z)));
                                    colors.Add(new Color(1, 1, 1, Mathf.Clamp01((b.center.y - p.y) / 2)));
                                }
                                for (int k = 1; k < clipped.Count - 1; k++)
                                    triangles.AddRange(new[] { start, start + k, start + k + 1 });
                            }
                            var sediment = ClipAtHeight(ClipAtHeight(tri.ToList(), b.center.y + .5f, true),
                                                        b.center.y - .2f, false);
                            if (sediment.Count < 3)
                                continue;
                            int s = sandVertices.Count;
                            foreach (var p in sediment)
                                sandVertices.Add(p + Vector3.up * .025f);
                            for (int k = 1; k < sediment.Count - 1; k++)
                                sandTriangles.AddRange(new[] { s, s + k, s + k + 1 });
                        }
                    }
                var mesh = f.sharedMesh;
                mesh.Clear();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.normals = Enumerable.Repeat(Vector3.up, vertices.Count).ToArray();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var sand = new Mesh { name = f.name + " sediment contour" };
                sand.SetVertices(sandVertices);
                sand.SetTriangles(sandTriangles, 0);
                sand.RecalculateNormals();
                sand.RecalculateBounds();
                AssetDatabase.CreateAsset(
                    sand, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Generated/" + sand.name + ".asset"));
                var go = Group(sand.name, group).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = sand;
                go.AddComponent<MeshRenderer>().sharedMaterial = shore;
                report.Add(
                    $"{f.name}: fitted shoreline {triangles.Count/3} water triangles, {sandTriangles.Count/3} sediment triangles.");
            }
            Save("Contour shores and channel");
        }
        static List<Vector3> ClipAtHeight(List<Vector3> input, float height, bool below)
        {
            var output = new List<Vector3>();
            if (input.Count == 0)
                return output;
            for (int i = 0; i < input.Count; i++)
            {
                var a = input[i];
                var b = input[(i + 1) % input.Count];
                bool ia = below ? a.y <= height : a.y >= height, ib = below ? b.y <= height : b.y >= height;
                if (ia)
                    output.Add(a);
                if (ia != ib)
                    output.Add(Vector3.Lerp(a, b, (height - a.y) / (b.y - a.y)));
            }
            return output;
        }
    }
}
