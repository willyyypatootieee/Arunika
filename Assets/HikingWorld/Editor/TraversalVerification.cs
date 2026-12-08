using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HikingWorld.Editor
{
    public static class TraversalVerification
    {
        [MenuItem("Tools/Arunika/Testing/Touch preview on")]
        public static void TouchOn()
        {
            Touch(true);
        }
        [MenuItem("Tools/Arunika/Testing/Touch preview off")]
        public static void TouchOff()
        {
            Touch(false);
        }
        static void Touch(bool enabled)
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Edit Mode required");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            p.GetComponent<HikingInput>().previewTouchControls = enabled;
            EditorUtility.SetDirty(p.GetComponent<HikingInput>());
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(p.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(p.gameObject.scene);
        }
        [MenuItem("Tools/Arunika/Testing/Verify touch UI")]
        public static void TouchUI()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            UnityEngine.Object.FindAnyObjectByType<MountainPlayer>().gameObject.AddComponent<TouchUIProbe>();
        }
        [MenuItem("Tools/Arunika/Testing/Verify new traversal")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required");
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            if (p.GetComponent<TraversalProbe>() == null)
                p.gameObject.AddComponent<TraversalProbe>();
        }
        [MenuItem("Tools/Arunika/Testing/Inspect traversal wiring")]
        public static void Inspect()
        {
            var p = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            var xr = p.GetComponent<XRHikingTraversal>();
            var lines = new System.Collections.Generic.List<string> {
                "Revision exists: " + (GameObject.Find("Mountain Traversal Revision") != null),
                "Input wired: " + (p.GetComponent<HikingInput>() != null),
                "Touch HUD wired: " + (p.GetComponent<HikingTouchHUD>() != null),
                "XR refs: " + (xr != null && xr.origin != null && xr.transformer != null && xr.controller != null),
                "Pushables: " + UnityEngine.Object.FindObjectsByType<HikingPushable>().Length,
                "Cave checkpoints: " + UnityEngine.Object.FindObjectsByType<CaveExpedition>().Length
            };
            foreach (var shaderPath in new[] { "Vegetation", "AlpineWater", "MountainSky" })
            {
                var shader =
                    AssetDatabase.LoadAssetAtPath<Shader>("Assets/HikingWorld/Shaders/" + shaderPath + ".shader");
                lines.Add(shaderPath + " shader supported=" + (shader != null && shader.isSupported) + " errors=" +
                          (shader != null
                               ? ShaderUtil.GetShaderMessages(shader).Count(
                                     m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                               : -1));
            }
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>().Where(
                         t => t.name == "Gua Embun" || t.name == "Gua Embun · winding cavern"))
                lines.Add(t.name + " " + t.position);
            File.WriteAllLines("Assets/HikingWorld/Reports/TraversalWiring.txt", lines);
            Debug.Log(string.Join("\n", lines));
        }
        [MenuItem("Tools/Arunika/Testing/Audit cave geometry")]
        public static void CaveAudit()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<MountainPlayer>();
            var entry = player.landmarks.First(t => t.name == "Gua Embun").position;
            var lines = new System.Collections.Generic.List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                if (r.bounds.SqrDistance(entry) > 225)
                    continue;
                lines.Add(r.name + " parent=" + r.transform.parent?.name + " pos=" + r.transform.position +
                          " bounds=" + r.bounds);
            }
            for (int i = -10; i < 48; i += 2)
            {
                float x = Mathf.Sin(Mathf.Clamp01(i / 48f) * Mathf.PI * 2) * 6;
                Vector3 p = entry + new Vector3(x, 1, i);
                foreach (var c in Physics.OverlapSphere(p, .25f, ~0, QueryTriggerInteraction.Ignore))
                    lines.Add("BLOCK " + i + " " + c.name + " parent=" + c.transform.parent?.name);
            }
            File.WriteAllLines("Assets/HikingWorld/Reports/CaveAudit.txt", lines);
        }
    }
}
