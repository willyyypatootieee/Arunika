using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HikingWorld.Editor
{
    public static class ForestArtPass
    {
        const string Root = "Assets/HikingWorld";
        const string Nature = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
        static readonly Vector4[] Lakes = { new Vector4(-14, 30, 15, 12), new Vector4(17, -18, 17, 11),
                                            new Vector4(94, -85, 35, 44), new Vector4(106, 112, 23, 17) };
        static readonly float[] LakeHeights = { 56, 33, 7, 96 };
        static readonly Dictionary<Vector2Int, List<Vector3>> trailGrid = new Dictionary<Vector2Int, List<Vector3>>();
        static System.Random random;
        static Transform art;
        static MountainPlayer player;
        static Material basalt, wood, leaf, bark, leafLight;
        static float Rand(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
        static Material Material(string name, Color color, string shader = "Universal Render Pipeline/Lit")
        {
            string path = Root + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader)) { name = name, enableInstancing = true };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", .12f);
            return mat;
        }
        static bool Ground(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, 1200, p.z), Vector3.down,
                                                                             out hit, 1600, 1 << 8,
                                                                             QueryTriggerInteraction.Ignore);
        static Vector3 Ground(Vector3 p) => Ground(p, out var hit) ? hit.point : p;
        static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / 24), Mathf.FloorToInt(p.z / 24));
        static void IndexTrails()
        {
            trailGrid.Clear();
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var v = f.sharedMesh.vertices;
                for (int i = 0; i + 5 < v.Length; i += 6)
                {
                    var p = f.transform.TransformPoint((v[i] + v[i + 5]) * .5f);
                    var c = Cell(p);
                    if (!trailGrid.TryGetValue(c, out var points))
                        trailGrid[c] = points = new List<Vector3>();
                    points.Add(p);
                }
            }
        }
        static float TrailDistance(Vector3 p, out float height)
        {
            float best = 10000;
            height = p.y;
            var c = Cell(p);
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                    if (trailGrid.TryGetValue(c + new Vector2Int(x, z), out var points))
                        foreach (var q in points)
                        {
                            float d = (new Vector2(q.x - p.x, q.z - p.z)).sqrMagnitude;
                            if (d < best)
                            {
                                best = d;
                                height = q.y;
                            }
                        }
            return Mathf.Sqrt(best);
        }
        static bool Protected(Vector3 p, float margin)
        {
            if (TrailDistance(p, out _) < margin)
                return true;
            foreach (var marker in player.landmarks)
            {
                float r = marker.name == "Basecamp"      ? 30
                          : marker.name == "Summit"      ? 25
                          : marker.name.Contains("Camp") ? 12
                                                         : 6;
                if (new Vector2(p.x - marker.position.x, p.z - marker.position.z).sqrMagnitude < r *r)
                    return true;
            }
            for (int i = 0; i < Lakes.Length; i++)
            {
                var l = Lakes[i];
                if (Mathf.Pow((p.x - l.x) / (l.z + 3), 2) + Mathf.Pow((p.z - l.y) / (l.w + 3), 2) < 1)
                    return true;
            }
            if (p.x > -324 && p.x < -288 && p.z > -117 && p.z < -42)
                return true;
            return false;
        }
        [MenuItem("Tools/Arunika/Art/10 Forest lake and cave art pass")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required.");
            if (GameObject.Find("Forest Art Revision") != null)
                throw new InvalidOperationException("Art revision already applied.");
            random = new System.Random(93026);
            player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            IndexTrails();
            art = Group("Forest Art Revision", GameObject.Find("WORLD").transform);
            basalt = Material("Forest moss basalt", new Color(.27f, .32f, .27f));
            wood = Material("Forest weathered timber", new Color(.28f, .21f, .13f));
            leaf = Material("Solid mountain canopy", new Color(.19f, .34f, .19f), "Arunika/Vegetation");
            leafLight = Material("Solid mountain canopy light", new Color(.30f, .43f, .20f), "Arunika/Vegetation");
            bark = Material("Solid mountain bark", new Color(.28f, .20f, .13f), "Arunika/Vegetation");
            foreach (var mat in new[] { leaf, leafLight, bark })
            {
                mat.SetFloat("_Cutoff", 0);
                mat.SetFloat("_BendHeight", 8);
                mat.SetFloat("_Amplitude", mat == bark ? .03f : .12f);
            }
            SmoothTerrain();
            RebuildForest();
            WaterAndShore();
            BuildCave();
            Wildlife();
            TrailProps();
            RenderSettings.fogDensity = .00032f;
            RenderSettings.fogColor = new Color(.55f, .66f, .68f);
            foreach (var pipeline in player.GetComponent<MountainQuality>().pipelines)
            {
                pipeline.msaaSampleCount = 4;
                EditorUtility.SetDirty(pipeline);
            }
            var clouds = GameObject.Find("High wispy clouds");
            if (clouds != null)
            {
                var ps = clouds.GetComponent<ParticleSystem>();
                var shape = ps.shape;
                shape.scale = new Vector3(2600, 60, 2600);
                var main = ps.main;
                main.startSize = new ParticleSystem.MinMaxCurve(220, 450);
                main.maxParticles = 14;
            }
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Forest art revision saved.");
        }
        static void SmoothTerrain()
        {
            var filters = GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>();
            var heights = new Dictionary<Vector2Int, float>();
            foreach (var f in filters)
                foreach (var p in f.sharedMesh.vertices)
                    heights[new Vector2Int(Mathf.RoundToInt(p.x / 4), Mathf.RoundToInt(p.z / 4))] = p.y;
            var original = new Dictionary<Vector2Int, float>(heights);
            var keys = heights.Keys.ToArray();
            var pins = new Dictionary<Vector2Int, float>();
            foreach (var k in keys)
            {
                Vector3 p = new Vector3(k.x * 4, heights[k], k.y * 4);
                float distance = TrailDistance(p, out float trailY);
                if (distance < 4.2f)
                    pins[k] = trailY - .09f;
                foreach (var marker in player.landmarks)
                    if (new Vector2(p.x - marker.position.x, p.z - marker.position.z).sqrMagnitude < 16)
                        pins[k] = original[k];
                for (int i = 0; i < Lakes.Length; i++)
                {
                    var l = Lakes[i];
                    float e = Mathf.Sqrt(Mathf.Pow((p.x - l.x) / l.z, 2) + Mathf.Pow((p.z - l.y) / l.w, 2));
                    if (e < 1.02f)
                        pins[k] = Mathf.Min(original[k], LakeHeights[i] - .35f);
                    else if (e < 1.25f && !pins.ContainsKey(k))
                        pins[k] =
                            Mathf.Lerp(LakeHeights[i] + .25f, original[k], Mathf.SmoothStep(0, 1, (e - 1.02f) / .23f));
                }
            }
            // Diffuse sharp nearest-route discontinuities while pinning walking corridors and shores.
            for (int pass = 0; pass < 32; pass++)
            {
                var next = new Dictionary<Vector2Int, float>(heights.Count);
                foreach (var k in keys)
                {
                    if (pins.TryGetValue(k, out float fixedY))
                    {
                        next[k] = fixedY;
                        continue;
                    }
                    float sum = 0;
                    int count = 0;
                    foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                        if (heights.TryGetValue(k + d, out float y))
                        {
                            sum += y;
                            count++;
                        }
                    next[k] = count == 4 ? Mathf.Lerp(heights[k], sum / count, .48f) : heights[k];
                }
                heights = next;
            }
            foreach (var f in filters)
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                var colors = new Color[v.Length];
                for (int i = 0; i < v.Length; i++)
                    v[i].y = heights[new Vector2Int(Mathf.RoundToInt(v[i].x / 4), Mathf.RoundToInt(v[i].z / 4))];
                for (int i = 0; i < v.Length; i += 3)
                {
                    var p = (v[i] + v[i + 1] + v[i + 2]) / 3;
                    float slope = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]).normalized.y;
                    float noise = Mathf.PerlinNoise(p.x * .017f + 8, p.z * .017f + 5);
                    Color green = Color.Lerp(new Color(.22f, .32f, .17f), new Color(.40f, .46f, .23f), noise);
                    Color dry = Color.Lerp(new Color(.44f, .43f, .25f), new Color(.56f, .52f, .32f), noise);
                    Color color = Color.Lerp(green, dry, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(240, 480, p.y)));
                    if (slope < .68f)
                        color = Color.Lerp(new Color(.30f, .33f, .29f), new Color(.45f, .46f, .37f), noise);
                    colors[i] = colors[i + 1] = colors[i + 2] = color;
                }
                mesh.vertices = v;
                mesh.colors = colors;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                f.GetComponent<MeshCollider>().sharedMesh = null;
                f.GetComponent<MeshCollider>().sharedMesh = mesh;
                EditorUtility.SetDirty(mesh);
            }
            Physics.SyncTransforms();
            // Re-seat existing authored props by the terrain delta at each root, retaining local assemblies.
            foreach (string rootName in new[] { "INTERACTABLES", "WORLD/Exploration Details" })
            {
                var root = GameObject.Find(rootName);
                if (root == null)
                    continue;
                foreach (Transform child in root.transform)
                {
                    if (child.name.Contains("bridge") || child.name.Contains("Bridge"))
                        continue;
                    var p = child.position;
                    var key = new Vector2Int(Mathf.RoundToInt(p.x / 4), Mathf.RoundToInt(p.z / 4));
                    if (original.TryGetValue(key, out float before) && heights.TryGetValue(key, out float after))
                        child.position += Vector3.up * (after - before);
                }
            }
        }
        sealed class Plant
        {
            public Mesh[] meshes = new Mesh[3];
            public Matrix4x4[] local = new Matrix4x4[3];
            public Material[][] materials = new Material[3][];
            public float height, minY;
        }
        static Plant LoadPlant(string path, bool tree)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var lod = prefab.GetComponentInChildren<LODGroup>();
            var renderers = lod != null
                                ? lod.GetLODs().Select(l => l.renderers.OfType<MeshRenderer>().First()).ToArray()
                                : prefab.GetComponentsInChildren<MeshRenderer>();
            var plant = new Plant();
            for (int i = 0; i < 3; i++)
            {
                var r = renderers[Mathf.Min(i, renderers.Length - 1)];
                plant.meshes[i] = r.GetComponent<MeshFilter>().sharedMesh;
                plant.local[i] = prefab.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                plant.materials[i] = tree ? new[] { leaf, bark }
                                          : r.sharedMaterials
                                                .Select(src =>
                                                        {
                                                            string pathMat =
                                                                Root + "/Materials/Forest " + src.name + ".mat";
                                                            var mat = AssetDatabase.LoadAssetAtPath<Material>(pathMat);
                                                            if (mat == null)
                                                            {
                                                                mat = new Material(Shader.Find("Arunika/Vegetation")) {
                                                                    name = "Forest " + src.name, enableInstancing = true
                                                                };
                                                                mat.SetTexture("_BaseMap", src.mainTexture);
                                                                mat.SetColor("_BaseColor", new Color(.58f, .70f, .40f));
                                                                mat.SetFloat("_Cutoff", .35f);
                                                                mat.SetFloat("_BendHeight", 1);
                                                                mat.SetFloat("_Amplitude", .06f);
                                                                AssetDatabase.CreateAsset(mat, pathMat);
                                                            }
                                                            return mat;
                                                        })
                                                .ToArray();
            }
            plant.height = plant.meshes[0].bounds.size.y;
            plant.minY = plant.meshes[0].bounds.min.y;
            return plant;
        }
        static void RebuildForest()
        {
            var root = GameObject.Find("WORLD/Vegetation").transform;
            foreach (Transform child in root.Cast<Transform>().ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            var tree = LoadPlant("Assets/Holotna/Mountain/Prefabs/Tree01A.prefab", true);
            var grass = LoadPlant(Nature + "Vegetation/Grass/Prefabs/UNS_Grass.prefab", false);
            var bush = LoadPlant(Nature + "Vegetation/Bushes/Prefabs/UNS_Bush.prefab", false);
            int trees = 0, cover = 0, sectors = 0;
            for (int z = -256; z < 1408; z += 64)
                for (int x = -640; x < 640; x += 64)
                    for (int kind = 0; kind < 3; kind++)
                    {
                        var plant = kind == 0 ? tree : kind == 1 ? grass : bush;
                        var matrices = new List<Matrix4x4>();
                        var positions = new List<Vector3>();
                        int attempts = kind == 0 ? 125 : kind == 1 ? 200 : 32;
                        for (int j = 0; j < attempts; j++)
                        {
                            var p = new Vector3(x + Rand(0, 64), 0, z + Rand(0, 64));
                            if (!Ground(p, out var hit) || hit.normal.y < (kind == 0 ? .70f : .75f) ||
                                Protected(hit.point, kind == 0 ? 3.2f : 1.35f))
                                continue;
                            p = hit.point;
                            float route = TrailDistance(p, out _);
                            float chance = kind == 0    ? Mathf.Lerp(.95f, .10f, Mathf.InverseLerp(230, 410, p.y))
                                           : route < 32 ? .95f
                                                        : .5f;
                            if (kind == 0 && p.y > 425 || kind > 0 && p.y > 505 || Rand(0, 1) > chance)
                                continue;
                            float height = kind == 0 ? Rand(8, 16) : kind == 1 ? Rand(.28f, .8f) : Rand(.7f, 2.0f);
                            if (kind == 0 && p.y > 310)
                                height *= .65f;
                            float scale = height / plant.height;
                            p.y -= plant.minY * scale + .07f;
                            matrices.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, Rand(0, 360), 0),
                                                       new Vector3(scale * Rand(.8f, 1.3f), scale, scale)));
                            positions.Add(p);
                        }
                        if (matrices.Count == 0)
                            continue;
                        var go = Group((kind == 0   ? "Canopy"
                                        : kind == 1 ? "Forest floor"
                                                    : "Understory") +
                                           $" {x} {z}",
                                       root)
                                     .gameObject;
                        var region = go.AddComponent<RegionalVegetation>();
                        region.groundCover = kind > 0;
                        var bounds = new Bounds(positions[0], Vector3.one);
                        foreach (var p in positions)
                            bounds.Encapsulate(p);
                        bounds.Expand(kind == 0 ? 32 : 5);
                        region.worldBounds = bounds;
                        region.batches = new RegionalVegetation.DrawBatch[3];
                        for (int level = 0; level < 3; level++)
                            region.batches[level] = new RegionalVegetation.DrawBatch {
                                mesh = plant.meshes[level],
                                materials = kind == 0 && ((x + z) / 64) % 3 == 0 ? new[] { leafLight, bark }
                                                                                 : plant.materials[level],
                                level = level, matrices = matrices.Select(m => m * plant.local[level]).ToArray()
                            };
                        if (kind == 0)
                        {
                            trees += matrices.Count;
                            foreach (var p in positions)
                                if (TrailDistance(p, out _) < 12)
                                {
                                    var c = go.AddComponent<CapsuleCollider>();
                                    c.center = p + Vector3.up * 2;
                                    c.height = 4;
                                    c.radius = .3f;
                                }
                        }
                        else
                            cover += matrices.Count;
                        sectors++;
                    }
            File.WriteAllText(Root + "/Reports/ForestPopulation.txt",
                              $"Solid low-poly trees: {trees}\nGrass/shrubs: {cover}\nSpatial groups: {sectors}\n");
        }
        static GameObject Prop(string asset, string name, Vector3 p, float height, Transform parent,
                               bool collision = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            if (prefab == null)
                throw new InvalidOperationException(asset);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0, Rand(0, 360), 0);
            var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            go.transform.localScale *= height / Mathf.Max(.01f, bounds.size.y);
            bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            go.transform.position = p - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var c in go.GetComponentsInChildren<Collider>())
                UnityEngine.Object.DestroyImmediate(c);
            if (collision)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(bounds.center + go.transform.position);
                box.size =
                    new Vector3(bounds.size.x / go.transform.lossyScale.x, bounds.size.y / go.transform.lossyScale.y,
                                bounds.size.z / go.transform.lossyScale.z) *
                    .8f;
            }
            return go;
        }
        static GameObject Rock(string name, Vector3 p, float height, Transform parent, bool collision = false)
        {
            var go = Prop(Nature + "Rocks/Forest/Prefabs/UNS_Standard_Rock_0" + (1 + random.Next(5)) + ".prefab", name,
                          p, height, parent, collision);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials
                                        .Select(
                                            _ => basalt)
                                        .ToArray();
            return go;
        }
        static void Action(GameObject go, string title, NatureInteraction.Activity activity, string message)
        {
            var action = go.AddComponent<HikingAction>();
            action.title = title;
            action.hint = activity == NatureInteraction.Activity.Drink ? "drink" : "inspect";
            var interaction = go.AddComponent<NatureInteraction>();
            interaction.activity = activity;
            interaction.message = message;
        }
        static GameObject Box(string name, Vector3 p, Vector3 size, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
        static void WaterAndShore()
        {
            var water = Material("Alpine lake deep", new Color(.035f, .20f, .22f), "Arunika/Alpine Water");
            var shallow = Material("Alpine lake shallows", new Color(.08f, .30f, .28f), "Arunika/Alpine Water");
            foreach (var r in GameObject.Find("WORLD/Water").GetComponentsInChildren<Renderer>())
            {
                if (r.name.Contains("whitewater"))
                {
                    r.gameObject.SetActive(false);
                    continue;
                }
                r.sharedMaterials = r.sharedMaterials.Select((_, i) => i == 0 ? water : shallow).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var shore = Group("Living shorelines", art);
            for (int lake = 0; lake < Lakes.Length; lake++)
            {
                var l = Lakes[lake];
                for (int j = 0; j < 65; j++)
                {
                    float angle = j * Mathf.PI * 2 / 65, r = Rand(1.02f, 1.28f);
                    var p = Ground(new Vector3(l.x + Mathf.Cos(angle) * l.z * r, 0, l.y + Mathf.Sin(angle) * l.w * r));
                    if (TrailDistance(p, out _) < 2.5f || p.y < LakeHeights[lake] - .4f)
                        continue;
                    Rock("Mossy shoreline boulder", p - Vector3.up * .15f, Rand(.4f, 1.7f), shore);
                }
                var drink = Rock("Water access " + lake, Ground(new Vector3(l.x + l.z + 2, 0, l.y)) + .08f * Vector3.up,
                                 .45f, shore, true);
                Action(drink, "Lakeside water", NatureInteraction.Activity.Drink, "Rest beside the mountain water.");
            }
            for (int i = 0; i < 32; i++)
            {
                var p = Ground(new Vector3(Rand(55, 145), 0, Rand(-140, -30)));
                if (Protected(p, 2) || p.y < 7.3f)
                    continue;
                var stone = Rock("Loose lake pebble", p, .18f + Rand(0, .15f),
                                 GameObject.Find("INTERACTABLES").transform, true);
                stone.AddComponent<Rigidbody>().mass = .25f;
                stone.AddComponent<XRGrabInteractable>();
                stone.AddComponent<HikingInteractable>().description = "Lake pebble";
            }
        }
        static void BuildCave()
        {
            var old = GameObject.Find("Gua Embun · rock shelter");
            if (old != null)
                old.SetActive(false);
            foreach (var t in GameObject.Find("WORLD/Medium Map Exploration")
                         .GetComponentsInChildren<Transform>()
                         .Where(t => t.name == "Shelter approach ramp")
                         .ToArray())
                t.gameObject.SetActive(false);
            var cave = Group("Gua Embun · winding cavern", art);
            var origin = Ground(new Vector3(-310, 0, -105));
            var centers = new List<Vector3>();
            for (int i = 0; i <= 24; i++)
                centers.Add(origin + new Vector3(Mathf.Sin(i / 24f * Mathf.PI * 2) * 6,
                                                 Mathf.Sin(i / 24f * Mathf.PI) * 1.4f, i * 2));
            foreach (var filter in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>())
            {
                var groundMesh = filter.sharedMesh;
                var points = groundMesh.vertices;
                bool changed = false;
                for (int i = 0; i < points.Length; i++)
                {
                    var p = points[i];
                    float progress = (p.z - origin.z) / 2;
                    if (progress < 0 || progress > 24)
                        continue;
                    var center = Vector3.Lerp(centers[Mathf.FloorToInt(progress)],
                                              centers[Mathf.Min(24, Mathf.FloorToInt(progress) + 1)],
                                              progress - Mathf.Floor(progress));
                    float distance = Mathf.Abs(p.x - center.x);
                    if (distance > 7)
                        continue;
                    points[i].y = Mathf.Lerp(Mathf.Min(p.y, center.y - 1.5f), p.y,
                                             Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.5f, 7, distance)));
                    changed = true;
                }
                if (changed)
                {
                    groundMesh.vertices = points;
                    groundMesh.RecalculateNormals();
                    groundMesh.RecalculateBounds();
                    filter.GetComponent<MeshCollider>().sharedMesh = null;
                    filter.GetComponent<MeshCollider>().sharedMesh = groundMesh;
                    EditorUtility.SetDirty(groundMesh);
                }
            }
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int sides = 12;
            for (int s = 0; s < 24; s++)
                for (int a = 0; a < sides; a++)
                    foreach (bool inside in new[] { true, false })
                    {
                        float radius = inside ? 3.3f : 5.8f;
                        Vector3 At(int row, int angle)
                        {
                            float theta = angle * Mathf.PI / sides;
                            return centers[row] + new Vector3(Mathf.Cos(theta) * radius,
                                                              Mathf.Sin(theta) * radius * (inside ? 1 : 1.3f), 0);
                        }
                        int k = vertices.Count;
                        vertices.AddRange(new[] { At(s, a), At(s, a + 1), At(s + 1, a + 1), At(s + 1, a) });
                        triangles.AddRange(inside ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 }
                                                  : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                    }
            var mesh = new Mesh { name = "Winding cave shell" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Root + "/Generated/Winding cave shell.asset");
            cave.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            cave.gameObject.AddComponent<MeshRenderer>().sharedMaterial = basalt;
            cave.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            for (int i = 0; i < 24; i++)
            {
                var d = centers[i + 1] - centers[i];
                float width = i >= 9 && i <= 15 ? 1.0f : 5.8f;
                var floor = Box(i >= 9 && i <= 15 ? "Cave narrow traverse" : "Cave rock floor",
                                (centers[i] + centers[i + 1]) * .5f - Vector3.up * .15f,
                                new Vector3(width, .3f, d.magnitude + .12f), basalt, cave);
                floor.transform.rotation = Quaternion.LookRotation(d);
                floor.layer = 8;
                if (i >= 9 && i <= 15)
                {
                    var lower = Box("Cave lower recovery floor", centers[i] - Vector3.up * 1.2f,
                                    new Vector3(6, .3f, 2.3f), basalt, cave);
                    lower.layer = 8;
                }
                if (i % 4 == 0)
                {
                    foreach (int sign in new[] { -1, 1 })
                        Rock("Cave embedded flank", centers[i] + new Vector3(sign * 5, -1, 0), Rand(4, 6), cave);
                    var lamp = Group("Amber cave guide", cave).gameObject;
                    lamp.transform.position = centers[i] + new Vector3(2.6f, 1.6f, 0);
                    var light = lamp.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(1, .60f, .26f);
                    light.intensity = 2;
                    light.range = 7;
                    light.shadows = LightShadows.None;
                }
            }
            for (int i = 0; i < 5; i++)
                Rock("Cave roof outcrop", centers[3 + i * 4] + Vector3.up * 3.8f, 3.5f, cave);
            for (int i = 0; i < 3; i++)
            {
                int index = i == 0 ? 1 : i == 1 ? 12 : 23;
                var rock = Rock("Cave expedition marker " + i, centers[index] + new Vector3(i == 1 ? 0 : 1.8f, .3f, 0),
                                .32f, cave, true);
                Action(rock,
                       i == 0   ? "Gua Embun · enter"
                       : i == 1 ? "Narrow ledge checkpoint"
                                : "Cavern summit token",
                       NatureInteraction.Activity.CaveCheckpoint,
                       i == 0   ? "Follow the amber lamps. A narrow traverse lies beyond the bend."
                       : i == 1 ? "Halfway through Gua Embun · keep your footing."
                                : "Gua Embun traverse completed · return via the forest loop.");
            }
            var arrival = player.landmarks.First(t => t.name == "Gua Embun");
            arrival.position = centers[0] + Vector3.up * .3f;
            foreach (int index in new[] { 0, 24 })
            {
                Vector3 a = centers[index], b = Ground(a + Vector3.forward * (index == 0 ? -10 : 10));
                var d = b - a;
                var ramp = Box("Cave approach", (a + b) * .5f - Vector3.up * .12f,
                               new Vector3(2, .24f, d.magnitude + 1), wood, cave);
                ramp.transform.rotation = Quaternion.LookRotation(d);
                ramp.layer = 8;
            }
        }
        static void Wildlife()
        {
            var existing = UnityEngine.Object.FindObjectsByType<WildlifeAgent>();
            var root = GameObject.Find("WILDLIFE").transform;
            for (int i = 0; i < 18; i++)
            {
                var landmark = player.landmarks[i % 7];
                var p = Ground(landmark.position + new Vector3(Rand(8, 24), 0, Rand(-20, 20)));
                if (p.y > 365)
                    continue;
                var source = existing[i % existing.Length];
                var go = UnityEngine.Object.Instantiate(source.gameObject, root);
                go.name = source.name + " grove " + i;
                go.transform.position = p;
                var animal = go.GetComponent<WildlifeAgent>();
                animal.player = player;
                animal.groundMask = 1 << 8;
                animal.wanderRadius = 8;
                animal.walkSpeed = go.name.StartsWith("Chicken") ? .45f : .9f;
            }
            foreach (var animal in UnityEngine.Object.FindObjectsByType<WildlifeAgent>())
            {
                animal.transform.position = Ground(animal.transform.position) + Vector3.up * animal.groundOffset;
                animal.groundMask = 1 << 8;
                animal.wanderRadius = Mathf.Min(animal.wanderRadius, 10);
                if (animal.animator != null)
                    animal.animator.applyRootMotion = false;
            }
        }
        static void TrailProps()
        {
            var path = Group("Forest exploration props", art);
            var samples = trailGrid.Values.SelectMany(v => v).ToArray();
            for (int i = 0; i < samples.Length; i += 65)
            {
                var p = samples[i];
                var offset = new Vector3(Rand(4, 10), 0, Rand(-5, 5));
                p = Ground(p + offset);
                if (Protected(p, 3) || p.y > 480)
                    continue;
                Rock("Trailside moss outcrop", p - Vector3.up * .2f, Rand(.7f, 2.6f), path, true);
                if (i % 195 == 0)
                {
                    var log = Prop(Nature + "Props/Logs/Prefabs/UNS_Log.prefab", "Resting log", p + Vector3.right * 2,
                                   .55f, path, true);
                    Action(log, "Fallen mountain tree", NatureInteraction.Activity.Rest,
                           "Rest stop · listen to the forest before continuing uphill.");
                }
            }
            foreach (var marker in player.landmarks.Take(7))
            {
                var p = Ground(marker.position + new Vector3(9, 0, 7));
                var tree =
                    Prop("Assets/Holotna/Mountain/Prefabs/Tree01A.prefab", "Trail guardian tree", p, 11, path, true);
                foreach (var r in tree.GetComponentsInChildren<MeshRenderer>())
                    r.sharedMaterials = new[] { leaf, bark };
                Action(tree, "Mountain tree", NatureInteraction.Activity.Tree,
                       "Rough bark and cool shade · a quiet forest landmark.");
            }
        }
    }
}
