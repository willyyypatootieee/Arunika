using UnityEngine;

namespace HikingWorld
{
    /// <summary>Unshadowed campsite light, culled by distance and daylight at 2 Hz.</summary>
    public sealed class TrailNightLight : MonoBehaviour
    {
        public Light lamp;
        public HikingClock clock;
        public MountainPlayer player;
        public float activationDistance = 32;
        float nextCheck;
        void Update()
        {
            if (lamp == null || clock == null || player == null || Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + .5f;
            lamp.enabled = clock.NightAmount > .35f && (player.Position - transform.position).sqrMagnitude <
                                                           activationDistance * activationDistance;
        }
        void OnDisable()
        {
            if (lamp != null)
                lamp.enabled = false;
        }
    }
}
