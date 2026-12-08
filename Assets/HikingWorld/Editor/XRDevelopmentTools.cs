using System.Linq;
using HikingWorld;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

namespace HikingWorld.Editor
{
    /// <summary>Session-only XR developer controls and a quick Linux/OpenXR readiness report.</summary>
    public static class XRDevelopmentTools
    {
        const string OverrideEnabledKey = "Arunika.XrDevelopment.OverrideEnabled";
        const string ModeKey = "Arunika.XrDevelopment.Mode";

        [MenuItem("Tools/Arunika/XR Development/Use Automatic mode (session only)", false, 1)]
        static void Automatic() => SetMode(MountainPlayer.TestingMode.Automatic);

        [MenuItem("Tools/Arunika/XR Development/Force Desktop (session only)", false, 2)]
        static void Desktop() => SetMode(MountainPlayer.TestingMode.Desktop);

        [MenuItem("Tools/Arunika/XR Development/Use XR Simulator (session only)", false, 3)]
        static void Simulator() => SetMode(MountainPlayer.TestingMode.XRSimulator);

        [MenuItem("Tools/Arunika/XR Development/Force Real OpenXR (session only)", false, 4)]
        static void RealOpenXR() => SetMode(MountainPlayer.TestingMode.RealXR);

        [MenuItem("Tools/Arunika/XR Development/Clear session override", false, 20)]
        static void ClearOverride()
        {
            SessionState.EraseBool(OverrideEnabledKey);
            SessionState.EraseInt(ModeKey);
            Debug.Log(
                "Arunika XR Development: session override cleared. The saved scene mode will be used next Play Mode.");
        }

        [MenuItem("Tools/Arunika/XR Development/Print Standalone OpenXR preflight", false, 40)]
        static void PrintPreflight()
        {
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            var manager = settings != null ? settings.Manager : null;
            var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            bool HasPackage(string name) => packages.Any(package => package.name == name);
            var lines = new[] {
                "ARUNIKA LINUX / STANDALONE OPENXR PREFLIGHT",
                "Unity " + Application.unityVersion + " | platform " + Application.platform,
                "Active scene: " + SceneManager.GetActiveScene().path,
                "Testing mode override: " +
                    (SessionState.GetBool(OverrideEnabledKey, false)
                         ? ((MountainPlayer.TestingMode)SessionState.GetInt(ModeKey, 0)).ToString()
                         : "none (scene setting)"),
                "Standalone XR settings: " + (settings != null ? "found" : "MISSING"),
                "Automatic loading / running: " +
                    (manager != null ? manager.automaticLoading + " / " + manager.automaticRunning : "manager MISSING"),
                "Configured loaders: " +
                    (manager != null && manager.loaders != null && manager.loaders.Count > 0
                         ? string.Join(", ",
                                       manager.loaders.Where(loader => loader != null).Select(loader => loader.name))
                         : "NONE"),
                "OpenXR package: " + HasPackage("com.unity.xr.openxr"),
                "XR Interaction Toolkit package: " + HasPackage("com.unity.xr.interaction.toolkit"),
                "Meta OpenXR package: " + HasPackage("com.unity.xr.meta-openxr"),
                "XR Origin in open scene: " +
                    (Object.FindAnyObjectByType<XROrigin>(FindObjectsInactive.Include) != null),
                "XR Interaction Manager in open scene: " +
                    (Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>(
                         FindObjectsInactive.Include) != null),
                "",
                "For headset detection, start your OpenXR runtime (for example ALVR/SteamVR) before entering Play " +
                    "Mode, " + "then use the in-game DEBUG panel."
            };
            Debug.Log(string.Join("\n", lines));
            EditorUtility.DisplayDialog("Arunika OpenXR preflight",
                                        "Report written to the Unity Console.\n\nStandalone XR settings: " +
                                            (settings != null ? "found" : "missing") +
                                            "\nConfigured loaders: " + (manager?.loaders?.Count ?? 0) +
                                            "\n\nStart the OpenXR runtime before Play Mode.",
                                        "OK");
        }

        [MenuItem("Tools/Arunika/XR Development/Open active scene in Play Mode", false, 60)]
        static void PlayActiveScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Arunika XR Development: already in Play Mode.");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorApplication.isPlaying = true;
        }

        static void SetMode(MountainPlayer.TestingMode mode)
        {
            SessionState.SetBool(OverrideEnabledKey, true);
            SessionState.SetInt(ModeKey, (int)mode);
            Debug.Log("Arunika XR Development: next Play Mode will use " + mode +
                      ". This does not save or modify the scene.");
        }
    }
}
