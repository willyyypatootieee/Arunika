using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld.Editor
{
    public static class NoonRevisionVerification
    {
        [MenuItem("Tools/Arunika/Testing/Verify noon runtime")]
        public static void Runtime()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required.");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            var clock = p.GetComponent<HikingClock>();
            var settings = p.GetComponent<HikingSettings>();
            var lines = new List<string> { DateTime.Now.ToString("s") + " " + p.ActiveMode };
            void Check(bool ok, string text) => lines.Add((ok ? "PASS " : "FAIL ") + text);
            Check(clock != null && clock.Display == "13:00 WIB", "Clock starts at 13:00 WIB");
            Check(clock != null && clock.sun != null && clock.sun.transform.eulerAngles.x > 65, "High noon sun");
            var button = GameObject.Find("Settings toggle").GetComponent<Button>();
            button.onClick.Invoke();
            Check(settings.IsOpen && p.GetComponent<HikingInput>().blockGameplay,
                  "Settings opens and blocks shared gameplay input");
            Check(GameObject.Find("Resolution").GetComponent<Slider>() != null, "Resolution slider built");
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            float previousScale = settings.resolutionScale;
            settings.resolutionScale = .75f;
            settings.Apply();
            Check(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null &&
                      UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name.Contains("runtime"),
                  "Settings use runtime pipeline clone");
            settings.resolutionScale = previousScale;
            settings.Apply();
            button.onClick.Invoke();
            Check(!settings.IsOpen && !p.GetComponent<HikingInput>().blockGameplay,
                  "Closing restores shared gameplay input");
            Check(p.landmarks.Any(t => t.name == "Canopy Bridge"), "Bridge is a reachable journal destination");
            Check(UnityEngine.Object.FindObjectsByType<WildlifeHabitat>().Length == 8,
                  "Eight distance-activated wildlife habitats");
            File.WriteAllLines("Assets/HikingWorld/Reports/NoonRuntime.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
        [MenuItem("Tools/Arunika/Testing/Show settings review")]
        public static void ShowSettings()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required.");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            if (!p.GetComponent<HikingSettings>().IsOpen)
                p.GetComponent<HikingSettingsHUD>().Toggle();
        }
        [MenuItem("Tools/Arunika/Testing/Audit noon revision")]
        public static void Audit()
        {
            var lines = new List<string> { DateTime.Now.ToString("s") };
            foreach (string name in new[] { "Arunika/Alpine Water", "Arunika/Alpine Ground", "Arunika/Vegetation",
                                            "Arunika/Mountain Cloud Sky" })
            {
                var shader = Shader.Find(name);
                lines.Add(
                    $"{name}: supported={shader != null && shader.isSupported}; errors={(shader != null ? ShaderUtil.GetShaderMessages(shader).Count(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) : -1)}");
            }
            var bridge = GameObject.Find("Canopy bridge");
            if (bridge != null)
            {
                var decks = bridge.GetComponentsInChildren<BoxCollider>()
                                .Where(c => c.name.Contains("walkable deck"))
                                .OrderBy(c => c.name)
                                .ToArray();
                lines.Add($"Bridge walkable deck colliders={decks.Length}");
                int covered = 0, blocked = 0;
                foreach (var c in decks)
                {
                    var p = c.transform.position + Vector3.up * .15f;
                    if (Physics.Raycast(p + Vector3.up, Vector3.down, out var hit, 2, 1 << 8) && hit.collider == c)
                        covered++;
                    if (Physics.CheckCapsule(p + Vector3.up * .5f, p + Vector3.up * 1.65f, .27f, ~0,
                                             QueryTriggerInteraction.Ignore))
                        blocked++;
                }
                lines.Add($"Bridge grounded samples={covered}/{decks.Length}; blocked center samples={blocked}");
            }
            File.WriteAllLines("Assets/HikingWorld/Reports/NoonAudit.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
        [MenuItem("Tools/Arunika/Testing/Capture noon review")]
        public static void Capture()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Edit Mode required.");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            var go = new GameObject("Temporary noon review", typeof(Camera));
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = 65;
            camera.farClipPlane = 5000;
            Directory.CreateDirectory("Assets/Screenshots/Noon");
            try
            {
                foreach (string name in new[] { "Basecamp", "Pos2", "Pos3", "Lake", "Waterfall", "Tarn",
                                                "Canopy Bridge", "Summit" })
                {
                    var marker = p.landmarks.FirstOrDefault(t => t.name == name);
                    if (marker == null)
                        continue;
                    camera.transform.position = marker.position + Vector3.up * 1.8f;
                    var target = marker.position + new Vector3(12, 3, 40);
                    if (name == "Lake")
                        target = new Vector3(94, 8, -85);
                    if (name == "Waterfall")
                    {
                        camera.transform.position = new Vector3(55, 55, -53);
                        target = new Vector3(20, 44, 0);
                    }
                    if (name == "Tarn")
                    {
                        camera.transform.position += new Vector3(6, 12, 5);
                        target = new Vector3(106, 96, 112);
                    }
                    if (name == "Summit")
                        target = marker.position + new Vector3(0, -180, -900);
                    if (name == "Canopy Bridge")
                        target = GameObject.Find("Canopy bridge")
                                     .GetComponentsInChildren<MeshRenderer>()
                                     .First(r => r.name.Contains("walkable deck"))
                                     .bounds.center +
                                 new Vector3(0, 1, 0);
                    camera.transform.LookAt(target);
                    Capture(camera, "Assets/Screenshots/Noon/" + name + ".png");
                }
                camera.transform.position = new Vector3(700, 950, -950);
                camera.transform.LookAt(new Vector3(0, 220, 600));
                Capture(camera, "Assets/Screenshots/Noon/Overview.png");
                var basecamp = p.landmarks.First(t => t.name == "Basecamp").position;
                var trees =
                    UnityEngine.Object.FindObjectsByType<RegionalVegetation>()
                        .Where(r => !r.groundCover)
                        .SelectMany(
                            r => r.batches.Where(b => b.level == 0)
                                     .SelectMany(b => b.matrices.Select(
                                                     m => new { p = (Vector3)m.GetColumn(3),
                                                                height = b.mesh.bounds.size.y * m.lossyScale.y })))
                        .OrderBy(t => (t.p - basecamp).sqrMagnitude)
                        .First();
                camera.transform.position = trees.p + new Vector3(0, 1.8f, -9);
                camera.transform.LookAt(trees.p + Vector3.up * trees.height * .55f);
                Capture(camera, "Assets/Screenshots/Noon/Tree closeup.png");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
        static void Capture(Camera camera, string path)
        {
            var rt = new RenderTexture(1280, 800, 24);
            camera.targetTexture = rt;
            var previous = RenderTexture.active;
            try
            {
                camera.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
