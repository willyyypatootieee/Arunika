using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MountainForestVR.Editor
{
    /// <summary>Editor-only natural landscape authoring. No runtime generation or gameplay objects.</summary>
    public static class MountainForestSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Pengunungan_Forest_VR.unity";
        const string Folder = "Assets/MountainForestVR";
        const string Innerverse = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
        static System.Random random;
        static Material[] land;
        static Material water, shallows, foam;
        static Transform terrainRoot, waterRoot, forestRoot, detailRoot;
        static MeshCollider ground;
        static readonly List<Vector3> trees = new List<Vector3>();
        // Shared route guides grade the terrain and author the visible hiking surfaces.
        static readonly List<Vector3> slopeGuide = new List<Vector3>();
        static readonly List<List<Vector3>> routes = new List<List<Vector3>>();
        static readonly string[] routeNames = {
            "Summit ascent",          "Western ridge loop",       "Upper lake spur",
            "Middle lake spur",       "Lower basin trail",        "High mountain traverse",
            "Lakeside camp approach", "Eastern foothill circuit", "Western valley expedition",
            "Northern saddle descent"
        };
        static readonly Vector3 LakeCamp = new Vector3(192, 18, -86);
        static readonly Vector3 HighCamp = new Vector3(0, 209, 170);
        static Material naturalStone;
        static readonly List<Vector3> walkingSamples = new List<Vector3>();
        static readonly Dictionary<string, Material> windMaterials = new Dictionary<string, Material>();
        static readonly Vector3 Clearing = new Vector3(-53, 10, -100);
        static readonly Vector3 Summit = new Vector3(-18, 85, 65);

        sealed class Lake
        {
            public string name;
            public Vector3 center;
            public Vector2 radius;
            public float phase;
            public Lake(string name, Vector3 center, Vector2 radius, float phase)
            {
                this.name = name;
                this.center = center;
                this.radius = radius;
                this.phase = phase;
            }
            public float Edge(float angle) => 1 + .07f * Mathf.Sin(3 * angle + phase) +
                                              .045f * Mathf.Sin(7 * angle - phase);
            public float Distance(float x, float z)
            {
                float dx = (x - center.x) / radius.x, dz = (z - center.z) / radius.y;
                return Mathf.Sqrt(dx * dx + dz * dz) / Edge(Mathf.Atan2(dz, dx));
            }
        }
        static readonly Lake[] lakes = {
            new Lake("Upper cirque lake", new Vector3(-14, 56, 30), new Vector2(15, 12), .7f),
            new Lake("Middle hanging lake", new Vector3(17, 33, -18), new Vector2(17, 11), 1.9f),
            new Lake("Eastern glacial basin", new Vector3(94, 7, -85), new Vector2(35, 44), 2.7f),
            new Lake("Highland tarn", new Vector3(106, 96, 112), new Vector2(23, 17), 1.2f)
        };
        static float Rand(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
        static float Ellipse(float x, float z, Vector3 c, float rx,
                             float rz) => Mathf.Sqrt(Mathf.Pow((x - c.x) / rx, 2) + Mathf.Pow((z - c.z) / rz, 2));
        static float Hill(float x, float z, float cx, float cz, float rx, float rz,
                          float h) => h * Mathf.Exp(-1.7f *
                                                    (Mathf.Pow((x - cx) / rx, 2) + Mathf.Pow((z - cz) / rz, 2)));

        [MenuItem("Tools/Mountain Forest VR/Rebuild Authored Environment")]
        public static void RebuildAuthoredEnvironment()
        {
            RequireScene();
            foreach (string name in new[] { "Mountain Forest VR", "Mountain Natural Environment",
                                            "XR Interaction Manager", "XR Origin • Forest trail spawn",
                                            "Spawn • start of summit trail", "Overview Camera • editor preview only" })
            {
                var go = GameObject.Find(name);
                if (go != null)
                    UnityEngine.Object.DestroyImmediate(go);
            }
            Build();
        }

        static void RequireScene()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("Open Pengunungan_Forest_VR in Edit mode first.");
        }

        [MenuItem("Tools/Mountain Forest VR/Build Reference Scene")]
        public static void Build()
        {
            RequireScene();
            if (GameObject.Find("Mountain Natural Environment") != null ||
                GameObject.Find("Mountain Forest VR") != null)
                throw new InvalidOperationException("Use Rebuild Authored Environment for an existing environment.");
            Directory.CreateDirectory(Folder + "/Generated");
            Directory.CreateDirectory(Folder + "/Materials");
            random = new System.Random(27109);
            trees.Clear();
            windMaterials.Clear();
            CreateMaterials();
            CreateSlopeGuide();
            var root = Group("Mountain Natural Environment", null);
            terrainRoot = Group("01 • Connected mountain terrain", root);
            waterRoot = Group("02 • Connected lakes and cascades", root);
            forestRoot = Group("03 • Innerverse spruce woodland", root);
            detailRoot = Group("04 • Innerverse natural rock and vegetation", root);
            BuildTerrain();
            BuildWater();
            BuildPaths(root);
            BuildForest();
            BuildDistantForest(root);
            BuildDetails();
            BuildDeadfall(root);
            BuildAtmosphere(root);
            SetupLighting();
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Validate();
        }

        static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static float BaseHeight(float x, float z)
        {
            float h = 5 + Hill(x, z, -8, 23, 122, 141, 45) + Hill(x, z, -19, 66, 49, 47, 46);
            // Flanking ridges have their own crests and intervening saddles, connected by lower foothills.
            h += Hill(x, z, -85, 4, 33, 70, 29) + Hill(x, z, 70, 32, 42, 77, 29);
            h += Hill(x, z, -105, -83, 34, 36, 13) + Hill(x, z, 9, -103, 32, 37, 12);
            h += Hill(x, z, 110, 83, 31, 43, 19) + Hill(x, z, -88, 91, 42, 32, 18);
            h += Hill(x, z, -158, 15, 43, 82, 29) + Hill(x, z, -155, -98, 40, 40, 15);
            h += Hill(x, z, 0, 163, 70, 68, 182) + Hill(x, z, -68, 207, 125, 67, 68);
            h += Hill(x, z, 152, 158, 58, 98, 122) + Hill(x, z, 231, 64, 60, 86, 65);
            h += Hill(x, z, -238, 102, 58, 117, 78) + Hill(x, z, -183, 216, 61, 68, 95);
            h += Hill(x, z, 195, -134, 65, 79, 33) + Hill(x, z, -193, -148, 68, 64, 32);
            h += Hill(x, z, 45, 245, 127, 64, 40);
            h += Hill(x, z, -85, 159, 105, 93, 74);
            // Broad outer ranges and rear buttresses keep the hiking area inside a landscape.
            h += Hill(x, z, 40, 355, 195, 175, 72) + Hill(x, z, -210, 390, 150, 180, 56);
            h += Hill(x, z, -430, 190, 165, 230, 105) + Hill(x, z, 430, 200, 175, 210, 95);
            h += Hill(x, z, -590, -235, 210, 160, 62) + Hill(x, z, 490, -290, 180, 170, 67);
            h += Hill(x, z, -340, -445, 230, 160, 39) + Hill(x, z, 150, -510, 240, 185, 42);
            h += Hill(x, z, -580, 575, 180, 200, 155) + Hill(x, z, 475, 590, 220, 165, 140);
            h += Hill(x, z, 730, 0, 135, 260, 95) + Hill(x, z, -750, 40, 135, 280, 113);
            float warp = 5 * Mathf.Sin(x * .045f) + 3 * Mathf.Sin(z * .057f + x * .025f);
            float west = Smooth(-59, -53, z + warp) * (1 - Smooth(-5, 15, z + warp)) * (1 - Smooth(-49, -29, x)) *
                         Smooth(-123, -91, x);
            float east = Smooth(-34, -28, z + warp) * (1 - Smooth(28, 52, z + warp)) * Smooth(34, 51, x) *
                         (1 - Smooth(94, 115, x));
            h += 10 * west + 12 * east;
            h -= Hill(x, z, -57, 20, 17, 74, 10) + Hill(x, z, 44, 55, 15, 51, 8);
            h += (Mathf.PerlinNoise(x * .047f + 31, z * .047f + 19) - .5f) * 3.8f;
            return h;
        }

        static float RiverX(float z)
        {
            if (z > 30)
                return Mathf.Lerp(-14, 106, Smooth(30, 112, z)) + 5 * Mathf.Sin((z - 30) * Mathf.PI / 82);
            if (z >= -18)
                return Mathf.Lerp(17, -14, Smooth(-18, 30, z)) + 3 * Mathf.Sin((z + 18) * Mathf.PI / 48);
            return Mathf.Lerp(94, 17, Smooth(-85, -18, z)) - 6 * Mathf.Sin((z + 85) * Mathf.PI / 67);
        }
        static float WaterHeight(float z)
        {
            if (z > 30)
                return 56 + 13 * Smooth(44, 52, z) + 14 * Smooth(68, 76, z) + 13 * Smooth(92, 100, z);
            if (z >= -18)
                return 33 + 9 * Smooth(-5, 0, z) + 14 * Smooth(12, 18, z);
            return 7 + 8 * Smooth(-69, -63, z) + 10 * Smooth(-51, -45, z) + 8 * Smooth(-36, -30, z);
        }
        static float RiverWidth(float z) => 2.6f + 1.1f * Mathf.Pow(Mathf.Sin(z * .17f + .5f), 2);

        static void CreateSlopeGuide()
        {
            slopeGuide.Clear();
            Vector2[] nodes = { new Vector2(-53, -100), new Vector2(-33, -78), new Vector2(-40, -53),
                                new Vector2(-61, -26),  new Vector2(-58, -2),  new Vector2(-47, 17),
                                new Vector2(-52, 39),   new Vector2(-47, 62),  new Vector2(-36, 80),
                                new Vector2(-18, 78),   new Vector2(-18, 65) };
            foreach (var p in nodes)
                slopeGuide.Add(new Vector3(p.x, BaseHeight(p.x, p.y), p.y));
            float total = 0;
            for (int i = 1; i < slopeGuide.Count; i++)
                total += Vector2.Distance(nodes[i - 1], nodes[i]);
            float travelled = 0;
            for (int i = 0; i < slopeGuide.Count; i++)
            {
                if (i > 0)
                    travelled += Vector2.Distance(nodes[i - 1], nodes[i]);
                var p = slopeGuide[i];
                p.y = Mathf.Lerp(Clearing.y, Summit.y, Mathf.InverseLerp(24, total - 13, travelled));
                slopeGuide[i] = p;
            }
            routes.Clear();
            routes.Add(new List<Vector3>(slopeGuide));
            routes.Add(new List<Vector3> { slopeGuide[1], new Vector3(-76, 18, -77), new Vector3(-120, 23, -83),
                                           new Vector3(-159, 25, -59), new Vector3(-171, 30, -21),
                                           new Vector3(-153, 34, 16), new Vector3(-124, 38, 37),
                                           new Vector3(-88, 42, 25), slopeGuide[4] });
            routes.Add(new List<Vector3> { slopeGuide[6], new Vector3(-38, 57, 37), new Vector3(-34, 58, 28) });
            routes.Add(new List<Vector3> { slopeGuide[3], new Vector3(-42, 34, -28), new Vector3(-21, 36, -22),
                                           new Vector3(-5, 35, -18) });
            routes.Add(new List<Vector3> { slopeGuide[0], new Vector3(-27, 10, -121), new Vector3(3, 10, -141),
                                           new Vector3(38, 10, -145), new Vector3(73, 10, -139),
                                           new Vector3(103, 10, -136), new Vector3(129, 11, -123),
                                           new Vector3(138, 12, -95), new Vector3(137, 14, -64) });
            routes.Add(new List<Vector3> { Summit, new Vector3(-18, 85, 88), new Vector3(-55, 96, 110),
                                           new Vector3(-92, 106, 115), new Vector3(-145, 124, 137),
                                           new Vector3(-145, 143, 185), new Vector3(-109, 164, 220),
                                           new Vector3(-57, 190, 225), new Vector3(-9, 209, 210),
                                           new Vector3(0, 209, 185), HighCamp });
            routes.Add(new List<Vector3> { new Vector3(137, 14, -64), new Vector3(157, 18, -56),
                                           new Vector3(180, 18, -65), LakeCamp });
            routes.Add(new List<Vector3> { LakeCamp, new Vector3(240, 18, -110), new Vector3(315, 28, -150),
                                           new Vector3(410, 38, -130), new Vector3(495, 49, -40),
                                           new Vector3(475, 66, 80), new Vector3(380, 75, 170),
                                           new Vector3(300, 76, 190), new Vector3(245, 61, 115),
                                           new Vector3(235, 43, 10), new Vector3(228, 20, -55), LakeCamp });
            routes.Add(new List<Vector3> { new Vector3(-159, 25, -59), new Vector3(-235, 28, -88),
                                           new Vector3(-310, 29, -160), new Vector3(-405, 28, -240),
                                           new Vector3(-520, 36, -300), new Vector3(-610, 45, -230),
                                           new Vector3(-595, 49, -110), new Vector3(-515, 60, 5),
                                           new Vector3(-420, 75, 70), new Vector3(-335, 63, 55),
                                           new Vector3(-245, 45, 15), new Vector3(-171, 30, -21) });
            routes.Add(new List<Vector3> { HighCamp, new Vector3(15, 209, 199), new Vector3(65, 195, 240),
                                           new Vector3(105, 172, 300), new Vector3(70, 147, 370),
                                           new Vector3(-10, 122, 420), new Vector3(-110, 91, 450),
                                           new Vector3(-205, 67, 430), new Vector3(-310, 56, 355),
                                           new Vector3(-385, 73, 250), new Vector3(-430, 79, 160),
                                           new Vector3(-420, 75, 70) });
            for (int r = 0; r < routes.Count; r++)
            {
                var nodes3 = routes[r];
                var curved = new List<Vector3>();
                for (int i = 0; i < nodes3.Count - 1; i++)
                {
                    var a = nodes3[Mathf.Max(0, i - 1)];
                    var b = nodes3[i];
                    var c = nodes3[i + 1];
                    var d = nodes3[Mathf.Min(nodes3.Count - 1, i + 2)];
                    for (int j = 0; j < 6; j++)
                    {
                        float t = j / 6f;
                        var p = .5f * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t +
                                       (-a + 3 * b - 3 * c + d) * t * t * t);
                        p.y = Mathf.Lerp(b.y, c.y, t);
                        curved.Add(p);
                    }
                }
                curved.Add(nodes3[nodes3.Count - 1]);
                routes[r] = curved;
            }
        }
        static float SlopeDistance(float x, float z, out float height)
        {
            float best = float.MaxValue;
            height = 0;
            var p = new Vector2(x, z);
            float weightSum = 0, weightedHeight = 0;
            foreach (var route in routes)
            {
                float routeBest = float.MaxValue, routeHeight = 0;
                for (int i = 0; i < route.Count - 1; i++)
                {
                    var a = route[i];
                    var b = route[i + 1];
                    var u = new Vector2(a.x, a.z);
                    var v = new Vector2(b.x, b.z);
                    float t = Mathf.Clamp01(Vector2.Dot(p - u, v - u) / (v - u).sqrMagnitude);
                    float d = Vector2.Distance(p, Vector2.Lerp(u, v, t));
                    if (d < routeBest)
                    {
                        routeBest = d;
                        routeHeight = Mathf.Lerp(a.y, b.y, t);
                    }
                }
                if (routeBest < best)
                {
                    best = routeBest;
                    height = routeHeight;
                }
                float weight = Mathf.Exp(-routeBest * routeBest / 32);
                weightSum += weight;
                weightedHeight += routeHeight * weight;
            }
            if (weightSum > .00001f)
                height = weightedHeight / weightSum;
            return best;
        }

        static float Height(float x, float z)
        {
            float h = BaseHeight(x, z);
            float route = SlopeDistance(x, z, out float grade);
            // Local wide grading avoids nearest-route height seams away from the paths.
            h = Mathf.Lerp(h, grade, 1 - Smooth(7, z > 90 ? 60 : 30, route));
            // Broad erosion valley surrounds the narrow stream, with no disconnected water ribbons.
            if (z > -100 && z < 140)
            {
                float d = Mathf.Abs(x - RiverX(z)), wh = WaterHeight(z);
                float valley = Mathf.Min(h, wh + 2 + (d - 5) * .55f);
                float bed = Mathf.Lerp(wh - 1.8f, valley, Smooth(RiverWidth(z) + 1.1f, 9, d));
                float carved = Mathf.Lerp(bed, h, Smooth(10, 40, d));
                h = Mathf.Lerp(h, carved, Smooth(-100, -85, z) * (1 - Smooth(112, 140, z)));
            }
            foreach (var lake in lakes)
            {
                float d = lake.Distance(x, z);
                float bank = Mathf.Min(h, lake.center.y + 2.5f + (d - 1) * 8);
                float basin = Mathf.Lerp(lake.center.y - 3, bank, Smooth(.94f, 1.30f, d));
                h = Mathf.Lerp(basin, h, Smooth(1.3f, 1.85f, d));
            }
            float summit = Ellipse(x, z, Summit, 16, 13);
            h = Mathf.Lerp(Summit.y + .14f * Mathf.Sin(x * .3f), h, Smooth(.78f, 1.55f, summit));
            float highSummit = Ellipse(x, z, HighCamp, 43, 35);
            h = Mathf.Lerp(209, h, Smooth(.88f, 2.6f, highSummit));
            h = Mathf.Lerp(h, grade, 1 - Smooth(5.5f, 14, route));
            h = Mathf.Lerp(Summit.y, h, Smooth(.76f, 1.18f, summit));
            float camp = Ellipse(x, z, Clearing, 39, 30);
            h = Mathf.Lerp(Clearing.y + .10f * Mathf.Sin(x * .12f) * Mathf.Cos(z * .14f), h, Smooth(.88f, 1.65f, camp));
            h = Mathf.Lerp(209, h, Smooth(.86f, 1.35f, highSummit));
            float lakeCamp = Ellipse(x, z, LakeCamp, 47, 36);
            h = Mathf.Lerp(LakeCamp.y, h, Smooth(.95f, 1.9f, lakeCamp));
            if (z > -85 && z < 113)
            {
                float d = Mathf.Abs(x - RiverX(z));
                h = Mathf.Min(h, Mathf.Lerp(WaterHeight(z) - 2.8f, h, Smooth(RiverWidth(z) + 1.5f, 10, d)));
            }
            return h;
        }

        static Material Mat(string name, Color color, float smoothness = 0)
        {
            string path = Folder + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
        static void CreateMaterials()
        {
            land = new Material[16];
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                land[i] = Mat("Natural grass facet " + i,
                              Color.Lerp(new Color(.28f, .36f, .13f), new Color(.45f, .51f, .23f), t));
                land[i + 8] = Mat("Natural rock facet " + i,
                                  Color.Lerp(new Color(.34f, .36f, .35f), new Color(.60f, .54f, .43f), t));
            }
            water = Mat("Mountain lake deep teal", new Color(.025f, .32f, .40f), .5f);
            shallows = Mat("Mountain lake turquoise margin", new Color(.075f, .48f, .51f), .4f);
            foam = Mat("Natural cascade foam", new Color(.77f, .90f, .87f), .15f);
            naturalStone = Mat("Weathered neutral mountain stone", new Color(.43f, .435f, .405f));
            foreach (var mat in new[] { water, shallows, foam })
            {
                mat.shader = Shader.Find("MountainForest/Flowing Water");
                mat.SetFloat("_Foam", mat == foam ? 1 : 0);
                EditorUtility.SetDirty(mat);
            }
        }
        sealed class MeshData
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int>[] indices;
            public MeshData(int count)
            {
                indices = Enumerable.Range(0, count)
                              .Select(
                                  _ => new List<int>())
                              .ToArray();
            }
            public void Triangle(Vector3 a, Vector3 b, Vector3 c, int material = 0)
            {
                int n = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                indices[material].Add(n);
                indices[material].Add(n + 1);
                indices[material].Add(n + 2);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material = 0)
            {
                Triangle(a, b, c, material);
                Triangle(a, c, d, material);
            }
        }
        static GameObject MeshObject(string name, MeshData data, Material[] materials, Transform parent, bool collision)
        {
            string path = Folder + "/Generated/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew)
                mesh = new Mesh { name = name };
            else
                mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.vertices);
            mesh.subMeshCount = materials.Length;
            for (int i = 0; i < materials.Length; i++)
                mesh.SetTriangles(data.indices[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew)
                AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            if (collision)
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go,
                                                   StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }
        static Vector2 Footprint(float x, float z)
        {
            float angle = Mathf.Atan2(z - 35, x),
                  edge = Mathf.Pow(Mathf.Max(Mathf.Abs(x) / 930, Mathf.Abs(z - 35) / 825), 5);
            float corner = 1 - .09f * Mathf.Pow(Mathf.Abs(x * (z - 35)) / (930 * 825), 2);
            float lobes = 1 + edge * (.075f * Mathf.Sin(angle * 5 + .4f) + .035f * Mathf.Sin(angle * 9));
            return new Vector2(x * corner * lobes, z * corner * lobes);
        }
        static void LandTriangle(MeshData data, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 p = (a + b + c) / 3;
            float up = Vector3.Cross(b - a, c - a).normalized.y;
            float noise = Mathf.PerlinNoise(p.x * .052f + 17, p.z * .052f + 29);
            int shade = Mathf.Clamp(Mathf.RoundToInt(noise * 7), 0, 7);
            bool rock = up < .76f || (p.y > 135 && noise < .7f);
            data.Triangle(a, b, c, shade + (rock ? 8 : 0));
        }
        static void BuildTerrain()
        {
            var xs = GridAxis(-930, -310, 310, 930);
            var zs = GridAxis(-790, -240, 310, 860);
            int nx = xs.Count, nz = zs.Count;
            var grid = new Vector3[nx, nz];
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    float px = xs[x], pz = zs[z];
                    if (x > 0 && z > 0 && x < nx - 1 && z < nz - 1)
                    {
                        px += Rand(-.65f, .65f);
                        pz += Rand(-.65f, .65f);
                    }
                    var p = Footprint(px, pz);
                    grid[x, z] = new Vector3(p.x, Height(p.x, p.y), p.y);
                }
            var data = new MeshData(16);
            for (int z = 0; z < nz - 1; z++)
                for (int x = 0; x < nx - 1; x++)
                {
                    var a = grid[x, z];
                    var b = grid[x, z + 1];
                    var c = grid[x + 1, z + 1];
                    var d = grid[x + 1, z];
                    if ((x + z) % 2 == 0)
                    {
                        LandTriangle(data, a, b, c);
                        LandTriangle(data, a, c, d);
                    }
                    else
                    {
                        LandTriangle(data, a, b, d);
                        LandTriangle(data, b, c, d);
                    }
                }
            ground = MeshObject("Connected faceted mountain landform", data, land, terrainRoot, true)
                         .GetComponent<MeshCollider>();
            var edge = new List<Vector3>();
            for (int i = 0; i < nx; i++)
                edge.Add(grid[i, 0]);
            for (int i = 1; i < nz; i++)
                edge.Add(grid[nx - 1, i]);
            for (int i = nx - 2; i >= 0; i--)
                edge.Add(grid[i, nz - 1]);
            for (int i = nz - 2; i > 0; i--)
                edge.Add(grid[0, i]);
            var skirt = new MeshData(16);
            for (int i = 0; i < edge.Count; i++)
            {
                var a = edge[i];
                var b = edge[(i + 1) % edge.Count];
                var c = new Vector3(b.x * .985f, -4, b.z * .985f);
                var d = new Vector3(a.x * .985f, -4, a.z * .985f);
                skirt.Quad(a, b, c, d, 9 + (i / 3) % 5);
            }
            MeshObject("Natural outer rock escarpment", skirt, land, terrainRoot, true);
            Physics.SyncTransforms();
        }
        static List<float> GridAxis(float min, float innerMin, float innerMax, float max)
        {
            var values = new List<float>();
            for (float p = min; p < innerMin; p += 10)
                values.Add(p);
            for (float p = innerMin; p < innerMax; p += 3)
                values.Add(p);
            for (float p = innerMax; p < max; p += 10)
                values.Add(p);
            values.Add(max);
            return values;
        }

        static Vector3 RiverPoint(float z, float side, float lift = 0) => new Vector3(RiverX(z) + side,
                                                                                      WaterHeight(z) + lift, z);
        static void BuildWater()
        {
            var stream = new MeshData(2);
            var white = new MeshData(1);
            for (float z = -85; z < 112; z += .5f)
            {
                float next = Mathf.Min(z + .5f, 112), a = RiverWidth(z), b = RiverWidth(next);
                stream.Quad(RiverPoint(z, -a), RiverPoint(next, -b), RiverPoint(next, b), RiverPoint(z, a));
                if (Mathf.Abs(WaterHeight(next) - WaterHeight(z)) > .18f)
                    for (int i = 0; i < 6; i++)
                    {
                        float u = (i - 2.5f) * .75f + .2f * Mathf.Sin(z * 1.8f + i),
                              v = (i - 2.5f) * .75f + .2f * Mathf.Sin(next * 1.8f + i);
                        float w = .3f + .17f * Mathf.Sin(i * 3 + z * 2.1f);
                        white.Quad(RiverPoint(z, u, .06f), RiverPoint(next, v, .06f), RiverPoint(next, v + w, .06f),
                                   RiverPoint(z, u + w, .06f));
                    }
            }
            MeshObject("Connected descending mountain stream", stream, new[] { water, shallows }, waterRoot, false);
            foreach (var lake in lakes)
            {
                var data = new MeshData(2);
                const int count = 64;
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2 / count, b = (i + 1) * Mathf.PI * 2 / count;
                    var u = new Vector3(Mathf.Cos(a) * lake.radius.x, 0, Mathf.Sin(a) * lake.radius.y) * lake.Edge(a);
                    var v = new Vector3(Mathf.Cos(b) * lake.radius.x, 0, Mathf.Sin(b) * lake.radius.y) * lake.Edge(b);
                    data.Triangle(lake.center, lake.center + v * .94f, lake.center + u * .94f);
                    data.Quad(lake.center + u * .94f, lake.center + v * .94f, lake.center + v, lake.center + u, 1);
                }
                MeshObject(lake.name, data, new[] { water, shallows }, waterRoot, false);
            }
            foreach (float lip in new[] { -69f, -51f, -36f, -5f, 12f, 44f, 68f, 92f })
                for (int i = 0; i < 30; i++)
                {
                    float z = lip - Rand(.5f, 3), x = Rand(-2.5f, 2.5f), r = Rand(.12f, .5f);
                    var p = RiverPoint(z, x, .07f);
                    white.Triangle(p + Vector3.left * r, p + Vector3.forward * r * .8f, p + Vector3.right * r);
                }
            MeshObject("Cascade whitewater and plunge foam", white, new[] { foam }, waterRoot, false);
            foreach (var renderer in waterRoot.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static bool GroundPoint(float x, float z,
                                out RaycastHit hit) => ground.Raycast(new Ray(new Vector3(x, 400, z), Vector3.down),
                                                                      out hit, 450);
        static Vector3 PathPoint(Vector3 p, float lift)
        {
            if (!GroundPoint(p.x, p.z, out var hit))
                throw new InvalidOperationException("Path outside terrain: " + p);
            return hit.point + Vector3.up * lift;
        }
        static void BuildPaths(Transform root)
        {
            var parent = Group("05 • Branching hiking trails and stone steps", root);
            var dirt = Mat("Hiking trail warm earth", new Color(.61f, .46f, .27f));
            var stone = Mat("Hiking step weathered stone", new Color(.52f, .49f, .40f));
            walkingSamples.Clear();
            for (int r = 0; r < routes.Count; r++)
            {
                var route = routes[r];
                var path = new MeshData(1);
                var steps = new MeshData(1);
                for (int segment = 0; segment < route.Count - 1; segment++)
                {
                    var start = route[segment];
                    var end = route[segment + 1];
                    var delta = end - start;
                    delta.y = 0;
                    float length = delta.magnitude;
                    var forward = delta.normalized;
                    var side = Vector3.Cross(Vector3.up, forward);
                    float width = r == 0 ? 1.6f : 1.35f;
                    int count = Mathf.CeilToInt(length / .65f);
                    for (int i = 0; i < count; i++)
                    {
                        var a = Vector3.Lerp(start, end, i / (float)count);
                        var b = Vector3.Lerp(start, end, (i + 1) / (float)count);
                        var pa = PathPoint(a, .09f);
                        var pb = PathPoint(b, .09f);
                        walkingSamples.Add(pa);
                        path.Quad(PathPoint(a - side * width, .09f), PathPoint(b - side * width, .09f),
                                  PathPoint(b + side * width, .09f), PathPoint(a + side * width, .09f));
                        float grade = Mathf.Abs(pb.y - pa.y) / (length / count);
                        // Short stone stair flights alternate with dirt landings; a continuous ramp collider underlies the treads.
                        if (grade > .19f && (i / 12) % 3 != 2)
                        {
                            int treads = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(pb.y - pa.y) / .16f));
                            for (int j = 0; j < treads; j++)
                            {
                                var u = Vector3.Lerp(pa, pb, j / (float)treads);
                                var v = Vector3.Lerp(pa, pb, (j + 1) / (float)treads);
                                float top = Mathf.Max(u.y, v.y) + .025f;
                                var ul = new Vector3(u.x, top, u.z) - side *(width - .12f);
                                var ur = ul + side * (width - .12f) * 2;
                                var vl = new Vector3(v.x, top, v.z) - side *(width - .12f);
                                var vr = vl + side * (width - .12f) * 2;
                                steps.Quad(ul, vl, vr, ur);
                                steps.Quad(ur, ul, ul - Vector3.up * .19f, ur - Vector3.up * .19f);
                                steps.Quad(vl, vr, vr - Vector3.up * .19f, vl - Vector3.up * .19f);
                            }
                        }
                    }
                }
                MeshObject(routeNames[r] + " walking surface", path, new[] { dirt }, parent, true);
                if (steps.vertices.Count > 0)
                    MeshObject(routeNames[r] + " stone stair flights", steps, new[] { stone }, parent, false);
            }
        }
        static bool Protected(float x, float z, float margin = 0)
        {
            if (Ellipse(x, z, LakeCamp, 52 + margin, 41 + margin) < 1 ||
                Ellipse(x, z, HighCamp, 48 + margin, 40 + margin) < 1)
                return true;
            if (Ellipse(x, z, Clearing, 42 + margin, 33 + margin) < 1 ||
                Ellipse(x, z, Summit, 16 + margin, 13 + margin) < 1)
                return true;
            if (lakes.Any(l => l.Distance(x, z) < 1.13f + margin / 25))
                return true;
            return SlopeDistance(x, z, out _) < 3.5f + margin;
        }
        static Bounds RenderBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
        static GameObject PlacePrefab(string asset, Vector3 point, float height, Transform parent, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Innerverse + asset);
            if (prefab == null)
                throw new InvalidOperationException("Missing Innerverse asset: " + asset);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0, Rand(0, 360), 0);
            var bounds = RenderBounds(go);
            go.transform.localScale *= height / Mathf.Max(.01f, bounds.size.y);
            bounds = RenderBounds(go);
            go.transform.position = point - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (var t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic |
                                                                         StaticEditorFlags.OccludeeStatic);
            foreach (var c in go.GetComponentsInChildren<Collider>())
                c.enabled = false;
            if (asset.StartsWith("Rocks/"))
            {
                foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterials = renderer.sharedMaterials
                                                   .Select(
                                                       _ => naturalStone)
                                                   .ToArray();
                // Embed outcrops rather than balancing large mossy props on steep cliff faces.
                if (GroundPoint(point.x, point.z, out var support))
                    go.transform.position -=
                        Vector3.up * Mathf.Lerp(height * .12f, height * .42f, 1 - support.normal.y);
            }
            return go;
        }
        static void BuildForest()
        {
            for (int attempt = 0; attempt < 100000 && trees.Count < 6200; attempt++)
            {
                float x = Rand(-287, 282), z = Rand(-216, 280);
                if (!GroundPoint(x, z, out var hit) || hit.normal.y < .78f || hit.point.y > 155 || Protected(x, z, 1))
                    continue;
                if (z > -86 && z < 113 && Mathf.Abs(x - RiverX(z)) < 9)
                    continue;
                if (trees.Any(p => new Vector2(p.x - x, p.z - z).sqrMagnitude < 12))
                    continue;
                float density = Mathf.PerlinNoise(x * .029f + 7, z * .029f + 5);
                if (density < .28f || random.NextDouble() > (hit.point.y > 120 ? .35 : .95))
                    continue;
                int n = trees.Count;
                var go =
                    PlacePrefab("Trees/Fir/Prefabs/UNS_Spruce_0" + (n % 2 + 1) + ".prefab",
                                hit.point - Vector3.up * .1f, Rand(7, 15), forestRoot, "Spruce " + n.ToString("0000"));
                ApplyWind(go, 1);
                foreach (var lod in go.GetComponentsInChildren<LODGroup>())
                {
                    var levels = lod.GetLODs();
                    float[] thresholds = { .24f, .10f, .035f, .003f };
                    for (int i = 0; i < levels.Length; i++)
                        levels[i].screenRelativeTransitionHeight = thresholds[Mathf.Min(i, 3)];
                    lod.SetLODs(levels);
                    lod.RecalculateBounds();
                }
                var trunk = new GameObject("Natural trunk collision", typeof(CapsuleCollider));
                trunk.transform.SetParent(go.transform, true);
                trunk.transform.position = hit.point;
                trunk.transform.rotation = Quaternion.identity;
                var capsule = trunk.GetComponent<CapsuleCollider>();
                capsule.radius = .24f;
                capsule.height = 3.5f;
                capsule.center = Vector3.up * 1.75f;
                trees.Add(hit.point);
            }
        }
        static void RockCollision(GameObject go)
        {
            var filter = go.GetComponentsInChildren<MeshFilter>().FirstOrDefault();
            if (filter != null)
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        }
        static void BuildDistantForest(Transform root)
        {
            var parent = Group("08 • Outer valley woodland", root);
            var prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(Innerverse + "Trees/Fir/Prefabs/UNS_Spruce_01.prefab");
            var lod = prefab.GetComponent<LODGroup>().GetLODs();
            var renderer = lod[lod.Length - 1].renderers.First();
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var materials = renderer.sharedMaterials;
            int placed = 0;
            for (int attempt = 0; attempt < 80000 && placed < 24000; attempt++)
            {
                float x = Rand(-850, 850), z = Rand(-710, 780);
                if (x > -295 && x < 295 && z > -225 && z < 290)
                    continue;
                if (!GroundPoint(x, z, out var hit) || hit.normal.y < .82f || Protected(x, z, 3))
                    continue;
                if (Mathf.PerlinNoise(x * .014f + 9, z * .014f + 31) < .38f)
                    continue;
                float size = Rand(8, 17) / mesh.bounds.size.y;
                Vector3 position = hit.point - Vector3.up * (mesh.bounds.min.y * size + .12f);
                var tree = Group("Outer spruce " + placed, parent).gameObject;
                tree.transform.SetPositionAndRotation(position, Quaternion.Euler(0, Rand(0, 360), 0));
                tree.transform.localScale = Vector3.one * size;
                tree.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = tree.AddComponent<MeshRenderer>();
                mr.sharedMaterials = materials;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                ApplyWind(tree, 1);
                var visibility = tree.AddComponent<LODGroup>();
                visibility.SetLODs(new[] { new LOD(.004f, new Renderer[] { mr }) });
                visibility.RecalculateBounds();
                placed++;
                if (SlopeDistance(x, z, out _) < 16)
                {
                    var trunk = Group("Outer trail trunk", parent).gameObject;
                    trunk.transform.position = hit.point;
                    var collider = trunk.AddComponent<CapsuleCollider>();
                    collider.radius = .3f;
                    collider.height = 4;
                    collider.center = Vector3.up * 2;
                }
            }
            Debug.Log("Outer forest: " + placed + " trees sharing the vendor LOD mesh.");
        }

        static void ApplyWind(GameObject go, float amplitude)
        {
            foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null || source.name.Contains("Palette"))
                        continue;
                    string key = source.name + " wind";
                    if (!windMaterials.TryGetValue(key, out var material))
                    {
                        string path = Folder + "/Materials/" + key + ".mat";
                        material = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (material == null)
                        {
                            material = new Material(Shader.Find("MountainForest/Vegetation Wind"));
                            AssetDatabase.CreateAsset(material, path);
                        }
                        material.shader = Shader.Find("MountainForest/Vegetation Wind");
                        material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                        material.SetColor("_BaseColor", source.GetColor("_BaseColor"));
                        material.SetFloat("_Cutoff", source.GetFloat("_Cutoff"));
                        material.SetFloat("_Amplitude", amplitude * .38f);
                        material.SetFloat("_BendHeight",
                                          renderer.GetComponent<MeshFilter>().sharedMesh.bounds.size.y * .85f);
                        material.enableInstancing = true;
                        EditorUtility.SetDirty(material);
                        windMaterials.Add(key, material);
                    }
                    materials[i] = material;
                }
                renderer.sharedMaterials = materials;
                var bounds = renderer.localBounds;
                bounds.Expand(1.2f);
                renderer.localBounds = bounds;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, 0);
            }
        }

        static void BuildDeadfall(Transform root)
        {
            var parent = Group("06 • Fallen timber and trail challenges", root);
            // Side-entry deadfalls narrow the trail while retaining a clear central passing line.
            for (int i = 8; i < routes[1].Count - 4; i += 7)
            {
                var p = routes[1][i];
                var direction = (routes[1][i + 1] - p);
                direction.y = 0;
                direction.Normalize();
                var side = Vector3.Cross(Vector3.up, direction) * (i % 2 == 0 ? 1 : -1);
                PlaceLog(p + side * 3.8f, side, 5.1f, parent, "Trail deadfall challenge " + i);
            }
            for (int i = 0; i < 180; i++)
            {
                float x = Rand(-270, 265), z = Rand(-200, 265);
                if (Protected(x, z, 5) || !GroundPoint(x, z, out var hit) || hit.point.y > 145 || hit.normal.y < .85f)
                    continue;
                if (z > -86 && z < 113 && Mathf.Abs(x - RiverX(z)) < 11)
                    continue;
                var direction = Quaternion.Euler(0, Rand(0, 360), 0) * Vector3.forward;
                PlaceLog(hit.point, direction, Rand(4, 9), parent, "Forest windfall " + i);
                var stump = PlacePrefab("Props/Logs/Prefabs/UNS_Stump.prefab", hit.point + direction * 2,
                                        Rand(.6f, 1.1f), parent, "Weathered stump " + i);
                RockCollision(stump);
            }
        }
        static void PlaceLog(Vector3 p, Vector3 direction, float length, Transform parent, string name)
        {
            if (!GroundPoint(p.x, p.z, out var hit))
                return;
            var go = PlacePrefab("Props/Logs/Prefabs/UNS_Log.prefab", hit.point, .65f, parent, name);
            // Align the mesh's longest local axis to the hillside, then settle both ends.
            var filter = go.GetComponentsInChildren<MeshFilter>().First();
            var size = filter.sharedMesh.bounds.size;
            Vector3 axis = size.x > size.y && size.x > size.z ? Vector3.right
                           : size.z > size.y                  ? Vector3.forward
                                                              : Vector3.up;
            var a = hit.point - direction * length * .45f;
            var b = hit.point + direction * length * .45f;
            if (GroundPoint(a.x, a.z, out var ha) && GroundPoint(b.x, b.z, out var hb))
                direction = (hb.point - ha.point).normalized;
            go.transform.rotation = Quaternion.FromToRotation(
                go.transform.InverseTransformDirection(filter.transform.TransformDirection(axis)), direction);
            var bounds = RenderBounds(go);
            go.transform.localScale *= length / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            bounds = RenderBounds(go);
            go.transform.position +=
                hit.point - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) - Vector3.up * .08f;
            RockCollision(go);
        }
        static void BuildAtmosphere(Transform root)
        {
            var parent = Group("07 • Wind and waterfall spray", root);
            var wind = Group("Prevailing mountain breeze", parent).gameObject.AddComponent<WindZone>();
            wind.mode = WindZoneMode.Directional;
            wind.windMain = .65f;
            wind.windTurbulence = .25f;
            wind.windPulseMagnitude = .3f;
            wind.windPulseFrequency = .37f;
            wind.transform.rotation = Quaternion.Euler(0, 60, 0);
            // The custom foliage shader supplies coherent gusts without thousands of CPU Update calls.
            string path = Folder + "/Generated/Water spray soft particle.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                texture.name = "Water spray soft particle";
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        float r = new Vector2((x - 15.5f) / 15.5f, (y - 15.5f) / 15.5f).magnitude;
                        texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - r), 2)));
                    }
                texture.Apply();
                AssetDatabase.CreateAsset(texture, path);
            }
            var mist = Mat("Waterfall spray", new Color(.86f, .94f, .94f, .22f));
            mist.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            mist.SetTexture("_BaseMap", texture);
            mist.SetColor("_BaseColor", new Color(.86f, .94f, .94f, .22f));
            mist.SetFloat("_Surface", 1);
            mist.SetFloat("_Blend", 0);
            mist.SetFloat("_ZWrite", 0);
            mist.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mist.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mist.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mist.renderQueue = 3000;
            EditorUtility.SetDirty(mist);
            foreach (float z in new[] { -70f, -52f, -37f, -6f, 11f, 43f, 67f, 91f })
            {
                var go = Group("Waterfall spray " + z, parent).gameObject;
                go.transform.position = RiverPoint(z, 0, .4f);
                go.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3);
                main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, 1.1f);
                main.startSize = new ParticleSystem.MinMaxCurve(.5f, 1.5f);
                main.maxParticles = 90;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.prewarm = true;
                var emission = ps.emission;
                emission.rateOverTime = 18;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 25;
                shape.radius = 2;
                var color = ps.colorOverLifetime;
                color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.55f, .2f), new GradientAlphaKey(0, 1) });
                color.color = gradient;
                var velocity = ps.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = .3f;
                velocity.y = .2f;
                velocity.z = .15f;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = mist;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                ps.Play();
            }
        }
        static void BuildDetails()
        {
            foreach (var lake in lakes)
                for (int i = 0; i < 48; i++)
                {
                    float angle = i * Mathf.PI * 2 / 48, edge = lake.Edge(angle) * Rand(.97f, 1.10f);
                    float x = lake.center.x + Mathf.Cos(angle) * lake.radius.x * edge,
                          z = lake.center.z + Mathf.Sin(angle) * lake.radius.y * edge;
                    if (z > -86 && z < 113 && Mathf.Abs(x - RiverX(z)) < 5)
                        continue;
                    if (!GroundPoint(x, z, out var hit))
                        continue;
                    var go = PlacePrefab("Rocks/River/Prefabs/UNS_Tiny_Rock_0" + (i % 5 + 1) + ".prefab",
                                         hit.point - Vector3.up * .2f, Rand(.7f, 2), detailRoot,
                                         "Weathered lakeshore stone " + lake.name + " " + i);
                    RockCollision(go);
                }
            for (int i = 0; i < 600; i++)
            {
                float z = Rand(-81, 112), x = RiverX(z) + (i % 2 == 0 ? -1 : 1) * Rand(5, 9);
                if (!GroundPoint(x, z, out var hit) || Protected(x, z))
                    continue;
                var go = PlacePrefab("Rocks/River/Prefabs/UNS_Tiny_Rock_0" + (i % 5 + 1) + ".prefab",
                                     hit.point - Vector3.up * .3f, Rand(.6f, 1.8f), detailRoot, "Channel boulder " + i);
                RockCollision(go);
            }
            for (int i = 0; i < 4200; i++)
            {
                float x = Rand(-280, 279), z = Rand(-209, 275);
                if (!GroundPoint(x, z, out var hit) || Protected(x, z, i < 1100 ? 8 : 1))
                    continue;
                if (z > -86 && z < 113 && Mathf.Abs(x - RiverX(z)) < 5)
                    continue;
                if (i < 1100)
                {
                    if (hit.normal.y < .60f)
                        continue;
                    bool cliff = hit.normal.y < .78f;
                    var go = PlacePrefab(cliff ? "Rocks/Cliffs/Prefabs/UNS_Rock_Cliff_0" + (i % 5 + 1) + ".prefab"
                                               : "Rocks/Forest/Prefabs/UNS_Standard_Rock_0" + (i % 5 + 1) + ".prefab",
                                         hit.point - Vector3.up * .4f, cliff ? Rand(4, 10) : Rand(1, 4), detailRoot,
                                         "Natural outcrop " + i);
                    RockCollision(go);
                }
                else if (hit.point.y < 145 && hit.normal.y > .82f)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        float px = x + Rand(-3, 3), pz = z + Rand(-3, 3);
                        if (Protected(px, pz) || !GroundPoint(px, pz, out var plantHit))
                            continue;
                        var plant = PlacePrefab(i % 5 == 0 ? "Vegetation/Bushes/Prefabs/UNS_Bush.prefab"
                                                           : "Vegetation/Grass/Prefabs/UNS_Grass.prefab",
                                                plantHit.point, Rand(.35f, .95f), detailRoot,
                                                "Native undergrowth " + i + "-" + j);
                        ApplyWind(plant, .16f);
                    }
                }
            }
        }

        static void SetupLighting()
        {
            var sun = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (sun == null)
                sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(46, -38, 0);
            sun.intensity = 1.25f;
            sun.color = new Color(1, .96f, .87f);
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = .04f;
            sun.shadowNormalBias = .25f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.43f, .51f, .60f);
            RenderSettings.ambientEquatorColor = new Color(.30f, .34f, .30f);
            RenderSettings.ambientGroundColor = new Color(.17f, .19f, .16f);
            RenderSettings.fog = false;
            RenderSettings.sun = sun;
            var view = new GameObject("Overview Camera • editor preview only", typeof(Camera));
            var camera = view.GetComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 940;
            camera.farClipPlane = 5000;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.96f, .96f, .945f);
            view.transform.position = new Vector3(500, 1250, -1900);
            view.transform.LookAt(new Vector3(0, 35, 40));
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 75, 70), Quaternion.Euler(33, 340, 0), 360, true,
                                                     true);
        }

        [MenuItem("Tools/Mountain Forest VR/Validate Scene")]
        public static void Validate()
        {
            RequireScene();
            Physics.SyncTransforms();
            CreateSlopeGuide();
            ground = GameObject.Find("Connected faceted mountain landform").GetComponent<MeshCollider>();
            var objects = SceneManager.GetActiveScene()
                              .GetRootGameObjects()
                              .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                              .Select(t => t.gameObject)
                              .ToArray();
            var errors = new List<string>();
            int missing = objects.Sum(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount);
            int invalid =
                objects.SelectMany(o => o.GetComponents<Renderer>())
                    .SelectMany(r => r.sharedMaterials)
                    .Count(m => m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader");
            if (missing > 0 || invalid > 0)
                errors.Add("Missing scripts or invalid materials");
            int gameplay =
                objects.SelectMany(o => o.GetComponents<Component>())
                    .Count(c => c != null &&
                                (c is TextMesh || c is Canvas || c is CharacterController ||
                                 c.GetType().Namespace?.StartsWith("UnityEngine.XR.Interaction.Toolkit") == true ||
                                 c.GetType().Name == "XROrigin"));
            if (gameplay > 0)
                errors.Add("Unexpected gameplay/UI components");
            int unsupported = 0, pathUnsupported = 0, pathBlocked = 0;
            float maxSlope = 0;
            var obstructionNames = new HashSet<string>();
            var dryLocations = new List<Vector3>();
            Vector3 steepest = Vector3.zero;
            foreach (var route in routes)
                for (int i = 0; i < route.Count - 1; i++)
                    for (int j = 0; j <= 20; j++)
                    {
                        var p = Vector3.Lerp(route[i], route[i + 1], j / 20f);
                        if (!GroundPoint(p.x, p.z, out var hit))
                        {
                            unsupported++;
                            continue;
                        }
                        var supports = Physics.RaycastAll(hit.point + Vector3.up, Vector3.down, 2, ~0,
                                                          QueryTriggerInteraction.Ignore);
                        if (!supports.Any(s => s.collider.name.EndsWith(" walking surface")))
                            pathUnsupported++;
                        var blockers =
                            Physics.OverlapCapsule(hit.point + Vector3.up * .65f, hit.point + Vector3.up * 1.7f, .23f,
                                                   ~0, QueryTriggerInteraction.Ignore);
                        if (blockers.Length > 0)
                        {
                            pathBlocked++;
                            foreach (var blocker in blockers)
                                obstructionNames.Add(blocker.transform.parent.name + "/" + blocker.name);
                        }
                        float angle = Vector3.Angle(hit.normal, Vector3.up);
                        if (angle > maxSlope)
                        {
                            maxSlope = angle;
                            steepest = hit.point;
                        }
                    }
            float campRange = FlatRange(Clearing, 26, 16), summitRange = FlatRange(Summit, 7, 5);
            float lakeCampRange = FlatRange(LakeCamp, 32, 20), highCampRange = FlatRange(HighCamp, 27, 17);
            if (lakeCampRange > .75f || highCampRange > .75f)
                errors.Add("New camp plateau exceeds height tolerance");
            if (campRange > .75f || summitRange > .75f)
                errors.Add("Flat clearing or summit exceeds height tolerance");
            int dry = 0;
            for (float z = -83; z < 112; z += .5f)
                if (GroundPoint(RiverX(z), z, out var hit) && hit.point.y > WaterHeight(z) - .08f)
                {
                    dry++;
                    dryLocations.Add(hit.point);
                }
            if (dry > 0)
                errors.Add(dry + " stream samples intersect the terrain");
            if (maxSlope > 40)
                errors.Add("Natural ascent too steep at " + steepest);
            if (pathUnsupported > 0 || pathBlocked > 0)
                errors.Add($"Trail support/clearance: {pathUnsupported} unsupported, {pathBlocked} obstructed");
            string text =
                $"Scene: {ScenePath}\nEnvironment only: {gameplay==0}\nTrees: {objects.Count(o=>o.name.StartsWith("Spruce "))}\nLakes: {lakes.Length}\nMissing scripts: {missing}\nInvalid materials: {invalid}\nUnsupported natural slope samples: {unsupported}\nMaximum sampled natural slope: {maxSlope:F2} degrees\nBasecamp inner 52 x 32 m height range: {campRange:F3} m\nOriginal summit inner 14 x 10 m height range: {summitRange:F3} m\nStream terrain intersections: {dry}\nErrors: {string.Join("; ",errors)}\n";
            text +=
                $"Branch routes: {routes.Count}\nUnsupported path samples: {pathUnsupported}\nBlocked path capsule samples: {pathBlocked}\n";
            text +=
                $"Outer spruce trees: {objects.Count(o=>o.name.StartsWith("Outer spruce "))}\nLakeside camp inner 64 x 40 m height range: {lakeCampRange:F3} m\nHigh camp inner 54 x 34 m height range: {highCampRange:F3} m\n";
            text += "Obstructions: " + string.Join("; ", obstructionNames) +
                    "\nWater intersections: " + string.Join("; ", dryLocations) + "\n";
            text +=
                $"Ground bounds: {ground.bounds.size}\nHighest terrain vertex: {ground.sharedMesh.vertices.Max(v=>v.y):F2} m\nHigh summit elevation: 209 m\nUndergrowth clumps: {objects.Count(o=>o.name.StartsWith("Native undergrowth "))}\nFallen logs: {objects.Count(o=>o.name.StartsWith("Forest windfall ")||o.name.StartsWith("Trail deadfall challenge "))}\nTrail deadfalls: {objects.Count(o=>o.name.StartsWith("Trail deadfall challenge "))}\nRock instances: {objects.Count(o=>o.name.StartsWith("Natural outcrop ")||o.name.StartsWith("Channel boulder ")||o.name.StartsWith("Weathered lakeshore stone "))}\nSpray emitters: {objects.Sum(o=>o.GetComponents<ParticleSystem>().Length)}\n";
            File.WriteAllText(Folder + "/Validation.txt", text);
            if (errors.Count > 0)
                Debug.LogError(text);
            else
                Debug.Log(text);
        }
        static float FlatRange(Vector3 center, float rx, float rz)
        {
            float min = float.MaxValue, max = float.MinValue;
            for (int x = -4; x <= 4; x++)
                for (int z = -4; z <= 4; z++)
                    if (GroundPoint(center.x + x * rx / 4, center.z + z * rz / 4, out var hit))
                    {
                        min = Mathf.Min(min, hit.point.y);
                        max = Mathf.Max(max, hit.point.y);
                    }
            return max - min;
        }
    }
}
