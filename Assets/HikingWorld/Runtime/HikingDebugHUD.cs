using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace HikingWorld
{
    /// <summary>Optional, throttled diagnostics shared by desktop, touch and XR.</summary>
    [RequireComponent(typeof(MountainPlayer))]
    public sealed class HikingDebugHUD : MonoBehaviour
    {
        public bool visible;
        public bool showActions = true;
        public float RefreshSeconds = .25f;
        public static event System.Action<string> ActionRecorded;
        public static void Record(string action)
        {
            ActionRecorded?.Invoke(action);
        }
        public string Snapshot { get; private set; }
        public string MovementState { get; private set; }
        public float FramesPerSecond { get; private set; }
        public float FrameTime95 { get; private set; }
        readonly Queue<string> actions = new Queue<string>();
        readonly float[] samples = new float[240], sorted = new float[240];
        readonly FrameTiming[] frameTimings = new FrameTiming[1];
        MountainPlayer player;
        HikingInput input;
        HikingSettings settings;
        XRHikingTraversal xr;
        MountainQuality quality;
        Canvas canvas;
        GameObject panel;
        Text details;
        RectTransform safe;
        int sampleCount, sampleIndex;
        float nextRefresh, latestFrameMilliseconds, latestCpuMilliseconds, latestGpuMilliseconds;
        string lastState;
        Vector3 previousPosition;
        float speed;
        Font font;
        void Awake()
        {
            player = GetComponent<MountainPlayer>();
            input = GetComponent<HikingInput>();
            settings = GetComponent<HikingSettings>();
            xr = GetComponent<XRHikingTraversal>();
            quality = GetComponent<MountainQuality>();
        }
        void OnEnable()
        {
            ActionRecorded += AddAction;
        }
        void OnDisable()
        {
            ActionRecorded -= AddAction;
            if (canvas != null)
                canvas.gameObject.SetActive(false);
        }
        void AddAction(string text)
        {
            while (actions.Count >= 5)
                actions.Dequeue();
            actions.Enqueue($"{Time.unscaledTime:0.0}s  {text}");
        }
        public void Toggle()
        {
            visible = !visible;
            if (panel != null)
                panel.SetActive(visible);
        }
        void Start()
        {
            previousPosition = player.Position;
            Build();
            AddAction("Diagnostics ready · F4 / DEBUG");
        }
        void Update()
        {
            if (player == null || player.ActiveCamera == null)
                return;
            if (canvas != null)
                canvas.gameObject.SetActive(settings == null || !settings.IsOpen);
            if (Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame)
                Toggle();
            float dt = Time.unscaledDeltaTime;
            if (dt > 0)
            {
                latestFrameMilliseconds = dt * 1000;
                samples[sampleIndex] = latestFrameMilliseconds;
                sampleIndex = (sampleIndex + 1) % samples.Length;
                sampleCount = Mathf.Min(sampleCount + 1, samples.Length);
            }
            FrameTimingManager.CaptureFrameTimings();
            uint timingCount = FrameTimingManager.GetLatestTimings(1, frameTimings);
            if (timingCount > 0)
            {
                latestCpuMilliseconds = (float)frameTimings[0].cpuFrameTime;
                latestGpuMilliseconds = (float)frameTimings[0].gpuFrameTime;
            }
            var cc = player.desktopRig.activeSelf ? player.controller : xr != null ? xr.controller : null;
            bool grounded = cc != null && cc.enabled && cc.isGrounded;
            bool crouch = player.desktopRig.activeSelf ? player.IsCrouched : xr != null && xr.Crouched;
            float instantaneous = Vector3.ProjectOnPlane(player.Position - previousPosition, Vector3.up).magnitude /
                                  Mathf.Max(dt, .0001f);
            previousPosition = player.Position;
            speed = Mathf.Lerp(speed, instantaneous > 40 ? 0 : instantaneous, .2f);
            MovementState = player.InventoryOpen ? "INVENTORY"
                            : player.TravelMenu  ? "JOURNAL"
                            : player.Fly         ? "FLY / collision OFF"
                            : !grounded          ? "AIRBORNE"
                            : crouch             ? "CROUCH"
                            : speed > .2f        ? (input != null && input.Sprint ? "BRISK" : "WALK")
                                                 : "IDLE";
            if (MovementState != lastState)
            {
                AddAction(MovementState);
                lastState = MovementState;
            }
            if (input != null && input.Jump)
                AddAction("Jump input");
            if (input != null && input.Use)
                AddAction("Use input");
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + Mathf.Max(.1f, RefreshSeconds);
            float budgetMilliseconds = 1000 / Mathf.Max(1, settings != null ? settings.FrameTarget : 60);
            float sum = 0;
            int overBudgetSamples = 0;
            for (int i = 0; i < sampleCount; i++)
            {
                sum += samples[i];
                sorted[i] = samples[i];
                if (samples[i] > budgetMilliseconds)
                    overBudgetSamples++;
            }
            System.Array.Sort(sorted, 0, sampleCount);
            float average = sum / Mathf.Max(1, sampleCount);
            FramesPerSecond = sampleCount > 0 ? 1000 / average : 0;
            FrameTime95 =
                sampleCount > 0 ? sorted[Mathf.Clamp(Mathf.CeilToInt(sampleCount * .95f) - 1, 0, sampleCount - 1)] : 0;
            float withinBudget = sampleCount > 0 ? 100f * (sampleCount - overBudgetSamples) / sampleCount : 0;
            string gpu = latestGpuMilliseconds > .01f ? $"{latestGpuMilliseconds:0.0} ms" : "unavailable";
            string cpu = latestCpuMilliseconds > .01f ? $"{latestCpuMilliseconds:0.0} ms" : "unavailable";
            long memoryMb = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            Snapshot =
                $"PERFORMANCE  {FramesPerSecond:0.0} FPS  |  latest {latestFrameMilliseconds:0.0} ms  |  avg {average:0.0} ms  |  p95 {FrameTime95:0.0} ms\nBudget {settings?.FrameTarget??60:0} Hz / {budgetMilliseconds:0.0} ms  |  {withinBudget:0}% samples within budget  |  CPU {cpu}  GPU {gpu}\n{player.ActiveMode} · {(quality!=null?quality.profile.ToString():"Default")} · {(Application.isFocused?"focused":"background")} · {memoryMb} MB allocated\nXR active {player.XRActive} · HMD {player.HmdConnected} · Left {player.LeftControllerConnected} · Right {player.RightControllerConnected}\n{MovementState} · {speed:0.0} m/s · grounded {grounded}\nPosition {player.Position:F1} · altitude {player.Position.y+1150:0} m\n{(player.environment!=null?player.environment.CurrentRegion:"")} · cave {CaveExpedition.Stage}/3\nHeld: {(player.HeldItem!=null?player.HeldItem.description:"—")}\nPush/pull: {(player.Pushing!=null?player.Pushing.displayName:"—")}\nTarget: {(string.IsNullOrEmpty(player.InteractionText)?"—":player.InteractionText)}\n{player.DeviceStatus}";
            Snapshot +=
                $"\nVegetation: {RegionalVegetation.VisibleRegions} cells / {RegionalVegetation.DrawCalls} draws / {RegionalVegetation.VisibleInstances} instances";
            if (details != null)
                details.text = Snapshot + (showActions ? "\n\nRECENT ACTIONS\n" + string.Join("\n", actions) : "");
            if (safe != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                safe.anchorMin = Screen.safeArea.min / new Vector2(Screen.width, Screen.height);
                safe.anchorMax = Screen.safeArea.max / new Vector2(Screen.width, Screen.height);
            }
        }
        void LateUpdate()
        {
            if (canvas == null || canvas.renderMode != RenderMode.WorldSpace || player.ActiveCamera == null)
                return;
            var camera = player.ActiveCamera.transform;
            canvas.transform.SetPositionAndRotation(camera.TransformPoint(new Vector3(.48f, 0, 1.4f)), camera.rotation);
        }
        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Trail diagnostics", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.sortingOrder = 65;
            bool desktop = player.desktopRig.activeSelf;
            canvas.renderMode = desktop ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
            canvas.worldCamera = player.ActiveCamera;
            if (desktop)
            {
                root.AddComponent<GraphicRaycaster>();
                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 800);
                scaler.matchWidthOrHeight = .5f;
            }
            else
            {
                root.AddComponent<TrackedDeviceGraphicRaycaster>();
                root.GetComponent<RectTransform>().sizeDelta = new Vector2(460, 540);
                root.transform.localScale = Vector3.one * .0013f;
            }
            safe = Rect("Safe area", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var toggle = Rect("Debug toggle", safe, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-90, 36),
                              new Vector2(116, 40));
            var image = toggle.gameObject.AddComponent<Image>();
            image.color = new Color(.055f, .11f, .09f, .93f);
            var button = toggle.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(Toggle);
            Label(toggle, "DEBUG / F4", 15);
            toggle.gameObject.SetActive(!desktop || input != null && input.TouchControls);
            var r = Rect("Diagnostics panel", safe, Vector2.one, Vector2.one, new Vector2(-278, -330),
                         new Vector2(520, 560));
            panel = r.gameObject;
            var background = panel.AddComponent<Image>();
            background.color = new Color(.025f, .05f, .04f, .94f);
            background.raycastTarget = false;
            details = Label(r, "Collecting frame samples…", 15);
            details.alignment = TextAnchor.UpperLeft;
            details.horizontalOverflow = HorizontalWrapMode.Wrap;
            details.rectTransform.offsetMin = new Vector2(16, 12);
            details.rectTransform.offsetMax = new Vector2(-16, -12);
            panel.SetActive(visible);
        }
        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position,
                                  Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.anchoredPosition = position;
            r.sizeDelta = size;
            return r;
        }
        Text Label(Transform parent, string value, int size)
        {
            var r = Rect("Label", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var text = r.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = new Color(.92f, .94f, .84f);
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
        void OnDestroy()
        {
            if (canvas != null)
                Destroy(canvas.gameObject);
        }
    }
}
