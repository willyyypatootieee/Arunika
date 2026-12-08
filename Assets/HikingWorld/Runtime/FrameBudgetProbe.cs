using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HikingWorld
{
    /// <summary>Temporary verification component installed by the editor benchmark command.</summary>
    public sealed class FrameBudgetProbe : MonoBehaviour
    {
        readonly List<float> samples = new List<float>();
        float start;
        bool previousBackground;
        int focusedFrames;
        public string outputPath;
        void OnEnable()
        {
            start = Time.realtimeSinceStartup;
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
        }
        void Update()
        {
            float elapsed = Time.realtimeSinceStartup - start;
            if (elapsed < 3)
                return;
            samples.Add(Time.unscaledDeltaTime * 1000);
            if (Application.isFocused)
                focusedFrames++;
            if (elapsed < 18)
                return;
            samples.Sort();
            float total = 0;
            foreach (float sample in samples)
                total += sample;
            string result =
                $"Runtime Update sampling, Editor Game view, {DateTime.Now:s}\n" +
                $"Frames {samples.Count}; average {total/samples.Count:F2} ms; median {samples[samples.Count/2]:F2} ms; p95 {samples[Mathf.Min(samples.Count-1,(int)(samples.Count*.95f))]:F2} ms\n" +
                $"16.67ms budget: {samples.FindAll(s=>s<=16.67f).Count}/{samples.Count} frames. Focused frames: {focusedFrames}/{samples.Count}.\n" +
                $"Resolution {Screen.width}x{Screen.height}; GPU {SystemInfo.graphicsDeviceName}; profile {GetComponent<MountainQuality>().profile}; adaptive {GetComponent<HikingSettings>()?.AdaptiveScale:F2}; trees/grass draws {RegionalVegetation.DrawCalls}.\n" +
                "Editor evidence only; no physical-headset or player-build performance claim.\n";
            File.WriteAllText(outputPath, result);
            Debug.Log(result);
            Destroy(this);
        }
        void OnDisable()
        {
            Application.runInBackground = previousBackground;
        }
    }
}
