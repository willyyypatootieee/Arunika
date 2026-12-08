using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace HikingWorld.Editor
{
    public static class HikingWorldBuilder
    {
        const string Folder = "Assets/HikingWorld";
        const string Target = "Assets/Scenes/PGNew.unity";
        const string Source = "Assets/Scenes/Pengunungan_Forest_VR.unity";
        const string Nature = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
        const string Camping = "Assets/URP GanzSe Free Camping Props/Prefabs/";
        static System.Random random;
        static MeshCollider sourceGround;
        static Transform world, terrainRoot, trailsRoot, vegetationRoot, distantRoot, gameplay, props, audio, lighting;
        static Material terrainMaterial, trailMaterial, woodMaterial, stoneMaterial;
        static readonly Dictionary<string, Vector3> points = new Dictionary<string, Vector3>();
        static readonly List<Route> routes = new List<Route>();
        static readonly List<MeshCollider> grounds = new List<MeshCollider>();
        static readonly Dictionary<string, Material> converted = new Dictionary<string, Material>();
        static MountainPlayer player;
        static readonly List<string> report = new List<string>();
        sealed class Route
        {
            public string name;
            public List<Vector3> nodes;
            public float width;
            public bool difficult;
        }
        sealed class MeshData
        {
            public List<Vector3> vertices = new List<Vector3>();
            public List<Color> colors = new List<Color>();
            public List<int> indices = new List<int>();
            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int n = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                colors.Add(color);
                colors.Add(color);
                colors.Add(color);
                indices.Add(n);
                indices.Add(n + 1);
                indices.Add(n + 2);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                Triangle(a, b, c, color);
                Triangle(a, c, d, color);
            }
        }
        static float Rand(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
        static float Hill(float x, float z, float cx, float cz, float rx, float rz,
                          float h) => h * Mathf.Exp(-1.8f * ((x - cx) * (x - cx) / (rx * rx) +
                                                             (z - cz) * (z - cz) / (rz * rz)));
        static void RequireTarget()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != Target)
                throw new InvalidOperationException("Open PGNew in Edit Mode.");
        }

        [MenuItem("Tools/Arunika/1 Audit existing assets")]
        public static void Audit()
        {
            RequireTarget();
            Directory.CreateDirectory(Folder + "/Reports");
            var lines = new List<string> { "Arunika pre-build asset audit", Application.unityVersion };
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                    continue;
                string shader = m.shader != null ? m.shader.name : "MISSING";
                bool broken = m.shader == null || !m.shader.isSupported || shader == "Hidden/InternalErrorShader";
                if (broken || shader == "Standard" || shader.StartsWith("Nature/") ||
                    shader.StartsWith("Legacy Shaders/") || path.Contains("wind"))
                    lines.Add(
                        $"{path} | {shader} | supported {!broken} | color {(m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.color)} | texture {AssetDatabase.GetAssetPath(m.mainTexture)}");
            }
            foreach (var root in SceneManager.GetSceneByPath(Source).GetRootGameObjects())
                lines.Add(
                    $"Source root {root.name}: {root.GetComponentsInChildren<Transform>(true).Length} transforms / {root.GetComponentsInChildren<LODGroup>(true).Length} LOD groups");
            File.WriteAllLines(Folder + "/Reports/Before.txt", lines);
            Debug.Log("Arunika audit saved: " + lines.Count + " entries");
        }

        static Material Material(string name, Color color, string shader = "Universal Render Pipeline/Lit")
        {
            var mat = new Material(Shader.Find(shader)) { name = name, enableInstancing = true };
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", .08f);
            AssetDatabase.CreateAsset(mat, Folder + "/Materials/" + name + ".mat");
            return mat;
        }
        static GameObject MeshObject(string name, MeshData data, Material mat, Transform parent, bool collision)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(data.vertices);
            mesh.SetColors(data.colors);
            mesh.SetTriangles(data.indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var uv = data.vertices.Select(v => new Vector2(v.x, v.z) * .1f).ToArray();
            mesh.uv = uv;
            AssetDatabase.CreateAsset(mesh, Folder + "/Generated/" + name + ".asset");
            var go = Group(name, parent).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
            if (collision)
            {
                var c = go.AddComponent<MeshCollider>();
                c.sharedMesh = mesh;
                grounds.Add(c);
            }
            return go;
        }
        static float Original(float x, float z)
        {
            if (sourceGround != null &&
                sourceGround.Raycast(new Ray(new Vector3(x, 1200, z), Vector3.down), out var hit, 1600))
                return hit.point.y;
            return 0;
        }
        static float Natural(float x, float z)
        {
            float h = 8 + Hill(x, z, 100, 1100, 470, 690, 380) + Hill(x, z, 145, 1270, 200, 250, 180);
            h += Hill(x, z, -510, 600, 410, 580, 170) + Hill(x, z, 670, 830, 390, 680, 240);
            h += Hill(x, z, -820, -230, 410, 430, 130) + Hill(x, z, 710, -320, 420, 420, 125);
            h += Hill(x, z, -780, 1330, 350, 400, 240) + Hill(x, z, 990, 1410, 330, 430, 260);
            h += (Mathf.PerlinNoise(x * .0025f + 31, z * .0025f + 7) - .5f) * 36;
            h += (Mathf.PerlinNoise(x * .016f + 5, z * .016f + 19) - .5f) * 4;
            float d = Mathf.Sqrt(x * x + z * z);
            if (d < 720)
            {
                float eroded = 8 + Hill(x, z, -55, 105, 190, 245, 82) + Hill(x, z, -150, 245, 260, 240, 100) +
                               Hill(x, z, 160, 235, 160, 230, 100);
                eroded += 5 * (Mathf.PerlinNoise(x * .012f + 42, z * .012f + 31) - .5f);
                h = Mathf.Lerp(eroded, h, Smooth(280, 720, d));
            }
            return h;
        }
        static void Point(string name, float x, float z, float? elevation = null)
        {
            points[name] = new Vector3(x, elevation ?? Natural(x, z), z);
        }
        static void RoutePath(string name, float width, bool difficult, params string[] names)
        {
            var nodes = names.Select(n => points[n]).ToList();
            // Corner cutting retains exact endpoints and avoids Catmull-Rom overshoot across cliffs.
            for (int pass = 0; pass < 2; pass++)
            {
                var smooth = new List<Vector3> { nodes[0] };
                for (int i = 0; i < nodes.Count - 1; i++)
                {
                    smooth.Add(Vector3.Lerp(nodes[i], nodes[i + 1], .25f));
                    smooth.Add(Vector3.Lerp(nodes[i], nodes[i + 1], .75f));
                }
                smooth.Add(nodes[nodes.Count - 1]);
                nodes = smooth;
            }
            routes.Add(new Route { name = name, nodes = nodes, width = width, difficult = difficult });
        }
        static void Plan()
        {
            points.Clear();
            routes.Clear();
            Point("Basecamp", -53, -100, 10);
            Point("Pos1", -125, 40, 38);
            Point("Pos2", -245, 245, 112);
            Point("FireRegion", -365, 455, 172);
            Point("Pos3", -170, 670, 242);
            Point("Grassland", 45, 840, 340);
            Point("Ridge", 65, 1040, 438);
            Point("Summit", 145, 1240, 530);
            Point("Lake", 137, -100, 12);
            Point("Waterfall", 38, -35, 34);
            Point("Lakeside Camp", 192, -86, 18);
            Point("Hidden Clearing", -295, -135, 23);
            Point("West Lookout", -520, 55, 70);
            Point("River Crossing", 35, 2, 46);
            Point("Tarn", 135, 117, 99);
            Point("Old Summit", -18, 65, 85);
            Point("Forest Shelter", -450, 280, 108);
            Point("Dry Camp", -490, 510, 173);
            Point("East Camp", 305, 560, 183);
            Point("Savanna Camp", 325, 855, 319);
            Point("Sunrise Spur", 450, 1040, 354);
            Point("A", -50, -40, 27);
            Point("B", -95, -4, 34);
            Point("C", -105, -150, 17);
            Point("D", -220, -170, 23);
            Point("E", -285, 0, 37);
            Point("F", -175, 130, 68);
            Point("G", -320, 125, 69);
            Point("H", -380, 210, 94);
            Point("I", -420, 345, 135);
            Point("J", -285, 390, 151);
            Point("K", -440, 590, 199);
            Point("L", -300, 630, 219);
            Point("M", -55, 545, 185);
            Point("N", 65, 620, 213);
            Point("O", 130, 730, 269);
            Point("P", -35, 735, 277);
            Point("Q", -170, 860, 337);
            Point("R", -55, 940, 392);
            Point("S", -25, 1095, 465);
            Point("T", 175, 1115, 480);
            Point("U", 65, 1170, 505);
            Point("V", -80, 1100, 456);
            Point("W", -140, 1000, 400);
            Point("Lake South", 45, -150, 11);
            Point("Lake East", 151, -20, 31);
            Point("Lower Falls", 75, -61, 18);
            Point("Forest East", 235, 220, 91);
            Point("East Valley", 260, 380, 139);
            Point("River West", -25, -25, 36);
            RoutePath("01 Basecamp to Pos1", 1.15f, false, "Basecamp", "A", "B", "Pos1");
            RoutePath("02 Long forest approach", .85f, false, "Basecamp", "C", "D", "Hidden Clearing", "E", "Pos1");
            RoutePath("03 Lake approach", 1.05f, false, "Basecamp", "Lake South", "Lake");
            RoutePath("04 Lake east bank", .8f, false, "Lake", "Lakeside Camp", "Lake East", "Tarn");
            RoutePath("05 Cascade explorer", .8f, true, "Lake", "Lower Falls", "Waterfall", "River West", "A");
            RoutePath("06 Waterfall forest link", .85f, false, "Waterfall", "River Crossing", "Old Summit", "Pos1");
            RoutePath("07 Pos1 normal ascent", 1.05f, false, "Pos1", "F", "Pos2");
            RoutePath("08 Western scenic route", .85f, false, "Pos1", "E", "West Lookout", "H", "Forest Shelter",
                      "Pos2");
            RoutePath("09 Rocky shortcut", .65f, true, "Pos1", "G", "Pos2");
            RoutePath("10 Fire region approach", 1, false, "Pos2", "J", "FireRegion");
            RoutePath("11 Dry woodland loop", .8f, false, "Pos2", "Forest Shelter", "I", "Dry Camp", "FireRegion");
            RoutePath("12 Western escape trail", .95f, false, "FireRegion", "Dry Camp", "K", "L", "Pos3");
            RoutePath("13 Fire region north exit", 1, false, "FireRegion", "L", "Pos3");
            RoutePath("14 Eastern fire bypass", 1, false, "Pos2", "M", "N", "Pos3");
            RoutePath("15 Water source traverse", .75f, false, "Pos2", "Old Summit", "Tarn", "Forest East",
                      "East Valley", "East Camp", "N");
            RoutePath("16 Savanna eastern approach", .9f, false, "East Camp", "O", "Savanna Camp", "Grassland");
            RoutePath("17 Pos3 to open grassland", 1, false, "Pos3", "P", "Grassland");
            RoutePath("18 Western grass ridge", .75f, true, "Pos3", "Q", "W", "V", "S");
            RoutePath("19 Grassland saddle", .9f, false, "Grassland", "R", "Ridge");
            RoutePath("20 Ridge switchback west", .85f, false, "Ridge", "S", "U", "Summit");
            RoutePath("21 Ridge switchback east", .85f, false, "Ridge", "T", "U");
            RoutePath("22 Sunrise viewpoint spur", .65f, true, "Savanna Camp", "Sunrise Spur");
            RoutePath("23 Savanna loop", .8f, false, "Savanna Camp", "T", "Ridge");
            RoutePath("24 Hidden clearing lookout", .65f, false, "Hidden Clearing", "West Lookout");
            RoutePath("25 High tarn loop", .7f, true, "Tarn", "Old Summit");
        }
        static float DistanceToRoute(float x, float z, out float grade)
        {
            float best = float.MaxValue;
            grade = 0;
            var p = new Vector2(x, z);
            foreach (var route in routes)
                for (int i = 0; i < route.nodes.Count - 1; i++)
                {
                    var a = route.nodes[i];
                    var b = route.nodes[i + 1];
                    var u = new Vector2(a.x, a.z);
                    var d = new Vector2(b.x - a.x, b.z - a.z);
                    float t = Mathf.Clamp01(Vector2.Dot(p - u, d) / Mathf.Max(.001f, d.sqrMagnitude));
                    float distance = (p - u - d * t).sqrMagnitude;
                    if (distance < best)
                    {
                        best = distance;
                        grade = Mathf.Lerp(a.y, b.y, t);
                    }
                }
            return Mathf.Sqrt(best);
        }
        static float Height(float x, float z)
        {
            float h = Natural(x, z);
            float d = DistanceToRoute(x, z, out float grade);
            float weighted = 0, weightSum = 0;
            foreach (var control in points.Values)
            {
                float dx = x - control.x, dz = z - control.z;
                float weight = 1 / Mathf.Pow(dx * dx + dz * dz + 900, 2);
                weighted += control.y * weight;
                weightSum += weight;
            }
            h = Mathf.Lerp(h, weighted / Mathf.Max(1e-12f, weightSum), 1 - Smooth(70, 220, d));
            h = Mathf.Lerp(h, grade, 1 - Smooth(8, 45, d));
            foreach (string key in new[] { "Basecamp", "Pos1", "Pos2", "FireRegion", "Pos3", "Grassland", "Ridge",
                                           "Summit", "Lakeside Camp", "Dry Camp", "Savanna Camp", "East Camp",
                                           "Forest Shelter", "Hidden Clearing", "West Lookout" })
            {
                var p = points[key];
                float r = key == "Basecamp" ? 45 : key == "Summit" ? 32 : key == "FireRegion" ? 28 : 14;
                float distance = Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z));
                h = Mathf.Lerp(p.y, h, Smooth(r, r + 75, distance));
            }
            // Keep the authored water basin, stream bed and banks intact.
            if (x > -50 && x < 155 && z > -145 && z < 155)
            {
                float river =
                    z > 30     ? Mathf.Lerp(-14, 106, Smooth(30, 112, z)) + 5 * Mathf.Sin((z - 30) * Mathf.PI / 82)
                    : z >= -18 ? Mathf.Lerp(17, -14, Smooth(-18, 30, z)) + 3 * Mathf.Sin((z + 18) * Mathf.PI / 48)
                               : Mathf.Lerp(94, 17, Smooth(-85, -18, z)) - 6 * Mathf.Sin((z + 85) * Mathf.PI / 67);
                float protect =
                    (1 - Smooth(8, 28, Mathf.Abs(x - river))) * Smooth(-130, -95, z) * (1 - Smooth(115, 150, z));
                foreach (var lake in new[] { new Vector4(-14, 30, 15, 12), new Vector4(17, -18, 17, 11),
                                             new Vector4(94, -85, 35, 44), new Vector4(106, 112, 23, 17) })
                {
                    float e = Mathf.Sqrt(Mathf.Pow((x - lake.x) / lake.z, 2) + Mathf.Pow((z - lake.y) / lake.w, 2));
                    protect = Mathf.Max(protect, 1 - Smooth(1.05f, 1.75f, e));
                }
                h = Mathf.Lerp(h, Original(x, z), protect);
            }
            return h;
        }
        static Color LandColor(Vector3 a, Vector3 b, Vector3 c)
        {
            float up = Vector3.Cross(b - a, c - a).normalized.y;
            var p = (a + b + c) / 3;
            float noise = Mathf.PerlinNoise(p.x * .025f + 6, p.z * .025f + 12);
            Color color = Color.Lerp(new Color(.23f, .34f, .15f), new Color(.43f, .49f, .23f), noise);
            color = Color.Lerp(color, Color.Lerp(new Color(.49f, .43f, .23f), new Color(.65f, .59f, .32f), noise),
                               Smooth(215, 365, p.y));
            if (up < .77f || p.y > 490 && noise < .55f)
                color = Color.Lerp(new Color(.32f, .34f, .31f), new Color(.53f, .51f, .43f), noise);
            return color;
        }
        static void BuildTerrain()
        {
            for (int iz = 0; iz < 18; iz++)
                for (int ix = 0; ix < 18; ix++)
                {
                    float x0 = -1152 + ix * 128, z0 = -768 + iz * 128;
                    int n = 32;
                    var data = new MeshData();
                    var grid = new Vector3[n + 1, n + 1];
                    for (int z = 0; z <= n; z++)
                        for (int x = 0; x <= n; x++)
                        {
                            float px = x0 + x * 128 / n, pz = z0 + z * 128 / n;
                            grid[x, z] = new Vector3(px, Height(px, pz), pz);
                        }
                    for (int z = 0; z < n; z++)
                        for (int x = 0; x < n; x++)
                        {
                            var a = grid[x, z];
                            var b = grid[x, z + 1];
                            var c = grid[x + 1, z + 1];
                            var d = grid[x + 1, z];
                            data.Triangle(a, b, c, LandColor(a, b, c));
                            data.Triangle(a, c, d, LandColor(a, c, d));
                        }
                    var go = MeshObject($"Ground {ix:00} {iz:00}", data, terrainMaterial, terrainRoot, true);
                    go.layer = 8;
                }
            Physics.SyncTransforms();
        }
        static bool Ground(float x, float z, out RaycastHit hit) => Physics.Raycast(new Vector3(x, 1300, z),
                                                                                    Vector3.down, out hit, 1800, 1 << 8,
                                                                                    QueryTriggerInteraction.Ignore);
        static Vector3 GroundPoint(Vector3 p, float lift = .04f)
        {
            return Ground(p.x, p.z, out var hit) ? hit.point + Vector3.up * lift : p;
        }
        static void BuildTrails()
        {
            foreach (var route in routes)
            {
                var data = new MeshData();
                var steps = new MeshData();
                float travelled = 0;
                for (int segment = 0; segment < route.nodes.Count - 1; segment++)
                {
                    var a = route.nodes[segment];
                    var b = route.nodes[segment + 1];
                    var forward = (b - a);
                    forward.y = 0;
                    float length = forward.magnitude;
                    if (length < .02f)
                        continue;
                    var side = Vector3.Cross(Vector3.up, forward.normalized);
                    int count = Mathf.CeilToInt(length / 1.2f);
                    for (int i = 0; i < count; i++)
                    {
                        var p = Vector3.Lerp(a, b, i / (float)count);
                        var q = Vector3.Lerp(a, b, (i + 1) / (float)count);
                        float w = route.width * (.88f + .16f * Mathf.Sin((travelled + i * length / count) * .16f));
                        var pl = GroundPoint(p - side * w);
                        var pr = GroundPoint(p + side * w);
                        var ql = GroundPoint(q - side * w);
                        var qr = GroundPoint(q + side * w);
                        data.Quad(pl, ql, qr, pr,
                                  Color.Lerp(new Color(.45f, .34f, .21f), new Color(.57f, .45f, .29f),
                                             Mathf.PerlinNoise(p.x * .2f, p.z * .2f)));
                        if (Mathf.Abs(GroundPoint(p).y - GroundPoint(q).y) > .25f && i % 3 == 0)
                        {
                            var c = GroundPoint(p, .09f);
                            steps.Quad(c - side * w, c - side * w + forward.normalized * .32f,
                                       c + side * w + forward.normalized * .32f, c + side * w,
                                       new Color(.47f, .45f, .37f));
                        }
                    }
                    travelled += length;
                }
                MeshObject(route.name, data, terrainMaterial, trailsRoot, false);
                if (steps.vertices.Count > 0)
                    MeshObject(route.name + " erosion steps", steps, terrainMaterial, trailsRoot, false);
            }
        }
        static void DistantWorld()
        {
            // Continuous nested terrain rings conceal every playable boundary; no scenery colliders.
            for (int ring = 0; ring < 3; ring++)
            {
                float inner = ring == 0   ? 1152
                              : ring == 1 ? 2550
                                          : 5000,
                      outer = ring == 0   ? 2550
                              : ring == 1 ? 5000
                                          : 9500;
                for (int sector = 0; sector < 24; sector++)
                {
                    var data = new MeshData();
                    const int radial = 7, angular = 7;
                    Vector3 Vertex(int r, int a)
                    {
                        float theta = (sector + a / (float)angular) * Mathf.PI * 2 / 24;
                        float radius = Mathf.Lerp(inner, outer, r / (float)radial);
                        float square = Mathf.Max(Mathf.Abs(Mathf.Cos(theta)), Mathf.Abs(Mathf.Sin(theta)));
                        float x = Mathf.Cos(theta) * radius / square, z = Mathf.Sin(theta) * radius / square + 384;
                        float h = 80 + Mathf.Pow(Mathf.PerlinNoise(x * .00085f + 43, z * .00085f + 61), 2) *
                                           Mathf.Lerp(650, 1000, Smooth(1152, 9500, radius));
                        if (ring == 0)
                            h = Mathf.Lerp(Height(x, z) - .1f, h, Smooth(1152, 1900, radius));
                        return new Vector3(x, h, z);
                    }
                    for (int r = 0; r < radial; r++)
                        for (int a = 0; a < angular; a++)
                        {
                            var p = Vertex(r, a);
                            var q = Vertex(r + 1, a);
                            var s = Vertex(r + 1, a + 1);
                            var t = Vertex(r, a + 1);
                            Color color =
                                Color.Lerp(new Color(.27f, .35f, .29f), new Color(.46f, .55f, .59f), ring / 2f);
                            data.Quad(p, t, s, q, color);
                        }
                    var go = MeshObject($"Horizon layer {ring} sector {sector:00}", data, terrainMaterial, distantRoot,
                                        false);
                    go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }
        static Material Convert(Material source)
        {
            if (source == null)
                return stoneMaterial;
            string key = AssetDatabase.GetAssetPath(source) + "|" + source.name;
            if (converted.TryGetValue(key, out var cached))
                return cached;
            var m = new Material(source) { name = "Arunika " + source.name, enableInstancing = true };
            string shader = source.shader != null ? source.shader.name : "";
            if (shader.Contains("Vegetation Wind"))
            {
                m.shader = Shader.Find("Arunika/Vegetation");
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Amplitude", .15f);
            }
            else if (shader == "Standard" || shader.StartsWith("Legacy") || shader.StartsWith("Nature/") ||
                     source.shader == null || !source.shader.isSupported || shader.Contains("InternalError"))
            {
                Texture tex = source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : source.mainTexture;
                Color color = source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                Texture normal = source.HasProperty("_BumpMap") ? source.GetTexture("_BumpMap") : null;
                m.shader = Shader.Find("Universal Render Pipeline/Lit");
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", .15f);
                if (normal != null)
                {
                    m.SetTexture("_BumpMap", normal);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (source.IsKeywordEnabled("_ALPHATEST_ON"))
                {
                    m.SetFloat("_AlphaClip", 1);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.renderQueue = 2450;
                }
            }
            string path =
                AssetDatabase.GenerateUniqueAssetPath(Folder + "/Materials/" + m.name.Replace('/', '_') + ".mat");
            AssetDatabase.CreateAsset(m, path);
            converted.Add(key, m);
            return m;
        }
        sealed class VegetationType
        {
            public Mesh[] meshes;
            public Material[][] materials;
            public Matrix4x4[] local;
            public float height, minY;
        }
        static VegetationType Vegetation(string path, bool grass)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var lod = prefab.GetComponentInChildren<LODGroup>();
            var renderers = lod != null ? lod.GetLODs()
                                              .Select(l => l.renderers.OfType<MeshRenderer>().FirstOrDefault())
                                              .Where(r => r != null)
                                              .ToArray()
                                        : prefab.GetComponentsInChildren<MeshRenderer>();
            var type =
                new VegetationType { meshes = new Mesh[3], materials = new Material[3][], local = new Matrix4x4[3] };
            for (int i = 0; i < 3; i++)
            {
                var r = renderers[Mathf.Min(i, renderers.Length - 1)];
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                type.meshes[i] = mesh;
                type.local[i] = prefab.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                type.materials[i] =
                    r.sharedMaterials
                        .Select(
                            src =>
                            {
                                string key = "foliage " + AssetDatabase.GetAssetPath(src) + (grass ? "grass" : "tree");
                                if (converted.TryGetValue(key, out var found))
                                    return found;
                                var m = new Material(Shader.Find("Arunika/Vegetation")) {
                                    name = "Arunika " + src.name + (grass ? " grass" : " tree"), enableInstancing = true
                                };
                                var texture =
                                    src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.mainTexture;
                                m.SetTexture("_BaseMap", texture);
                                m.SetColor("_BaseColor", Color.white);
                                m.SetFloat("_Cutoff", src.HasProperty("_Cutoff") ? src.GetFloat("_Cutoff") : .35f);
                                m.SetFloat("_Amplitude", grass ? .06f : .17f);
                                m.SetFloat("_BendHeight", mesh.bounds.max.y);
                                AssetDatabase.CreateAsset(
                                    m, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Materials/" + m.name + ".mat"));
                                converted[key] = m;
                                return m;
                            })
                        .ToArray();
            }
            var bounds = type.meshes[0].bounds;
            type.height = bounds.size.y;
            type.minY = bounds.min.y;
            return type;
        }
        static bool Protected(Vector3 p, float margin)
        {
            if (DistanceToRoute(p.x, p.z, out _) < margin)
                return true;
            foreach (var kv in points)
            {
                float r = kv.Key == "Basecamp"                                                                  ? 49
                          : kv.Key == "Summit"                                                                  ? 37
                          : kv.Key == "Lakeside Camp"                                                           ? 23
                          : kv.Key == "Pos1" || kv.Key == "Pos2" || kv.Key == "Pos3" || kv.Key.EndsWith("Camp") ? 19
                                                                                                                : 0;
                if (r > 0 && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(kv.Value.x, kv.Value.z)) < r)
                    return true;
            }
            foreach (var lake in new[] { new Vector4(-14, 30, 18, 15), new Vector4(17, -18, 20, 14),
                                         new Vector4(94, -85, 39, 48), new Vector4(106, 112, 26, 20) })
                if (Mathf.Pow((p.x - lake.x) / lake.z, 2) + Mathf.Pow((p.z - lake.y) / lake.w, 2) < 1)
                    return true;
            return false;
        }
        static void Forest()
        {
            var spruce = Vegetation(Nature + "Trees/Fir/Prefabs/UNS_Spruce_01.prefab", false);
            var grass = Vegetation(Nature + "Vegetation/Grass/Prefabs/UNS_Grass.prefab", true);
            var bush = Vegetation(Nature + "Vegetation/Bushes/Prefabs/UNS_Bush.prefab", true);
            int total = 0, colliders = 0;
            for (int iz = 0; iz < 36; iz++)
                for (int ix = 0; ix < 36; ix++)
                {
                    float x0 = -1152 + ix * 64, z0 = -768 + iz * 64;
                    for (int kind = 0; kind < 3; kind++)
                    {
                        var type = kind == 0 ? spruce : kind == 1 ? grass : bush;
                        var transforms = new List<Matrix4x4>();
                        int attempts = kind == 0 ? 55 : kind == 1 ? 100 : 14;
                        var trunks = new List<Vector3>();
                        for (int i = 0; i < attempts; i++)
                        {
                            float x = x0 + Rand(1, 63), z = z0 + Rand(1, 63);
                            if (!Ground(x, z, out var hit) || hit.normal.y < .78f ||
                                Protected(hit.point, kind == 0 ? 4.3f : 1.3f))
                                continue;
                            float noise = Mathf.PerlinNoise(x * .012f + 18, z * .012f + 41);
                            if (kind == 0 &&
                                (hit.point.y > 330 || Rand(0, 1) > Mathf.Lerp(.9f, 0, Smooth(130, 330, hit.point.y)) ||
                                 noise < .35f))
                                continue;
                            if (kind > 0 && (hit.point.y > 515 || noise < .25f))
                                continue;
                            float height = kind == 0 ? Rand(7, 15) : kind == 1 ? Rand(.25f, .75f) : Rand(.6f, 1.8f);
                            float scale = height / Mathf.Max(.1f, type.height);
                            Vector3 p = hit.point - Vector3.up * (type.minY * scale + .06f);
                            transforms.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, Rand(0, 360), 0),
                                                         new Vector3(scale * Rand(.85f, 1.1f), scale, scale)));
                            if (kind == 0)
                                trunks.Add(hit.point);
                        }
                        if (transforms.Count == 0)
                            continue;
                        var go = Group($"{(kind==0?"Woodland":kind==1?"Grass":"Shrub")} sector {ix:00} {iz:00}",
                                       vegetationRoot)
                                     .gameObject;
                        var v = go.AddComponent<RegionalVegetation>();
                        v.groundCover = kind > 0;
                        v.worldBounds = new Bounds(new Vector3(x0 + 32, 180, z0 + 32), new Vector3(90, 750, 90));
                        v.batches = new RegionalVegetation.DrawBatch[3];
                        for (int level = 0; level < 3; level++)
                            v.batches[level] = new RegionalVegetation.DrawBatch {
                                mesh = type.meshes[level], materials = type.materials[level], level = level,
                                matrices = transforms.Select(m => m * type.local[level]).ToArray()
                            };
                        foreach (var p in trunks)
                        {
                            var c = go.AddComponent<CapsuleCollider>();
                            c.center = p + Vector3.up * 2;
                            c.height = 4;
                            c.radius = .3f;
                            colliders++;
                        }
                        total += transforms.Count;
                    }
                }
            report.Add($"Instanced vegetation: {total}; regional trunk colliders: {colliders}");
        }
        static GameObject Prop(string path, string name, Vector3 p, float height, Transform parent, bool collider)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                report.Add("Missing optional prop " + path);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0, Rand(0, 360), 0);
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return go;
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            go.transform.localScale *= height / Mathf.Max(.01f, bounds.size.y);
            bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                r.sharedMaterials = r.sharedMaterials.Select(Convert).ToArray();
            }
            go.transform.position = p - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var c in go.GetComponentsInChildren<Collider>())
                UnityEngine.Object.DestroyImmediate(c);
            if (collider)
            {
                var box = go.AddComponent<BoxCollider>();
                Bounds local = new Bounds();
                bool first = true;
                foreach (var r in renderers)
                {
                    var b = r.localBounds;
                    var min = go.transform.InverseTransformPoint(r.transform.TransformPoint(b.min));
                    var max = go.transform.InverseTransformPoint(r.transform.TransformPoint(b.max));
                    if (first)
                    {
                        local = new Bounds(min, Vector3.zero);
                        first = false;
                    }
                    local.Encapsulate(min);
                    local.Encapsulate(max);
                }
                box.center = local.center;
                box.size = local.size;
            }
            return go;
        }
        static GameObject Cube(string name, Vector3 p, Vector3 scale, Material material, Transform parent,
                               bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        static void Sign(string name, Vector3 p, string text)
        {
            p = GroundPoint(p, 0);
            Cube(name + " post", p + Vector3.up * .85f, new Vector3(.13f, 1.7f, .13f), woodMaterial, props);
            Cube(name + " board", p + Vector3.up * 1.5f, new Vector3(2, .7f, .12f), woodMaterial, props);
            var t = Group(name + " lettering", props);
            t.position = p + new Vector3(0, 1.5f, -.071f);
            t.rotation = Quaternion.identity;
            var mesh = t.gameObject.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 42;
            mesh.characterSize = .055f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(.94f, .9f, .69f);
        }
        static void Landmarks()
        {
            var list = new List<Transform>();
            string[] names = { "Basecamp",     "Pos1",           "Pos2",          "FireRegion",
                               "Pos3",         "Grassland",      "Ridge",         "Summit",
                               "Lake",         "Waterfall",      "Lakeside Camp", "Hidden Clearing",
                               "West Lookout", "River Crossing", "Tarn",          "Forest Shelter",
                               "Dry Camp",     "East Camp",      "Savanna Camp",  "Sunrise Spur" };
            foreach (string name in names)
            {
                var t = Group(name, gameplay);
                t.position = GroundPoint(points[name], .12f);
                list.Add(t);
                var zone = Group(name + " ambience", audio).gameObject.AddComponent<EnvironmentZone>();
                zone.transform.position = t.position;
                zone.regionName = name;
                zone.radius = name == "Waterfall" ? 70 : name == "Basecamp" ? 100 : 160;
                zone.wind = Mathf.Lerp(.15f, 1, Mathf.InverseLerp(30, 530, t.position.y));
                zone.ambience =
                    AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/Audio/" +
                                                             (name == "Waterfall"                          ? "Waterfall"
                                                              : name == "Lake" || name == "River Crossing" ? "Stream"
                                                              : name == "Basecamp"                         ? "Basecamp"
                                                              : t.position.y < 240                         ? "Forest"
                                                                                                           : "Wind") +
                                                             ".wav");
                Sign(name, points[name] + Vector3.right * 4,
                     name.ToUpper() + "\nARUNIKA · " + Mathf.RoundToInt(points[name].y + 1150) + " m");
                if (name.StartsWith("Pos") || name.EndsWith("Camp") || name == "Forest Shelter")
                {
                    Prop(Camping + "FCP_Tent_Type1_Color1.prefab", name + " shelter tent",
                         GroundPoint(points[name] + new Vector3(-6, 0, 5), 0), 2.1f, props, true);
                    Prop(Camping + "FCP_Bench_Type1_Color1.prefab", name + " rest bench",
                         GroundPoint(points[name] + new Vector3(5, 0, 6), 0), .8f, props, true);
                }
            }
            player.landmarks = list.ToArray();
            foreach (var route in routes)
            {
                for (int i = 1; i < route.nodes.Count - 1; i += 6)
                {
                    var p = GroundPoint(route.nodes[i] + Vector3.right * 2.3f, 0);
                    Cube("Trail blaze " + route.name, p + Vector3.up * .65f, new Vector3(.13f, 1.3f, .13f),
                         woodMaterial, props);
                    Cube("Ochre trail marker", p + Vector3.up * 1.18f, new Vector3(.16f, .16f, .16f), stoneMaterial,
                         props, false);
                }
            }
            Sign("Basecamp junction", points["Basecamp"] + new Vector3(0, 0, 12),
                 "POS 1 ↑  FOREST ←\nLAKE →  ·  SUMMIT VIA POS 3");
            Sign("Pos2 junction", points["Pos2"] + new Vector3(0, 0, 8), "DRY WOODLAND ←\nPOS 3 BY EAST VALLEY →");
            Sign("Fire escape", points["FireRegion"] + new Vector3(6, 0, 5),
                 "DRY SEASON REGION\nWEST SHELTER ←  EAST BYPASS →");
            Sign("Cliff warning", points["Sunrise Spur"] + new Vector3(0, 0, 3),
                 "VIEWPOINT · TRAIL ENDS\nEXPOSED EDGE — KEEP BACK");
            // Basecamp perimeter leaves the central ~70 x 60 m available for later multiplayer/tutorial content.
            for (int i = 0; i < 3; i++)
                Prop(Camping + "FCP_Tent_Type1_Color1.prefab", "Basecamp perimeter tent " + i,
                     GroundPoint(points["Basecamp"] + new Vector3(-34 + i * 9, 0, -30), 0), 2.3f, props, true);
            var table =
                Cube("Equipment table", GroundPoint(points["Basecamp"] + new Vector3(10, 0, 4), 0) + Vector3.up * .8f,
                     new Vector3(3, .15f, 1.1f), woodMaterial, props);
            foreach (float x in new[] { -1.2f, 1.2f })
                Cube("Table leg", table.transform.position + new Vector3(x, -.4f, 0), new Vector3(.15f, .8f, .8f),
                     woodMaterial, props);
            foreach (var item in new[] { ("FCP_Lantern_Type1_Color1.prefab", "Lantern", .45f),
                                         ("FCP__Bottle_Type1_Color1.prefab", "Water bottle", .3f),
                                         ("FCP_Backpack_Type1_Color1.prefab", "Backpack", .6f) })
            {
                int index = item.Item2 == "Lantern" ? 0 : item.Item2 == "Water bottle" ? 1 : 2;
                var go = Prop(Camping + item.Item1, item.Item2,
                              table.transform.position + new Vector3(index - 1, .08f, 0), item.Item3, props, true);
                var body = go.AddComponent<Rigidbody>();
                body.mass = .6f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var grab = go.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                var interaction = go.AddComponent<HikingInteractable>();
                interaction.description = item.Item2;
                if (index == 0)
                {
                    var lamp = Group("Warm lantern light", go.transform).gameObject.AddComponent<Light>();
                    lamp.type = LightType.Point;
                    lamp.range = 7;
                    lamp.intensity = 2;
                    lamp.color = new Color(1, .72f, .38f);
                    lamp.shadows = LightShadows.None;
                    lamp.enabled = false;
                    interaction.lamp = lamp;
                }
            }
            // The original cascade has a ford; bridge deck spans both banks with simple collision.
            Vector3 crossing = GroundPoint(points["River Crossing"], .15f);
            for (int i = 0; i < 12; i++)
                Cube("River footbridge plank " + i, crossing + new Vector3(i - 5.5f, 0, 0), new Vector3(.95f, .16f, 2),
                     woodMaterial, props);
            foreach (float side in new[] { -1.1f, 1.1f })
                Cube("Bridge handrail", crossing + new Vector3(0, 1, side), new Vector3(12, .12f, .12f), woodMaterial,
                     props);
        }
        static void PlayerSetup()
        {
            var debug = Group("DEBUG");
            player = debug.gameObject.AddComponent<MountainPlayer>();
            var desktop = Group("Desktop Debug Player", debug);
            var cc = desktop.gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.center = Vector3.up * .9f;
            cc.radius = .28f;
            cc.stepOffset = .35f;
            cc.slopeLimit = 48;
            var camera = Group("Desktop Camera", desktop);
            camera.localPosition = Vector3.up * 1.65f;
            var c = camera.gameObject.AddComponent<Camera>();
            c.nearClipPlane = .06f;
            c.farClipPlane = 11000;
            c.fieldOfView = 72;
            camera.gameObject.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();
            player.desktopRig = desktop.gameObject;
            player.desktopCamera = c;
            player.controller = cc;
            var xr = Group("XR");
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
            player.xrRig = (GameObject)PrefabUtility.InstantiatePrefab(rig);
            player.xrRig.transform.SetParent(xr, false);
            player.xrRig.SetActive(false);
            var sim = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Samples/XR Interaction Toolkit/3.6.0/XR Device Simulator/XR Device Simulator.prefab");
            player.simulator = (GameObject)PrefabUtility.InstantiatePrefab(sim);
            player.simulator.transform.SetParent(xr, false);
            player.simulator.SetActive(false);
            Group("XR Interaction Manager", xr).gameObject.AddComponent<XRInteractionManager>();
            foreach (var cam in player.xrRig.GetComponentsInChildren<Camera>(true))
            {
                cam.nearClipPlane = .06f;
                cam.farClipPlane = 11000;
            }
            player.environment = audio.gameObject.AddComponent<EnvironmentManager>();
            player.environment.player = player;
            var quality = debug.gameObject.AddComponent<MountainQuality>();
            quality.pipelines = new UniversalRenderPipelineAsset[4];
            var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            string[] names = { "EDITOR FAST", "VR LOW", "VR MEDIUM", "VR HIGH" };
            for (int i = 0; i < 4; i++)
            {
                var pipeline = UnityEngine.Object.Instantiate(current);
                pipeline.name = names[i];
                pipeline.shadowDistance = new[] { 35, 50, 80, 110 }[i];
                pipeline.renderScale = new[] { .7f, .8f, 1, 1.1f }[i];
                pipeline.msaaSampleCount = i < 2 ? 2 : 4;
                pipeline.supportsHDR = false;
                AssetDatabase.CreateAsset(pipeline, Folder + "/Settings/" + names[i] + ".asset");
                quality.pipelines[i] = pipeline;
            }
            Group("OPTIMIZATION");
        }
        static void Lighting()
        {
            var sun = Group("Morning sunlight", lighting).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(31, -38, 0);
            sun.intensity = 1.15f;
            sun.color = new Color(1, .91f, .76f);
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = .025f;
            sun.shadowNormalBias = .22f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.46f, .57f, .68f);
            RenderSettings.ambientEquatorColor = new Color(.39f, .43f, .37f);
            RenderSettings.ambientGroundColor = new Color(.22f, .24f, .19f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.58f, .68f, .73f);
            RenderSettings.fogDensity = .00038f;
            var sky = Material("Arunika morning sky", Color.white, "Skybox/Procedural");
            sky.SetColor("_SkyTint", new Color(.48f, .57f, .66f));
            sky.SetFloat("_AtmosphereThickness", 1.1f);
            sky.SetFloat("_Exposure", 1.1f);
            RenderSettings.skybox = sky;
            var wind = Group("Mountain breeze", lighting).gameObject.AddComponent<WindZone>();
            wind.windMain = .5f;
            wind.windTurbulence = .3f;
            Shader.SetGlobalFloat("_MountainWind", .4f);
        }
        static void Wildlife()
        {
            var root = Group("WILDLIFE");
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = i < 3   ? points["Basecamp"] + new Vector3(-28 + i * 5, 0, 28)
                            : i < 7 ? points["Hidden Clearing"] + new Vector3(i * 4, 0, 12)
                                    : points["East Camp"] + new Vector3(i * 3, 0, 20);
                string type = i < 3 ? "Chicken_001" : "Deer_001";
                var go = Prop("Assets/ithappy/Animals_FREE/Prefabs/" + type + ".prefab", type + " " + i,
                              GroundPoint(p, 0), i < 3 ? .45f : 1.6f, root, false);
                var agent = go.AddComponent<WildlifeAgent>();
                agent.player = player;
                agent.groundMask = 1 << 8;
                agent.animator = go.GetComponentInChildren<Animator>();
                agent.groundOffset = go.transform.position.y - GroundPoint(p, 0).y;
                if (agent.animator != null)
                {
                    agent.animator.applyRootMotion = false;
                    agent.animator.cullingMode = AnimatorCullingMode.CullCompletely;
                }
            }
        }

        [MenuItem("Tools/Arunika/2 Build PGNew mountain")]
        public static void Build()
        {
            RequireTarget();
            if (GameObject.Find("WORLD") != null)
                throw new InvalidOperationException(
                    "WORLD already exists. Build is deliberately one-shot; restore the backup to rebuild.");
            var source = SceneManager.GetSceneByPath(Source);
            if (!source.isLoaded)
                source = EditorSceneManager.OpenScene(Source, OpenSceneMode.Additive);
            var sourceRoot = source.GetRootGameObjects().First(r => r.name == "Mountain Natural Environment");
            sourceGround = sourceRoot.GetComponentsInChildren<MeshCollider>().First(
                c => c.name == "Connected faceted mountain landform");
            foreach (var c in sourceRoot.GetComponentsInChildren<Collider>())
                c.gameObject.layer = 2;
            foreach (string folder in new[] { "Generated", "Materials", "Settings", "Reports" })
                Directory.CreateDirectory(Folder + "/" + folder);
            random = new System.Random(92731);
            grounds.Clear();
            converted.Clear();
            report.Clear();
            Plan();
            var target = SceneManager.GetSceneByPath(Target);
            SceneManager.SetActiveScene(target);
            foreach (var root in target.GetRootGameObjects())
                UnityEngine.Object.DestroyImmediate(root);
            world = Group("WORLD");
            terrainRoot = Group("Terrain", world);
            Group("Mountains", world);
            trailsRoot = Group("Trails", world);
            vegetationRoot = Group("Vegetation", world);
            distantRoot = Group("DistantWorld", world);
            Group("Atmosphere", world);
            gameplay = Group("GAMEPLAY");
            props = Group("INTERACTABLES");
            audio = Group("AUDIO");
            lighting = Group("LIGHTING");
            terrainMaterial = Material("Arunika faceted earth", Color.white, "Arunika/Faceted Landscape");
            trailMaterial = terrainMaterial;
            woodMaterial = Material("Weathered camp wood", new Color(.28f, .19f, .105f));
            stoneMaterial = Material("Trail ochre", new Color(.88f, .6f, .18f));
            var water = Group("Water", world);
            var originalWater = sourceRoot.transform.Find("02 • Connected lakes and cascades");
            var waterCopy = UnityEngine.Object.Instantiate(originalWater.gameObject, water);
            waterCopy.name = "Preserved lakes and cascades";
            foreach (var r in waterCopy.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(Convert).ToArray();
            BuildTerrain();
            BuildTrails();
            DistantWorld();
            Forest();
            PlayerSetup();
            Landmarks();
            Wildlife();
            Lighting();
            player.environment.zones = audio.GetComponentsInChildren<EnvironmentZone>();
            player.desktopRig.transform.position = player.landmarks[0].position;
            player.desktopRig.transform.rotation = Quaternion.Euler(0, 20, 0);
            // Only gameplay destinations are teleportable; horizon meshes have no colliders or interactables.
            foreach (var landmark in player.landmarks)
            {
                var pad = Group(landmark.name + " teleport arrival", landmark);
                var collider = pad.gameObject.AddComponent<BoxCollider>();
                collider.center = Vector3.down * .1f;
                collider.size = new Vector3(2, .15f, 2);
                var anchor = pad.gameObject.AddComponent<TeleportationAnchor>();
                anchor.teleportAnchorTransform = pad;
            }
            EditorSceneManager.CloseScene(source, true);
            sourceGround = null;
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(target);
            EditorSceneManager.SaveScene(target);
            report.Add("Playable footprint: 2304 x 2304 metres; summit 530 m above local origin (fictional elevation " +
                       "1680 m).");
            report.Add("Purposeful named routes: " + routes.Count);
            report.Add("Preserved source lakes: 4, connected cascade chain.");
            File.WriteAllLines(Folder + "/Reports/Build.txt", report);
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 170, 550), Quaternion.Euler(35, -20, 0), 1500,
                                                     false, true);
            Debug.Log("Arunika PGNew build completed. " + string.Join(" | ", report));
        }

        [MenuItem("Tools/Arunika/3 Validate PGNew")]
        public static void Validate()
        {
            Debug.Log("Arunika validation revision: medium-map integration 2026-09-29");
            RequireTarget();
            Physics.SyncTransforms();
            var objects = SceneManager.GetActiveScene()
                              .GetRootGameObjects()
                              .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                              .ToArray();
            var errors = new List<string>();
            var lines = new List<string>();
            int missing = objects.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            int bad = objects.SelectMany(t => t.GetComponents<Renderer>())
                          .SelectMany(r => r.sharedMaterials)
                          .Count(m => m == null || m.shader == null || !m.shader.isSupported ||
                                      m.shader.name.Contains("InternalError"));
            if (missing > 0)
                errors.Add("Missing scripts: " + missing);
            if (bad > 0)
                errors.Add("Broken renderer material slots: " + bad);
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            foreach (var point in p.landmarks)
            {
                if (!Ground(point.position.x, point.position.z, out var hit))
                {
                    errors.Add("No ground at " + point.name);
                    continue;
                }
                var blockers =
                    Physics
                        .OverlapCapsule(point.position + Vector3.up * .5f, point.position + Vector3.up * 1.65f, .27f,
                                        ~(1 << 8), QueryTriggerInteraction.Ignore)
                        .Where(c => !c.name.Contains("teleport") && !(c is CharacterController))
                        .ToArray();
                if (blockers.Length > 0)
                    errors.Add("Spawn blocked " + point.name + ": " + string.Join(",", blockers.Select(c => c.name)));
                lines.Add(point.name + " ground=" + hit.point + " slope=" + Vector3.Angle(hit.normal, Vector3.up));
            }
            int listeners = UnityEngine.Object.FindObjectsByType<AudioListener>().Count(a => a.enabled);
            if (listeners != 1)
                errors.Add("Active AudioListeners: " + listeners);
            var horizon = GameObject.Find("WORLD/DistantWorld");
            if (horizon.GetComponentsInChildren<Collider>().Length > 0)
                errors.Add("Distant collider present");
            lines.Add("Transforms " + objects.Length + "; Renderer components " +
                      objects.Sum(t => t.GetComponents<Renderer>().Length) + "; regional vegetation groups " +
                      objects.Sum(t => t.GetComponents<RegionalVegetation>().Length));
            lines.Add("Active listeners " + listeners + "; errors " + errors.Count);
            lines.AddRange(errors);
            File.WriteAllLines(Folder + "/Reports/Validation.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }

        [MenuItem("Tools/Arunika/4 Refine landform and vegetation")]
        public static void Refine()
        {
            RequireTarget();
            random = new System.Random(92731);
            Plan();
            var temp = new GameObject("Temporary source elevation sampler");
            temp.layer = 2;
            sourceGround = temp.AddComponent<MeshCollider>();
            sourceGround.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                "Assets/MountainForestVR/Generated/Connected faceted mountain landform.asset");
            Physics.SyncTransforms();
            if (sourceGround.sharedMesh == null)
            {
                UnityEngine.Object.DestroyImmediate(temp);
                throw new InvalidOperationException("Source terrain mesh is missing.");
            }
            var heightCache = new Dictionary<Vector2, float>();
            // Save local grounding offsets before replacing the terrain elevation.
            var instances = UnityEngine.Object.FindObjectsByType<RegionalVegetation>();
            var offsets = new Dictionary<RegionalVegetation, float[]>();
            foreach (var sector in instances)
            {
                var matrices = sector.batches[0].matrices;
                var values = new float[matrices.Length];
                for (int i = 0; i < matrices.Length; i++)
                {
                    var m = matrices[i];
                    values[i] = m.m13 - (Ground(m.m03, m.m23, out var hit) ? hit.point.y : m.m13);
                }
                offsets[sector] = values;
            }
            var propRoot = GameObject.Find("INTERACTABLES").transform;
            var propOffsets = new Dictionary<Transform, float>();
            foreach (Transform t in propRoot)
                propOffsets[t] = t.position.y - GroundPoint(t.position, 0).y;
            foreach (var filter in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices;
                var colors = mesh.colors;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var key = new Vector2(vertices[i].x, vertices[i].z);
                    if (!heightCache.TryGetValue(key, out float h))
                    {
                        h = Height(key.x, key.y);
                        heightCache.Add(key, h);
                    }
                    vertices[i].y = h;
                }
                for (int i = 0; i < vertices.Length; i += 3)
                {
                    Color c = LandColor(vertices[i], vertices[i + 1], vertices[i + 2]);
                    colors[i] = colors[i + 1] = colors[i + 2] = c;
                }
                mesh.vertices = vertices;
                mesh.colors = colors;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var collider = filter.GetComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
            Physics.SyncTransforms();
            foreach (var filter in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++)
                    v[i] = GroundPoint(v[i], filter.name.Contains("erosion") ? .065f : .025f);
                mesh.vertices = v;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            foreach (var sector in instances)
            {
                var reference = sector.batches[0].matrices;
                var deltas = new float[reference.Length];
                for (int i = 0; i < reference.Length; i++)
                    deltas[i] = GroundPoint(new Vector3(reference[i].m03, 0, reference[i].m23), 0).y +
                                offsets[sector][i] - reference[i].m13;
                foreach (var batch in sector.batches)
                    for (int i = 0; i < batch.matrices.Length; i++)
                    {
                        var m = batch.matrices[i];
                        m.m13 += deltas[i];
                        batch.matrices[i] = m;
                    }
                foreach (var c in sector.GetComponents<CapsuleCollider>())
                {
                    var p = c.center;
                    p.y = GroundPoint(p, 0).y + 2;
                    c.center = p;
                }
                Bounds bounds = new Bounds();
                bool first = true;
                foreach (var m in sector.batches[0].matrices)
                {
                    Vector3 p = m.GetColumn(3);
                    if (first)
                    {
                        bounds = new Bounds(p, Vector3.one);
                        first = false;
                    }
                    bounds.Encapsulate(p);
                    bounds.Encapsulate(p + Vector3.up * 18);
                }
                bounds.Expand(8);
                sector.worldBounds = bounds;
                EditorUtility.SetDirty(sector);
            }
            foreach (var pair in propOffsets)
            {
                var p = pair.Key.position;
                p.y = GroundPoint(p, 0).y + pair.Value;
                pair.Key.position = p;
            }
            foreach (var text in propRoot.GetComponentsInChildren<TextMesh>())
                text.transform.rotation = Quaternion.identity;
            var detailRoot = GameObject.Find("Exploration Details");
            if (detailRoot != null)
                foreach (Transform detail in detailRoot.transform)
                {
                    var rs = detail.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0)
                        continue;
                    Bounds b = rs[0].bounds;
                    foreach (var r in rs)
                        b.Encapsulate(r.bounds);
                    float maxSize = Mathf.Max(b.size.x, b.size.z);
                    if (maxSize > 5)
                    {
                        detail.localScale *= 5 / maxSize;
                        b = rs[0].bounds;
                        foreach (var r in rs)
                            b.Encapsulate(r.bounds);
                    }
                    var p = b.center;
                    p.y = 0;
                    if (DistanceToRoute(p.x, p.z, out _) < 4)
                    {
                        float best = 0;
                        Vector3 chosen = p;
                        for (int k = 0; k < 16; k++)
                        {
                            float a = k * Mathf.PI / 8;
                            var q = p + new Vector3(Mathf.Cos(a) * 10, 0, Mathf.Sin(a) * 10);
                            float distance = DistanceToRoute(q.x, q.z, out _);
                            if (distance > best)
                            {
                                best = distance;
                                chosen = q;
                            }
                        }
                        detail.position += chosen - p;
                        p = chosen;
                    }
                    detail.position += Vector3.up * (GroundPoint(p, 0).y - b.min.y - .12f);
                }
            foreach (var name in new[] { "Basecamp perimeter tent 0", "East Camp shelter tent" })
            {
                var t = GameObject.Find(name).transform;
                t.position += Vector3.right * 12;
                var rs = t.GetComponentsInChildren<Renderer>();
                float low = rs.Min(r => r.bounds.min.y);
                t.position += Vector3.up * (GroundPoint(t.position, 0).y - low);
            }
            foreach (var filter in GameObject.Find("WORLD/DistantWorld").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    float radius = Mathf.Max(Mathf.Abs(v[i].x), Mathf.Abs(v[i].z - 384));
                    float h = 80 + Mathf.Pow(Mathf.PerlinNoise(v[i].x * .00085f + 43, v[i].z * .00085f + 61), 2) *
                                       Mathf.Lerp(650, 1000, Smooth(1152, 9500, radius));
                    v[i].y =
                        radius < 1900 ? Mathf.Lerp(Height(v[i].x, v[i].z) - .1f, h, Smooth(1152, 1900, radius)) : h;
                }
                mesh.vertices = v;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            if (RenderSettings.skybox != null)
            {
                RenderSettings.skybox.SetColor("_SkyTint", new Color(.5f, .5f, .5f));
                RenderSettings.skybox.SetFloat("_AtmosphereThickness", .9f);
                EditorUtility.SetDirty(RenderSettings.skybox);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Folder + "/Materials" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m.shader.name == "Arunika/Vegetation")
                {
                    bool palette = m.name.Contains("Palette");
                    m.SetColor("_BaseColor", palette                    ? Color.white
                                             : m.name.Contains("Grass") ? new Color(.49f, .59f, .24f)
                                             : m.name.Contains("Bush")  ? new Color(.37f, .51f, .24f)
                                                                        : new Color(.32f, .46f, .24f));
                    EditorUtility.SetDirty(m);
                }
            }
            var p1 = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            foreach (var marker in p1.landmarks)
            {
                var position = marker.position;
                if (marker.name == "Waterfall")
                    position = new Vector3(50, 0, -40);
                if (marker.name == "Tarn")
                    position = new Vector3(140, 0, 120);
                marker.position = GroundPoint(position, .12f);
                if (marker.name == "River Crossing")
                {
                    var deck = GameObject.Find("River footbridge plank 6");
                    if (deck != null)
                        marker.position = new Vector3(
                            marker.position.x, deck.GetComponent<Renderer>().bounds.max.y + .12f, marker.position.z);
                }
            }
            foreach (var anchor in UnityEngine.Object.FindObjectsByType<TeleportationAnchor>())
                anchor.interactionLayers = 1 << 31;
            foreach (var zone in UnityEngine.Object.FindObjectsByType<EnvironmentZone>())
            {
                var match = p1.landmarks.FirstOrDefault(t => t.name == zone.regionName);
                if (match != null)
                    zone.transform.position = match.position;
            }
            p1.desktopRig.transform.position = p1.landmarks[0].position;
            UnityEngine.Object.DestroyImmediate(temp);
            sourceGround = null;
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Arunika landform, signs, vegetation tint and teleport layer refined.");
        }
    }
}
