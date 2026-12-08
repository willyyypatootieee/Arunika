using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HikingWorld.Editor
{
    public static class EquipmentPolishVerification
    {
        [MenuItem("Tools/Arunika/Repair/Inspect physical equipment geometry")]
        public static void Inspect()
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/PGNew.unity");
            bool opened = !scene.isLoaded;
            if (opened) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/PGNew.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            var text = new System.Text.StringBuilder();
            foreach (var item in Object.FindObjectsByType<HikingInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (item.description != "Senter" && item.description != "Lantern" && item.GetComponent<HikingAnimatedEquipment>() == null) continue;
                text.AppendLine(item.name + " " + item.description + " scale=" + item.transform.localScale);
                foreach (var t in item.GetComponentsInChildren<Transform>(true))
                    if (t.GetComponent<Renderer>() != null) text.AppendLine("  " + t.name + " scale=" + t.localScale + " angles=" + t.localEulerAngles);
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FBX/book.glb");
            var book = Object.Instantiate(source);
            var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/FBX/book.glb").OfType<AnimationClip>().ToArray();
            foreach (float time in new[] { 0f, 4.9f, 7.4f })
            {
                foreach (var clip in clips) clip.SampleAnimation(book, time);
                foreach (var r in book.GetComponentsInChildren<Renderer>())
                {
                    text.AppendLine("BOOK " + time + " " + r.name + " center=" + book.transform.InverseTransformPoint(r.bounds.center) + " size=" + r.bounds.size + " material=" + r.sharedMaterial.name);
                    if (r is SkinnedMeshRenderer skin)
                    {
                        var mesh = new Mesh(); skin.BakeMesh(mesh); mesh.RecalculateBounds();
                        text.AppendLine("BAKED " + r.name + " center=" + book.transform.InverseTransformPoint(r.transform.TransformPoint(mesh.bounds.center)) + " size=" + mesh.bounds.size);
                        Object.DestroyImmediate(mesh);
                    }
                }
            }
            Object.DestroyImmediate(book);
            File.WriteAllText("Logs/equipment-polish-inspection.txt", text.ToString());
            if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
        }
    }
}
