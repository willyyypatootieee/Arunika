using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HikingWorld.Editor
{
    public static partial class NoonMountainRevision
    {
        [MenuItem("Tools/Arunika/Testing/Capture living expedition")]
        public static void CaptureLiving()
        {
            Initialize();
            var positions = new List<Vector3>();
            var targets = new List<Vector3>();
            var names = new List<string>();
            void Add(string name, Vector3 p, Vector3 target)
            {
                names.Add(name);
                positions.Add(p);
                targets.Add(target);
            }
            Add("Senter table", new Vector3(-44, 12, -98), new Vector3(-43, 11, -96));
            Add("Basecamp animals", new Vector3(-66, 15, -115), new Vector3(-50, 11, -96));
            Add("Gua Embun approach", new Vector3(-310, 26, -123), new Vector3(-310, 28, -101));
            Add("Gua Embun landscape", new Vector3(-275, 77, -148), new Vector3(-310, 29, -82));
            Add("Mixed forest lake", new Vector3(350, 265, 520), LakeCenter);
            foreach (string name in new[] { "Telaga Damar", "Telaga Senja", "Gua Damar" })
            {
                var t = player.landmarks.First(l => l.name == name);
                Add(name, t.position + new Vector3(14, 13, -20), t.position + new Vector3(-10, 0, 8));
                Add(name + " walking", t.position + Vector3.up * 1.65f,
                    t.position + (name.Contains("Gua") ? new Vector3(0, 2, 12) : new Vector3(-20, -1, 2)));
            }
            Directory.CreateDirectory("Assets/Screenshots/LivingExpedition");
            var go = new GameObject("Temporary living expedition review", typeof(Camera));
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = 65;
            camera.farClipPlane = 3500;
            try
            {
                for (int i = 0; i < names.Count; i++)
                {
                    camera.transform.position = positions[i];
                    camera.transform.LookAt(targets[i]);
                    var rt = new RenderTexture(1280, 800, 24);
                    var previous = RenderTexture.active;
                    camera.targetTexture = rt;
                    try
                    {
                        camera.Render();
                        RenderTexture.active = rt;
                        var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                        image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
                        image.Apply();
                        File.WriteAllBytes("Assets/Screenshots/LivingExpedition/" + names[i] + ".png",
                                           image.EncodeToPNG());
                        Object.DestroyImmediate(image);
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                        camera.targetTexture = null;
                        Object.DestroyImmediate(rt);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
        [MenuItem("Tools/Arunika/Testing/Audit living expedition")]
        public static void AuditLiving()
        {
            Initialize();
            Physics.SyncTransforms();
            var lines = new List<string> { DateTime.Now.ToString("s") };
            void Check(bool ok, string text) => lines.Add((ok ? "PASS " : "FAIL ") + text);
            var animals =
                Object.FindObjectsByType<WildlifeAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (string kind in new[] { "Deer", "Chicken", "Dog", "Kitty", "Horse" })
            {
                var matches = animals.Where(a => a.name.StartsWith(kind)).ToArray();
                Check(matches.Length > 0,
                      kind + " " + matches.Length + " / animated=" +
                          matches.Count(a => a.animator != null && a.animator.runtimeAnimatorController != null));
            }
            Check(!animals.Any(a => a.name.Contains("Tiger") || a.name.Contains("Pinguin")),
                  "No tiger or penguin wildlife placed");
            var senter = Object.FindObjectsByType<HikingInteractable>().SingleOrDefault(i => i.hotbarItem);
            Check(senter != null && senter.lamp != null && !senter.lamp.enabled,
                  "Senter table object with initially disabled spotlight");
            Check(player.GetComponent<HikingHotbar>() != null, "Player hotbar wired");
            var table = GameObject.Find("Equipment table").GetComponent<Renderer>().bounds;
            if (senter != null)
            {
                var b = senter.GetComponent<Collider>().bounds;
                Check(b.min.y >= table.max.y && b.min.y - table.max.y < .08f &&
                          table.Contains(new Vector3(b.center.x, table.center.y, b.center.z)),
                      "Senter supported on table; gap " + (b.min.y - table.max.y).ToString("F3"));
            }
            foreach (string name in new[] { "Telaga Damar", "Telaga Senja", "Gua Damar" })
                Check(player.landmarks.Any(t => t.name == name), name + " destination wired");
            // Sample standing-player capsules through both cave centerlines, not merely their topmost roofs.
            foreach (string cave in new[] { "Gua Embun", "Gua Damar" })
            {
                int blocked = 0, supported = 0;
                var arrival = player.landmarks.First(t => t.name == cave).position;
                int length = cave == "Gua Embun" ? 48 : 15;
                for (int i = 0; i < length; i++)
                {
                    float z = cave == "Gua Embun" ? -105 + i : arrival.z + i;
                    float x = cave == "Gua Embun" ? -310 + Mathf.Sin(i / 48f * Mathf.PI * 2) * 6 : arrival.x;
                    float y = cave == "Gua Embun" ? 23.82f + Mathf.Sin(i / 48f * Mathf.PI) * 1.4f : arrival.y;
                    var p = new Vector3(x, y, z);
                    if (Physics.Raycast(p + Vector3.up * .65f, Vector3.down, out var hit, 2, ~0,
                                        QueryTriggerInteraction.Ignore))
                    {
                        p.y = hit.point.y;
                        supported++;
                    }
                    var overlaps = Physics
                                       .OverlapCapsule(p + Vector3.up * .37f, p + Vector3.up * 1.4f, .28f, ~0,
                                                       QueryTriggerInteraction.Ignore)
                                       .Where(c => c.GetComponentInParent<MountainPlayer>() == null)
                                       .ToArray();
                    if (overlaps.Length > 0 && overlaps.All(c => c.name.Contains("Crouch passage")))
                    {
                        var low = Physics.OverlapCapsule(p + Vector3.up * .33f, p + Vector3.up * .75f, .28f, ~0,
                                                         QueryTriggerInteraction.Ignore);
                        if (low.Length == 0)
                        {
                            lines.Add("PASS " + cave + " intentional crouch section " + i + " has crouching clearance");
                            overlaps = Array.Empty<Collider>();
                        }
                    }
                    if (overlaps.Length > 0)
                    {
                        blocked++;
                        lines.Add("BLOCK " + cave + " " + i + " " + string.Join(",", overlaps.Select(c => c.name)));
                    }
                }
                Check(blocked == 0 && supported == length,
                      cave + " standing samples " + supported + "/" + length + " supported, " + blocked + " blocked");
            }
            var bad = Object.FindObjectsByType<RegionalVegetation>().Count(
                r => r.batches != null && r.batches.Any(b => b.materials.Any(m => m == null || !m.enableInstancing)));
            Check(bad == 0, "Vegetation instancing materials valid: invalid regions " + bad);
            File.WriteAllLines(Folder + "/Reports/LivingAudit.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
        [MenuItem("Tools/Arunika/Testing/Living runtime probe")]
        public static void LivingProbe()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required.");
            Application.runInBackground = true;
            var p = Object.FindAnyObjectByType<MountainPlayer>();
            if (p.GetComponent<LivingExpeditionProbe>() == null)
                p.gameObject.AddComponent<LivingExpeditionProbe>();
        }
        [MenuItem("Tools/Arunika/Testing/Living XR preview")]
        public static void LivingXRPreview()
        {
            Initialize();
            SessionState.SetInt("Arunika.LivingPreviousMode", (int)player.mode);
            player.mode = MountainPlayer.TestingMode.XRSimulator;
        }
        [MenuItem("Tools/Arunika/Testing/Restore living preview mode")]
        public static void RestoreLivingPreview()
        {
            Initialize();
            player.mode = (MountainPlayer.TestingMode)SessionState.GetInt("Arunika.LivingPreviousMode", 0);
            player.GetComponent<HikingInput>().previewTouchControls = false;
            EditorUtility.SetDirty(player);
            Save("Restore testing mode");
        }
    }
}
