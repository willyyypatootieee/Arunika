using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HikingWorld
{
    public sealed class MountainQuality : MonoBehaviour
    {
        public enum Profile
        {
            EditorFast,
            VRLow,
            VRMedium,
            VRHigh
        }
        public Profile profile = Profile.VRLow;
        public UniversalRenderPipelineAsset[] pipelines;
        RenderPipelineAsset previous;
        float previousLodBias;
        UniversalRenderPipelineAsset runtimePipeline;
        int activeProfile = -1;
        void OnEnable()
        {
            previous = QualitySettings.renderPipeline;
            previousLodBias = QualitySettings.lodBias;
            Apply();
        }
        public void Cycle()
        {
            profile = (Profile)(((int)profile + 1) % 4);
            Apply();
        }
        public void Apply()
        {
            if (pipelines != null && pipelines.Length == 4)
            {
                if (runtimePipeline == null || activeProfile != (int)profile)
                {
                    var old = runtimePipeline;
                    runtimePipeline = Instantiate(pipelines[(int)profile]);
                    runtimePipeline.name = pipelines[(int)profile].name + " (runtime)";
                    runtimePipeline.maxAdditionalLightsCount = (int)profile < 2 ? 2 : 4;
                    activeProfile = (int)profile;
                    QualitySettings.renderPipeline = runtimePipeline;
                    if (old != null)
                        Destroy(old);
                }
                QualitySettings.renderPipeline = runtimePipeline;
            }
            RegionalVegetation.DistanceMultiplier = new[] { .55f, .7f, 1, 1.3f }[(int)profile];
            RegionalVegetation.DensityMultiplier = new[] { .55f, .65f, .85f, 1 }[(int)profile];
            bool mobile = Application.isMobilePlatform;
            if (mobile && (int)profile < 2)
            {
                RegionalVegetation.DistanceMultiplier *= .65f;
                RegionalVegetation.DensityMultiplier *= .55f;
            }
            QualitySettings.lodBias = new[] { .6f, .8f, 1, 1.3f }[(int)profile];
        }
        public void Configure(float scale, bool shadows)
        {
            if (runtimePipeline == null)
                return;
            // User scale is absolute. Multiplying a low-profile base by adaptation made text
            // pass through two downscales even when the resolution slider read 100%.
            runtimePipeline.renderScale = Mathf.Clamp(scale, .6f, 1.2f);
            runtimePipeline.msaaSampleCount = (int)profile < 2 ? 2 : 4;
            runtimePipeline.supportsHDR = (int)profile >= 2;
            runtimePipeline.shadowDistance = shadows ? new[] { 24f, 40f, 65f, 90f }[(int)profile] : 0;
        }
        void OnDisable()
        {
            QualitySettings.renderPipeline = previous;
            QualitySettings.lodBias = previousLodBias;
            RegionalVegetation.DistanceMultiplier = 1;
            RegionalVegetation.DensityMultiplier = 1;
            if (runtimePipeline != null)
                Destroy(runtimePipeline);
            activeProfile = -1;
        }
    }
}
