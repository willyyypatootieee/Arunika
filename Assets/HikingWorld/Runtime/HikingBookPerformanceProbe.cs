using Unity.Profiling;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Short Editor/development observation, not a device performance guarantee.</summary>
    public sealed class HikingBookPerformanceProbe : MonoBehaviour
    {
        ProfilerRecorder mainThread, gc, memory;
        int frames;
        double totalFrame, totalMain;
        long maxGC;
        float started;
        void OnEnable()
        {
            if (!Debug.isDebugBuild && !Application.isEditor) { enabled = false; return; }
            mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1);
            started = Time.realtimeSinceStartup;
        }
        void Update()
        {
            if (Time.realtimeSinceStartup - started < 5) return;
            frames++; totalFrame += Time.unscaledDeltaTime;
            if (mainThread.Valid) totalMain += mainThread.LastValue / 1000000.0;
            if (gc.Valid) maxGC = System.Math.Max(maxGC, gc.LastValue);
            if (frames < 300) return;
            string report = "ARUNIKA PROFILE observation: platform=" + Application.platform + "; frames=" + frames +
                "; mean frame ms=" + (totalFrame * 1000 / frames).ToString("F2") + "; mean main-thread ms=" + (totalMain / frames).ToString("F2") +
                "; peak observed frame GC bytes=" + maxGC + "; used memory bytes=" + (memory.Valid ? memory.LastValue : -1) +
                "; GPU not measured; scene and book transitions mixed, not isolated.";
            Debug.Log(report);
            if (Application.isEditor) System.IO.File.WriteAllText("Logs/book-editor-profile.txt", report);
            enabled = false;
        }
        void OnDisable() { mainThread.Dispose(); gc.Dispose(); memory.Dispose(); }
    }
}
