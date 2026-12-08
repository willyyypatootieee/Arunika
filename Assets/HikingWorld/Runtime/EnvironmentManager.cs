using UnityEngine;

namespace HikingWorld
{
    public sealed class EnvironmentManager : MonoBehaviour
    {
        public MountainPlayer player;
        public EnvironmentZone[] zones;
        public string CurrentRegion { get; private set; } = "Mountain wilderness";
        AudioSource[] sources;
        float nextSample;
        static readonly int WindId = Shader.PropertyToID("_MountainWind");

        void Start()
        {
            sources = new AudioSource[zones.Length];
            for (int i = 0; i < zones.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.clip = zones[i].ambience;
                source.loop = true;
                source.spatialBlend = 0;
                source.volume = 0;
                source.playOnAwake = false;
                sources[i] = source;
            }
        }
        void Update()
        {
            if (player == null || sources == null || Time.unscaledTime < nextSample)
                return;
            nextSample = Time.unscaledTime + .1f;
            float best = 0, totalWeight = 0, wind = Mathf.Lerp(.25f, 1, Mathf.InverseLerp(20, 530, player.Position.y));
            for (int i = 0; i < zones.Length; i++)
                if (zones[i] != null)
                    totalWeight += zones[i].Weight(player.Position);
            CurrentRegion = "Mountain wilderness";
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] == null)
                    continue;
                float weight = zones[i].Weight(player.Position);
                if (weight > best)
                {
                    best = weight;
                    CurrentRegion = zones[i].regionName;
                }
                float target = weight * zones[i].volume / Mathf.Max(1, totalWeight);
                sources[i].volume = Mathf.MoveTowards(sources[i].volume, target, .025f);
                if (sources[i].volume > .001f && !sources[i].isPlaying && sources[i].clip != null)
                    sources[i].Play();
                if (sources[i].volume <= .001f && sources[i].isPlaying)
                    sources[i].Stop();
                wind = Mathf.Max(wind, weight * zones[i].wind);
            }
            Shader.SetGlobalFloat(WindId, wind);
        }
        void OnDisable()
        {
            Shader.SetGlobalFloat(WindId, .4f);
        }
    }
}
