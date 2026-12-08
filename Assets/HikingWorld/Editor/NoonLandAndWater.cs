using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        static readonly Dictionary<Vector2Int, List<Vector3>> routeCells = new Dictionary<Vector2Int, List<Vector3>>();
        static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / 16), Mathf.FloorToInt(p.z / 16));
        static void IndexRoutes()
        {
            routeCells.Clear();
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var vertices = f.sharedMesh.vertices;
                for (int i = 0; i + 5 < vertices.Length; i += 12)
                {
                    var p = f.transform.TransformPoint((vertices[i] + vertices[i + 5]) * .5f);
                    var cell = Cell(p);
                    if (!routeCells.TryGetValue(cell, out var list))
                        routeCells[cell] = list = new List<Vector3>();
                    list.Add(p);
                }
            }
        }
        static float RouteDistance(Vector3 p)
        {
            float best = 10000;
            var cell = Cell(p);
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                    if (routeCells.TryGetValue(cell + new Vector2Int(x, z), out var points))
                        foreach (var q in points)
                            best = Mathf.Min(best, new Vector2(p.x - q.x, p.z - q.z).sqrMagnitude);
            return Mathf.Sqrt(best);
        }
        static void WeldNormals(IEnumerable<MeshFilter> filters)
        {
            var sums = new Dictionary<Vector2, Vector3>();
            foreach (var f in filters)
            {
                f.sharedMesh.RecalculateNormals();
                var vertices = f.sharedMesh.vertices;
                var normals = f.sharedMesh.normals;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var key = new Vector2(vertices[i].x, vertices[i].z);
                    sums.TryGetValue(key, out var n);
                    sums[key] = n + normals[i];
                }
            }
            foreach (var f in filters)
            {
                f.sharedMesh.normals =
                    f.sharedMesh.vertices.Select(v => sums[new Vector2(v.x, v.z)].normalized).ToArray();
                EditorUtility.SetDirty(f.sharedMesh);
            }
        }
        [MenuItem("Tools/Arunika/Art/20 Smooth mountain scars")]
        public static void Landform()
        {
            Initialize();
            if (root.Find("Landform complete") != null)
                throw new InvalidOperationException("Landform stage already applied.");
            IndexRoutes();
            var filters = terrain.Select(c => c.GetComponent<MeshFilter>()).ToArray();
            var heights = new Dictionary<Vector2, float>();
            var adjacency = new Dictionary<Vector2, HashSet<Vector2>>();
            foreach (var f in filters)
            {
                var vertices = f.sharedMesh.vertices;
                var triangles = f.sharedMesh.triangles;
                foreach (var v in vertices)
                {
                    var key = new Vector2(v.x, v.z);
                    heights[key] = v.y;
                    if (!adjacency.ContainsKey(key))
                        adjacency[key] = new HashSet<Vector2>();
                }
                for (int i = 0; i < triangles.Length; i += 3)
                    for (int j = 0; j < 3; j++)
                    {
                        var a = vertices[triangles[i + j]];
                        var b = vertices[triangles[i + (j + 1) % 3]];
                        var ka = new Vector2(a.x, a.z);
                        var kb = new Vector2(b.x, b.z);
                        adjacency[ka].Add(kb);
                        adjacency[kb].Add(ka);
                    }
            }
            var protectedBounds =
                Object.FindObjectsByType<Collider>()
                    .Where(c => !c.isTrigger &&
                                !(c is MeshCollider &&
                                  c.transform.IsChildOf(GameObject.Find("WORLD/Terrain").transform)) &&
                                !c.transform.IsChildOf(GameObject.Find("WORLD/Trails").transform) &&
                                !(c is CapsuleCollider && c.GetComponent<RegionalVegetation>() != null))
                    .Select(c =>
                            {
                                var b = c.bounds;
                                b.Expand(5);
                                return b;
                            })
                    .ToArray();
            var masks = new Dictionary<Vector2, float>();
            foreach (var pair in heights)
            {
                var p = new Vector3(pair.Key.x, pair.Value, pair.Key.y);
                float mask = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 22, RouteDistance(p)));
                if (p.z < 175 || Mathf.Abs(p.x) > 628 || p.z > 1396 ||
                    player.landmarks.Any(t => Vector2.Distance(pair.Key, new Vector2(t.position.x, t.position.z)) < 22))
                    mask = 0;
                if (mask > 0 &&
                    protectedBounds.Any(b => p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z))
                    mask = 0;
                masks[pair.Key] = mask;
            }
            var original = new Dictionary<Vector2, float>(heights);
            for (int pass = 0; pass < 3; pass++)
            {
                var next = new Dictionary<Vector2, float>(heights);
                foreach (var pair in heights)
                {
                    if (masks[pair.Key] == 0 || adjacency[pair.Key].Count == 0)
                        continue;
                    float mean = adjacency[pair.Key].Average(k => heights[k]);
                    next[pair.Key] = Mathf.Clamp(Mathf.Lerp(pair.Value, mean, .62f * masks[pair.Key]),
                                                 original[pair.Key] - 7, original[pair.Key] + 7);
                }
                heights = next;
            }
            int changed = 0;
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    float y = heights[new Vector2(vertices[i].x, vertices[i].z)];
                    if (Mathf.Abs(vertices[i].y - y) > .01f)
                        changed++;
                    vertices[i].y = y;
                }
                mesh.vertices = vertices;
                mesh.RecalculateBounds();
                var collider = f.GetComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
                EditorUtility.SetDirty(mesh);
            }
            WeldNormals(filters);
            Physics.SyncTransforms();
            foreach (var region in Object.FindObjectsByType<RegionalVegetation>())
            {
                var source = region.batches.FirstOrDefault(b => b.level == 0);
                if (source == null)
                    continue;
                var matrices = source.matrices.ToArray();
                for (int i = 0; i < matrices.Length; i++)
                {
                    var m = matrices[i];
                    Vector3 p = m.GetColumn(3);
                    if (p.z < 175)
                        continue;
                    p.y = Ground(p).y - .035f;
                    m.SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                    matrices[i] = m;
                }
                foreach (var batch in region.batches)
                    batch.matrices = matrices.ToArray();
                region.worldBounds.Expand(Vector3.up * 14);
                EditorUtility.SetDirty(region);
            }
            Group("Landform complete", root);
            report.Add(
                $"Smoothed {changed} duplicated terrain vertices, max +/-7m; route, prop, camp, cave and perimeter pins retained; vegetation reseated and normals welded.");
            Save("Landform");
        }
        static GameObject Stone(string name, Vector3 p, Vector3 size, Transform parent, Material material)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holotna/Mountain/Prefabs/Rock02.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(Rand(-12, 12), Rand(0, 360), Rand(-12, 12));
            var renderer = go.GetComponentInChildren<LODGroup>().GetLODs()[0].renderers[0];
            var bounds = renderer.bounds;
            go.transform.localScale =
                Vector3.Scale(go.transform.localScale,
                              new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z));
            bounds = renderer.bounds;
            go.transform.position = p - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterials = r.sharedMaterials
                                        .Select(
                                            _ => material)
                                        .ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            return go;
        }
        [MenuItem("Tools/Arunika/Art/21 Water banks and cascades")]
        public static void Water()
        {
            Initialize();
            if (root.Find("Water complete") != null)
                throw new InvalidOperationException("Water stage already applied.");
            IndexRoutes();
            var group = Group("Water complete", root);
            var rock = Material("Noon wet volcanic rock", "Universal Render Pipeline/Lit", new Color(.22f, .25f, .21f));
            rock.SetFloat("_Smoothness", .32f);
            var stream = GameObject.Find("WORLD/Water")
                             .GetComponentsInChildren<MeshFilter>()
                             .First(f => f.name == "Connected descending mountain stream");
            // Never modify the shared source-scene mesh asset.
            var mesh = Object.Instantiate(stream.sharedMesh);
            mesh.name = "Arunika grounded cascade";
            AssetDatabase.CreateAsset(mesh, Folder + "/Generated/Noon grounded cascade.asset");
            stream.sharedMesh = mesh;
            var vertices = mesh.vertices;
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            int rocks = 0;
            for (int i = 0; i + 5 < vertices.Length; i += 6)
            {
                // Source quads are duplicated triangles; derive cross-stream width from their X extrema.
                for (int j = 0; j < 6; j++)
                {
                    var p = stream.transform.TransformPoint(vertices[i + j]);
                    float wave = Mathf.Sin(p.z * 2.1f + p.x * 3) * .045f;
                    p.y += wave;
                    vertices[i + j] = stream.transform.InverseTransformPoint(p);
                    uv[i + j] = new Vector2(p.x * .4f, p.z * .35f);
                    colors[i + j] = Color.white;
                }
                if (i % 48 != 0)
                    continue;
                float minX = float.MaxValue, maxX = float.MinValue;
                Vector3 center = Vector3.zero;
                for (int j = 0; j < 6; j++)
                {
                    var p = stream.transform.TransformPoint(vertices[i + j]);
                    center += p / 6;
                    minX = Mathf.Min(minX, p.x);
                    maxX = Mathf.Max(maxX, p.x);
                }
                foreach (float x in new[] { minX - .6f, maxX + .6f })
                {
                    var p = new Vector3(x, center.y, center.z);
                    if (RouteDistance(p) < 2.8f)
                        continue;
                    float bottom = Mathf.Min(Ground(p).y, p.y - .8f);
                    float height = Mathf.Clamp(p.y - bottom + .6f, 1.4f, 16);
                    Stone("Cascade bank basalt", new Vector3(x, p.y - height + .4f, p.z),
                          new Vector3(Rand(2, 3.8f), height, Rand(3.5f, 6)), group, rock);
                    rocks++;
                }
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var deep = Material("Noon clear lake", "Arunika/Alpine Water", new Color(.025f, .14f, .13f));
            deep.SetColor("_ShallowColor", new Color(.13f, .30f, .22f));
            deep.SetFloat("_FlowSpeed", .18f);
            var flowing = Material("Noon cascade flow", "Arunika/Alpine Water", new Color(.06f, .23f, .22f));
            flowing.SetColor("_ShallowColor", new Color(.25f, .43f, .36f));
            flowing.SetFloat("_FlowSpeed", 1.4f);
            foreach (var f in GameObject.Find("WORLD/Water").GetComponentsInChildren<MeshFilter>())
            {
                var renderer = f.GetComponent<MeshRenderer>();
                if (renderer == null ||
                    !renderer.sharedMaterials.Any(m => m != null && m.shader.name == "Arunika/Alpine Water"))
                    continue;
                renderer.sharedMaterials = renderer.sharedMaterials
                                               .Select(
                                                   _ => f == stream ? flowing : deep)
                                               .ToArray();
                if (f == stream)
                    continue;
                var lake = Object.Instantiate(f.sharedMesh);
                lake.name = "Noon " + f.name;
                var v = lake.vertices;
                var c = new Color[v.Length];
                var b = lake.bounds;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 p = f.transform.TransformPoint(v[i]);
                    float depth = Mathf.Max(0, p.y - Ground(p).y);
                    float radial = Mathf.Sqrt(Mathf.Pow((v[i].x - b.center.x) / Mathf.Max(1, b.extents.x), 2) +
                                              Mathf.Pow((v[i].z - b.center.z) / Mathf.Max(1, b.extents.z), 2));
                    c[i] = new Color(1, 1, 1,
                                     Mathf.Max(Mathf.Clamp01(depth / 2),
                                               1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, 1, radial))));
                }
                lake.colors = c;
                AssetDatabase.CreateAsset(lake, Folder + "/Generated/Noon " + f.name + ".asset");
                f.sharedMesh = lake;
            }
            report.Add(
                $"Grounded cascade rock banks: {rocks} reused basalt assets; cloned source water meshes; depth-tinted shores, directional falling flow and restrained sun highlights.");
            Save("Water");
        }
    }
}
