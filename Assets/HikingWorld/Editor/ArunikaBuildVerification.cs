using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.Rendering;

namespace HikingWorld.Editor
{
    public static class ArunikaBuildVerification
    {
        const string PendingAndroid = "Arunika.BuildAndroidPair";

        [InitializeOnLoadMethod]
        static void ResumeAndroidBuild()
        {
            if (SessionState.GetBool(PendingAndroid, false))
                EditorApplication.delayCall += BuildAndroidPair;
        }

        [MenuItem("Tools/Arunika/Build/Android APKs - Touch and OpenXR")]
        public static void BuildAndroidPair()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode before building.");
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += BuildAndroidPair;
                return;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                SessionState.SetBool(PendingAndroid, true);
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    SessionState.SetBool(PendingAndroid, false);
                    throw new System.InvalidOperationException("Android target switch failed.");
                }
                return;
            }
            SessionState.SetBool(PendingAndroid, false);
            var target = UnityEditor.Build.NamedBuildTarget.Android;
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (xr == null || xr.Manager == null) throw new System.InvalidOperationException("Android XR settings missing.");
            var manager = xr.Manager;
            var loaders = manager.activeLoaders.ToList();
            bool init = xr.InitManagerOnStart, loading = manager.automaticLoading, running = manager.automaticRunning;
            string identifier = PlayerSettings.GetApplicationIdentifier(target);
            var backend = PlayerSettings.GetScriptingBackend(target);
            var architecture = PlayerSettings.Android.targetArchitectures;
            var minSdk = PlayerSettings.Android.minSdkVersion;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool defaultGraphics = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            var graphics = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            System.IO.Directory.CreateDirectory("Builds/Android");
            System.IO.Directory.CreateDirectory("Logs");
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
                foreach (bool headset in new[] { false, true })
                {
                    manager.TrySetLoaders(new System.Collections.Generic.List<XRLoader>());
                    if (headset && !XRPackageMetadataStore.AssignLoader(manager,
                        "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Android))
                        throw new System.InvalidOperationException("Cannot assign Android OpenXR loader.");
                    xr.InitManagerOnStart = headset;
                    manager.automaticLoading = headset;
                    manager.automaticRunning = headset;
                    PlayerSettings.SetApplicationIdentifier(target, headset ? "com.arunika.expedition.xr" : "com.arunika.expedition.touch");
                    EditorUtility.SetDirty(xr);
                    EditorUtility.SetDirty(manager);
                    AssetDatabase.SaveAssets();
                    string variant = headset ? "OpenXR" : "Touch";
                    var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                    {
                        scenes = new[] { "Assets/Scenes/ArunikaMainMenu.unity", "Assets/Scenes/PGNew.unity" },
                        locationPathName = "Builds/Android/Arunika-" + variant + ".apk",
                        target = BuildTarget.Android,
                        extraScriptingDefines = new[] { headset ? "ARUNIKA_ANDROID_XR" : "ARUNIKA_ANDROID_TOUCH" },
                        options = BuildOptions.None
                    });
                    var s = report.summary;
                    string result = "ARUNIKA ANDROID " + variant + " " + s.result + "; errors=" + s.totalErrors + "; warnings=" + s.totalWarnings + "; bytes=" + s.totalSize + "; duration=" + s.totalTime;
                    System.IO.File.WriteAllText("Logs/android-" + variant + "-build.txt", result + "\n" +
                        string.Join("\n", report.steps.SelectMany(step => step.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => m.content)));
                    if (s.result == BuildResult.Succeeded) Debug.Log(result); else Debug.LogError(result);
                }
            }
            finally
            {
                manager.TrySetLoaders(loaders);
                xr.InitManagerOnStart = init;
                manager.automaticLoading = loading;
                manager.automaticRunning = running;
                PlayerSettings.SetApplicationIdentifier(target, identifier);
                PlayerSettings.SetScriptingBackend(target, backend);
                PlayerSettings.Android.targetArchitectures = architecture;
                PlayerSettings.Android.minSdkVersion = minSdk;
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, graphics);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, defaultGraphics);
                EditorUtility.SetDirty(xr);
                EditorUtility.SetDirty(manager);
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Tools/Arunika/Repair/Build Linux verification player")]
        public static void BuildLinux()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Exit Play Mode before building.");
            System.IO.Directory.CreateDirectory("Builds/LinuxVerification");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/LinuxVerification/Arunika.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.Development
            });
            var summary = report.summary;
            string result = "ARUNIKA BUILD " + summary.result + "; errors=" + summary.totalErrors + "; warnings=" + summary.totalWarnings + "; bytes=" + summary.totalSize + "; duration=" + summary.totalTime;
            System.IO.File.WriteAllText("Logs/linux-build-verification.txt", result);
            if (summary.result == BuildResult.Succeeded) Debug.Log(result); else Debug.LogError(result);
        }
    }
}
