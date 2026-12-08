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
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace HikingWorld.Editor
{
    public static class ArunikaMediumPass
    {
        const string Root = "Assets/HikingWorld";
        static MountainPlayer player;
        static Transform details;
        static Material rock, wood;
        static readonly List<Vector3> trailSamples = new List<Vector3>();
        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
        static Vector3 Ground(Vector3 p)
        {
            return Physics.Raycast(new Vector3(p.x, 1300, p.z), Vector3.down, out var hit, 1800, 1 << 8,
                                   QueryTriggerInteraction.Ignore)
                       ? hit.point
                       : p;
        }
        static bool Inside(Vector3 p) => p.x >= -640 && p.x <= 640 && p.z >= -256 && p.z <= 1408;
        static float TrailDistance(Vector3 p)
        {
            float d = float.MaxValue;
            foreach (var t in trailSamples)
            {
                float x = p.x - t.x, z = p.z - t.z;
                d = Mathf.Min(d, x * x + z * z);
            }
            return Mathf.Sqrt(d);
        }
        static GameObject Box(string name, Vector3 p, Vector3 size, Material mat, Transform parent,
                              bool collision = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collision)
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        static Material Mat(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
                return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", .08f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
        static void Save()
        {
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        [MenuItem("Tools/Arunika/8 Medium map and exploration upgrade")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("Open PGNew in Edit Mode.");
            if (GameObject.Find("Medium Map Exploration") != null)
                throw new InvalidOperationException("Medium pass already applied.");
            player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            details = Group("Medium Map Exploration", GameObject.Find("WORLD").transform);
            rock = Mat("Cave weathered basalt", new Color(.28f, .30f, .27f));
            wood = Mat("Medium trail timber", new Color(.32f, .23f, .13f));
            trailSamples.Clear();
            foreach (var filter in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                var v = filter.sharedMesh.vertices;
                for (int i = 0; i + 5 < v.Length; i += 18)
                    trailSamples.Add((v[i] + v[i + 5]) * .5f);
            }
            int chunks = 0, regions = 0, instances = 0, colliders = 0;
            foreach (Transform t in GameObject.Find("WORLD/Terrain").transform.Cast<Transform>().ToArray())
            {
                var b = t.GetComponent<MeshRenderer>().bounds;
                if (!Inside(b.center))
                {
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                    chunks++;
                }
            }
            Physics.SyncTransforms();
            foreach (var sector in UnityEngine.Object.FindObjectsByType<RegionalVegetation>())
            {
                if (!Inside(sector.worldBounds.center))
                {
                    UnityEngine.Object.DestroyImmediate(sector.gameObject);
                    regions++;
                    continue;
                }
                var reference = sector.batches[0].matrices;
                var keep = new List<int>();
                for (int i = 0; i < reference.Length; i++)
                {
                    Vector3 p = reference[i].GetColumn(3);
                    float d = TrailDistance(p);
                    bool lake = (p - new Vector3(94, p.y, -85)).sqrMagnitude < 85 * 85;
                    float spacing = sector.groundCover ? (d < 28 || lake ? 1 : .15f) : (d < 85 || lake ? .7f : .22f);
                    float hash = Mathf.Repeat(Mathf.Sin(p.x * 12.9898f + p.z * 78.233f) * 43758.5453f, 1);
                    if (hash < spacing)
                        keep.Add(i);
                }
                foreach (var b in sector.batches)
                    b.matrices = keep.Select(i => b.matrices[i]).ToArray();
                instances += keep.Count;
                foreach (var c in sector.GetComponents<CapsuleCollider>())
                {
                    if (TrailDistance(c.center) > 18)
                    {
                        UnityEngine.Object.DestroyImmediate(c);
                        colliders++;
                    }
                }
                if (keep.Count == 0)
                    UnityEngine.Object.DestroyImmediate(sector.gameObject);
                else
                    EditorUtility.SetDirty(sector);
            }
            foreach (var sector in UnityEngine.Object.FindObjectsByType<RegionalVegetation>())
            {
                // High-poly vendor LOD0 is unnecessary for this low-poly world; retain only the two cheaper source meshes.
                sector.batches[0].mesh = sector.batches[1].mesh;
                sector.batches[0].materials = sector.batches[1].materials;
                EditorUtility.SetDirty(sector);
            }
            // Replace the large, visibly disconnected horizon rings with a continuous close skirt.
            var horizon = GameObject.Find("WORLD/DistantWorld").transform;
            foreach (Transform t in horizon.Cast<Transform>().ToArray())
                UnityEngine.Object.DestroyImmediate(t.gameObject);
            BuildSkirt(horizon);
            AddCave();
            AddLakeLife();
            AddAnimals();
            AddTrailActivities();
            AddXRJournal();
            if (player.GetComponent<HikingHUD>() == null)
                player.gameObject.AddComponent<HikingHUD>();
            player.GetComponent<MountainQuality>().profile = MountainQuality.Profile.VRLow;
            foreach (var pipeline in player.GetComponent<MountainQuality>().pipelines)
            {
                pipeline.shadowDistance = Mathf.Min(pipeline.shadowDistance, 55);
                var settings = new SerializedObject(pipeline);
                settings.FindProperty("m_AdditionalLightsRenderingMode").intValue =
                    (int)UnityEngine.Rendering.Universal.LightRenderingMode.PerPixel;
                settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
            }
            foreach (var cam in new[] { player.desktopCamera }.Concat(
                         player.xrRig.GetComponentsInChildren<Camera>(true)))
                cam.farClipPlane = 5000;
            RenderSettings.fogDensity = .00055f;
            foreach (var ps in GameObject.Find("WORLD/Atmosphere").GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.maxParticles = ps.name.Contains("cloud") ? 10 : 7;
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Save();
            File.WriteAllLines(Root + "/Reports/MediumMap.txt", new[] {
                "Footprint 1280 x 1664 metres, 2.13 km² (previous 5.31 km²).",
                $"Removed terrain chunks {chunks}; removed outer vegetation sectors {regions}; retained vegetation instances {instances}; removed far-trail trunk colliders {colliders}",
                "Vegetation view distances 65m ground cover / 420m trees, further scaled by profile. LOD thresholds " +
                    "18m " + "/ 65m. Vegetation shadows disabled.",
                "Added cave shelter loop, lake stepping stones, field discoveries, friendly animal pet/follow " +
                    "interactions and field-journal HUD."
            });
        }
        static void BuildSkirt(Transform parent)
        {
            const int nx = 320, nz = 416;
            var perimeter = new List<Vector3>();
            for (int i = 0; i < nx; i++)
                perimeter.Add(Ground(new Vector3(-640 + i * 4, 0, -256)));
            for (int i = 0; i < nz; i++)
                perimeter.Add(Ground(new Vector3(640, 0, -256 + i * 4)));
            for (int i = 0; i < nx; i++)
                perimeter.Add(Ground(new Vector3(640 - i * 4, 0, 1408)));
            for (int i = 0; i < nz; i++)
                perimeter.Add(Ground(new Vector3(-640, 0, 1408 - i * 4)));
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Arunika faceted earth.mat");
            for (int start = 0; start < perimeter.Count; start += 64)
            {
                var v = new List<Vector3>();
                var colors = new List<Color>();
                var indices = new List<int>();
                for (int i = start; i < Mathf.Min(start + 64, perimeter.Count); i++)
                    for (int ring = 0; ring < 4; ring++)
                    {
                        Vector3 At(int index, int level)
                        {
                            var p = perimeter[index % perimeter.Count];
                            var d = new Vector3(p.x, 0, p.z - 576);
                            var q = p + d * (level * .65f);
                            if (level > 0)
                                q.y = Mathf.Lerp(p.y, 70 + Mathf.PerlinNoise(q.x * .0015f + 4, q.z * .0015f + 8) * 420,
                                                 level / 4f);
                            return q;
                        }
                        var a = At(i, ring);
                        var b = At(i + 1, ring);
                        var c = At(i + 1, ring + 1);
                        var d = At(i, ring + 1);
                        foreach (var p in new[] { a, c, b, a, d, c })
                        {
                            indices.Add(v.Count);
                            v.Add(p);
                            colors.Add(Color.Lerp(new Color(.30f, .40f, .23f), new Color(.4f, .5f, .51f), ring / 3f));
                        }
                    }
                var mesh = new Mesh { name = "Medium horizon " + start };
                mesh.SetVertices(v);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Root + "/Generated/Medium horizon " + start + ".asset");
                var go = Group(mesh.name, parent).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            // Physical boundary sits beyond the routes and is hidden by the terrain skirt.
            foreach (var side in new[] { new Vector4(-642, 576, 4, 1668), new Vector4(642, 576, 4, 1668),
                                         new Vector4(0, -258, 1288, 4), new Vector4(0, 1410, 1288, 4) })
            {
                var go = Group("Distant boundary", parent).gameObject;
                go.transform.position = new Vector3(side.x, 300, side.y);
                var c = go.AddComponent<BoxCollider>();
                c.size = new Vector3(side.z, 1400, side.w);
            }
        }
        static void Discovery(GameObject go, string title, string message)
        {
            var action = go.AddComponent<HikingAction>();
            action.title = title;
            action.hint = "inspect";
            var discovery = go.AddComponent<HikingDiscovery>();
            discovery.message = message;
        }
        static void Label(string text, Vector3 position, Transform parent, float size = .055f)
        {
            var t = Group("Field label", parent);
            t.position = position;
            var m = t.gameObject.AddComponent<TextMesh>();
            m.text = text;
            m.fontSize = 44;
            m.characterSize = size;
            m.anchor = TextAnchor.MiddleCenter;
            m.alignment = TextAlignment.Center;
            m.color = new Color(.95f, .85f, .6f);
        }
        static void AddCave()
        {
            var entrance = Ground(new Vector3(-310, 0, -105));
            // A hollow rock shelter with two walk-through mouths, seated on the existing hillside.
            var cave = Group("Gua Embun · rock shelter", details);
            var vertices = new List<Vector3>();
            var tris = new List<int>();
            const int segments = 16, arch = 12;
            float length = 24;
            for (int s = 0; s <= segments; s++)
                for (int a = 0; a <= arch; a++)
                {
                    float theta = a * Mathf.PI / arch;
                    float radius = 4.5f + .28f * Mathf.Sin(s * 1.8f + a * .7f);
                    vertices.Add(entrance + new Vector3(Mathf.Cos(theta) * radius,
                                                        .1f + Mathf.Sin(theta) * radius * .85f, s * length / segments));
                }
            for (int s = 0; s < segments; s++)
                for (int a = 0; a < arch; a++)
                {
                    int k = s * (arch + 1) + a;
                    tris.AddRange(new[] { k, k + 1, k + arch + 2, k, k + arch + 2, k + arch + 1, k, k + arch + 2, k + 1,
                                          k, k + arch + 1, k + arch + 2 });
                }
            var mesh = new Mesh { name = "Gua Embun vaulted basalt" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Root + "/Generated/Gua Embun.asset");
            cave.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            cave.gameObject.AddComponent<MeshRenderer>().sharedMaterial = rock;
            cave.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            // Solid floor avoids intersections with the old uneven terrain inside the shelter.
            float floor = Enumerable.Range(0, segments + 1)
                              .Max(i => Ground(entrance + Vector3.forward * i * length / segments).y) +
                          .12f;
            cave.position += Vector3.up * (floor - entrance.y);
            entrance.y = floor;
            Box("Cave walking floor", entrance + new Vector3(0, -.12f, 12), new Vector3(8.6f, .24f, 24), rock, cave);
            for (int i = 0; i < 2; i++)
            {
                var lightObject = Group("Cave warm lamp", cave).gameObject;
                lightObject.transform.position = entrance + new Vector3(i == 0 ? -3 : 3, 1.8f, 6 + i * 12);
                var lamp = lightObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = new Color(1, .66f, .32f);
                lamp.intensity = 1.5f;
                lamp.range = 8;
                lamp.shadows = LightShadows.None;
                var switchObject = Box("Cave lamp switch", lightObject.transform.position - Vector3.up * .6f,
                                       Vector3.one * .3f, wood, cave);
                Discovery(switchObject, "Shelter lantern", "Gua Embun shelter lantern toggled");
                switchObject.GetComponent<HikingDiscovery>().lightToToggle = lamp;
            }
            Label("GUA EMBUN\nROCK SHELTER · EXPLORE BOTH EXITS", entrance + new Vector3(0, 3, -.2f), cave);
            var journal =
                Box("Cave field journal", entrance + new Vector3(2, .8f, 12), new Vector3(.45f, .12f, .3f), wood, cave);
            Discovery(journal, "Ranger journal", "Gua Embun discovered · A cool shelter on the western forest loop");
            var arrival = Group("Gua Embun", GameObject.Find("GAMEPLAY").transform);
            arrival.position = entrance + new Vector3(0, .2f, 2);
            player.landmarks = player.landmarks.Concat(new[] { arrival }).ToArray();
            var c = arrival.gameObject.AddComponent<BoxCollider>();
            c.center = Vector3.down * .15f;
            c.size = new Vector3(2, .12f, 2);
            var teleport = arrival.gameObject.AddComponent<TeleportationAnchor>();
            teleport.interactionLayers = 1 << 31;
            teleport.teleportAnchorTransform = arrival;
            foreach (float end in new[] { -1f, 25f })
            {
                var p = entrance + Vector3.forward * end;
                var ground = Ground(p + Vector3.forward * (end < 0 ? -10 : 10));
                var d = p - ground;
                var ramp = Box("Shelter approach ramp", (p + ground) * .5f - Vector3.up * .1f,
                               new Vector3(2.4f, .2f, d.magnitude + 1), wood, details);
                ramp.transform.rotation = Quaternion.LookRotation(d);
            }
        }
        static void AddLakeLife()
        {
            string nature = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                nature + ("Rocks/River/Prefabs/" + "UNS_Tiny_Rock_01.prefab"));
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2 / 36;
                var p = Ground(new Vector3(94 + Mathf.Cos(a) * 41, 0, -85 + Mathf.Sin(a) * 49));
                if (TrailDistance(p) < 3)
                    continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "Lake shore cluster";
                go.transform.SetParent(details, false);
                go.transform.position = p - Vector3.up * .15f;
                go.transform.localScale = Vector3.one * (.6f + i % 3 * .25f);
            }
            for (int i = 0; i < 7; i++)
            {
                var p = Ground(new Vector3(133 + i * 1.05f, 0, -118 + Mathf.Sin(i) * .6f));
                Box("Optional balance stones", p + Vector3.up * .22f, new Vector3(.8f, .44f, .8f), rock, details);
            }
            var board = Box("Lake observation board", Ground(new Vector3(148, 0, -114)) + Vector3.up,
                            new Vector3(1.4f, .9f, .12f), wood, details);
            Discovery(board, "Lake observation", "Lake life recorded · follow the bank to the cascade viewpoint");
            Label("LAKE FIELD NOTES\nE / XR SELECT", board.transform.position + Vector3.back * .07f, details, .035f);
        }
        static void AddAnimals()
        {
            int number = 0;
            foreach (var animal in UnityEngine.Object.FindObjectsByType<WildlifeAgent>())
            {
                if (animal.GetComponent<AnimalCompanion>() != null)
                    continue;
                var action = animal.gameObject.AddComponent<HikingAction>();
                action.title = animal.name.StartsWith("Chicken") ? "Forest chicken" : "Rusa deer";
                action.hint = "pet";
                action.cooldown = 2;
                var collider = animal.gameObject.AddComponent<BoxCollider>();
                var rs = animal.GetComponentsInChildren<Renderer>();
                Bounds bounds = rs[0].bounds;
                foreach (var r in rs)
                    bounds.Encapsulate(r.bounds);
                collider.center = animal.transform.InverseTransformPoint(bounds.center);
                collider.size = new Vector3(bounds.size.x / animal.transform.lossyScale.x,
                                            bounds.size.y / animal.transform.lossyScale.y,
                                            bounds.size.z / animal.transform.lossyScale.z);
                var pet = animal.gameObject.AddComponent<AnimalCompanion>();
                pet.wildlife = animal;
                pet.animalName = action.title + " " + (++number);
                var label = Group("Animal trust overlay", animal.transform);
                label.position = bounds.center + Vector3.up * (bounds.extents.y + .35f);
                label.localScale = Vector3.one / Mathf.Max(.01f, animal.transform.lossyScale.x);
                pet.label = label.gameObject.AddComponent<TextMesh>();
                pet.label.fontSize = 40;
                pet.label.characterSize = .035f;
                pet.label.anchor = TextAnchor.MiddleCenter;
                pet.label.alignment = TextAlignment.Center;
            }
        }
        static void AddTrailActivities()
        {
            foreach (string name in new[] { "Pos1", "Pos2", "Pos3", "Grassland", "Summit" })
            {
                var p = player.landmarks.First(t => t.name == name).position;
                var post = Box(name + " trail stamp", Ground(p + Vector3.right * 3) + Vector3.up * .85f,
                               new Vector3(.35f, 1.7f, .35f), wood, details);
                Discovery(post, name + " trail stamp", name + " stamp collected · keep exploring Arunika");
                Label("TRAIL STAMP\n" + name, post.transform.position + new Vector3(0, .4f, -.2f), details, .028f);
            }
            var table = GameObject.Find("Equipment table");
            foreach (var tuple in new[] { ("Compass", new Vector3(-.5f, .18f, .3f)),
                                          ("Trail journal", new Vector3(.4f, .18f, -.3f)) })
            {
                var go = Box(tuple.Item1, table.transform.position + tuple.Item2, new Vector3(.18f, .06f, .23f), wood,
                             GameObject.Find("INTERACTABLES").transform);
                go.AddComponent<Rigidbody>().mass = .2f;
                go.AddComponent<XRGrabInteractable>();
                go.AddComponent<HikingInteractable>().description = tuple.Item1;
            }
        }
        static void AddXRJournal()
        {
            var rig = player.xrRig;
            var camera = rig.GetComponentInChildren<Camera>(true);
            if (camera == null)
                return;
            var canvasObject = Group("XR field journal overlay", camera.transform).gameObject;
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = canvasObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(520, 130);
            rect.localPosition = new Vector3(0, -.32f, 1.2f);
            rect.localScale = Vector3.one * .0012f;
            var textObject = Group("Status", rect).gameObject;
            var text = textObject.AddComponent<UnityEngine.UI.Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 21;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(.97f, .89f, .68f);
            text.raycastTarget = false;
            var tr = text.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            var overlay = canvasObject.AddComponent<XRFieldOverlay>();
            overlay.player = player;
            overlay.text = text;
        }
    }
}
