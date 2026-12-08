using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static class SunriseVerification
    {
        static List<string> lines;
        static MountainPlayer player;
        static HikingExpedition expedition;
        static HikingClock clock;
        static double deadline;
        static float startHour;
        static int stage;
        static void Check(bool ok, string text)
        {
            lines.Add((ok ? "PASS " : "FAIL ") + text);
        }
        [MenuItem("Tools/Arunika/Testing/Verify sunrise expedition")]
        public static void Verify()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Fresh Play Mode required.");
            EditorApplication.update -= Tick;
            player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            expedition = player.GetComponent<HikingExpedition>();
            clock = player.GetComponent<HikingClock>();
            lines = new List<string> { DateTime.Now.ToString("s") };
            Check(Mathf.Abs(clock.Hour - 23) < .02f && clock.Day == 1,
                  "New expedition begins at 23:00 WIB (11 PM) on day 1");
            Check(Time.timeScale == 0, "Title pauses clock and objectives");
            Check(!expedition.Prepared && !expedition.SunriseSeen && !expedition.SummitReached,
                  "Objectives begin incomplete");
            player.GetComponent<HikingSettingsHUD>().Begin();
            var items = UnityEngine.Object.FindObjectsByType<HikingInteractable>(FindObjectsSortMode.None);
            items.First(i => i.description == "Water bottle").Activate();
            var torch = items.First(i => i.description == "Flashlight");
            if (!torch.IsOn)
                torch.Activate();
            Check(expedition.Prepared && torch.lamp.enabled, "Bottle and functional torch complete preparation");
            var tasks = UnityEngine.Object.FindObjectsByType<ExpeditionTask>(FindObjectsInactive.Include,
                                                                             FindObjectsSortMode.None);
            var first = tasks.First(t => t.kind == ExpeditionTask.Kind.Litter);
            first.Use();
            first.Use();
            Check(expedition.LitterCount == 1 && !first.gameObject.activeSelf, "Litter packs out once and disappears");
            foreach (var t in tasks.Where(t => t.kind == ExpeditionTask.Kind.Litter && t != first))
                t.Use();
            Check(expedition.LitterCount == 5, "All five cleanup locations complete");
            foreach (var t in tasks.Where(t => t.kind == ExpeditionTask.Kind.Bridge))
                t.Use();
            Check(expedition.BridgeSurveyed, "Both bridge anchorage inspections complete survey");
            foreach (var t in tasks.Where(t => t.kind == ExpeditionTask.Kind.Wildlife).Take(3))
                t.Use();
            Check(expedition.WildlifeCount == 3, "Three distinct wildlife observations recorded");
            tasks.First(t => t.kind == ExpeditionTask.Kind.Cave).Use();
            Check(expedition.CaveVisited, "Cave field note completes");
            Check(clock.NightAmount > .95f && clock.sun.intensity < .3f,
                  "Expedition starts at night with low-intensity moonlight");
            player.Travel(Array.FindIndex(player.landmarks, t => t.name == "Basecamp"));
            stage = 0;
            deadline = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Tick;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }
            if (EditorApplication.timeSinceStartup < deadline)
                return;
            if (stage == 0)
            {
                Check(UnityEngine.Object.FindObjectsByType<TrailNightLight>(FindObjectsSortMode.None)
                          .Any(n => n.lamp.enabled),
                      "Nearby campsite lantern activates at night");
                expedition.RestUntil(4.75f);
                Check(clock.Day == 2 && Mathf.Abs(clock.Hour - 4.75f) < .02f,
                      "Overnight rest advances to next day 04:45");
                expedition.RestUntil(5.75f);
                Check(clock.Day == 2, "Waiting for dawn remains on the same day");
                player.Travel(Array.FindIndex(player.landmarks, t => t.name == "Sunrise Spur"));
                player.desktopRig.transform.rotation = Quaternion.Euler(0, 90, 0);
                player.desktopCamera.transform.localRotation = Quaternion.identity;
                // Keep mouse-look from overwriting the test orientation.
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                startHour = clock.Hour;
                stage = 1;
                deadline = EditorApplication.timeSinceStartup + 16;
            }
            else if (stage == 1)
            {
                Check(clock.Hour > startHour, "Simulation clock advances during gameplay");
                Check(expedition.SunriseSeen, "Ten seconds watching eastern dawn completes sunrise objective");
                player.Travel(Array.FindIndex(player.landmarks, t => t.name == "Summit"));
                stage = 2;
                deadline = EditorApplication.timeSinceStartup + 2;
            }
            else
            {
                Check(expedition.SummitReached, "Summit completes only after sunrise");
                foreach (string path in new[] { "MountainSky", "AlpineGround", "AlpineWater", "Vegetation",
                                                "FacetedLandscape" })
                {
                    var shader =
                        AssetDatabase.LoadAssetAtPath<Shader>("Assets/HikingWorld/Shaders/" + path + ".shader");
                    Check(shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader),
                          path + " supported with no shader errors");
                }
                File.WriteAllLines("Assets/HikingWorld/Reports/SunriseRuntime.txt", lines);
                Debug.Log(string.Join("\n", lines));
                EditorApplication.update -= Tick;
            }
        }
        [MenuItem("Tools/Arunika/Testing/Capture moonlit camp")]
        public static void NightCapture()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            p.GetComponent<HikingSettingsHUD>().Begin();
            p.GetComponent<HikingClock>().AdvanceToHour(23);
            var marker = p.landmarks.First(t => t.name == "Basecamp");
            p.Travel(Array.FindIndex(p.landmarks, t => t.name == "Basecamp"));
            foreach (var light in UnityEngine.Object.FindObjectsByType<TrailNightLight>())
                light.lamp.enabled = (light.transform.position - p.Position).sqrMagnitude <
                                     light.activationDistance * light.activationDistance;
            Capture("MoonlitCamp", marker.position + new Vector3(-9, 3, -10), marker.position + new Vector3(4, 2, 3));
            Vector3 direction = Shader.GetGlobalVector("_ArunikaMoonDirection");
            Capture("ArunikaMoon", marker.position + Vector3.up * 2,
                    marker.position + Vector3.up * 2 + direction * 100);
        }
        [MenuItem("Tools/Arunika/Testing/Show sunrise task menu")]
        public static void Tasks()
        {
            UnityEngine.Object.FindAnyObjectByType<HikingSettingsHUD>().OpenObjectives();
        }
        static void Capture(string name, Vector3 position, Vector3 target)
        {
            var go = new GameObject("Temporary night review", typeof(Camera));
            var cam = go.GetComponent<Camera>();
            cam.transform.position = position;
            cam.transform.LookAt(target);
            cam.farClipPlane = 3000;
            var rt = new RenderTexture(1280, 800, 24);
            var previous = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                image.Apply();
                File.WriteAllBytes("Assets/Screenshots/" + name + ".png", image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
