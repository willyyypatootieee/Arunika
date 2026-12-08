using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace HikingWorld.Editor
{
    public static class HikingWorldVerification
    {
        static readonly List<string> results = new List<string>();
        static MountainPlayer player;
        static int destination;
        static double next;
        static bool running;
        static float startHeight;
        static readonly List<float> frameTimes = new List<float>();
        static int lastFrame = -1;
        [MenuItem("Tools/Arunika/Testing/Verify desktop inputs")]
        public static void DesktopInputs()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Enter Play Mode first.");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            if (p.GetComponent<DesktopInputProbe>() == null)
                p.gameObject.AddComponent<DesktopInputProbe>();
        }
        [MenuItem("Tools/Arunika/Testing/Measure frame budget")]
        public static void Benchmark()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Enter Play Mode first.");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            if (p.GetComponent<FrameBudgetProbe>() != null)
                throw new InvalidOperationException("Benchmark already running.");
            var gameView = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null)
                EditorWindow.GetWindow(gameView).Focus();
            p.Travel(0);
            var probe = p.gameObject.AddComponent<FrameBudgetProbe>();
            probe.outputPath = "Assets/HikingWorld/Reports/FrameBudget-" + p.ActiveMode.Replace(" ", "-") + ".txt";
        }
        [MenuItem("Tools/Arunika/Testing/Run runtime smoke test")]
        public static void RuntimeSmoke()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Enter Play Mode first.");
            if (running)
                throw new InvalidOperationException("Runtime smoke test is already running.");
            player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            results.Clear();
            frameTimes.Clear();
            results.Add("Runtime smoke test · " + player.ActiveMode + " · " + DateTime.Now.ToString("s"));
            results.Add("Testing actual runtime destinations, gravity, audio listeners, shared activation and " +
                        "profile switching.");
            foreach (var companion in UnityEngine.Object.FindObjectsByType<AnimalCompanion>())
            {
                var action = companion.GetComponent<HikingAction>();
                float cooldown = action.cooldown;
                action.cooldown = 0;
                action.Use();
                action.Use();
                action.Use();
                action.cooldown = cooldown;
                results.Add((companion.Following && companion.Affection >= 3 ? "PASS " : "FAIL ") +
                            companion.animalName + " pet/trust/follow state");
            }
            foreach (var discovery in UnityEngine.Object.FindObjectsByType<HikingDiscovery>())
            {
                bool lightBefore = discovery.lightToToggle != null && discovery.lightToToggle.enabled;
                discovery.GetComponent<HikingAction>().Use();
                bool passed = discovery.Discovered &&
                              (discovery.lightToToggle == null || discovery.lightToToggle.enabled != lightBefore);
                results.Add((passed ? "PASS " : "FAIL ") + discovery.name + " shared action/discovery");
            }
            foreach (var item in UnityEngine.Object.FindObjectsByType<HikingInteractable>())
            {
                bool before = item.IsOn;
                item.Activate();
                bool switched = item.IsOn != before;
                if (item.lamp != null)
                    switched &= item.lamp.enabled == item.IsOn;
                item.Activate();
                switched &= item.IsOn == before;
                results.Add((switched ? "PASS " : "FAIL ") + item.name + " shared Activate on/off; grab component=" +
                            (item.GetComponent<XRGrabInteractable>() != null));
            }
            var quality = player.GetComponent<MountainQuality>();
            var profile = quality.profile;
            for (int i = 0; i < 4; i++)
            {
                quality.Cycle();
                results.Add("Quality " + quality.profile + ": " +
                            UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name);
            }
            results.Add((quality.profile == profile ? "PASS" : "FAIL") + " quality cycle restored original profile");
            destination = 0;
            player.Travel(destination);
            startHeight = player.Position.y;
            next = EditorApplication.timeSinceStartup + 1.5;
            running = true;
            EditorApplication.update += Tick;
        }
        static void Tick()
        {
            if (!running)
                return;
            if (!EditorApplication.isPlaying || player == null)
            {
                Finish("FAIL Play Mode stopped before completion");
                return;
            }
            if (Time.frameCount != lastFrame)
            {
                lastFrame = Time.frameCount;
                frameTimes.Add(Time.unscaledDeltaTime * 1000);
            }
            if (EditorApplication.timeSinceStartup < next)
                return;
            Vector3 p = player.Position;
            bool ground =
                Physics.Raycast(p + Vector3.up, Vector3.down, out var hit, 5, 1 << 8, QueryTriggerInteraction.Ignore);
            if (!ground && player.landmarks[destination].name == "Gua Embun")
                ground = Physics.Raycast(p, Vector3.down, out hit, 5, ~0, QueryTriggerInteraction.Ignore);
            int listeners = UnityEngine.Object.FindObjectsByType<AudioListener>().Count(
                a => a.enabled && a.gameObject.activeInHierarchy);
            bool stable = ground && Mathf.Abs(startHeight - p.y) < 2.5f && listeners == 1;
            results.Add(
                $"{(stable?"PASS":"FAIL")} {player.landmarks[destination].name}: position={p}, ground={ground}, slope={(ground?Vector3.Angle(hit.normal,Vector3.up):0):F1}, active listeners={listeners}");
            if (++destination >= player.landmarks.Length)
            {
                int audible =
                    UnityEngine.Object.FindObjectsByType<AudioSource>().Count(a => a.isPlaying && a.volume > .005f);
                results.Add((audible > 0 ? "PASS" : "FAIL") + " ambience sources audible=" + audible);
                if (frameTimes.Count > 0)
                {
                    frameTimes.Sort();
                    results.Add(
                        $"Editor sampling (not headset benchmark): median {frameTimes[frameTimes.Count/2]:F1} ms, p95 {frameTimes[(int)(frameTimes.Count*.95f)]:F1} ms; {frameTimes.Count} editor update samples.");
                }
                player.Travel(0);
                Finish("Completed");
                return;
            }
            player.Travel(destination);
            startHeight = player.Position.y;
            next = EditorApplication.timeSinceStartup + 1.5;
        }
        static void Finish(string state)
        {
            running = false;
            EditorApplication.update -= Tick;
            results.Add(state);
            File.WriteAllLines("Assets/HikingWorld/Reports/Runtime-" + player.ActiveMode.Replace(" ", "-") + ".txt",
                               results);
            Debug.Log(string.Join("\n", results));
        }
        [MenuItem("Tools/Arunika/Testing/Audit trails and seams")]
        public static void Geometry()
        {
            Physics.SyncTransforms();
            var lines = new List<string>();
            foreach (var route in GameObject.Find("WORLD/Trails").GetComponentsInChildren<MeshFilter>())
            {
                if (route.name.Contains("erosion"))
                    continue;
                var v = route.sharedMesh.vertices;
                float max = 0, length = 0;
                int steep = 0, blocked = 0;
                var blockers = new HashSet<string>();
                for (int i = 0; i + 5 < v.Length; i += 6)
                {
                    Vector3 a = (v[i] + v[i + 5]) * .5f, b = (v[i + 1] + v[i + 2]) * .5f, d = b - a;
                    float flat = new Vector2(d.x, d.z).magnitude;
                    float slope = Mathf.Atan2(Mathf.Abs(d.y), flat) * Mathf.Rad2Deg;
                    max = Mathf.Max(max, slope);
                    length += d.magnitude;
                    if (slope > 45)
                        steep++;
                    if (i % 30 == 0)
                    {
                        var obstacles = Physics
                                            .OverlapCapsule(a + Vector3.up * .5f, a + Vector3.up * 1.65f, .27f,
                                                            ~(1 << 8), QueryTriggerInteraction.Ignore)
                                            .Where(c => !c.name.Contains("teleport") && !(c is CharacterController) &&
                                                        !c.name.Contains("footbridge"))
                                            .ToArray();
                        if (obstacles.Length > 0)
                        {
                            blocked++;
                            foreach (var c in obstacles)
                                blockers.Add(c.name);
                        }
                    }
                }
                lines.Add(
                    $"{route.name}: length {length:F0} m; max grade {max:F1} degrees; segments >45 degrees {steep}; obstructed samples {blocked} [{string.Join(", ",blockers)}]");
            }
            var heights = new Dictionary<Vector2, float>();
            int seamErrors = 0;
            float maximum = 0;
            foreach (var filter in GameObject.Find("WORLD/Terrain").GetComponentsInChildren<MeshFilter>())
                foreach (var p in filter.sharedMesh.vertices)
                {
                    var key = new Vector2(p.x, p.z);
                    if (heights.TryGetValue(key, out var y))
                    {
                        float difference = Mathf.Abs(y - p.y);
                        maximum = Mathf.Max(maximum, difference);
                        if (difference > .001f)
                            seamErrors++;
                    }
                    else
                        heights.Add(key, p.y);
                }
            lines.Add(
                $"Terrain duplicate vertex mismatches={seamErrors}, maximum={maximum:F6} m; unique vertices={heights.Count}");
            int wrong = UnityEngine.Object.FindObjectsByType<TeleportationAnchor>().Count(
                a => a.interactionLayers.value != (1 << 31));
            lines.Add("Teleport interaction mask mismatches=" + wrong);
            var batches =
                UnityEngine.Object.FindObjectsByType<RegionalVegetation>().SelectMany(v => v.batches).ToArray();
            lines.Add("Instanced batches=" + batches.Length + "; unsupported instancing materials=" +
                      batches.SelectMany(b => b.materials)
                          .Distinct()
                          .Count(m => m == null || !m.enableInstancing || !m.shader.isSupported));
            File.WriteAllLines("Assets/HikingWorld/Reports/Geometry.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
    }
}
