using UnityEngine;

namespace HikingWorld
{
    /// <summary>Local expedition time. Pauses with gameplay; a camp rest can advance to the next dawn.</summary>
    public sealed class HikingClock : MonoBehaviour
    {
        [Range(0, 23.99f)]
        public float startHour = 23;
        public bool advanceTime = true;
        [Min(0)]
        public float gameMinutesPerRealMinute = 12;
        public Light sun;
        [Range(.05f, .6f)]
        public float moonIntensity = .28f;
        public float Hour { get; private set; }
        public int Day { get; private set; } = 1;
        public float NightAmount { get; private set; }
        public string Display => $"{Mathf.FloorToInt(Hour):00}:{Mathf.FloorToInt(Hour * 60) % 60:00} WIB";
        float nextLight;
        Material previousSky, runtimeSky;
        Color previousSkyColor, previousEquator, previousGround, previousFog;
        Quaternion previousRotation;
        Color previousSunColor;
        float previousIntensity;
        void Awake()
        {
            previousSky = RenderSettings.skybox;
            previousSkyColor = RenderSettings.ambientSkyColor;
            previousEquator = RenderSettings.ambientEquatorColor;
            previousGround = RenderSettings.ambientGroundColor;
            previousFog = RenderSettings.fogColor;
            if (sun != null)
            {
                previousRotation = sun.transform.rotation;
                previousSunColor = sun.color;
                previousIntensity = sun.intensity;
            }
            if (previousSky != null)
            {
                runtimeSky = Instantiate(previousSky);
                RenderSettings.skybox = runtimeSky;
            }
            Hour = startHour;
            ApplySun();
        }
        void Update()
        {
            if (!advanceTime)
                return;
            float next = Hour + Time.deltaTime * gameMinutesPerRealMinute / 3600;
            Day += Mathf.FloorToInt(next / 24);
            Hour = Mathf.Repeat(next, 24);
            if (Time.time >= nextLight)
            {
                nextLight = Time.time + 1;
                ApplySun();
            }
        }
        public void AdvanceToHour(float hour)
        {
            hour = Mathf.Repeat(hour, 24);
            if (hour <= Hour)
                Day++;
            Hour = hour;
            ApplySun();
        }
        public void ApplySun()
        {
            if (sun == null)
                return;
            float elevation = 78 * Mathf.Sin((Hour - 6) / 12 * Mathf.PI);
            float daylight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-8, 16, elevation));
            NightAmount = 1 - daylight;
            var solarRotation = Quaternion.Euler(elevation, 270 + (Hour - 6) * 15, 0);
            var moonRotation = Quaternion.Euler(Mathf.Max(8, -elevation), 270 + (Hour - 18) * 15, 0);
            sun.transform.rotation = elevation >= 0 ? solarRotation : moonRotation;
            sun.intensity =
                elevation >= 0 ? Mathf.Lerp(.12f, 1.45f, Mathf.SmoothStep(0, 1, elevation / 45)) : moonIntensity;
            sun.color = elevation >= 0 ? Color.Lerp(new Color(1, .56f, .30f), new Color(1, .965f, .9f),
                                                    Mathf.Clamp01(elevation / 26))
                                       : new Color(.48f, .62f, 1);
            RenderSettings.ambientSkyColor =
                Color.Lerp(new Color(.022f, .034f, .061f), new Color(.38f, .47f, .56f), daylight);
            RenderSettings.ambientEquatorColor =
                Color.Lerp(new Color(.012f, .020f, .033f), new Color(.29f, .33f, .29f), daylight);
            RenderSettings.ambientGroundColor =
                Color.Lerp(new Color(.006f, .009f, .014f), new Color(.16f, .18f, .14f), daylight);
            RenderSettings.fogColor = Color.Lerp(new Color(.012f, .023f, .042f), new Color(.44f, .53f, .58f), daylight);
            Shader.SetGlobalFloat("_ArunikaNight", NightAmount);
            Shader.SetGlobalVector("_ArunikaMoonDirection", -(moonRotation * Vector3.forward));
            Shader.SetGlobalVector("_ArunikaSunDirection", -(solarRotation * Vector3.forward));
        }
        void OnDestroy()
        {
            RenderSettings.skybox = previousSky;
            RenderSettings.ambientSkyColor = previousSkyColor;
            RenderSettings.ambientEquatorColor = previousEquator;
            RenderSettings.ambientGroundColor = previousGround;
            RenderSettings.fogColor = previousFog;
            if (sun != null)
            {
                sun.transform.rotation = previousRotation;
                sun.color = previousSunColor;
                sun.intensity = previousIntensity;
            }
            Shader.SetGlobalFloat("_ArunikaNight", 0);
            if (runtimeSky != null)
                Destroy(runtimeSky);
        }
    }
}
