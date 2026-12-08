using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        const string DenseRoot = "Dense trail revision 35";
        const string LogPrefab = Nature + "Props/Logs/Prefabs/UNS_Log.prefab";
        const string BushPrefab = Nature + "Vegetation/Bushes/Prefabs/UNS_Bush.prefab";
        [MenuItem("Tools/Arunika/Art/38 Slope cave frontage into ground")]
        public static void SlopeCaveFrontage()
        {
            Initialize();
            var parent = root.Find(DenseRoot);
            if (parent == null || parent.Find("Sloped cave frontage") != null)
                throw new InvalidOperationException("Requires dense trails, once only.");
            var group = Group("Sloped cave frontage", parent);
            var material = terrain[0].GetComponent<Renderer>().sharedMaterial;
            foreach (var r in parent.GetComponentsInChildren<MeshRenderer>())
                if (r.name.StartsWith("Natural cave portal face"))
                    r.enabled = false;
            foreach (int end in new[] { 0, 1 })
            {
                float seam = end == 0 ? -105 : -57, sign = end == 0 ? -1 : 1;
                var v = new List<Vector3>();
                var tri = new List<int>();
                var colors = new List<Color>();
                const int cols = 49, rows = 17;
                for (int row = 0; row < rows; row++)
                    for (int col = 0; col < cols; col++)
                    {
                        float x = (col - 24) * 1.25f, away = row * 1.5f;
                        var p = Ground(new Vector3(-310 + x, 0, seam + away * sign));
                        float roof = 34 + Mathf.PerlinNoise(p.x * .14f, seam * .14f) * 2;
                        float lip = Mathf.Lerp(roof, Ground(new Vector3(p.x, 0, seam)).y, Ease(6, 30, Mathf.Abs(x)));
                        float blend = (1 - Ease(0, 24, away)) * Ease(3.5f, 8.5f, Mathf.Abs(x));
                        p.y = Mathf.Lerp(p.y, lip, blend) + .035f;
                        v.Add(p);
                        colors.Add(ReliefColor(p));
                        if (row < rows - 1 && col < cols - 1)
                        {
                            // Keep both entrances and their approach walks open.
                            if (Mathf.Abs(x) < 4.5f)
                                continue;
                            int k = row * cols + col;
                            if (end == 0)
                                tri.AddRange(new[] { k, k + 1, k + cols, k + 1, k + cols + 1, k + cols });
                            else
                                tri.AddRange(new[] { k, k + cols, k + 1, k + 1, k + cols, k + cols + 1 });
                        }
                    }
                var mesh = new Mesh { name = "Cave sloped apron " + end };
                mesh.SetVertices(v);
                mesh.SetColors(colors);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Folder + "/Generated/" + mesh.name + ".asset");
                var go = Group(mesh.name, group).gameObject;
                go.layer = 8;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            foreach (var f in parent.GetComponentsInChildren<MeshFilter>().Where(
                         f => f.name.StartsWith("Soft trail shoulders")))
            {
                var mesh = f.sharedMesh;
                var old = mesh.triangles;
                var tri = new List<int>();
                for (int i = 0; i + 11 < old.Length; i += 12)
                {
                    int a = old[i], b = old[i + 1], c = old[i + 2];
                    var v = mesh.vertices;
                    bool up = Vector3.Cross(v[b] - v[a], v[c] - v[a]).y >= 0;
                    for (int j = 0; j < 6; j += 3)
                    {
                        if (up)
                            tri.AddRange(new[] { old[i + j], old[i + j + 1], old[i + j + 2] });
                        else
                            tri.AddRange(new[] { old[i + j], old[i + j + 2], old[i + j + 1] });
                    }
                }
                mesh.triangles = tri.ToArray();
                EditorUtility.SetDirty(mesh);
            }
            report.Add("Replaced flat dark cave facade with sloping terrain aprons, leaving entrance corridors open; " +
                       "removed coincident backfaces from trail shoulders.");
            Save("Cave slopes 38");
        }
        [MenuItem("Tools/Arunika/Art/37 Join cave mouth and soften trail edges")]
        public static void JoinCaveMouth()
        {
            Initialize();
            IndexRoutes();
            var parent = root.Find(DenseRoot);
            if (parent == null || parent.Find("Mouth and trail edges") != null)
                throw new InvalidOperationException("Requires dense trails, once only.");
            var group = Group("Mouth and trail edges", parent);
            var cave = GameObject.Find("Gua Embun · winding cavern");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            foreach (float z in new[] { -105.1f, -56.9f })
            {
                var vertices = new List<Vector3>();
                var tri = new List<int>();
                for (int i = 0; i <= 48; i++)
                {
                    float x = -30 + i * 1.25f;
                    float ground = Ground(new Vector3(-310 + x, 0, z)).y;
                    float lower = Mathf.Abs(x) < 3.6f
                                      ? 23.82f + Mathf.Sqrt(Mathf.Max(0, 1 - x * x / (3.6f * 3.6f))) * 7.6f
                                      : ground;
                    float roof = 34 + Mathf.PerlinNoise((-310 + x) * .14f, z * .14f) * 2;
                    float upper = Mathf.Lerp(roof, ground, Ease(6, 30, Mathf.Abs(x)));
                    vertices.Add(new Vector3(-310 + x, Mathf.Min(lower, upper), z));
                    vertices.Add(new Vector3(-310 + x, upper, z));
                    if (i == 48)
                        continue;
                    int k = i * 2;
                    if (z < -100)
                        tri.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
                    else
                        tri.AddRange(new[] { k, k + 3, k + 1, k, k + 2, k + 3 });
                }
                var mesh = new Mesh { name = "Natural cave portal face " + z };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Folder + "/Generated/" + mesh.name + ".asset");
                var go = Group(mesh.name, group).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            // Add narrow terrain-fitted shoulders around the trail, without changing the collision centreline.
            var groundMaterial = terrain[0].GetComponent<Renderer>().sharedMaterial;
            foreach (var f in GameObject.Find("WORLD/Trails")
                         .GetComponentsInChildren<MeshFilter>()
                         .Where(f => !f.name.Contains("erosion")))
            {
                var original = f.sharedMesh.vertices;
                var edges = new Dictionary<(Vector3, Vector3), int>();
                Vector3 Round(Vector3 p) => new Vector3(Mathf.Round(p.x * 1000) / 1000, Mathf.Round(p.y * 1000) / 1000,
                                                        Mathf.Round(p.z * 1000) / 1000);
                var indices = f.sharedMesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                    for (int j = 0; j < 3; j++)
                    {
                        var a = Round(f.transform.TransformPoint(original[indices[i + j]]));
                        var b = Round(f.transform.TransformPoint(original[indices[i + (j + 1) % 3]]));
                        var key = (a, b);
                        var reverse = (b, a);
                        if (edges.ContainsKey(reverse))
                            edges[reverse]++;
                        else if (edges.ContainsKey(key))
                            edges[key]++;
                        else
                            edges[key] = 1;
                    }
                var v = new List<Vector3>();
                var colors = new List<Color>();
                var tris = new List<int>();
                foreach (var pair in edges)
                {
                    if (pair.Value != 1)
                        continue;
                    var a = pair.Key.Item1;
                    var b = pair.Key.Item2;
                    var direction = b - a;
                    if (direction.magnitude > 4 || direction.magnitude < .1f)
                        continue;
                    if (Mathf.Abs(Ground(a).y - a.y) > .35f || Mathf.Abs(Ground(b).y - b.y) > .35f)
                        continue;
                    var outward = Vector3.Cross(direction.normalized, Vector3.up);
                    float width = .22f + .22f * Mathf.PerlinNoise(a.x * .7f, a.z * .7f);
                    var c = Ground(a + outward * width) + Vector3.up * .025f;
                    var d = Ground(b + outward * width) + Vector3.up * .025f;
                    int n = v.Count;
                    v.AddRange(new[] { a, b, c, d });
                    colors.AddRange(new[] { new Color(.36f, .30f, .19f), new Color(.36f, .30f, .19f), ReliefColor(c),
                                            ReliefColor(d) });
                    tris.AddRange(new[] { n, n + 1, n + 2, n + 1, n + 3, n + 2, n, n + 2, n + 1, n + 1, n + 2, n + 3 });
                }
                if (v.Count == 0)
                    continue;
                var mesh = new Mesh { name = "Soft trail shoulders " + f.name };
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v);
                mesh.SetColors(colors);
                mesh.SetTriangles(tris, 0);
                mesh.normals = Enumerable.Repeat(Vector3.up, v.Count).ToArray();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Folder + "/Generated/" + mesh.name + ".asset");
                var go = Group(mesh.name, group).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = groundMaterial;
            }
            report.Add("Joined exposed cave cover ends around arch openings; added irregular narrow terrain-fitted " +
                       "dirt/grass shoulders to trail surfaces.");
            Save("Cave mouth and trail edges 37");
        }
        [MenuItem("Tools/Arunika/Testing/Traverse fallen trees")]
        public static void TraverseFallenTrees()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play mode required.");
            var p = Object.FindAnyObjectByType<MountainPlayer>();
            if (p.GetComponent<FallenTreeProbe>() == null)
                p.gameObject.AddComponent<FallenTreeProbe>();
        }
        [MenuItem("Tools/Arunika/Art/36 Natural cave frontage and trail surface")]
        public static void FinishDenseTrails()
        {
            Initialize();
            IndexRoutes();
            var parent = root.Find(DenseRoot);
            if (parent == null || parent.Find("Trail finish") != null)
                throw new InvalidOperationException("Requires stage 35 once.");
            var group = Group("Trail finish", parent);
            var groundMat = terrain[0].GetComponent<Renderer>().sharedMaterial;
            var dirt = Object.Instantiate(groundMat);
            dirt.name = "Damp forest trail";
            AssetDatabase.CreateAsset(dirt, Folder + "/Materials/Damp forest trail.mat");
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (f.name.Contains("erosion"))
                    continue;
                var mesh = Object.Instantiate(f.sharedMesh);
                var v = mesh.vertices;
                var colors = new Color[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    float n = Mathf.PerlinNoise(p.x * .31f + 13, p.z * .31f + 8);
                    colors[i] = Color.Lerp(new Color(.31f, .255f, .16f), new Color(.46f, .385f, .24f), n);
                }
                mesh.colors = colors;
                AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(
                                                    Folder + "/Generated/Dense trail " + f.name + ".asset"));
                f.sharedMesh = mesh;
                f.GetComponent<Renderer>().sharedMaterial = dirt;
            }
            var caveGroup = parent.Find("Gua Embun embedded hillside");
            foreach (Transform t in caveGroup)
                if (t.name == "Cave weathered portal")
                    t.gameObject.SetActive(false);
            var rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            // Uneven sloping rock faces frame the two mouths rather than a regular row of pillars.
            foreach (float z in new[] { -105f, -57f })
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++)
                    {
                        float x = side * (5 + i * 5.5f), y = Ground(new Vector3(-310 + x, 0, z)).y;
                        Stone("Buried portal flank", new Vector3(-310 + x, y - 1, z + Rand(-1.2f, 1.2f)),
                              new Vector3(Rand(7, 10), Mathf.Max(3, 34 - y), Rand(6, 10)), group, rock);
                    }
                Stone("Portal crown", new Vector3(-310, 31.5f, z + 1), new Vector3(11, 3.4f, 7), group, rock);
            }
            // Dress the new cover with actual vegetation seated to its collision surface.
            var canopy = parent.GetComponentsInChildren<RegionalVegetation>().First(r => !r.groundCover);
            var shrubs = parent.GetComponentsInChildren<RegionalVegetation>().First(r => r.groundCover);
            var cover =
                parent.GetComponentsInChildren<MeshCollider>().First(c => c.name == "Gua Embun hillside overburden");
            foreach (var source in new[] { canopy, shrubs })
            {
                var matrices = new List<Matrix4x4>();
                float spacing = source.groundCover ? 3.7f : 7;
                for (float z = -101; z < -60; z += spacing)
                    for (float x = -333; x < -286; x += spacing)
                    {
                        var p = new Vector3(x + Rand(-1.5f, 1.5f), 100, z + Rand(-1.5f, 1.5f));
                        if (!cover.Raycast(new Ray(p, Vector3.down), out var hit, 150))
                            continue;
                        float s = source.groundCover ? Rand(.5f, .95f) : Rand(.8f, 1.3f);
                        matrices.Add(Matrix4x4.TRS(hit.point, Quaternion.Euler(0, Rand(0, 360), 0), Vector3.one * s));
                    }
                var r = Group(source.groundCover ? "Cave roof understory" : "Cave roof canopy", group)
                            .gameObject.AddComponent<RegionalVegetation>();
                r.groundCover = source.groundCover;
                r.drawDistance = source.drawDistance;
                r.lodDistances = source.lodDistances;
                r.worldBounds = cover.bounds;
                r.worldBounds.Expand(40);
                r.batches = source.batches
                                .Select(b => new RegionalVegetation.DrawBatch { level = b.level, mesh = b.mesh,
                                                                                materials = b.materials,
                                                                                matrices = matrices.ToArray() })
                                .ToArray();
            }
            report.Add(
                "Textured brown trail surfaces replace pale strips; asymmetric buried portal rocks and forested " +
                "cave roof replace pillar row.");
            Save("Dense trail finish 36");
        }
        [MenuItem("Tools/Arunika/Testing/Capture dense trail review")]
        public static void CaptureDenseTrails()
        {
            Initialize();
            var positions = new List<Vector3> { new Vector3(-275, 77, -148), new Vector3(350, 265, 520),
                                                new Vector3(700, 950, -950) };
            var targets = new List<Vector3> { new Vector3(-310, 29, -82), LakeCenter, new Vector3(0, 220, 600) };
            var names = new List<string> { "Cave hillside", "Lake forest", "Mountain overview" };
            foreach (var obstacle in Object.FindObjectsByType<TrailObstacle>().OrderBy(o => o.name).Take(4))
            {
                positions.Add(obstacle.approach - obstacle.transform.forward * 4 + Vector3.up * 1.65f);
                targets.Add(obstacle.transform.position + Vector3.up * 1.1f);
                names.Add(obstacle.name);
            }
            Directory.CreateDirectory("Assets/Screenshots/DenseTrails");
            var go = new GameObject("Temporary dense trails review", typeof(Camera));
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = 65;
            camera.farClipPlane = 5000;
            try
            {
                for (int i = 0; i < names.Count; i++)
                {
                    camera.transform.position = positions[i];
                    camera.transform.LookAt(targets[i]);
                    var rt = new RenderTexture(1280, 800, 24);
                    var previous = RenderTexture.active;
                    camera.targetTexture = rt;
                    try
                    {
                        camera.Render();
                        RenderTexture.active = rt;
                        var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                        image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                        image.Apply();
                        File.WriteAllBytes("Assets/Screenshots/DenseTrails/" + names[i] + ".png", image.EncodeToPNG());
                        Object.DestroyImmediate(image);
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                        camera.targetTexture = null;
                        Object.DestroyImmediate(rt);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
        [MenuItem("Tools/Arunika/Testing/Audit fallen tree clearances")]
        public static void AuditFallenTrees()
        {
            var lines = new List<string> { DateTime.Now.ToString("s") };
            foreach (var o in Object.FindObjectsByType<TrailObstacle>().OrderBy(o => o.name))
            {
                var b = o.obstacle;
                float floor = o.transform.position.y;
                bool lower = Physics.CheckCapsule(o.transform.position + Vector3.up * .33f,
                                                  o.transform.position + Vector3.up * .72f, .30f, ~0,
                                                  QueryTriggerInteraction.Ignore);
                bool standing = b.bounds.Intersects(
                    new Bounds(o.transform.position + Vector3.up * .85f, new Vector3(.6f, 1.7f, .6f)));
                lines.Add(
                    $"{o.name}: bottom={b.bounds.min.y-floor:F2} top={b.bounds.max.y-floor:F2} standingBlocked={standing} crouchBlocked={lower} route={o.route}");
            }
            File.WriteAllLines(Folder + "/Reports/FallenTreeClearances.txt", lines);
        }
        static bool DenseExcluded(Vector3 p, float clearance, Bounds[] water)
        {
            if (RouteDistance(p) < clearance)
                return true;
            if (p.x > -340 && p.x < -280 && p.z > -133 && p.z < -32)
                return true;
            foreach (var b in water)
                if (new Vector2((p.x - b.center.x) / (b.extents.x + 3), (p.z - b.center.z) / (b.extents.z + 3))
                        .sqrMagnitude < 1.1f)
                    return true;
            foreach (var t in player.landmarks)
            {
                float r = t.name == "Basecamp" ? 25 : t.name == "Summit" ? 25 : t.name.Contains("Camp") ? 12 : 5;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(t.position.x, t.position.z)) < r)
                    return true;
            }
            return false;
        }
        [MenuItem("Tools/Arunika/Art/35 Dense forest and fallen tree trails")]
        public static void DenseTrails()
        {
            Initialize();
            IndexRoutes();
            if (root.Find(DenseRoot) != null)
                throw new InvalidOperationException("Stage 35 already present.");
            var group = Group(DenseRoot, root);
            var clock = player.GetComponent<HikingClock>();
            clock.startHour = 23;
            clock.advanceTime = true;
            EditorUtility.SetDirty(clock);
            var water = LakeFilters().Select(f => f.GetComponent<Renderer>().bounds).ToArray();
            int restored = 0;
            foreach (var c in terrain)
            {
                var f = c.GetComponent<MeshFilter>();
                var original = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/Generated/" + f.name + ".asset");
                if (original == null || original.vertexCount != f.sharedMesh.vertexCount)
                    continue;
                var old = original.vertices;
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = f.transform.TransformPoint(v[i]);
                    if (p.y < 120 || water.Any(b => new Vector2((p.x - b.center.x) / (b.extents.x + 35),
                                                                (p.z - b.center.z) / (b.extents.z + 35))
                                                        .sqrMagnitude < 1))
                        continue;
                    if (Mathf.Abs(v[i].y - old[i].y) > .01f)
                        restored++;
                    v[i].y = old[i].y;
                }
                mesh.vertices = v;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                c.sharedMesh = null;
                c.sharedMesh = mesh;
            }
            WeldNormals(terrain.Select(c => c.GetComponent<MeshFilter>()));
            Physics.SyncTransforms();
            var regions = Object.FindObjectsByType<RegionalVegetation>();
            foreach (var region in regions)
            {
                if (region.batches == null || region.batches.Length == 0)
                    continue;
                var source = region.batches[0].matrices;
                var heights = source.Select(m => Ground(m.GetColumn(3)).y - .035f).ToArray();
                foreach (var b in region.batches)
                {
                    if (b.matrices.Length != source.Length)
                        continue;
                    var matrices = b.matrices.ToArray();
                    for (int i = 0; i < matrices.Length; i++)
                    {
                        var p = matrices[i].GetColumn(3);
                        p.y = heights[i];
                        matrices[i].SetColumn(3, p);
                    }
                    b.matrices = matrices;
                }
                foreach (var c in region.GetComponents<CapsuleCollider>())
                {
                    var p = c.transform.TransformPoint(c.center);
                    p.y = Ground(p).y + c.height * .5f;
                    c.center = c.transform.InverseTransformPoint(p);
                }
                EditorUtility.SetDirty(region);
            }
            var treeSource = regions.First(r => !r.groundCover && r.batches.Length >= 3);
            var bush = AssetDatabase.LoadAssetAtPath<GameObject>(BushPrefab);
            var bushFilters = bush.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray();
            var leaves = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured needles.mat"));
            leaves.name = "Trail understory leaves";
            var sourceMat = bushFilters[0].GetComponent<Renderer>().sharedMaterial;
            if (sourceMat.HasProperty("_BaseMap"))
                leaves.SetTexture("_BaseMap", sourceMat.GetTexture("_BaseMap"));
            else if (sourceMat.mainTexture != null)
                leaves.SetTexture("_BaseMap", sourceMat.mainTexture);
            leaves.SetColor("_BaseColor", new Color(.62f, .78f, .44f));
            leaves.SetFloat("_Amplitude", .012f);
            AssetDatabase.CreateAsset(leaves, Folder + "/Materials/Trail understory leaves.mat");
            var trees = new Dictionary<Vector2Int, List<Matrix4x4>>();
            var shrubs = new Dictionary<Vector2Int, List<Matrix4x4>>();
            int treeCount = 0, bushCount = 0;
            void Add(Dictionary<Vector2Int, List<Matrix4x4>> cells, Vector3 p, Vector3 scale)
            {
                var key = new Vector2Int(Mathf.FloorToInt(p.x / 48), Mathf.FloorToInt(p.z / 48));
                if (!cells.TryGetValue(key, out var list))
                    cells[key] = list = new List<Matrix4x4>();
                list.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, Rand(0, 360), 0), scale));
            }
            for (float z = -215; z < 1070; z += 5.2f)
                for (float x = -610; x < 610; x += 5.2f)
                {
                    var p = Ground(new Vector3(x + Rand(-2.3f, 2.3f), 0, z + Rand(-2.3f, 2.3f)));
                    float rd = RouteDistance(p);
                    if (p.y > 365 || DenseExcluded(p, 3.4f, water))
                        continue;
                    float probability = rd < 35 ? .92f : .58f;
                    if (p.y > 290)
                        probability *= .62f;
                    if (Rand(0, 1) > probability)
                        continue;
                    float s = Rand(.85f, 1.65f);
                    p.y -= .04f;
                    Add(trees, p, new Vector3(s * Rand(.85f, 1.2f), s, s * Rand(.85f, 1.2f)));
                    treeCount++;
                }
            for (float z = -215; z < 1100; z += 3.6f)
                for (float x = -610; x < 610; x += 3.6f)
                {
                    var p = Ground(new Vector3(x + Rand(-1.6f, 1.6f), 0, z + Rand(-1.6f, 1.6f)));
                    float rd = RouteDistance(p);
                    if (p.y > 400 || rd > 32 || DenseExcluded(p, 2.1f, water) || Rand(0, 1) > .82f)
                        continue;
                    float s = Rand(.45f, 1.05f);
                    Add(shrubs, p, new Vector3(s, s * Rand(.7f, 1.15f), s));
                    bushCount++;
                }
            void CreateCells(Dictionary<Vector2Int, List<Matrix4x4>> cells, bool groundCover)
            {
                foreach (var pair in cells)
                {
                    var go = Group((groundCover ? "Understory " : "Dense canopy ") + pair.Key, group).gameObject;
                    var region = go.AddComponent<RegionalVegetation>();
                    region.groundCover = groundCover;
                    region.drawDistance = groundCover ? 48 : 540;
                    region.lodDistances = groundCover ? new Vector2(10, 24) : new Vector2(14, 48);
                    var matrices = pair.Value.ToArray();
                    var bounds = new Bounds(matrices[0].GetColumn(3), Vector3.one);
                    foreach (var m in matrices)
                        bounds.Encapsulate((Vector3)m.GetColumn(3));
                    bounds.Expand(new Vector3(18, 50, 18));
                    region.worldBounds = bounds;
                    region.batches =
                        Enumerable.Range(0, 3)
                            .Select(l => new RegionalVegetation.DrawBatch {
                                level = l,
                                mesh = groundCover ? bushFilters[Mathf.Min(l + 1, bushFilters.Length - 1)].sharedMesh
                                                   : treeSource.batches[l].mesh,
                                materials = groundCover ? new[] { leaves } : treeSource.batches[l].materials,
                                matrices = matrices
                            })
                            .ToArray();
                }
            }
            CreateCells(trees, false);
            CreateCells(shrubs, true);
            BuildCaveExterior(group);
            int obstacles = BuildFallenTrees(group);
            report.Add(
                $"Start corrected to 23:00 WIB (11 PM). Restored {restored} terrain vertices from pre-gully mesh. Added {treeCount} trees and {bushCount} understory bushes in spatially culled instanced cells. Added {obstacles} authored jump/crouch fallen-log challenges.");
            Save("Dense trails 35");
            File.WriteAllLines(Folder + "/Reports/DenseTrailAuthoring.txt",
                               new[] { DateTime.Now.ToString("s") }.Concat(report));
        }
        static void BuildCaveExterior(Transform parent)
        {
            var cave = GameObject.Find("Gua Embun · winding cavern");
            var group = Group("Gua Embun embedded hillside", parent);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var colors = new List<Color>();
            const int rows = 25, columns = 25;
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    float t = row / 24f, z = -105 + t * 48, center = -310 + Mathf.Sin(t * Mathf.PI * 2) * 6;
                    float x = (col - 12) * 2.5f;
                    var p = Ground(new Vector3(center + x, 0, z));
                    float roof = 34 + Mathf.Sin(t * Mathf.PI) * 2 + Mathf.PerlinNoise(p.x * .14f, p.z * .14f) * 2;
                    p.y = Mathf.Lerp(roof, p.y, Ease(6, 30, Mathf.Abs(x)));
                    vertices.Add(p);
                    colors.Add(ReliefColor(p));
                    if (row < rows - 1 && col < columns - 1)
                    {
                        int k = row * columns + col;
                        triangles.AddRange(new[] { k, k + columns, k + 1, k + 1, k + columns, k + columns + 1 });
                    }
                }
            var mesh = new Mesh { name = "Gua Embun hillside overburden" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetColors(colors);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Folder + "/Generated/Gua Embun hillside overburden.asset");
            var go = Group(mesh.name, group).gameObject;
            go.layer = 8;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = terrain[0].GetComponent<Renderer>().sharedMaterial;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            var rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Noon wet volcanic rock.mat");
            foreach (float z in new[] { -105f, -57f })
                for (int i = -5; i <= 5; i++)
                {
                    float x = i * 4.4f;
                    float baseY = Ground(new Vector3(-310 + x, 0, z)).y;
                    if (Mathf.Abs(x) < 4)
                        baseY = 31.8f;
                    Stone("Cave weathered portal", new Vector3(-310 + x, baseY - .3f, z),
                          new Vector3(Rand(4.5f, 6), Mathf.Abs(x) < 4 ? 4 : Mathf.Max(3, 35 - baseY), Rand(5, 7)),
                          group, rock);
                }
        }
        static int BuildFallenTrees(Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LogPrefab);
            var wood = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Alpine textured bark.mat");
            int count = 0;
            foreach (var f in GameObject.Find("WORLD/Trails")
                         .GetComponentsInChildren<MeshFilter>()
                         .Where(f => !f.name.Contains("erosion"))
                         .OrderBy(f => f.name))
            {
                if (count >= 12)
                    break;
                var v = f.sharedMesh.vertices;
                for (int i = 120; i + 17 < v.Length; i += 120)
                {
                    Vector3 p = f.transform.TransformPoint((v[i] + v[i + 5]) * .5f),
                            q = f.transform.TransformPoint((v[i + 12] + v[i + 17]) * .5f);
                    var d = q - p;
                    if (p.y > 310 || d.magnitude < .05f || Mathf.Abs(d.y) / d.magnitude > .12f ||
                        player.landmarks.Any(t => Vector3.Distance(p, t.position) < 25))
                        continue;
                    if (Mathf.Abs(Ground(p).y - p.y) > .4f)
                        continue;
                    var group = Group((count % 2 == 0 ? "Jump" : "Crouch") + " fallen trunk " + count, parent);
                    group.position = p;
                    group.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(d, Vector3.up));
                    bool crouch = count % 2 == 1;
                    var log = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    log.transform.SetParent(group, false);
                    log.transform.localPosition = new Vector3(0, crouch ? 1.28f : 0, 0);
                    log.transform.localScale = new Vector3(2.25f, crouch ? 1.3f : 1.1f, 1.3f);
                    foreach (var c in log.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(c);
                    foreach (var r in log.GetComponentsInChildren<Renderer>())
                        r.sharedMaterials = r.sharedMaterials
                                                .Select(
                                                    _ => wood)
                                                .ToArray();
                    var box = group.gameObject.AddComponent<BoxCollider>();
                    box.center = new Vector3(0, crouch ? 1.57f : .25f, 0);
                    box.size = new Vector3(5.5f, crouch ? .58f : .50f, .58f);
                    var marker = group.gameObject.AddComponent<TrailObstacle>();
                    marker.crouch = crouch;
                    marker.obstacle = box;
                    marker.route = f.name;
                    marker.approach = p - group.forward * 2;
                    marker.exit = p + group.forward * 2;
                    if (crouch)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var stump =
                                (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                                    Nature + "Props/Logs/Prefabs/UNS_Stump.prefab"));
                            stump.transform.SetParent(group, false);
                            stump.transform.localPosition = new Vector3(side * 2.4f, 0, 0);
                            stump.transform.localScale = new Vector3(1.1f, 2.4f, 1.1f);
                        }
                    count++;
                    break;
                }
            }
            return count;
        }
        [MenuItem("Tools/Arunika/Testing/Inspect dense trail sources")]
        public static void InspectDenseSources()
        {
            Initialize();
            var lines = new List<string>();
            foreach (string path in new[] { LogPrefab, BushPrefab })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                lines.Add("PREFAB " + path);
                foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
                    lines.Add(
                        $"MESH {f.name}: {f.sharedMesh.bounds} transform={f.transform.localToWorldMatrix} materials={string.Join(",",f.GetComponent<Renderer>().sharedMaterials.Select(m=>m.name))}");
            }
            var cave = GameObject.Find("Gua Embun · winding cavern");
            lines.Add(
                $"CAVE position={cave.transform.position} rotation={cave.transform.eulerAngles} bounds={cave.GetComponent<Renderer>().bounds}");
            var v = cave.GetComponent<MeshFilter>().sharedMesh.vertices;
            for (int i = 0; i < v.Length; i += 96)
                lines.Add($"CAVE V {i}: {cave.transform.TransformPoint(v[i])}");
            foreach (var f in terrain.Take(2).Select(c => c.GetComponent<MeshFilter>()))
                lines.Add($"TERRAIN {f.name}: {f.sharedMesh.name} {AssetDatabase.GetAssetPath(f.sharedMesh)}");
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>().Take(3))
                lines.Add($"ROUTE {f.name}: {f.sharedMesh.vertexCount} {f.sharedMesh.bounds}");
            File.WriteAllLines(Folder + "/Reports/DenseSources.txt", lines);
        }
    }
}
