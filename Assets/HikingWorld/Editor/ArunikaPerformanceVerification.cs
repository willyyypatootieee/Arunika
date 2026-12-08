using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;

namespace HikingWorld.Editor
{
    [InitializeOnLoad]
    public static class ArunikaPerformanceVerification
    {
        const string Key = "Arunika.PerformanceCapture";
        static HikingPerformanceCapture capture;
        static double deadline;
        [MenuItem("Tools/Arunika/Performance/Capture fixed-quality baseline (30 seconds)")]
        public static void FixedQuality()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(Key+".fixed", true);
            Run();
        }
        static ArunikaPerformanceVerification() { EditorApplication.playModeStateChanged += State; }

        [MenuItem("Tools/Arunika/Performance/Capture gameplay baseline (30 seconds)")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Exit Play Mode before starting baseline capture."); return; }
            SessionState.SetString(Key+".previousScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(Key, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/PGNew.unity");
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.isPlaying = true;
        }
        [MenuItem("Tools/Arunika/Performance/Capture current view (30 seconds)")]
        static void Current()
        {
            if (!EditorApplication.isPlaying) return;
            var probe = Object.FindAnyObjectByType<HikingPerformanceCapture>();
            if (probe == null) probe = new GameObject("Explicit performance capture").AddComponent<HikingPerformanceCapture>();
            probe.Begin("manual-current-view");
        }
        static void State(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 120;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick;
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Key+".previousScene", ""));
                SessionState.SetBool(Key, false);
                SessionState.SetBool(Key+".fixed", false);
            }
        }
        static void Tick()
        {
            if (capture == null)
            {
                var player = Object.FindAnyObjectByType<MountainPlayer>();
                if (player == null) { if (EditorApplication.timeSinceStartup > deadline) EditorApplication.isPlaying = false; return; }
                capture = player.gameObject.AddComponent<HikingPerformanceCapture>();
                WriteRendererInventory(player.ActiveCamera);
                bool fixedQuality = SessionState.GetBool(Key+".fixed", false);
                if (fixedQuality)
                {
                    var settings = player.GetComponent<HikingSettings>();
                    settings.adaptiveQuality = false;
                    settings.resolutionScale = .75f;
                    settings.Apply();
                }
                capture.Begin(fixedQuality ? "fixed-scale-075-stationary-editor" : "stationary-gameplay-editor-baseline");
            }
            if (capture.Finished || EditorApplication.timeSinceStartup > deadline)
                EditorApplication.isPlaying = false;
        }
        static void WriteRendererInventory(Camera camera)
        {
            if (camera == null) return;
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && (camera.cullingMask & (1 << r.gameObject.layer)) != 0 && GeometryUtility.TestPlanesAABB(planes, r.bounds)).ToArray();
            var text = new System.Text.StringBuilder("Frustum candidates, NOT measured draw calls; occlusion, LOD and shader passes not resolved. Runtime instanced vegetation excluded.\n");
            text.AppendLine("Candidates=" + renderers.Length);
            foreach (var group in renderers.GroupBy(r => r.sharedMaterial != null ? r.sharedMaterial.name : "no material").OrderByDescending(g => g.Count()).Take(30))
                text.AppendLine(group.Count() + " renderers | " + group.Key);
            System.IO.Directory.CreateDirectory("Logs/Performance");
            System.IO.File.WriteAllText("Logs/Performance/renderer-inventory.txt", text.ToString());
        }
    }
}
