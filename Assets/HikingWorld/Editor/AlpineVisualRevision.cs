using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HikingWorld.Editor
{
    public static partial class AlpineVisualRevision
    {
        const string Folder = "Assets/HikingWorld";
        const string Nature = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
        static readonly Dictionary<Vector2Int, List<Vector3>> trails = new Dictionary<Vector2Int, List<Vector3>>();
        static readonly Vector4[] lakes = { new Vector4(-14, 30, 19, 16),
                                            new Vector4(17, -18, 21, 15),
                                            new Vector4(94, -85, 40, 49),
                                            new Vector4(106, 112, 28, 22),
                                            new Vector4(-283.87f, -176.53f, 24, 30),
                                            new Vector4(-487.24f, 258.50f, 24, 30) };
        static MountainPlayer player;
        static System.Random random;
        static float Rand(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / 32), Mathf.FloorToInt(p.z / 32));
        static void Index()
        {
            player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            trails.Clear();
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var v = f.sharedMesh.vertices;
                for (int i = 0; i + 5 < v.Length; i += 6)
                {
                    var p = f.transform.TransformPoint((v[i] + v[i + 5]) * .5f);
                    var cell = Cell(p);
                    if (!trails.TryGetValue(cell, out var list))
                        trails[cell] = list = new List<Vector3>();
                    list.Add(p);
                }
            }
        }
        static float TrailDistance(Vector3 p)
        {
            float best = 10000;
            var cell = Cell(p);
            for (int z = -2; z <= 2; z++)
                for (int x = -2; x <= 2; x++)
                    if (trails.TryGetValue(cell + new Vector2Int(x, z), out var points))
                        foreach (var q in points)
                            best = Mathf.Min(best, (new Vector2(q.x - p.x, q.z - p.z)).sqrMagnitude);
            return Mathf.Sqrt(best);
        }
        static bool Lake(Vector3 p, float margin = 0) => lakes.Any(l => Mathf.Pow((p.x - l.x) / (l.z + margin), 2) +
                                                                            Mathf.Pow((p.z - l.y) / (l.w + margin), 2) <
                                                                        1);
        static bool Clearing(Vector3 p, float extra = 0)
        {
            if (p.x > -342 && p.x < -278 && p.z > -143 && p.z < -26)
                return true;
            foreach (var t in player.landmarks)
            {
                float r = t.name == "Basecamp" ? 24 : t.name == "Summit" ? 18 : t.name.Contains("Camp") ? 10 : 3;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(t.position.x, t.position.z)) < r + extra)
                    return true;
            }
            return false;
        }
        static bool Ground(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, 1200, p.z), Vector3.down,
                                                                             out hit, 1600, 1 << 8,
                                                                             QueryTriggerInteraction.Ignore);
        static Material Mat(string name, Shader shader, Color color, Texture texture = null, float cutoff = 0,
                            float height = 5)
        {
            string path = Folder + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_Cutoff"))
            {
                mat.SetFloat("_Cutoff", cutoff);
                mat.SetFloat("_BendHeight", height);
                mat.SetFloat("_Amplitude", .045f);
                mat.SetFloat("_AlphaToMask", cutoff > 0 ? 1 : 0);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
        [MenuItem("Tools/Arunika/Art/14 Alpine vegetation and relief")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required");
            if (GameObject.Find("Alpine Visual Revision") != null)
                throw new InvalidOperationException("Alpine revision already applied");
            Index();
            random = new System.Random(9302026);
            var root = new GameObject("Alpine Visual Revision").transform;
            root.SetParent(GameObject.Find("WORLD").transform, false);
            var report = new StringBuilder();
            Sculpt(report);
            GroundMaterial();
            NarrowTrails(report);
            ReplantTrees(report);
            Grass(root, report);
            Scramble(root, report);
            if (player.GetComponent<HikingDebugHUD>() == null)
                player.gameObject.AddComponent<HikingDebugHUD>();
            RenderSettings.fogDensity = .00023f;
            RenderSettings.fogColor = new Color(.66f, .74f, .76f);
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.WriteAllText(Folder + "/Reports/AlpineRevision.txt", report.ToString());
            Debug.Log(report.ToString());
        }
        static void Sculpt(StringBuilder report)
        {
            // Keep authored walks, camps, lakes and prop footprints pinned. Sculpt only their surroundings.
            var pins = new Dictionary<Vector2Int, List<Vector3>>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>())
            {
                if (c is MeshCollider && c.transform.IsChildOf(GameObject.Find("WORLD/Terrain").transform) ||
                    c is CapsuleCollider && c.GetComponent<RegionalVegetation>() != null || c.isTrigger)
                    continue;
                var p = c.bounds.center;
                var cell = Cell(p);
                if (!pins.TryGetValue(cell, out var list))
                    pins[cell] = list = new List<Vector3>();
                list.Add(p);
            }
            float Offset(Vector3 p)
            {
                if (p.z < 170 || Lake(p, 18) || Clearing(p, 16))
                    return 0;
                float clearance = TrailDistance(p);
                var cell = Cell(p);
                for (int z = -1; z <= 1; z++)
                    for (int x = -1; x <= 1; x++)
                        if (pins.TryGetValue(cell + new Vector2Int(x, z), out var points))
                            foreach (var q in points)
                                clearance = Mathf.Min(clearance,
                                                      Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z)));
                float mask = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10, 42, clearance)) *
                             Mathf.SmoothStep(0, 1, Mathf.InverseLerp(170, 400, p.z));
                float ridge = 1 - Mathf.Abs(2 * Mathf.PerlinNoise(p.x * .008f + 32, p.z * .0045f + 17) - 1);
                float ribs = Mathf.Pow(ridge, 5) * 68 - 17;
                float detail = (Mathf.PerlinNoise(p.x * .031f + 4, p.z * .023f + 13) - .5f) * 12;
                return (ribs + detail) * mask;
            }
            var normals = new Dictionary<Vector2, Vector3>();
            var filters = GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>();
            int count = 0;
            float maximum = 0;
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    float d = Offset(v[i]);
                    v[i].y += d;
                    if (Mathf.Abs(d) > .01f)
                        count++;
                    maximum = Mathf.Max(maximum, Mathf.Abs(d));
                }
                mesh.vertices = v;
                mesh.RecalculateNormals();
                var n = mesh.normals;
                for (int i = 0; i < v.Length; i++)
                {
                    var key = new Vector2(v[i].x, v[i].z);
                    normals.TryGetValue(key, out var sum);
                    normals[key] = sum + n[i];
                }
                mesh.RecalculateBounds();
                var collider = f.GetComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
                EditorUtility.SetDirty(mesh);
            }
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                var n = new Vector3[v.Length];
                var colors = new Color[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    n[i] = normals[new Vector2(v[i].x, v[i].z)].normalized;
                    float dry = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(250, 520, v[i].y));
                    colors[i] = Color.Lerp(new Color(.29f, .39f, .19f), new Color(.49f, .47f, .25f), dry);
                }
                mesh.normals = n;
                mesh.colors = colors;
                EditorUtility.SetDirty(mesh);
            }
            Physics.SyncTransforms();
            // Keep all existing regional vegetation rooted on the modified surface.
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionalVegetation>())
            {
                foreach (var b in region.batches)
                    for (int i = 0; i < b.matrices.Length; i++)
                    {
                        var m = b.matrices[i];
                        Vector3 p = m.GetColumn(3);
                        if (Ground(p, out var hit))
                        {
                            p.y = hit.point.y;
                            m.SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                            b.matrices[i] = m;
                        }
                    }
                region.worldBounds.Expand(new Vector3(0, 110, 0));
                EditorUtility.SetDirty(region);
            }
            report.AppendLine(
                $"Relief: {count} mesh vertices adjusted; maximum delta {maximum:F1} m; shared normals welded across chunk seams.");
        }
        static Texture2D DetailTexture(string name, bool rock)
        {
            string path = Folder + "/Generated/" + name + ".asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null)
                return tex;
            const int size = 256;
            tex = new Texture2D(size, size, TextureFormat.RGB24, true) { name = name, wrapMode = TextureWrapMode.Repeat,
                                                                         filterMode = FilterMode.Trilinear,
                                                                         anisoLevel = 4 };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Periodic value fields keep the authored detail texture seamless under repeat.
                    float u = x / (float)size * Mathf.PI * 2, v = y / (float)size * Mathf.PI * 2;
                    float n = .5f + .18f * Mathf.Sin(u * 3 + Mathf.Sin(v * 2)) +
                              .13f * Mathf.Cos(v * 5 + Mathf.Cos(u * 4)) + .09f * Mathf.Sin(u * 21 + v * 17) +
                              .05f * Mathf.Cos(u * 53 - v * 39);
                    float blade = Mathf.Pow(Mathf.Abs(Mathf.Sin(u * 43 + Mathf.Sin(v * 13) * 2)), 8) * .13f;
                    float value = Mathf.Clamp01(.46f + n * .5f + (rock ? 0 : blade));
                    pixels[y * size + x] = new Color(value, value, value, 1);
                }
            tex.SetPixels(pixels);
            tex.Apply(true, false);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }
        [MenuItem("Tools/Arunika/Art/15 Finish alpine surfaces")]
        public static void Finish()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required");
            Index();
            random = new System.Random(1630);
            foreach (bool rock in new[] { false, true })
            {
                var tex = DetailTexture(rock ? "Alpine stone detail" : "Alpine grass detail", rock);
                int size = tex.width;
                var pixels = new Color[size * size];
                float Noise(float u, float v, float frequency, float seed)
                {
                    float a = Mathf.PerlinNoise(u * frequency + seed, v * frequency + seed),
                          b = Mathf.PerlinNoise((u - 1) * frequency + seed, v * frequency + seed);
                    float c = Mathf.PerlinNoise(u * frequency + seed, (v - 1) * frequency + seed),
                          d = Mathf.PerlinNoise((u - 1) * frequency + seed, (v - 1) * frequency + seed);
                    return Mathf.Lerp(Mathf.Lerp(a, b, Mathf.SmoothStep(0, 1, u)),
                                      Mathf.Lerp(c, d, Mathf.SmoothStep(0, 1, u)), Mathf.SmoothStep(0, 1, v));
                }
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)size, v = y / (float)size;
                        float n = Noise(u, v, 7, 33) * .5f + Noise(u, v, 23, 57) * .3f + Noise(u, v, 67, 81) * .2f;
                        float value = .68f + n * .32f;
                        pixels[y * size + x] = new Color(value, value, value, 1);
                    }
                tex.SetPixels(pixels);
                tex.Apply(true, false);
                EditorUtility.SetDirty(tex);
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "Trees/Fir/Prefabs/UNS_Spruce_01.prefab");
            var lods = source.GetComponentInChildren<LODGroup>().GetLODs();
            var mats =
                new[] { AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured needles.mat"),
                        AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured bark.mat") };
            int replacements = 0;
            foreach (var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>())
            {
                if (filter.sharedMesh == null || !AssetDatabase.GetAssetPath(filter.sharedMesh).Contains("Holotna") ||
                    !filter.sharedMesh.name.StartsWith("Tree"))
                    continue;
                var old = filter.sharedMesh;
                int level = old.name.Contains("LOD2") ? 3 : old.name.Contains("LOD1") ? 2 : 1;
                var mesh = ((MeshRenderer)lods[level].renderers[0]).GetComponent<MeshFilter>().sharedMesh;
                string path = Folder + "/Generated/Alpine standalone " + old.name + ".asset";
                var replacement = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (replacement == null)
                {
                    replacement = UnityEngine.Object.Instantiate(mesh);
                    replacement.name = "Alpine " + old.name;
                    float ratio = old.bounds.size.y / mesh.bounds.size.y;
                    var vertices = replacement.vertices;
                    for (int i = 0; i < vertices.Length; i++)
                        vertices[i] = new Vector3(vertices[i].x * ratio * .8f,
                                                  (vertices[i].y - mesh.bounds.min.y) * ratio + old.bounds.min.y,
                                                  vertices[i].z * ratio * .8f);
                    replacement.vertices = vertices;
                    replacement.RecalculateBounds();
                    replacement.RecalculateNormals();
                    AssetDatabase.CreateAsset(replacement, path);
                }
                filter.sharedMesh = replacement;
                filter.GetComponent<MeshRenderer>().sharedMaterials = mats;
                replacements++;
            }
            var terrain = GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshCollider>();
            foreach (var filter in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name.Contains("erosion"))
                    continue;
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var p = filter.transform.TransformPoint(vertices[i]);
                    var ray = new Ray(p + Vector3.up * 80, Vector3.down);
                    foreach (var collider in terrain)
                        if (collider.Raycast(ray, out var hit, 160))
                        {
                            p.y = Mathf.Max(p.y, hit.point.y + .075f);
                            break;
                        }
                    vertices[i] = filter.transform.InverseTransformPoint(p);
                }
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var c = filter.GetComponent<MeshCollider>();
                if (c != null)
                {
                    c.sharedMesh = null;
                    c.sharedMesh = mesh;
                }
                EditorUtility.SetDirty(mesh);
            }
            // Join the decorative skirt to the edited boundary and use smooth shared normals.
            var horizon = GameObject.Find("WORLD/DistantWorld").GetComponentsInChildren<MeshFilter>();
            var normals = new Dictionary<Vector3, Vector3>();
            foreach (var f in horizon)
            {
                var mesh = f.sharedMesh;
                var vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var p = vertices[i];
                    if (Mathf.Abs(Mathf.Abs(p.x) - 640) < .1f || Mathf.Abs(p.z + 256) < .1f ||
                        Mathf.Abs(p.z - 1408) < .1f)
                    {
                        var ray = new Ray(new Vector3(Mathf.Clamp(p.x, -639.99f, 639.99f), 1200,
                                                      Mathf.Clamp(p.z, -255.99f, 1407.99f)),
                                          Vector3.down);
                        foreach (var collider in terrain)
                            if (collider.Raycast(ray, out var hit, 1600))
                            {
                                vertices[i].y = hit.point.y;
                                break;
                            }
                    }
                }
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var n = mesh.normals;
                for (int i = 0; i < vertices.Length; i++)
                {
                    normals.TryGetValue(vertices[i], out var sum);
                    normals[vertices[i]] = sum + n[i];
                }
                EditorUtility.SetDirty(mesh);
            }
            foreach (var f in horizon)
            {
                var mesh = f.sharedMesh;
                mesh.normals = mesh.vertices.Select(p => normals[p].normalized).ToArray();
                EditorUtility.SetDirty(mesh);
            }
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.AppendAllText(
                Folder + "/Reports/AlpineRevision.txt",
                $"Finish: {replacements} standalone tree renderers replaced; nonperiodic-looking seamless detail; trail edges reseated; skirt seam and normals joined.\n");
        }
        static void GroundMaterial()
        {
            var mat = Mat("Alpine continuous grass ground", Shader.Find("Arunika/Alpine Ground"), Color.white);
            mat.SetTexture("_GrassMap", DetailTexture("Alpine grass detail", false));
            mat.SetTexture("_RockMap", DetailTexture("Alpine stone detail", true));
            EditorUtility.SetDirty(mat);
            foreach (var r in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterial = mat;
        }
        static void NarrowTrails(StringBuilder report)
        {
            int count = 0;
            foreach (var filter in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name.Contains("erosion"))
                    continue;
                var mesh = filter.sharedMesh;
                var v = mesh.vertices;
                for (int i = 0; i + 5 < v.Length; i += 6)
                {
                    var a = (v[i] + v[i + 5]) * .5f;
                    var b = (v[i + 1] + v[i + 2]) * .5f;
                    float Width(Vector3 p) =>
                        Clearing(p, 5) ? 1 : Mathf.Lerp(.50f, .70f, Mathf.PerlinNoise(p.x * .08f + 12, p.z * .08f));
                    float wa = Width(a), wb = Width(b);
                    v[i] = Vector3.Lerp(a, v[i], wa);
                    v[i + 5] = Vector3.Lerp(a, v[i + 5], wa);
                    v[i + 3] = v[i];
                    v[i + 1] = Vector3.Lerp(b, v[i + 1], wb);
                    v[i + 2] = Vector3.Lerp(b, v[i + 2], wb);
                    v[i + 4] = v[i + 2];
                }
                mesh.vertices = v;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var c = filter.GetComponent<MeshCollider>();
                if (c != null)
                {
                    c.sharedMesh = null;
                    c.sharedMesh = mesh;
                }
                EditorUtility.SetDirty(mesh);
                count++;
            }
            report.AppendLine(
                $"Trails: {count} ribbons narrowed with smoothly irregular edges; camp and junction approaches retained.");
        }
        [MenuItem("Tools/Arunika/Art/16 Conform narrow trail surfaces")]
        public static void ConformTrails()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Edit Mode required");
            var terrain = GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshCollider>();
            var filters = GameObject.Find("WORLD/Trails")
                              .GetComponentsInChildren<MeshFilter>()
                              .Where(f => !f.name.Contains("erosion"))
                              .ToArray();
            float Surface(Vector3 p)
            {
                var ray = new Ray(new Vector3(p.x, 1200, p.z), Vector3.down);
                foreach (var c in terrain)
                    if (c.bounds.min.x <= p.x && c.bounds.max.x >= p.x && c.bounds.min.z <= p.z &&
                        c.bounds.max.z >= p.z && c.Raycast(ray, out var hit, 1600))
                        return hit.point.y;
                return p.y;
            }
            int segments = 0;
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var old = mesh.vertices;
                var oldColors = mesh.colors;
                var left = new List<Vector3>();
                var right = new List<Vector3>();
                var colors = new List<Color>();
                for (int i = 0; i + 5 < old.Length; i += 6)
                {
                    var a = (old[i] + old[i + 5]) * .5f;
                    var b = (old[i + 1] + old[i + 2]) * .5f;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / .6f));
                    for (int j = 0; j < steps; j++)
                    {
                        float t = j / (float)steps;
                        left.Add(Vector3.Lerp(old[i], old[i + 1], t));
                        right.Add(Vector3.Lerp(old[i + 5], old[i + 2], t));
                        colors.Add(oldColors.Length == old.Length ? oldColors[i] : new Color(.48f, .39f, .23f));
                    }
                }
                if (left.Count == 0)
                    continue;
                left.Add(old[old.Length - 5]);
                right.Add(old[old.Length - 4]);
                colors.Add(colors[colors.Count - 1]);
                var height = new float[left.Count];
                for (int i = 0; i < height.Length; i++)
                {
                    height[i] =
                        Mathf.Max(Surface(left[i]), Surface(right[i]), Surface((left[i] + right[i]) * .5f)) + .10f;
                }
                // Raise approaches to isolated bumps; never create an abrupt >38 degree lip.
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 1; i < height.Length; i++)
                    {
                        float run = Vector2.Distance(new Vector2(left[i].x, left[i].z),
                                                     new Vector2(left[i - 1].x, left[i - 1].z));
                        height[i] = Mathf.Max(height[i], height[i - 1] - run * .70f);
                    }
                    for (int i = height.Length - 2; i >= 0; i--)
                    {
                        float run = Vector2.Distance(new Vector2(left[i].x, left[i].z),
                                                     new Vector2(left[i + 1].x, left[i + 1].z));
                        height[i] = Mathf.Max(height[i], height[i + 1] - run * .70f);
                    }
                }
                var v = new List<Vector3>();
                var c2 = new List<Color>();
                for (int i = 0; i + 1 < left.Count; i++)
                {
                    var a = left[i];
                    var d = right[i];
                    var b = left[i + 1];
                    var c = right[i + 1];
                    a.y = d.y = height[i];
                    b.y = c.y = height[i + 1];
                    v.AddRange(new[] { a, b, c, a, c, d });
                    for (int j = 0; j < 6; j++)
                        c2.Add(colors[i]);
                    segments++;
                }
                mesh.Clear();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);
                mesh.SetColors(c2);
                mesh.SetTriangles(Enumerable.Range(0, v.Count).ToArray(), 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var collider = f.GetComponent<MeshCollider>();
                if (collider != null)
                {
                    collider.sharedMesh = null;
                    collider.sharedMesh = mesh;
                }
                EditorUtility.SetDirty(mesh);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.AppendAllText(
                Folder + "/Reports/AlpineRevision.txt",
                $"Trail conformance: {segments} short surface segments, slope-limited raised approaches.\n");
        }
        [MenuItem("Tools/Arunika/Art/17 Clear dense trail samples")]
        public static void ClearSamples()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Edit Mode required");
            Index();
            int moved = 0;
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionalVegetation>().Where(r =>
                                                                                                        !r.groundCover))
            {
                region.drawDistance = 420;
                region.lodDistances = new Vector2(16, 50);
                EditorUtility.SetDirty(region);
            }
            foreach (var route in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (route.name.Contains("erosion"))
                    continue;
                var v = route.sharedMesh.vertices;
                for (int i = 0; i + 5 < v.Length; i += 30)
                {
                    var p = (v[i] + v[i + 5]) * .5f;
                    foreach (var c in Physics.OverlapCapsule(p + Vector3.up * .5f, p + Vector3.up * 1.65f, .27f,
                                                             ~(1 << 8), QueryTriggerInteraction.Ignore))
                    {
                        if (c is CharacterController || c.name.Contains("teleport") || c.name.Contains("footbridge"))
                            continue;
                        var t = c.transform;
                        while (t.parent != null && t.parent.name != "INTERACTABLES" && t.parent.name != "WILDLIFE")
                            t = t.parent;
                        if (t.parent == null)
                            continue;
                        var direction = Vector3.ProjectOnPlane(t.position - p, Vector3.up).normalized;
                        if (direction.sqrMagnitude < .1f)
                            direction = Vector3.right;
                        float clearance = Mathf.Max(c.bounds.extents.x, c.bounds.extents.z) + 2.5f;
                        Vector3 target = t.position;
                        bool found = false;
                        for (float radius = clearance + 2; radius < 40 && !found; radius += 3)
                            for (int angle = 0; angle < 360; angle += 30)
                            {
                                var candidate = t.position + Quaternion.Euler(0, angle, 0) * direction * radius;
                                if (TrailDistance(candidate) < clearance || Lake(candidate) ||
                                    !Ground(candidate, out var hit) || hit.normal.y < .8f)
                                    continue;
                                target = hit.point;
                                found = true;
                                break;
                            }
                        if (!found)
                            continue;
                        t.position = target;
                        Physics.SyncTransforms();
                        moved++;
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.AppendAllText(
                Folder + "/Reports/AlpineRevision.txt",
                $"Dense route samples: moved {moved} obstructing prop/wildlife roots away from walking corridor.\n");
        }
        static void ReplantTrees(StringBuilder report)
        {
            var shader = Shader.Find("Arunika/Vegetation");
            var sources = new[] { "01", "02" }
                              .Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(
                                          Nature + "Trees/Fir/Prefabs/UNS_Spruce_" + id + ".prefab"))
                              .ToArray();
            var leaves = Mat(
                "Alpine textured needles", shader, new Color(.37f, .47f, .26f),
                AssetDatabase.LoadAssetAtPath<Texture2D>(Nature + "Trees/Fir/Textures/UNS_Spruce_Tree_Branch.png"),
                .42f, 8);
            var bark = Mat(
                "Alpine textured bark", shader, new Color(.78f, .75f, .65f),
                AssetDatabase.LoadAssetAtPath<Texture2D>(Nature + "Shared/Palettes/Textures/UNS_Color_Palette.png"),
                0, 8);
            int trees = 0;
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionalVegetation>().Where(r =>
                                                                                                        !r.groundCover))
            {
                var src = sources[Mathf.Abs(Mathf.RoundToInt(region.worldBounds.center.x / 64)) % 2];
                var lods = src.GetComponentInChildren<LODGroup>().GetLODs();
                var source = region.batches.First(b => b.level == 0);
                var old = source.mesh;
                var matrices = new List<Matrix4x4>();
                foreach (var matrix in source.matrices)
                {
                    Vector3 p = matrix.GetColumn(3);
                    if (Lake(p) || !Ground(p, out var hit))
                        continue;
                    float height = old.bounds.size.y * matrix.lossyScale.y * Rand(.77f, 1.03f);
                    var mesh = ((MeshRenderer)lods[1].renderers[0]).GetComponent<MeshFilter>().sharedMesh;
                    float scale = height / mesh.bounds.size.y;
                    p.y = hit.point.y - mesh.bounds.min.y * scale - .04f;
                    matrices.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, Rand(0, 360), 0),
                                               new Vector3(scale * Rand(.68f, .88f), scale, scale * Rand(.68f, .88f))));
                }
                region.batches = new RegionalVegetation.DrawBatch[3];
                for (int l = 0; l < 3; l++)
                {
                    var r = (MeshRenderer)lods[Mathf.Min(l + 1, lods.Length - 1)].renderers[0];
                    region.batches[l] =
                        new RegionalVegetation.DrawBatch { level = l, mesh = r.GetComponent<MeshFilter>().sharedMesh,
                                                           materials = new[] { leaves, bark },
                                                           matrices = matrices.ToArray() };
                }
                region.drawDistance = 620;
                region.lodDistances = new Vector2(28, 95);
                trees += matrices.Count;
                EditorUtility.SetDirty(region);
            }
            report.AppendLine(
                $"Trees: {trees} replaced with two textured layered silhouettes; near/mid/far vendor LODs, narrower crowns and varied height.");
        }
        static void Grass(Transform root, StringBuilder report)
        {
            var prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "Vegetation/Grass/Prefabs/UNS_Grass.prefab");
            var lods = prefab.GetComponentInChildren<LODGroup>().GetLODs();
            var mat =
                Mat("Alpine meadow blades", Shader.Find("Arunika/Vegetation"), new Color(.40f, .49f, .24f),
                    AssetDatabase.LoadAssetAtPath<Texture2D>(Nature + "Vegetation/Grass/Textures/UNS_Grass.png"),
                    .38f, .5f);
            var groups = new Dictionary<Vector2Int, List<Matrix4x4>>();
            int total = 0;
            // Jittered coverage, rather than isolated randomly scattered patches. Ground shading continues beyond the mesh draw range.
            const float spacing = 2.15f;
            for (float z = -254; z < 1406; z += spacing)
                for (float x = -638; x < 638; x += spacing)
                {
                    var p = new Vector3(x + Rand(-.65f, .65f), 0, z + Rand(-.65f, .65f));
                    if (Lake(p) || Clearing(p) || TrailDistance(p) < 1.5f || !Ground(p, out var hit) ||
                        hit.normal.y < .58f)
                        continue;
                    p = hit.point;
                    float height = Rand(.32f, .60f) * Mathf.Lerp(1, 1.35f, Mathf.InverseLerp(240, 410, p.y));
                    var q = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, hit.normal, .65f)) *
                            Quaternion.Euler(0, Rand(0, 360), 0);
                    var matrix = Matrix4x4.TRS(p - Vector3.up * .04f, q,
                                               new Vector3(Rand(1.3f, 1.65f), height / .5f, Rand(1.3f, 1.65f)));
                    var cell = Cell(p);
                    if (!groups.TryGetValue(cell, out var list))
                        groups[cell] = list = new List<Matrix4x4>();
                    list.Add(matrix);
                    total++;
                }
            foreach (var pair in groups)
            {
                var go = new GameObject($"Continuous meadow {pair.Key.x} {pair.Key.y}");
                go.transform.SetParent(root, false);
                var region = go.AddComponent<RegionalVegetation>();
                region.groundCover = true;
                region.drawDistance = 135;
                region.lodDistances = new Vector2(18, 48);
                var bounds = new Bounds(pair.Value[0].GetColumn(3), Vector3.one);
                foreach (var m in pair.Value)
                    bounds.Encapsulate((Vector3)m.GetColumn(3));
                bounds.Expand(5);
                region.worldBounds = bounds;
                region.batches = new RegionalVegetation.DrawBatch[3];
                for (int l = 0; l < 3; l++)
                {
                    var renderer = (MeshRenderer)lods[l + 1].renderers[0];
                    region.batches[l] =
                        new RegionalVegetation.DrawBatch { level = l,
                                                           mesh = renderer.GetComponent<MeshFilter>().sharedMesh,
                                                           materials = new[] { mat }, matrices = pair.Value.ToArray() };
                }
            }
            report.AppendLine(
                $"Continuous grass: {total} additional tufts in {groups.Count} small culling cells; 2.15 m jittered lattice; paths/camps/water excluded.");
        }
        static void Scramble(Transform root, StringBuilder report)
        {
            // Optional stepping route adjacent to Pos3; a clear main path remains available.
            var start = player.landmarks.First(t => t.name == "Pos3").position;
            var route = new GameObject("Pos3 optional rock scramble").transform;
            route.SetParent(root, false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Nature + "Rocks/Forest/Prefabs/UNS_Standard_Rock_03.prefab");
            int count = 0;
            for (int i = 0; i < 12; i++)
            {
                var p = start + new Vector3(9 + Mathf.Sin(i * .5f) * 2, 0, 8 + i * 2.3f);
                if (TrailDistance(p) < 4 || !Ground(p, out var hit))
                    continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "Optional scramble foothold " + (i + 1);
                go.transform.SetParent(route, false);
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.Euler(0, i * 71, 0);
                var renderer = go.GetComponentInChildren<LODGroup>().GetLODs()[0].renderers[0];
                var b = renderer.bounds;
                go.transform.localScale *= 1.6f / b.size.x;
                b = renderer.bounds;
                go.transform.position = hit.point - new Vector3(b.center.x, b.min.y + .12f, b.center.z);
                foreach (var c in go.GetComponentsInChildren<Collider>())
                    UnityEngine.Object.DestroyImmediate(c);
                var filter = renderer.GetComponent<MeshFilter>();
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                filter.gameObject.layer = 8;
                count++;
            }
            report.AppendLine($"Optional Pos3 scramble: {count} collidable natural footholds beside the main route.");
        }
        [MenuItem("Tools/Arunika/Art/Inspect alpine sources")]
        public static void Inspect()
        {
            var text = new StringBuilder();
            foreach (var path in new[] { Nature + "Trees/Fir/Prefabs/UNS_Spruce_02.prefab",
                                         Nature + "Vegetation/Grass/Prefabs/UNS_Grass.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                text.AppendLine(path);
                foreach (var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var m = r.GetComponent<MeshFilter>().sharedMesh;
                    text.AppendLine(
                        $"{r.name} triangles={m.triangles.Length/3} bounds={m.bounds} transform={prefab.transform.worldToLocalMatrix*r.transform.localToWorldMatrix}");
                    foreach (var mat in r.sharedMaterials)
                        text.AppendLine(
                            $" {mat.name} texture={AssetDatabase.GetAssetPath(mat.mainTexture)} color={mat.color}");
                }
            }
            foreach (var t in UnityEngine.Object.FindAnyObjectByType<MountainPlayer>().landmarks)
                text.AppendLine($"LANDMARK {t.name} {t.position}");
            foreach (var f in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>().Take(3))
                text.AppendLine($"TERRAIN {f.name} {f.transform.localToWorldMatrix} {f.sharedMesh.bounds}");
            File.WriteAllText(Folder + "/Reports/AlpineSources.txt", text.ToString());
        }
    }
}
