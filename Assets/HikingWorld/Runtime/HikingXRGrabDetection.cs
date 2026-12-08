using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace HikingWorld
{
    /// <summary>Small targeting tolerance without changing object physics or layer masks.</summary>
    public sealed class HikingXRGrabDetection : MonoBehaviour
    {
        bool configuredActiveRig;
        void Update()
        {
            if (configuredActiveRig) return;
            var player = GetComponent<MountainPlayer>();
            if (player == null || !player.XRActive) return;
            Configure();
            configuredActiveRig = true;
        }
        void Start()
        {
            Configure();
        }
        public void Configure()
        {
            foreach (var direct in GetComponentsInChildren<XRDirectInteractor>(true))
                direct.improveAccuracyWithSphereCollider = true;
            foreach (var nearFar in GetComponentsInChildren<NearFarInteractor>(true))
            {
                var caster = nearFar.farInteractionCaster as CurveInteractionCaster;
                if (caster == null) caster = nearFar.GetComponent<CurveInteractionCaster>();
                if (caster == null) continue;
                if (caster.hitDetectionType == CurveInteractionCaster.HitDetectionType.Raycast)
                {
                    caster.hitDetectionType = CurveInteractionCaster.HitDetectionType.SphereCast;
                    caster.sphereCastRadius = .012f;
                }
            }
        }
    }
}
