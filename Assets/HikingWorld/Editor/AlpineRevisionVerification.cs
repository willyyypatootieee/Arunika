using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HikingWorld.Editor
{
    public static class AlpineRevisionVerification
    {
        [MenuItem("Tools/Arunika/Testing/Focus game review")]
        public static void FocusGame()
        {
            EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        }
        [MenuItem("Tools/Arunika/Testing/Audit alpine revision")]
        public static void Audit()
        {
            var lines = new List<string>();
            int bad = 0, grounded = 0, floating = 0;
            float maximum = 0;
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionalVegetation>())
                foreach (var batch in region.batches)
                {
                    if (batch.matrices.Length > 1024 || batch.mesh == null ||
                        batch.materials.Any(m => m == null || !m.shader.isSupported))
                        bad++;
                    if (batch.level != 0)
                        continue;
                    for (int i = 0; i < batch.matrices.Length; i += 31)
                    {
                        var matrix = batch.matrices[i];
                        Vector3 p = matrix.GetColumn(3);
                        if (!Physics.Raycast(p + Vector3.up * 80, Vector3.down, out var hit, 160, 1 << 8,
                                             QueryTriggerInteraction.Ignore))
                            continue;
                        float gap = p.y - hit.point.y;
                        maximum = Mathf.Max(maximum, Mathf.Abs(gap));
                        grounded++;
                        if (Mathf.Abs(gap) > 1.2f)
                            floating++;
                    }
                }
            lines.Add(
                $"Invalid batches: {bad}; sampled roots: {grounded}; roots >1.2 m from surface: {floating}; maximum {maximum:F2} m");
            foreach (string shader in new[] { "Arunika/Vegetation", "Arunika/Alpine Ground" })
            {
                var s = Shader.Find(shader);
                lines.Add(
                    $"{shader}: supported={s!=null&&s.isSupported}; errors={(s!=null?ShaderUtil.GetShaderMessages(s).Count(m=>m.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error):-1)}");
            }
            var player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            lines.Add("Debug HUD wired=" + (player.GetComponent<HikingDebugHUD>() != null));
            File.WriteAllLines("Assets/HikingWorld/Reports/AlpineAudit.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
        [MenuItem("Tools/Arunika/Testing/Verify debug HUD")]
        public static void DebugHUD()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            var hud = UnityEngine.Object.FindAnyObjectByType<HikingDebugHUD>();
            var lines = new List<string>();
            void Check(bool ok, string name)
            {
                lines.Add((ok ? "PASS " : "FAIL ") + name);
            }
            Check(hud != null, "Debug HUD exists");
            if (hud != null)
            {
                Check(hud.FramesPerSecond > 0 && hud.FrameTime95 > 0, "Measured FPS and p95 frame time");
                Check(!string.IsNullOrEmpty(hud.Snapshot) && hud.Snapshot.Contains("grounded"),
                      "Movement and grounding snapshot");
                bool before = hud.visible;
                var button = GameObject.Find("Debug toggle").GetComponent<Button>();
                button.onClick.Invoke();
                Check(hud.visible != before, "UGUI debug toggle opens/closes panel");
                HikingDebugHUD.Record("Verification action");
                hud.visible = true;
                File.WriteAllText("Assets/HikingWorld/Reports/DebugHUDSnapshot.txt", hud.Snapshot);
            }
            File.WriteAllLines("Assets/HikingWorld/Reports/DebugHUDVerification.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
    }
}
