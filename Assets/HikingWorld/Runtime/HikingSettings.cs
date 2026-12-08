using UnityEngine;

namespace HikingWorld
{
    /// <summary>Persistent user preferences; pipeline assets are cloned by MountainQuality.</summary>
    [RequireComponent(typeof(MountainQuality))]
    public sealed class HikingSettings : MonoBehaviour
    {
        public bool adaptiveQuality = true;
        [Range(.6f, 1.2f)]
        public float resolutionScale = 1;
        [Range(.5f, 1.25f)]
        public float vegetationRange = 1;
        [Range(0, 1)]
        public float volume = .8f;
        public bool shadows = true;
        public int fpsLimit = 60;
        [Range(.25f, 3)] public float sensitivity = 1;
        public bool IsOpen { get; private set; }
        public float AdaptiveScale { get; private set; } = 1;
        public string DeviceLabel { get; private set; }
        public float FrameTarget { get; private set; } = 60;
        string preferencePrefix;
        public string QualityLabel => new[] { "Performance", "Balanced", "High", "Ultra" }[(int)quality.profile];
        MountainQuality quality;
        HikingInput input;
        MountainPlayer player;
        float average, nextAdjustment, previousVolume;
        int previousTarget, previousVSync;
        void Awake()
        {
            quality = GetComponent<MountainQuality>();
            input = GetComponent<HikingInput>();
            player = GetComponent<MountainPlayer>();
            previousVolume = AudioListener.volume;
            previousTarget = Application.targetFrameRate;
            previousVSync = QualitySettings.vSyncCount;
            bool xr = !player.desktopRig.activeSelf;
            DeviceLabel = xr ? "VR" : input != null && input.TouchControls ? "Mobile" : "PC";
            preferencePrefix = "Arunika." + DeviceLabel + ".";
            FrameTarget = xr ? 90 : 60;
            if (xr)
            {
                var displays = new System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displays);
                foreach (var display in displays)
                    if (display.running && display.TryGetDisplayRefreshRate(out var rate) && rate > 0)
                        FrameTarget = rate;
            }
            quality.profile = (MountainQuality.Profile)Mathf.Clamp(
                PlayerPrefs.GetInt(preferencePrefix + "quality", Application.isMobilePlatform || xr ? 0 : 1), 0, 3);
            resolutionScale = Mathf.Clamp(PlayerPrefs.GetFloat(preferencePrefix + "resolution", Application.isMobilePlatform && !xr ? .7f : 1), .6f, 1.2f);
            vegetationRange = Mathf.Clamp(PlayerPrefs.GetFloat(preferencePrefix + "vegetation", 1), .5f, 1.25f);
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Arunika.volume", .8f));
            fpsLimit = Mathf.Clamp(PlayerPrefs.GetInt(preferencePrefix + "fps", Application.isMobilePlatform && !xr ? 30 : 60), 30, 144);
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(preferencePrefix + "sensitivity", 1), .25f, 3);
            shadows = PlayerPrefs.GetInt(preferencePrefix + "shadows", Application.isMobilePlatform ? 0 : 1) != 0;
            adaptiveQuality = PlayerPrefs.GetInt(preferencePrefix + "adaptive", 1) != 0;
        }
        void Start()
        {
            Apply();
            nextAdjustment = Time.unscaledTime + 12;
        }
        public void SetOpen(bool value)
        {
            IsOpen = value;
            input.ClearTouch();
            input.blockGameplay = value;
            if (player.desktopRig.activeSelf)
            {
                Cursor.lockState = value || input.TouchControls ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = value || input.TouchControls;
            }
        }
        public void CycleQuality()
        {
            quality.Cycle();
            AdaptiveScale = 1;
            Apply();
        }
        public void Apply()
        {
            if (!adaptiveQuality)
                AdaptiveScale = 1;
            quality.Apply();
            bool reading = player.InventoryOpen || player.ReadingScroll || IsOpen;
            quality.Configure(reading ? Mathf.Max(1,resolutionScale) : resolutionScale * AdaptiveScale, shadows);
            RegionalVegetation.DistanceMultiplier *= vegetationRange * Mathf.Lerp(.8f, 1, AdaptiveScale);
            AudioListener.volume = volume;
            // XR display timing is controlled by the active XR runtime.
            if (player.desktopRig.activeSelf)
            {
                Application.targetFrameRate = fpsLimit;
                FrameTarget = fpsLimit;
                QualitySettings.vSyncCount = 0;
            }
        }
        public void Save()
        {
            PlayerPrefs.SetInt(preferencePrefix + "quality", (int)quality.profile);
            PlayerPrefs.SetFloat(preferencePrefix + "resolution", resolutionScale);
            PlayerPrefs.SetFloat(preferencePrefix + "vegetation", vegetationRange);
            PlayerPrefs.SetFloat("Arunika.volume", volume);
            PlayerPrefs.SetInt(preferencePrefix + "fps", fpsLimit);
            PlayerPrefs.SetFloat(preferencePrefix + "sensitivity", sensitivity);
            PlayerPrefs.SetInt(preferencePrefix + "shadows", shadows ? 1 : 0);
            PlayerPrefs.SetInt(preferencePrefix + "adaptive", adaptiveQuality ? 1 : 0);
            PlayerPrefs.Save();
        }
        void Update()
        {
            if (!adaptiveQuality || IsOpen || !Application.isFocused || Time.unscaledDeltaTime > .2f)
                return;
            average = Mathf.Lerp(average, Time.unscaledDeltaTime, .035f);
            if (Time.unscaledTime < nextAdjustment)
                return;
            nextAdjustment = Time.unscaledTime + 5;
            float budget = 1 / FrameTarget;
            float target = average > budget * 1.06f  ? Mathf.Max(.65f, AdaptiveScale - .05f)
                           : average < budget * .83f ? Mathf.Min(1, AdaptiveScale + .025f)
                                                     : AdaptiveScale;
            if (Mathf.Abs(target - AdaptiveScale) > .001f)
            {
                AdaptiveScale = target;
                Apply();
            }
        }
        public void ResetPreferences()
        {
            vegetationRange = sensitivity = 1;
            bool mobileTouch = Application.isMobilePlatform && player.desktopRig.activeSelf;
            resolutionScale = mobileTouch ? .7f : 1;
            volume = .8f; fpsLimit = mobileTouch ? 30 : 60; adaptiveQuality = true;
            shadows = !Application.isMobilePlatform;
            quality.profile = (MountainQuality.Profile)(Application.isMobilePlatform ? 0 : 1);
            AdaptiveScale = 1; Apply(); Save();
        }
        void OnDisable()
        {
            if (input != null)
                input.blockGameplay = false;
            IsOpen = false;
            AudioListener.volume = previousVolume;
            Application.targetFrameRate = previousTarget;
            QualitySettings.vSyncCount = previousVSync;
        }
    }
}
