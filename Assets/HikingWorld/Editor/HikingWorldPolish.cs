using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace HikingWorld.Editor
{
    public static class HikingWorldPolish
    {
        const string Folder = "Assets/HikingWorld";
        static MountainPlayer Player => UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
        static Vector3 Ground(Vector3 p)
        {
            return Physics.Raycast(p + Vector3.up * 1200, Vector3.down, out var h, 2400, 1 << 8,
                                   QueryTriggerInteraction.Ignore)
                       ? h.point
                       : p;
        }
        static void Save()
        {
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
        static Material Mat(string name, Color color)
        {
            string path = Folder + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", .05f);
            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
        static GameObject Primitive(string name, PrimitiveType shape, Vector3 pos, Vector3 scale, Material material,
                                    Transform parent, bool collision)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision)
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        static GameObject VendorProp(string path, string name, Vector3 point, float height, Transform parent,
                                     bool collision)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0)
                return go;
            Bounds b = rs[0].bounds;
            foreach (var r in rs)
                b.Encapsulate(r.bounds);
            go.transform.localScale *= height / Mathf.Max(.01f, b.size.y);
            b = rs[0].bounds;
            foreach (var r in rs)
                b.Encapsulate(r.bounds);
            go.transform.position = point - new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (var c in go.GetComponentsInChildren<Collider>())
                c.enabled = false;
            if (collision)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(b.center + go.transform.position);
                box.size = new Vector3(b.size.x / go.transform.lossyScale.x, b.size.y / go.transform.lossyScale.y,
                                       b.size.z / go.transform.lossyScale.z) *
                           .8f;
            }
            return go;
        }
        [MenuItem("Tools/Arunika/5 Add exploration details and XR UI")]
        public static void Polish()
        {
            if (EditorApplication.isPlaying || Player == null)
                throw new InvalidOperationException("Open PGNew in Edit Mode.");
            if (GameObject.Find("Exploration Details") != null)
                throw new InvalidOperationException("Detail pass already present.");
            var details = Group("Exploration Details", GameObject.Find("WORLD").transform);
            var random = new System.Random(2713);
            float Rand(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var rock = Mat("Arunika volcanic basalt", new Color(.39f, .40f, .36f));
            string nature = "Assets/InnerverseInteractive/Ultimate Nature – Starter/Environment/";
            foreach (var route in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (route.name.Contains("erosion"))
                    continue;
                var v = route.sharedMesh.vertices;
                for (int i = 60; i < v.Length - 6; i += 180)
                {
                    var point = (v[i] + v[i + 2]) * .5f;
                    var side = (v[i + 2] - v[i]).normalized;
                    point = Ground(point + side * Rand(3.5f, 7));
                    var go = VendorProp(
                        nature + "Rocks/Forest/Prefabs/UNS_Standard_Rock_0" + (1 + random.Next(5)) + ".prefab",
                        "Trailside volcanic outcrop", point - Vector3.up * .15f, Rand(.6f, 2.3f), details, true);
                    if (go != null)
                        foreach (var r in go.GetComponentsInChildren<Renderer>())
                            r.sharedMaterials = r.sharedMaterials
                                                    .Select(
                                                        _ => rock)
                                                    .ToArray();
                }
            }
            foreach (var lake in new[] { new Vector4(-14, 30, 16, 13), new Vector4(17, -18, 18, 12),
                                         new Vector4(94, -85, 37, 46), new Vector4(106, 112, 25, 19) })
                for (int i = 0; i < 35; i++)
                {
                    float a = i * Mathf.PI * 2 / 35;
                    var point = Ground(new Vector3(lake.x + Mathf.Cos(a) * lake.z, 0, lake.y + Mathf.Sin(a) * lake.w));
                    var go = VendorProp(nature + "Rocks/River/Prefabs/UNS_Tiny_Rock_0" + (i % 5 + 1) + ".prefab",
                                        "Embedded shoreline stone", point - Vector3.up * .2f, Rand(.3f, 1.1f), details,
                                        false);
                    if (go != null)
                        foreach (var r in go.GetComponentsInChildren<Renderer>())
                            r.sharedMaterials = r.sharedMaterials
                                                    .Select(
                                                        _ => rock)
                                                    .ToArray();
                }
            var wood = Mat("Arunika fallen wood", new Color(.31f, .23f, .14f));
            for (int i = 0; i < 30; i++)
            {
                var center = Player.landmarks[i % 5].position;
                var p = Ground(center + new Vector3(Rand(-50, 50), 0, Rand(-50, 50)));
                if (Vector3.Distance(p, center) < 22)
                    continue;
                VendorProp(nature + "Props/Logs/Prefabs/UNS_Log.prefab", "Weathered deadfall", p, .55f, details, true);
            }
            // A small reusable flashlight uses the same activation component as the vendor lantern.
            var equipment = GameObject.Find("INTERACTABLES").transform;
            var table = GameObject.Find("Equipment table").transform;
            var flashlight = Primitive("Flashlight", PrimitiveType.Cylinder,
                                       table.position + new Vector3(.5f, .2f, .25f), new Vector3(.075f, .14f, .075f),
                                       Mat("Flashlight graphite", new Color(.11f, .13f, .14f)), equipment, true);
            flashlight.transform.rotation = Quaternion.Euler(90, 0, 0);
            var rb = flashlight.AddComponent<Rigidbody>();
            rb.mass = .25f;
            flashlight.AddComponent<XRGrabInteractable>();
            var item = flashlight.AddComponent<HikingInteractable>();
            item.description = "Flashlight";
            var spot = Group("Flashlight beam", flashlight.transform).gameObject.AddComponent<Light>();
            spot.transform.localPosition = Vector3.up;
            spot.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            spot.type = LightType.Spot;
            spot.intensity = 3;
            spot.range = 28;
            spot.spotAngle = 42;
            spot.shadows = LightShadows.None;
            spot.enabled = false;
            item.lamp = spot;
            AddTravelUI();
            AddAtmosphere();
            foreach (var audioGuid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder + "/Audio" }))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(audioGuid));
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .45f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
            var layerAsset =
                new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = layerAsset.FindProperty("layers");
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(8).stringValue))
                layers.GetArrayElementAtIndex(8).stringValue = "HikingGround";
            layerAsset.ApplyModifiedProperties();
            foreach (var agent in UnityEngine.Object.FindObjectsByType<WildlifeAgent>())
            {
                foreach (var behaviour in agent.GetComponentsInChildren<MonoBehaviour>())
                    if (behaviour != agent && behaviour.GetType().Namespace == "ithappy.Animals_FREE")
                        behaviour.enabled = false;
                if (agent.animator != null && agent.animator.runtimeAnimatorController == null)
                {
                    string animal = agent.name.StartsWith("Chicken") ? "Chicken" : "Deer";
                    agent.animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                        "Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/" + animal + ".controller");
                }
            }
            // Enable an existing Standalone OpenXR loader; desktop remains the fallback if no runtime is available.
            var settingsPerTarget =
                UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(
                    BuildTargetGroup.Standalone);
            if (settingsPerTarget != null && settingsPerTarget.Manager != null)
            {
                settingsPerTarget.Manager.automaticLoading = true;
                settingsPerTarget.Manager.automaticRunning = true;
                EditorUtility.SetDirty(settingsPerTarget.Manager);
            }
            Save();
            Debug.Log("Arunika detail, atmosphere, shared equipment, UI and XR configuration pass completed.");
        }
        static void AddTravelUI()
        {
            var ui = Group("Development travel board", GameObject.Find("DEBUG").transform).gameObject;
            var canvas = ui.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = ui.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(720, 900);
            rect.position = Player.landmarks[0].position + new Vector3(-7, 2.1f, 5);
            rect.localScale = Vector3.one * .003f;
            ui.AddComponent<TrackedDeviceGraphicRaycaster>();
            var bg = Group("Panel", rect).gameObject;
            var br = bg.gameObject.AddComponent<RectTransform>();
            br.anchorMin = Vector2.zero;
            br.anchorMax = Vector2.one;
            br.offsetMin = br.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(.06f, .1f, .08f, .95f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < Player.landmarks.Length; i++)
            {
                var button = Group("Travel " + Player.landmarks[i].name, rect).gameObject;
                var r = button.gameObject.AddComponent<RectTransform>();
                r.sizeDelta = new Vector2(650, 36);
                r.anchoredPosition = new Vector2(0, 390 - i * 40);
                button.AddComponent<Image>().color = new Color(.25f, .32f, .22f);
                var b = button.AddComponent<Button>();
                UnityEventTools.AddIntPersistentListener(b.onClick, Player.Travel, i);
                var label = Group("Label", r).gameObject;
                var t = label.AddComponent<Text>();
                t.font = font;
                t.text = Player.landmarks[i].name;
                t.fontSize = 22;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = new Color(.96f, .92f, .77f);
                var lr = label.GetComponent<RectTransform>();
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = lr.offsetMax = Vector2.zero;
            }
            var events = Group("XR UI EventSystem", GameObject.Find("XR").transform).gameObject;
            events.AddComponent<EventSystem>();
            events.AddComponent<XRUIInputModule>();
        }
        static void AddAtmosphere()
        {
            var root = GameObject.Find("WORLD/Atmosphere").transform;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.name = "Valley mist soft sprite";
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float r = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude;
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - r), 2)));
                }
            texture.Apply();
            AssetDatabase.CreateAsset(texture, Folder + "/Generated/ValleyMistTexture.asset");
            var mist =
                new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Arunika valley mist" };
            mist.SetTexture("_BaseMap", texture);
            mist.SetColor("_BaseColor", new Color(.76f, .84f, .87f, .12f));
            mist.SetFloat("_Surface", 1);
            mist.SetFloat("_ZWrite", 0);
            mist.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mist.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mist.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mist.renderQueue = 3000;
            AssetDatabase.CreateAsset(mist, Folder + "/Materials/Valley Mist.mat");
            foreach (var p in new[] { new Vector3(-440, 125, 200), new Vector3(350, 170, 380),
                                      new Vector3(-650, 140, 500), new Vector3(600, 200, 800) })
            {
                var go = Group("Valley morning mist", root).gameObject;
                go.transform.position = p;
                var particles = go.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.startLifetime = 40;
                main.startSpeed = .6f;
                main.startSize = new ParticleSystem.MinMaxCurve(50, 90);
                main.maxParticles = 14;
                main.prewarm = true;
                var emission = particles.emission;
                emission.rateOverTime = .25f;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(220, 7, 110);
                var color = particles.colorOverLifetime;
                color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.7f, .25f), new GradientAlphaKey(0, 1) });
                color.color = gradient;
                var r = particles.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = mist;
                r.shadowCastingMode = ShadowCastingMode.Off;
                particles.Play();
            }
            var cloudMaterial = new Material(mist) { name = "Arunika horizon cloud" };
            cloudMaterial.SetColor("_BaseColor", new Color(.88f, .9f, .89f, .24f));
            AssetDatabase.CreateAsset(cloudMaterial, Folder + "/Materials/Horizon Clouds.mat");
            var cloud = Group("High wispy clouds", root).gameObject;
            cloud.transform.position = new Vector3(0, 1200, 1200);
            var ps = cloud.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.startLifetime = 200;
            m.startSpeed = 1;
            m.startSize = new ParticleSystem.MinMaxCurve(550, 900);
            m.maxParticles = 18;
            m.prewarm = true;
            var e = ps.emission;
            e.rateOverTime = .08f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(7000, 120, 7000);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = cloudMaterial;
            ps.Play();
        }
        [MenuItem("Tools/Arunika/Testing/Desktop Debug")]
        public static void Desktop()
        {
            Player.mode = MountainPlayer.TestingMode.Desktop;
            EditorUtility.SetDirty(Player);
            Save();
        }
        [MenuItem("Tools/Arunika/Testing/XR Simulator")]
        public static void Simulator()
        {
            Player.mode = MountainPlayer.TestingMode.XRSimulator;
            EditorUtility.SetDirty(Player);
            Save();
        }
        [MenuItem("Tools/Arunika/Testing/Automatic HMD or Desktop")]
        public static void Automatic()
        {
            Player.mode = MountainPlayer.TestingMode.Automatic;
            EditorUtility.SetDirty(Player);
            Save();
        }
        [MenuItem("Tools/Arunika/Testing/Real OpenXR")]
        public static void RealXR()
        {
            Player.mode = MountainPlayer.TestingMode.RealXR;
            EditorUtility.SetDirty(Player);
            Save();
        }

        [MenuItem("Tools/Arunika/6 Capture review viewpoints")]
        public static void Capture()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Use Edit Mode for review captures.");
            Directory.CreateDirectory("Assets/Screenshots/Arunika");
            var go = new GameObject("Review camera");
            var camera = go.AddComponent<Camera>();
            camera.farClipPlane = 15000;
            camera.nearClipPlane = .08f;
            camera.fieldOfView = 70;
            foreach (var name in new[] { "Basecamp", "Pos1", "Pos2", "FireRegion", "Pos3", "Grassland", "Ridge",
                                         "Summit", "Lake", "Waterfall", "Tarn", "Hidden Clearing" })
            {
                var p = Player.landmarks.First(t => t.name == name).position;
                camera.transform.position = p + Vector3.up * 1.7f;
                Vector3 target = name == "Summit"      ? p + new Vector3(0, -120, -900)
                                 : name == "Lake"      ? new Vector3(94, 10, -85)
                                 : name == "Waterfall" ? new Vector3(30, 38, -20)
                                 : name == "Tarn"      ? new Vector3(106, 96, 112)
                                                       : p + new Vector3(10, 5, 55);
                camera.transform.LookAt(target);
                CaptureCamera(camera, "Assets/Screenshots/Arunika/" + name + ".png");
            }
            var cave = Player.landmarks.FirstOrDefault(t => t.name == "Gua Embun");
            if (cave != null)
            {
                camera.transform.position = cave.position + new Vector3(0, 1.7f, -10);
                camera.transform.LookAt(cave.position + new Vector3(0, 1.6f, 14));
                CaptureCamera(camera, "Assets/Screenshots/Arunika/Cave.png");
            }
            camera.transform.position = new Vector3(900, 1250, -1250);
            camera.transform.LookAt(new Vector3(0, 150, 500));
            CaptureCamera(camera, "Assets/Screenshots/Arunika/Overview.png");
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log("Arunika review captures saved.");
        }
        static void CaptureCamera(Camera camera, string path)
        {
            var rt = new RenderTexture(1280, 800, 24);
            camera.targetTexture = rt;
            camera.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            RenderTexture.active = old;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(image);
        }

        [MenuItem("Tools/Arunika/7 Repair walking surfaces")]
        public static void RepairTrails()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Edit Mode required.");
            var supports = GameObject.Find("Trail timber supports");
            if (supports != null)
                throw new InvalidOperationException("Walking surface repair has already been applied.");
            supports = Group("Trail timber supports", GameObject.Find("WORLD").transform).gameObject;
            var timber = Mat("Trail boardwalk timber", new Color(.32f, .25f, .17f));
            foreach (var route in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (route.name.Contains("erosion"))
                {
                    route.gameObject.SetActive(false);
                    continue;
                }
                var mesh = route.sharedMesh;
                var v = mesh.vertices;
                int count = v.Length / 6;
                var centers = new Vector3[count + 1];
                var heights = new float[count + 1];
                for (int i = 0; i < count; i++)
                    centers[i] = (v[i * 6] + v[i * 6 + 5]) * .5f;
                centers[count] = (v[(count - 1) * 6 + 1] + v[(count - 1) * 6 + 2]) * .5f;
                for (int i = 0; i <= count; i++)
                    heights[i] = centers[i].y;
                // The least upward correction satisfying a 31-degree longitudinal grade.
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 1; i <= count; i++)
                        heights[i] = Mathf.Max(
                            heights[i],
                            heights[i - 1] - .60f * Vector2.Distance(new Vector2(centers[i].x, centers[i].z),
                                                                     new Vector2(centers[i - 1].x, centers[i - 1].z)));
                    for (int i = count - 1; i >= 0; i--)
                        heights[i] = Mathf.Max(
                            heights[i],
                            heights[i + 1] - .60f * Vector2.Distance(new Vector2(centers[i].x, centers[i].z),
                                                                     new Vector2(centers[i + 1].x, centers[i + 1].z)));
                }
                for (int i = 0; i < count; i++)
                {
                    int k = i * 6;
                    v[k].y = v[k + 3].y = v[k + 5].y = heights[i] + .04f;
                    v[k + 1].y = v[k + 2].y = v[k + 4].y = heights[i + 1] + .04f;
                    float rise = Mathf.Max(heights[i] - centers[i].y, heights[i + 1] - centers[i + 1].y);
                    if (rise > .3f)
                    {
                        var a = centers[i];
                        a.y = heights[i];
                        var b = centers[i + 1];
                        b.y = heights[i + 1];
                        var forward = b - a;
                        var slab = Primitive(
                            "Elevated trail timber deck", PrimitiveType.Cube, (a + b) * .5f - Vector3.up * .08f,
                            new Vector3(Vector3.Distance(v[k], v[k + 5]), .16f, forward.magnitude + .03f), timber,
                            supports.transform, false);
                        slab.transform.rotation = Quaternion.LookRotation(forward);
                        if (i % 4 == 0)
                        {
                            var side = Vector3.Cross(Vector3.up, forward.normalized) *
                                       (Vector3.Distance(v[k], v[k + 5]) * .45f);
                            foreach (float sign in new[] { -1f, 1f })
                            {
                                var top = a + side * sign;
                                var ground = Ground(top);
                                float height = top.y - ground.y;
                                if (height > .2f)
                                    Primitive("Boardwalk support", PrimitiveType.Cube,
                                              ground + Vector3.up * height * .5f, new Vector3(.15f, height, .15f),
                                              timber, supports.transform, true);
                            }
                        }
                    }
                }
                mesh.vertices = v;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var collider = route.GetComponent<MeshCollider>();
                if (collider == null)
                    collider = route.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
                route.gameObject.layer = 8;
            }
            Physics.SyncTransforms();
            foreach (var marker in Player.landmarks)
            {
                var p = marker.position;
                marker.position = Ground(p) + Vector3.up * .15f;
            }
            // Keep the footbridge level rather than independently grounding its planks.
            var crossing = Player.landmarks.First(t => t.name == "River Crossing");
            float y = Enumerable.Range(0, 12).Max(
                          i => Ground(GameObject.Find("River footbridge plank " + i).transform.position).y) +
                      .2f;
            for (int i = 0; i < 12; i++)
            {
                var t = GameObject.Find("River footbridge plank " + i).transform;
                var p = t.position;
                p.y = y;
                t.position = p;
            }
            crossing.position = new Vector3(crossing.position.x, y + .24f, crossing.position.z);
            foreach (var rail in GameObject.Find("INTERACTABLES")
                         .GetComponentsInChildren<Transform>()
                         .Where(t => t.name == "Bridge handrail"))
            {
                var p = rail.position;
                p.y = y + 1;
                rail.position = p;
            }
            Player.desktopRig.transform.position = Player.landmarks[0].position;
            Save();
        }
    }
}
