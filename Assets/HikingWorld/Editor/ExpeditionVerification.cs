using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace HikingWorld.Editor
{
    public static class ExpeditionVerification
    {
        [MenuItem("Tools/Arunika/Testing/Verify expedition menu")]
        public static void Menu()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            var hud = p.GetComponent<HikingSettingsHUD>();
            var settings = p.GetComponent<HikingSettings>();
            var input = p.GetComponent<HikingInput>();
            var lines = new List<string> { DateTime.Now.ToString("s") + " " + p.ActiveMode };
            void Check(bool ok, string message) => lines.Add((ok ? "PASS " : "FAIL ") + message);
            Check(hud.ScreenName == "Title" && !hud.HasStarted && settings.IsOpen && Time.timeScale == 0 &&
                      input.blockGameplay,
                  "Title precedes gameplay and freezes simulation");
            hud.OpenSettings();
            Check(hud.ScreenName == "Settings" && GameObject.Find("Resolution").GetComponent<Slider>() != null,
                  "Settings reachable before starting");
            var pipeline = (UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            float scale = settings.resolutionScale, range = settings.vegetationRange, volume = settings.volume;
            bool shadows = settings.shadows;
            float originalRender = pipeline.renderScale, originalRange = RegionalVegetation.DistanceMultiplier;
            GameObject.Find("Resolution").GetComponent<Slider>().value = .7f;
            Check(pipeline.renderScale < originalRender, "Resolution slider changes runtime pipeline scale");
            GameObject.Find("Forest range").GetComponent<Slider>().value = .6f;
            Check(RegionalVegetation.DistanceMultiplier < originalRange, "Forest slider changes actual culling range");
            GameObject.Find("Sound").GetComponent<Slider>().value = .25f;
            Check(Mathf.Approximately(AudioListener.volume, .25f), "Audio slider changes listener volume");
            settings.shadows = false;
            settings.Apply();
            Check(pipeline.shadowDistance == 0, "Shadow toggle controls pipeline shadow range");
            settings.resolutionScale = scale;
            settings.vegetationRange = range;
            settings.volume = volume;
            settings.shadows = shadows;
            settings.Apply();
            hud.OpenPause();
            Check(hud.ScreenName == "Title" && input.blockGameplay, "Back to title keeps input blocked");
            GameObject.Find("Begin expedition").GetComponent<Button>().onClick.Invoke();
            Check(hud.HasStarted && hud.ScreenName == "Trail" && Time.timeScale == 1 && !input.blockGameplay,
                  "Begin releases pause and gameplay");
            hud.OpenPause();
            Check(hud.ScreenName == "Pause" && Time.timeScale == 0, "Pause menu freezes simulation");
            hud.OpenJournal();
            Check(GameObject.Find("Destination 20") != null && p.landmarks.Any(t => t.name == "Gua Embun"),
                  "Field guide exposes cave and destination list");
            hud.Begin();
            Check(!settings.IsOpen && Time.timeScale == 1, "Resume restores gameplay");
            Check(p.landmarks.Any(t => t.name == "Telaga Arunika"), "Large lake destination registered");
            lines.Add("Device=" + settings.DeviceLabel + "; frame target=" + settings.FrameTarget +
                      "; total wildlife=" +
                      UnityEngine.Object
                          .FindObjectsByType<WildlifeAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                          .Length);
            File.WriteAllLines("Assets/HikingWorld/Reports/ExpeditionRuntime.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
        [MenuItem("Tools/Arunika/Testing/Audit expedition crossing")]
        public static void Crossing()
        {
            Physics.SyncTransforms();
            var lines = new List<string> { DateTime.Now.ToString("s") };
            var start = new Vector3(305, 183.22f, 560);
            var end = new Vector3(272.19f, 189.70f, 591.88f);
            int ground = 0, blocked = 0;
            for (int i = 0; i <= 184; i++)
            {
                var p = Vector3.Lerp(start, end, i / 184f);
                if (Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out var hit, 1.2f, 1 << 8,
                                    QueryTriggerInteraction.Ignore))
                    ground++;
                if (Physics
                        .OverlapCapsule(p + Vector3.up * .48f, p + Vector3.up * 1.65f, .26f, ~0,
                                        QueryTriggerInteraction.Ignore)
                        .Any(c => !(c is CharacterController)))
                    blocked++;
            }
            lines.Add($"Crossing samples at 25cm: grounded={ground}/185; blocked={blocked}");
            foreach (var f in GameObject.Find("WORLD/Water").GetComponentsInChildren<MeshFilter>())
            {
                var b = f.sharedMesh.bounds;
                lines.Add($"{f.name}: {f.sharedMesh.triangles.Length/3} triangles, bounds={b}");
            }
            File.WriteAllLines("Assets/HikingWorld/Reports/ExpeditionCrossing.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
        [MenuItem("Tools/Arunika/Testing/Capture expedition lake")]
        public static void Capture()
        {
            var go = new GameObject("Temporary expedition camera", typeof(Camera));
            var camera = go.GetComponent<Camera>();
            camera.farClipPlane = 3000;
            camera.fieldOfView = 60;
            var rt = new RenderTexture(1280, 800, 24);
            var previous = RenderTexture.active;
            try
            {
                camera.transform.position = new Vector3(390, 257, 503);
                camera.transform.LookAt(new Vector3(288, 184, 576));
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                image.Apply();
                File.WriteAllBytes("Assets/Screenshots/Noon/Telaga Arunika.png", image.EncodeToPNG());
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
