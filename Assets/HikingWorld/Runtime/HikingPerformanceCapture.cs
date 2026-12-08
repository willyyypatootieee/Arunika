using System;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Explicit, bounded capture. No per-frame strings, file IO or growing collections.</summary>
    public sealed class HikingPerformanceCapture : MonoBehaviour
    {
        const int Capacity = 18000;
        readonly float[] times = new float[Capacity];
        ProfilerRecorder main, gc, memory, draws, triangles;
        int count, mainSamples, gcSamples, over33, over50, over100, unfocused;
        double sum, mainSum, gcSum;
        long peakGC, peakMemory, peakDraws, peakTriangles;
        int peakVegetationDraws, peakVegetationInstances;
        float sampleStart;
        float seconds = 30;
        string label;
        bool capturing;
        public bool Finished { get; private set; }
        public string ReportPath { get; private set; }

        [ContextMenu("Capture performance for 30 seconds")]
        public void CaptureCurrentView() => Begin("manual-current-view");

        public void Begin(string scenario, float duration = 30)
        {
            if (capturing) return;
            label = scenario;
            seconds = Mathf.Clamp(duration, 5, 120);
            main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1);
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1);
            count = mainSamples = gcSamples = over33 = over50 = over100 = unfocused = 0;
            sum = mainSum = gcSum = 0;
            peakGC = peakMemory = peakDraws = peakTriangles = 0;
            peakVegetationDraws = peakVegetationInstances = 0;
            Finished = false; capturing = true;
            sampleStart = Time.realtimeSinceStartup + 5;
        }
        void LateUpdate()
        {
            if (!capturing) return;
            float now = Time.realtimeSinceStartup;
            if (now < sampleStart) return;
            if (now >= sampleStart + seconds || count == Capacity) { Finish(); return; }
            float ms = Time.unscaledDeltaTime * 1000;
            times[count++] = ms; sum += ms;
            if (ms > 33.334f) over33++;
            if (ms > 50) over50++;
            if (ms > 100) over100++;
            if (!Application.isFocused) unfocused++;
            if (main.Valid && main.Count > 0) { mainSum += main.LastValue / 1000000.0; mainSamples++; }
            if (gc.Valid && gc.Count > 0) { gcSum += gc.LastValue; gcSamples++; peakGC = Math.Max(peakGC, gc.LastValue); }
            if (memory.Valid) peakMemory = Math.Max(peakMemory, memory.LastValue);
            if (draws.Valid) peakDraws = Math.Max(peakDraws, draws.LastValue);
            if (triangles.Valid) peakTriangles = Math.Max(peakTriangles, triangles.LastValue);
            peakVegetationDraws = Math.Max(peakVegetationDraws, RegionalVegetation.DrawCalls);
            peakVegetationInstances = Math.Max(peakVegetationInstances, RegionalVegetation.VisibleInstances);
        }
        [Serializable]
        sealed class Report
        {
            public string scenario, utc, platform, device, gpu, unity, scene, mode, caveat, qualityProfile, validity;
            public float renderScale;
            public bool adaptiveQuality;
            public int msaa, vSync;
            public int peakVegetationDraws, peakVegetationInstances;
            public int frames, width, height, targetFPS, unfocusedFrames, framesOver33ms, framesOver50ms, framesOver100ms;
            public double meanMs, p50Ms, p95Ms, p99Ms, maxMs, meanMainThreadMs, meanGCBytes;
            public long peakGCBytes, peakUsedMemoryBytes, peakDrawCalls, peakTriangles;
        }
        float Percentile(float percentile) => count == 0 ? 0 : times[Mathf.Clamp(Mathf.CeilToInt(count * percentile)-1, 0, count-1)];
        void Finish()
        {
            Array.Sort(times, 0, count);
            var player = FindAnyObjectByType<MountainPlayer>();
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            var settings = player != null ? player.GetComponent<HikingSettings>() : null;
            var quality = player != null ? player.GetComponent<MountainQuality>() : null;
            var report = new Report {
                scenario = label, utc = DateTime.UtcNow.ToString("O"), platform = Application.platform.ToString(),
                device = SystemInfo.deviceModel, gpu = SystemInfo.graphicsDeviceName, unity = Application.unityVersion,
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                mode = player != null ? player.ActiveMode : "menu", frames = count,
                qualityProfile = quality != null ? quality.profile.ToString() : "unknown",
                renderScale = pipeline != null ? pipeline.renderScale : -1, msaa = pipeline != null ? pipeline.msaaSampleCount : -1,
                adaptiveQuality = settings != null && settings.adaptiveQuality, vSync = QualitySettings.vSyncCount,
                peakVegetationDraws = peakVegetationDraws, peakVegetationInstances = peakVegetationInstances,
                validity = count == 0 ? "invalid-no-samples" : unfocused > 0 ? "contaminated-unfocused-frames" : Application.isEditor ? "editor-observation-only" : "device-observation-not-controlled-benchmark",
                width = Screen.width, height = Screen.height, targetFPS = Application.targetFrameRate,
                unfocusedFrames = unfocused, framesOver33ms = over33, framesOver50ms = over50, framesOver100ms = over100,
                meanMs = count > 0 ? sum/count : 0, p50Ms = Percentile(.5f), p95Ms = Percentile(.95f), p99Ms = Percentile(.99f), maxMs = Percentile(1),
                meanMainThreadMs = mainSamples > 0 ? mainSum/mainSamples : -1,
                meanGCBytes = gcSamples > 0 ? gcSum/gcSamples : -1, peakGCBytes = gcSamples > 0 ? peakGC : -1,
                peakUsedMemoryBytes = memory.Valid ? peakMemory : -1, peakDrawCalls = draws.Valid ? peakDraws : -1,
                peakTriangles = triangles.Valid ? peakTriangles : -1,
                caveat = "5s warmup excluded. Frame times include pacing, Editor overhead and stalls; main thread includes waits. GPU not measured. -1 means counter unavailable. No device certification or before/after speedup inferred."
            };
            var directory = Application.isEditor ? Path.Combine("Logs", "Performance") : Path.Combine(Application.persistentDataPath, "Performance");
            Directory.CreateDirectory(directory);
            ReportPath = Path.Combine(directory, "capture-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".json");
            File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            capturing = false; Finished = true; Dispose();
            Debug.Log("ARUNIKA PERFORMANCE CAPTURE: " + ReportPath + "; frames=" + count + "; p95 ms=" + report.p95Ms.ToString("F2"));
        }
        void Dispose() { main.Dispose(); gc.Dispose(); memory.Dispose(); draws.Dispose(); triangles.Dispose(); }
        void OnDisable() { if (capturing) { capturing = false; Dispose(); } }
    }
}
