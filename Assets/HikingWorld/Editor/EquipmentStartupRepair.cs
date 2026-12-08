using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;

namespace HikingWorld.Editor
{
    public static class EquipmentStartupRepair
    {
        [MenuItem("Tools/Arunika/Repair/Inspect equipment assets")]
        public static void Inspect()
        {
            foreach (string name in new[] { "scroll_map", "book", "hiking_backpack", "obor" })
            {
                string path = "Assets/FBX/" + name + ".glb";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
                Debug.Log("EQUIPMENT ASSET " + name + " prefab=" + (prefab != null) + " clips=" +
                    string.Join(", ", clips.Select(c => c.name + " (" + c.length + "s)")));
            }
        }

        [MenuItem("Tools/Arunika/Repair/Install animated equipment and startup defaults")]
        public static void Install()
        {
            // Preserve unrelated open scenes, including any unsaved user work.
            var previous = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/PGNew.unity");
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene("Assets/Scenes/PGNew.unity", OpenSceneMode.Additive);
            if (scene.isDirty)
                throw new System.InvalidOperationException("Save PGNew's pending changes before installing equipment.");
            SceneManager.SetActiveScene(scene);
            try
            {
                var items = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HikingInteractable>(true)).ToArray();
                var anchor = items.First(i => i.description == "Senter").transform.position;
                Add(scene, "Animated scroll map", "scroll_map", HikingAnimatedEquipment.EquipmentKind.ScrollMap,
                    anchor + new Vector3(.5f, .05f, 0), .48f);
                Add(scene, "Animated menu book", "book", HikingAnimatedEquipment.EquipmentKind.MenuBook,
                    anchor + new Vector3(-.5f, .05f, 0), .32f);
                Add(scene, "Obor", "obor", HikingAnimatedEquipment.EquipmentKind.Torch,
                    anchor + new Vector3(.85f, .1f, .15f), .7f);
                var backpack = items.FirstOrDefault(i => i.description == "Backpack");
                if (backpack != null && backpack.GetComponent<HikingAnimatedEquipment>() == null)
                {
                    // Keep the original inventory object and physics; replace only its visible mesh.
                    foreach (var renderer in backpack.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                    AttachModel(backpack.gameObject, "hiking_backpack", HikingAnimatedEquipment.EquipmentKind.Backpack, .65f);
                }
                foreach (var equipment in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<HikingAnimatedEquipment>(true)))
                    ConfigureClips(equipment);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                // Explicit runtime loading prevents an unsupported XR loader from blocking the first scene.
                var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
                if (xr != null)
                {
                    xr.InitManagerOnStart = false;
                    EditorUtility.SetDirty(xr);
                }
                // Keep Vulkan first for OpenXR; ordinary phones can fall back to GLES3.
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                    new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
                AssetDatabase.SaveAssets();
                Debug.Log("ARUNIKA REPAIR installed animated equipment; Android explicit XR startup and GLES3 fallback saved.");
            }
            finally
            {
                if (previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void Add(Scene scene, string name, string asset, HikingAnimatedEquipment.EquipmentKind kind,
            Vector3 position, float size)
        {
            if (scene.GetRootGameObjects().Any(g => g.name == name)) return;
            var root = new GameObject(name);
            root.transform.position = position;
            var body = root.AddComponent<Rigidbody>();
            body.mass = .5f;
            var collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(size, .12f, size * .6f);
            var item = root.AddComponent<HikingInteractable>();
            item.description = kind == HikingAnimatedEquipment.EquipmentKind.Torch ? "Obor" : name;
            item.hotbarItem = true;
            var equipment = AttachModel(root, asset, kind, size);
            if (kind == HikingAnimatedEquipment.EquipmentKind.Torch)
            {
                var light = new GameObject("Obor warm light").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = Vector3.up * size * .4f;
                light.type = LightType.Point;
                light.color = new Color(1, .47f, .13f);
                light.range = 7;
                light.intensity = 2;
                light.shadows = LightShadows.None;
                light.enabled = false;
                item.lamp = light;
            }
        }

        static HikingAnimatedEquipment AttachModel(GameObject root, string asset,
            HikingAnimatedEquipment.EquipmentKind kind, float size)
        {
            string path = "Assets/FBX/" + asset + ".glb";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new System.InvalidOperationException("Missing model: " + path);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            var bounds = new Bounds(model.transform.position, Vector3.zero);
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                if (renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = false;
            }
            model.transform.localScale *= size / Mathf.Max(.001f, bounds.size.x, bounds.size.y, bounds.size.z);
            bounds = new Bounds(model.transform.position, Vector3.zero);
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            model.transform.position += root.transform.position - bounds.center;
            var equipment = root.AddComponent<HikingAnimatedEquipment>();
            equipment.kind = kind;
            equipment.model = model;
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            equipment.openClip = clips.FirstOrDefault(c => c.name == (kind == HikingAnimatedEquipment.EquipmentKind.ScrollMap
                ? "Scroll_Open" : kind == HikingAnimatedEquipment.EquipmentKind.Backpack ? "Lid_OpenClose" : "Object_0"));
            equipment.closeClip = clips.FirstOrDefault(c => c.name == "Scroll_Close");
            equipment.ambientClips = kind == HikingAnimatedEquipment.EquipmentKind.Torch ? clips : new AnimationClip[0];
            // Lid_OpenClose returns to its closed pose at the end: its midpoint is open.
            if (kind == HikingAnimatedEquipment.EquipmentKind.Backpack) equipment.openPose = .5f;
            return equipment;
        }

        static void ConfigureClips(HikingAnimatedEquipment equipment)
        {
            string asset = equipment.kind == HikingAnimatedEquipment.EquipmentKind.MenuBook ? "book" :
                equipment.kind == HikingAnimatedEquipment.EquipmentKind.Backpack ? "hiking_backpack" : null;
            if (asset == null) return;
            var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/FBX/" + asset + ".glb").OfType<AnimationClip>().ToArray();
            equipment.poseClips = clips.Where(c => c != equipment.openClip).ToArray();
            EditorUtility.SetDirty(equipment);
        }
    }
}
