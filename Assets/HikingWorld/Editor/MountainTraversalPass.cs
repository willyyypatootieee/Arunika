using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace HikingWorld.Editor
{
    public static class MountainTraversalPass
    {
        const string Folder = "Assets/HikingWorld";
        static readonly List<Vector3> trail = new List<Vector3>();
        static readonly Vector4[] lakes = { new Vector4(-14, 30, 15, 12), new Vector4(17, -18, 17, 11),
                                            new Vector4(94, -85, 35, 44), new Vector4(106, 112, 23, 17) };
        static System.Random random;
        static Transform root;
        static MountainPlayer player;
        static Material rock, wood;
        static float Rand(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
        static float Distance(Vector3 p, out Vector3 nearest)
        {
            float best = float.MaxValue;
            nearest = p;
            foreach (var q in trail)
            {
                float d = (new Vector2(q.x - p.x, q.z - p.z)).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    nearest = q;
                }
            }
            return Mathf.Sqrt(best);
        }
        static bool Ground(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, 1000, p.z), Vector3.down,
                                                                             out hit, 1400, 1 << 8,
                                                                             QueryTriggerInteraction.Ignore);
        static Vector3 Ground(Vector3 p) => Ground(p, out var hit) ? hit.point : p;
        static Material Mat(string name, Color color, string shader = "Universal Render Pipeline/Lit")
        {
            var path = Folder + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader)) { name = name, enableInstancing = true };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", .08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
        [MenuItem("Tools/Arunika/Art/12 Mountain traversal and density")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required");
            if (GameObject.Find("Mountain Traversal Revision") != null)
                throw new InvalidOperationException("Traversal revision already applied");
            random = new System.Random(30926);
            player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            trail.Clear();
            foreach (var f in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var v = f.sharedMesh.vertices;
                for (int i = 0; i + 5 < v.Length; i += 6)
                    trail.Add(f.transform.TransformPoint((v[i] + v[i + 5]) * .5f));
            }
            root = Group("Mountain Traversal Revision", GameObject.Find("WORLD").transform);
            rock = Mat("Mountain weathered granite", new Color(.43f, .47f, .39f));
            wood = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Forest weathered timber.mat");
            Wire();
            ForestArtFinish.Apply();
            Lighting();
            ClearPaths();
            Cave();
            Density();
            CliffsAndLakes();
            Pushables();
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Mountain traversal revision saved");
        }
        static void Wire()
        {
            if (player.GetComponent<HikingInput>() == null)
                player.gameObject.AddComponent<HikingInput>();
            if (player.GetComponent<HikingTouchHUD>() == null)
                player.gameObject.AddComponent<HikingTouchHUD>();
            var xr = player.GetComponent<XRHikingTraversal>() ?? player.gameObject.AddComponent<XRHikingTraversal>();
            xr.player = player;
            xr.origin = player.xrRig.GetComponentInChildren<XROrigin>(true);
            xr.controller = xr.origin.Origin.GetComponent<CharacterController>();
            xr.transformer = player.xrRig.GetComponentInChildren<XRBodyTransformer>(true);
            xr.moveProvider = player.xrRig.GetComponentInChildren<ContinuousMoveProvider>(true);
            xr.gravityProvider = player.xrRig.GetComponentInChildren<GravityProvider>(true);
            if (xr.transformer == null || xr.controller == null)
                throw new InvalidOperationException("XR body transformer/controller not wired");
        }
        static void Lighting()
        {
            Mat("Solid mountain canopy", new Color(.40f, .57f, .29f), "Arunika/Vegetation");
            Mat("Solid mountain canopy light", new Color(.52f, .65f, .33f), "Arunika/Vegetation");
            var path = Folder + "/Materials/Layered mountain sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Arunika/Mountain Cloud Sky"));
                AssetDatabase.CreateAsset(sky, path);
            }
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.64f, .72f, .78f);
            RenderSettings.ambientEquatorColor = new Color(.44f, .50f, .40f);
            RenderSettings.ambientGroundColor = new Color(.25f, .27f, .18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .00048f;
            RenderSettings.fogColor = new Color(.64f, .74f, .76f);
            var sun =
                UnityEngine.Object.FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (sun != null)
            {
                sun.color = new Color(1, .94f, .79f);
                sun.intensity = 1.2f;
            }
        }
        static void ClearPaths()
        {
            var art = GameObject.Find("Forest Art Revision");
            int moved = 0;
            foreach (var c in art.GetComponentsInChildren<Collider>())
            {
                if (c.gameObject.layer == 8 || c.name.Contains("Cave") || c.name.Contains("Gua"))
                    continue;
                var bounds = c.bounds;
                float clearance = Mathf.Max(bounds.extents.x, bounds.extents.z) + 1.4f;
                float d = Distance(bounds.center, out var nearest);
                if (d >= clearance)
                    continue;
                var direction = Vector3.ProjectOnPlane(bounds.center - nearest, Vector3.up).normalized;
                if (direction.sqrMagnitude < .1f)
                    direction = Vector3.right;
                Vector3 target = c.transform.position + direction * (clearance - d + 1);
                float oldGround = Ground(c.transform.position).y;
                target.y += Ground(target).y - oldGround;
                c.transform.position = target;
                moved++;
            }
            File.WriteAllText(Folder + "/Reports/TraversalPlacement.txt",
                              "Moved obstructing art props: " + moved + "\n");
        }
        static GameObject Box(string name, Vector3 p, Vector3 size, Material mat, Transform parent, int layer = 8)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.layer = layer;
            return go;
        }
        static GameObject Stone(string name, Vector3 p, Vector3 size, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Holotna/Mountain/Prefabs/Rock0" +
                                                                   (random.Next(2) + 1) + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            var lod = go.GetComponentInChildren<LODGroup>();
            var renderer = lod != null ? lod.GetLODs()[0].renderers[0] : go.GetComponentInChildren<Renderer>();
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
                                            _ => rock)
                                        .ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var collider in go.GetComponentsInChildren<Collider>())
                UnityEngine.Object.DestroyImmediate(collider);
            return go;
        }
        static void Cave()
        {
            var cave = GameObject.Find("Gua Embun · winding cavern").transform;
            var entry = player.landmarks.First(t => t.name == "Gua Embun");
            Vector3 origin = entry.position - Vector3.up * .3f;
            // Old shelter dressing is outside its old shell hierarchy and was occluding the replacement entrance.
            var medium = GameObject.Find("WORLD/Medium Map Exploration");
            foreach (Transform t in medium.transform)
                if (t.position.x > -340 && t.position.x < -280 && t.position.z > -135 && t.position.z < -35)
                    t.gameObject.SetActive(false);
            foreach (Transform t in cave.Cast<Transform>().ToArray())
                if (t.name == "Cave embedded flank" || t.name == "Cave roof outcrop")
                    t.gameObject.SetActive(false);
            var centers = Enumerable.Range(0, 25)
                              .Select(i => origin + new Vector3(Mathf.Sin(i / 24f * Mathf.PI * 2) * 6,
                                                                Mathf.Sin(i / 24f * Mathf.PI) * 1.4f, i * 2))
                              .ToArray();
            foreach (var f in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                var v = mesh.vertices;
                bool changed = false;
                for (int i = 0; i < v.Length; i++)
                {
                    float z = v[i].z - origin.z;
                    if (z < -24 || z > 68)
                        continue;
                    float phase = Mathf.Clamp(z, 0, 48) / 48;
                    float x = origin.x + Mathf.Sin(phase * Mathf.PI * 2) * 6;
                    float d = Mathf.Abs(v[i].x - x);
                    if (d > 12)
                        continue;
                    float y = origin.y + Mathf.Sin(phase * Mathf.PI) * 1.4f - 1.45f;
                    float blend = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, 12, d))) *
                                  (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(12, 24, Mathf.Max(-z, z - 48))));
                    v[i].y = Mathf.Lerp(v[i].y, Mathf.Min(v[i].y, y), blend);
                    changed = true;
                }
                if (changed)
                {
                    mesh.vertices = v;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    f.GetComponent<MeshCollider>().sharedMesh = null;
                    f.GetComponent<MeshCollider>().sharedMesh = mesh;
                    EditorUtility.SetDirty(mesh);
                }
            }
            cave.GetComponent<Renderer>().sharedMaterial = rock;
            // Rebuild approaches at floor elevation, so the review camera and arrival no longer sit inside the slope.
            foreach (Transform t in cave.Cast<Transform>().ToArray())
                if (t.name == "Cave approach")
                    t.gameObject.SetActive(false);
            foreach (int end in new[] { 0, 24 })
            {
                Vector3 a = centers[end], b = a + Vector3.forward * (end == 0 ? -18 : 18);
                Vector3 d = b - a;
                var deck = Box("Clear cave approach", (a + b) * .5f - Vector3.up * .14f,
                               new Vector3(2.2f, .28f, d.magnitude + .2f), wood, cave);
                deck.transform.rotation = Quaternion.LookRotation(d);
                for (int side = -1; side <= 1; side += 2)
                    Stone("Cave mouth buttress", a + new Vector3(side * 4, -.7f, 0), new Vector3(2.4f, 5.5f, 5), cave);
            }
            for (int i = 2; i < 24; i += 4)
                Stone("Embedded cave roof", centers[i] + Vector3.up * 4, new Vector3(7, 3, 6), cave);
            var low = Box("Crouch passage · low rock lintel", centers[5] + Vector3.up * 2.05f,
                          new Vector3(6.3f, 1.45f, 2.4f), rock, cave);
            low.transform.rotation = Quaternion.LookRotation(centers[6] - centers[4]);
            // A small optional hop on the narrow traverse, with a walkable recovery floor below.
            var floors = cave.Cast<Transform>()
                             .Where(t => t.name == "Cave narrow traverse")
                             .OrderBy(t => t.position.z)
                             .ToArray();
            if (floors.Length > 3)
            {
                var size = floors[3].localScale;
                size.z = Mathf.Max(.7f, size.z - .85f);
                floors[3].localScale = size;
            }
            for (int i = 8; i <= 16; i += 8)
            {
                Vector3 a = centers[i] - Vector3.up * 1.05f, b = centers[Mathf.Clamp(i + (i == 8 ? -2 : 2), 0, 24)];
                var d = b - a;
                var ramp = Box("Ledge recovery ramp", (a + b) * .5f - Vector3.up * .13f,
                               new Vector3(1.1f, .26f, d.magnitude), wood, cave);
                ramp.transform.rotation = Quaternion.LookRotation(d);
            }
            foreach (var marker in cave.GetComponentsInChildren<CaveExpedition>())
                if (marker.checkpoint == 1)
                    marker.transform.position = centers[12] + new Vector3(.7f, .6f, 0);
            entry.position = origin + Vector3.up * .25f;
            // Visible lamp meshes communicate the route even on the low profile with additional lights disabled.
            var amber = Mat("Cave amber markers", new Color(1, .55f, .14f), "Universal Render Pipeline/Unlit");
            for (int i = 0; i < 25; i += 3)
                Box("Amber trail lamp", centers[i] + new Vector3(2.7f, 1.25f, 0), new Vector3(.16f, .26f, .16f), amber,
                    cave, 0);
            Physics.SyncTransforms();
        }
        static bool Excluded(Vector3 p, float clearance)
        {
            if (p.x > -338 && p.x < -282 && p.z > -140 && p.z < -30)
                return true;
            if (Distance(p, out _) < clearance)
                return true;
            foreach (var l in lakes)
                if (Mathf.Pow((p.x - l.x) / (l.z + 2), 2) + Mathf.Pow((p.z - l.y) / (l.w + 2), 2) < 1)
                    return true;
            foreach (var landmark in player.landmarks)
            {
                float r = landmark.name == "Basecamp"      ? 22
                          : landmark.name == "Summit"      ? 22
                          : landmark.name.Contains("Camp") ? 11
                                                           : 4;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(landmark.position.x, landmark.position.z)) < r)
                    return true;
            }
            return false;
        }
        static void Density()
        {
            int addedTrees = 0, addedCover = 0;
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionalVegetation>())
            {
                if (region.batches.Length != 3)
                    continue;
                var original = region.batches[0].matrices;
                var transforms = new List<Matrix4x4>();
                int attempts = Mathf.Min(original.Length, region.groundCover ? 85 : 45);
                for (int i = 0; i < attempts; i++)
                {
                    var src = original[random.Next(original.Length)];
                    Vector3 old = src.GetColumn(3), p = old + new Vector3(Rand(-5, 5), 0, Rand(-5, 5));
                    float distance = Distance(p, out _);
                    bool shore = lakes.Any(
                        l => Mathf.Pow((p.x - l.x) / (l.z + 15), 2) + Mathf.Pow((p.z - l.y) / (l.w + 15), 2) < 1);
                    if ((distance > 42 && !shore) || Excluded(p, region.groundCover ? 2 : 4.5f) ||
                        !Ground(p, out var hit) || hit.normal.y < .8f)
                        continue;
                    p.y = hit.point.y;
                    src.SetColumn(3, new Vector4(p.x, p.y, p.z, 1));
                    transforms.Add(src);
                }
                if (transforms.Count == 0)
                    continue;
                foreach (var batch in region.batches)
                    batch.matrices = batch.matrices.Concat(transforms).Take(1000).ToArray();
                region.worldBounds.Expand(12);
                EditorUtility.SetDirty(region);
                if (region.groundCover)
                    addedCover += transforms.Count;
                else
                    addedTrees += transforms.Count;
            }
            File.AppendAllText(Folder + "/Reports/TraversalPlacement.txt",
                               $"Added near-route trees: {addedTrees}\nAdded understory instances: {addedCover}\n");
        }
        static void CliffsAndLakes()
        {
            var cliffs = Group("Tebing · layered outcrops", root);
            int count = 0;
            foreach (string name in new[] { "West Lookout", "Waterfall", "Tarn", "Pos3", "Ridge", "Sunrise Spur" })
            {
                var landmark = player.landmarks.First(t => t.name == name);
                for (int i = 0; i < 10; i++)
                {
                    var p = Ground(landmark.position + new Vector3(Rand(-40, 40), 0, Rand(14, 45)));
                    float width = Rand(5, 10);
                    if (Excluded(p, width * .6f + 3))
                        continue;
                    Stone("Weathered tebing " + name, p - Vector3.up * 2, new Vector3(width, Rand(7, 17), Rand(5, 9)),
                          cliffs);
                    count++;
                }
            }
            var shore = Group("Lakeside stones and reeds", root);
            foreach (var l in lakes)
                for (int j = 0; j < 50; j++)
                {
                    float theta = j * Mathf.PI * 2 / 50;
                    var p = Ground(new Vector3(l.x + Mathf.Cos(theta) * (l.z + Rand(1, 5)), 0,
                                               l.y + Mathf.Sin(theta) * (l.w + Rand(1, 5))));
                    if (Distance(p, out _) < 3)
                        continue;
                    Stone("Water-worn bank stone", p - Vector3.up * .12f,
                          new Vector3(Rand(.5f, 1.6f), Rand(.3f, .9f), Rand(.5f, 1.8f)), shore);
                }
            // Replace broad rectangular wave artifacts on the original shoreline materials too.
            foreach (var r in GameObject.Find("WORLD/Water").GetComponentsInChildren<Renderer>())
                foreach (var mat in r.sharedMaterials)
                    if (mat.shader.name == "Arunika/Alpine Water")
                    {
                        mat.SetFloat("_FlowSpeed", .22f);
                        EditorUtility.SetDirty(mat);
                    }
            File.AppendAllText(Folder + "/Reports/TraversalPlacement.txt", "Cliff outcrops: " + count + "\n");
        }
        static void Pushables()
        {
            var props = Group("Push pull trail challenges", root);
            foreach (string name in new[] { "Basecamp", "Pos1", "Lake", "Hidden Clearing", "Forest Shelter" })
            {
                var landmark = player.landmarks.First(t => t.name == name);
                Vector3 p = Ground(landmark.position + new Vector3(5, 0, 3));
                var pad =
                    Box("Push pull practice footing", p - Vector3.up * .12f, new Vector3(7, .24f, 6), rock, props);
                var go = Stone("Movable boulder · " + name, p + Vector3.up * .07f, new Vector3(1.2f, .65f, .9f), props);
                var renderer = go.GetComponentInChildren<LODGroup>().GetLODs()[0].renderers[0];
                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(renderer.bounds.center);
                box.size = new Vector3(1.05f / go.transform.lossyScale.x, .55f / go.transform.lossyScale.y,
                                       .8f / go.transform.lossyScale.z);
                var body = go.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                var push = go.AddComponent<HikingPushable>();
                push.displayName = "Heavy trail boulder";
                push.travelRadius = 2.5f;
            }
        }
    }
}
