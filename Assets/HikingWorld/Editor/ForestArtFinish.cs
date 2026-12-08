using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HikingWorld.Editor
{
    public static class ForestArtFinish
    {
        [MenuItem("Tools/Arunika/Art/11 Wire expedition and tree grips")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/PGNew.unity")
                throw new InvalidOperationException("PGNew Edit Mode required.");
            foreach (var action in UnityEngine.Object.FindObjectsByType<HikingAction>())
            {
                if (action.name.StartsWith("Cave expedition marker"))
                {
                    var challenge =
                        action.GetComponent<CaveExpedition>() ?? action.gameObject.AddComponent<CaveExpedition>();
                    challenge.checkpoint = int.Parse(action.name.Last().ToString());
                }
                if (action.name == "Trail guardian tree")
                {
                    var collider = action.GetComponent<BoxCollider>();
                    collider.center = Vector3.up * (1.5f / action.transform.lossyScale.y);
                    collider.size = new Vector3(.6f / action.transform.lossyScale.x, 3 / action.transform.lossyScale.y,
                                                .6f / action.transform.lossyScale.z);
                    action.title = "Mountain tree · bark grip";
                    action.hint = "hold / inspect";
                }
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        [MenuItem("Tools/Arunika/Art/Capture gameplay HUD")]
        public static void CaptureGame()
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Play Mode required.");
            ScreenCapture.CaptureScreenshot("Assets/Screenshots/Arunika/GameplayHUD.png");
        }
    }
}
