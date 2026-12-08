using UnityEngine;

namespace HikingWorld
{
    /// <summary>Gives carried lamps a subtle, deterministic live-light variation without creating extra lights.</summary>
    [RequireComponent(typeof(HikingInteractable))]
    public sealed class HikingDynamicLight : MonoBehaviour
    {
        public float baseIntensity = 3.5f;
        public float variation = .16f;
        public float speed = 6f;
        HikingInteractable item;

        void Awake()
        {
            item = GetComponent<HikingInteractable>();
        }

        void LateUpdate()
        {
            if (item == null || item.lamp == null || !item.IsOn)
                return;

            float phase =
                Mathf.PerlinNoise(Time.unscaledTime * speed, transform.position.x + transform.position.z * .37f);
            item.lamp.intensity = baseIntensity * (1f - variation + phase * variation * 2f);
        }
    }
}
