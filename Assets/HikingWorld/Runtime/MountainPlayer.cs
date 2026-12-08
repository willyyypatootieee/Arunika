using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;

namespace HikingWorld
{
    [DefaultExecutionOrder(-10000)]
    public sealed class MountainPlayer : MonoBehaviour
    {
        public enum TestingMode
        {
            Automatic,
            Desktop,
            XRSimulator,
            RealXR,
            AndroidPreview
        }
        public TestingMode mode = TestingMode.Automatic;
        public GameObject desktopRig, xrRig, simulator;
        public Camera desktopCamera;
        public CharacterController controller;
        public Transform[] landmarks;
        public EnvironmentManager environment;
        public bool showHUD = true;
        public string ActiveMode { get; private set; }
        public bool Fly { get; private set; }
        public Vector3 Position => activeCamera != null ? activeCamera.transform.position : transform.position;
        public Camera ActiveCamera => activeCamera;
        public string DeviceStatus => deviceStatus;
        public bool XRActive => xrRig != null && xrRig.activeInHierarchy;
        public bool HmdConnected => UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
        public bool LeftControllerConnected => UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).isValid;
        public bool RightControllerConnected => UnityEngine.XR.InputDevices.GetDeviceAtXRNode(XRNode.RightHand).isValid;
        public string InteractionText => interactionText;
        public float FrameMilliseconds { get; private set; }
        public bool TravelMenu => travelMenu;
        public void ToggleTravel()
        {
            travelMenu = !travelMenu;
            controls?.ClearTouch();
            Cursor.lockState =
                travelMenu || controls != null && controls.TouchControls ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = travelMenu || controls != null && controls.TouchControls;
        }
        public bool IsCrouched { get; private set; }
        public HikingPushable Pushing => pushing;
        public HikingInteractable HeldItem => held;
        public bool ReadingScroll => held != null && held.GetComponent<HikingPhysicalScroll>() != null && held.GetComponent<HikingAnimatedEquipment>().IsOpen;
        readonly HikingHeldMotion equipmentMotion = new HikingHeldMotion();
        public bool InventoryOpen { get; set; }
        HikingInput controls;
        HikingVitals vitals;
        HikingPushable pushing;
        float standingHeight, eyeHeight, lastGrounded = -10, jumpBuffered = -10;
        Camera activeCamera;
        XROrigin origin;
        float yaw, pitch, vertical, fps, nextStatus;
        bool travelMenu;
        string deviceStatus = "Checking devices", interactionText = "";
        HikingInteractable held;
        Rigidbody heldBody;
        bool heldDetectedCollisions;
        public void EmptyHands() { if(!XRActive) StowHeldForQuickSwitch(); }
        public void LookIntoPack()
        {
            if(XRActive) return;
            packPreviousPitch=pitch;
            pitch=72; desktopCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        float packPreviousPitch;
        public void RestorePackLook()
        {
            if(XRActive) return;
            pitch=packPreviousPitch; desktopCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        bool heldWasKinematic;
        readonly List<UnityEngine.XR.InputDevice> devices = new List<UnityEngine.XR.InputDevice>();

        void Awake()
        {
            if (GetComponent<HikingXRGrabDetection>() == null) gameObject.AddComponent<HikingXRGrabDetection>();
            bool explicitMenuMode=ArunikaMainMenu.RequestedMode.HasValue;
            if (ArunikaMainMenu.RequestedMode.HasValue)
            {
                mode = ArunikaMainMenu.RequestedMode.Value;
                ArunikaMainMenu.RequestedMode = null;
            }
#if UNITY_EDITOR
            // XR development choices are session-only so testing does not dirty PGNew.unity.
            if (!explicitMenuMode && UnityEditor.SessionState.GetBool("Arunika.XrDevelopment.OverrideEnabled", false))
                mode = (TestingMode)UnityEditor.SessionState.GetInt("Arunika.XrDevelopment.Mode",
                                                                    (int)TestingMode.Automatic);
#endif
            controls = GetComponent<HikingInput>() ?? gameObject.AddComponent<HikingInput>();
            controls.previewTouchControls=mode==TestingMode.AndroidPreview;
            vitals = GetComponent<HikingVitals>();
            standingHeight = controller.height;
            eyeHeight = desktopCamera.transform.localPosition.y;
            origin = xrRig != null ? xrRig.GetComponentInChildren<XROrigin>(true) : null;
            bool realXrReady = false;
            if (mode == TestingMode.RealXR)
            {
                var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
                if (manager != null && manager.activeLoader == null)
                {
                    try
                    {
                        manager.InitializeLoaderSync();
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogWarning("OpenXR initialization unavailable; falling back to desktop. " + exception.Message);
                    }
                }
                realXrReady = manager != null && manager.activeLoader != null;
                if (realXrReady)
                    manager.StartSubsystems();
                if (!realXrReady)
                    HikingDiscovery.Notify("OpenXR belum siap · jalankan runtime headset lalu pilih OpenXR Nyata lagi");
            }
            bool hmd = HmdConnected;
            bool xr = mode == TestingMode.XRSimulator || (mode == TestingMode.RealXR && realXrReady) ||
                      (mode == TestingMode.Automatic && hmd);
            if (simulator != null)
                simulator.SetActive(mode == TestingMode.XRSimulator);
            desktopRig.SetActive(!xr);
            if (xrRig != null)
                xrRig.SetActive(xr);
            activeCamera = xr && origin != null ? origin.Camera : desktopCamera;
            if(!xr && GetComponent<HikingDesktopView>()==null) gameObject.AddComponent<HikingDesktopView>();
            ActiveMode = xr ? (mode == TestingMode.XRSimulator ? "XR Simulator" : "Real XR")
                            : mode == TestingMode.RealXR ? "Desktop · OpenXR unavailable" : mode==TestingMode.AndroidPreview ? "Android Touch Preview" : "Desktop Debug";
            if (!xr)
            {
                yaw = desktopRig.transform.eulerAngles.y;
                Cursor.lockState = controls.TouchControls ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = controls.TouchControls;
            }
            if (landmarks != null && landmarks.Length > 0)
                Travel(0);
        }
        void Update()
        {
            if (activeCamera == null)
                return;
            fps = Mathf.Lerp(fps, 1 / Mathf.Max(.001f, Time.unscaledDeltaTime), .05f);
            FrameMilliseconds = Mathf.Lerp(FrameMilliseconds, Time.unscaledDeltaTime * 1000, .05f);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                showHUD = !showHUD;
            if (keyboard != null && keyboard.f2Key.wasPressedThisFrame)
                ToggleTravel();
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (keyboard != null && keyboard.f6Key.wasPressedThisFrame)
            {
                var settings = GetComponent<HikingSettings>();
                if (settings != null)
                    settings.CycleQuality();
                else
                    GetComponent<MountainQuality>()?.Cycle();
            }
            if (Time.unscaledTime > nextStatus)
            {
                nextStatus = Time.unscaledTime + 1;
                devices.Clear();
                UnityEngine.XR.InputDevices.GetDevices(devices);
                var loader = XRGeneralSettings.Instance != null && XRGeneralSettings.Instance.Manager != null
                                 ? XRGeneralSettings.Instance.Manager.activeLoader
                                 : null;
                string requested = mode == TestingMode.Automatic ? "Auto" : mode.ToString();
                deviceStatus =
                    $"Mode: {requested} | Loader: {(loader!=null?loader.name:"none")} | HMD {HmdConnected} | L {LeftControllerConnected} R {RightControllerConnected}";
            }
            if (!desktopRig.activeSelf || travelMenu || InventoryOpen || controls.blockGameplay)
            {
                if (pushing != null)
                    pushing.EndDesktop();
                pushing = null;
                return;
            }
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                Fly = !Fly;
                vertical = 0;
            }
            var mouse = Mouse.current;
            bool overUI = UnityEngine.EventSystems.EventSystem.current != null &&
                          UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            var standaloneMenu=FindAnyObjectByType<ArunikaMainMenu>();
            bool standaloneMenuOpen=standaloneMenu!=null && standaloneMenu.MenuCanvas!=null && standaloneMenu.MenuCanvas.gameObject.activeInHierarchy;
            if(standaloneMenuOpen) return;
            if (!ReadingScroll && !controls.TouchControls && mouse != null && mouse.leftButton.wasPressedThisFrame &&
                Cursor.lockState != CursorLockMode.Locked && !overUI)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (!ReadingScroll && (controls.TouchControls || Cursor.lockState == CursorLockMode.Locked))
            {
                Vector2 delta = controls.Look;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -85, 85);
                desktopRig.transform.rotation = Quaternion.Euler(0, yaw, 0);
                desktopCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            Vector3 input = new Vector3(controls.Move.x, 0, controls.Move.y);
            Vector3 move = (Fly ? desktopCamera.transform : desktopRig.transform)
                               .TransformDirection(Vector3.ClampMagnitude(input, 1));
            float speed = controls.Sprint && (vitals == null || vitals.CanSprint) ? (Fly ? 40 : 6.2f) : 3.7f;
            if (Fly)
            {
                move.y += (keyboard != null && keyboard.spaceKey.isPressed ? 1 : 0) - (controls.Crouch ? 1 : 0);
                controller.enabled = false;
                desktopRig.transform.position += move * speed * Time.deltaTime;
            }
            else
            {
                controller.enabled = true;
                bool crouch = controls.Crouch || (IsCrouched && !HikingStance.HasHeadroom(controller, standingHeight));
                IsCrouched = crouch;
                float height =
                    Mathf.MoveTowards(controller.height, crouch ? 1.05f : standingHeight, 4 * Time.deltaTime);
                controller.height = height;
                controller.center = Vector3.up * (height * .5f);
                var eye = desktopCamera.transform.localPosition;
                eye.y = eyeHeight - (standingHeight - height);
                desktopCamera.transform.localPosition = eye;
                if (crouch)
                    speed = 1.7f;
                if (controller.isGrounded)
                {
                    lastGrounded = Time.time;
                    if (vertical < 0)
                        vertical = -2;
                }
                if (controls.Jump)
                    jumpBuffered = Time.time;
                if (!crouch && Time.time - jumpBuffered < .15f && Time.time - lastGrounded < .12f)
                {
                    vertical = 5.8f;
                    jumpBuffered = lastGrounded = -10;
                }
                vertical = Mathf.Max(-35, vertical - 20 * Time.deltaTime);
                var flags = controller.Move((move * speed + Vector3.up * vertical) * Time.deltaTime);
                if ((flags & CollisionFlags.Above) != 0 && vertical > 0)
                    vertical = 0;
            }
            interactionText = "";
            if (pushing != null)
            {
                if (Vector3.Distance(Position, pushing.transform.position) > 3.5f || controls.Use)
                {
                    pushing.EndDesktop();
                    pushing = null;
                }
                else
                {
                    pushing.SetDesktopMotion(desktopCamera.transform.forward, controls.Push);
                    interactionText = "R push · F pull · E release";
                }
                return;
            }
            if (held != null)
            {
                var eye = desktopCamera.transform;
                Vector3 target = eye.TransformPoint(ReadingScroll ? new Vector3(.005f, .015f, .35f) : new Vector3(.24f, -.23f, .58f));
                float sway = Mathf.Sin(Time.time * 6) * Mathf.Min(.8f, controls.Move.magnitude) * 1.1f;
                equipmentMotion.Evaluate(target, eye.rotation * (ReadingScroll ? Quaternion.Euler(-72,-3,-2) : Quaternion.Euler(sway, 0, -sway)), Time.deltaTime,
                    controls.Move.sqrMagnitude < .01f, out var heldPosition, out var heldRotation);
                heldBody.MovePosition(heldPosition);
                heldBody.MoveRotation(heldRotation);
                interactionText = held.description + " | E jatuhkan · klik gunakan";
                if (controls.Activate)
                    held.Activate();
                if (controls.Use)
                    Drop();
            }
            else if (Physics.Raycast(desktopCamera.transform.position, desktopCamera.transform.forward, out var hit, 3,
                                     ~0, QueryTriggerInteraction.Ignore))
            {
                var item = hit.collider.GetComponentInParent<HikingInteractable>();
                var action = hit.collider.GetComponentInParent<HikingAction>();
                var pushable = hit.collider.GetComponentInParent<HikingPushable>();
                if (pushable != null)
                {
                    interactionText = pushable.displayName + " · E hold · R/F push/pull";
                    if (controls.Use && pushable.BeginDesktop())
                        pushing = pushable;
                    return;
                }
                if (action != null)
                {
                    interactionText = action.title + " · E " + action.hint;
                    if (controls.Use)
                        action.Use();
                }
                if (item != null)
                {
                    if (item.description == "Backpack")
                    {
                        var backpack = item.GetComponent<HikingBackpack>();
                        interactionText = backpack != null && backpack.IsWorn
                                              ? "Ransel | I buka inventaris"
                                              : "Ransel | E pakai ransel";
                        if (controls.Use)
                            item.Activate();
                        return;
                    }

                    interactionText = item.description + " | E ambil";
                    if (controls.Use &&
                        !item.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>()
                             .isSelected)
                    {
                        if (GetComponent<HikingHotbar>()?.Collect(item) == true)
                            return;
                        heldBody = item.GetComponent<Rigidbody>();
                        if (heldBody != null)
                        {
                            held = item;
                            heldWasKinematic = heldBody.isKinematic;
                            heldDetectedCollisions=heldBody.detectCollisions;
                            heldBody.detectCollisions=false;
                            heldBody.isKinematic = true;
                            HikingDebugHUD.Record("Grab · " + item.description);
                        }
                    }
                }
            }
        }
        void Drop()
        {
            if (held != null) held.GetComponent<HikingAnimatedEquipment>()?.SetEquipped(false);
            if (held != null)
                HikingDebugHUD.Record("Drop · " + held.description);
            if (pushing != null)
                pushing.EndDesktop();
            pushing = null;
            if (held != null)
                GetComponent<HikingHotbar>()?.ReleaseForDrop(held);
            if (heldBody != null)
            {
                heldBody.detectCollisions=heldDetectedCollisions;
                heldBody.isKinematic = heldWasKinematic;
                heldBody.linearVelocity = desktopCamera != null ? desktopCamera.transform.forward * .35f : Vector3.zero;
            }
            held = null;
            heldBody = null;
        }

        /// <summary>Equips the original scene object represented by a hotbar slot into the desktop hand.</summary>
        public bool EquipFromHotbar(HikingInteractable item)
        {
            if (item == null || !desktopRig.activeSelf)
                return false;
            if (held != null && held != item)
                StowHeldForQuickSwitch();
            held = item;
            heldBody = item.GetComponent<Rigidbody>();
            if (heldBody == null)
            {
                held = null;
                return false;
            }
            heldWasKinematic = heldBody.isKinematic;
            heldDetectedCollisions=heldBody.detectCollisions;
            heldBody.detectCollisions=false;
            item.gameObject.SetActive(true);
            heldBody.isKinematic = true;
            item.transform.SetPositionAndRotation(desktopCamera.transform.TransformPoint(new Vector3(.24f, -.48f, .40f)),
                                                   desktopCamera.transform.rotation);
            equipmentMotion.Reset(item.transform.position, item.transform.rotation);
            item.GetComponent<HikingAnimatedEquipment>()?.SetEquipped(true);
            return true;
        }

        // Switching numbered slots must not behave as a world drop: preserve the existing hotbar reference,
        // restore its authored physics state, then hide it until the player selects that slot again.
        void StowHeldForQuickSwitch()
        {
            if (heldBody != null)
            {
                heldBody.detectCollisions=heldDetectedCollisions;
                heldBody.isKinematic = heldWasKinematic;
                heldBody.linearVelocity = Vector3.zero;
                heldBody.angularVelocity = Vector3.zero;
            }
            if (held != null)
            {
                held.GetComponent<HikingAnimatedEquipment>()?.SetEquipped(false);
                held.gameObject.SetActive(false);
            }
            held = null;
            heldBody = null;
        }

        /// <summary>Removes a slot item from the desktop hand so an inventory can hide the original object.</summary>
        public bool StowHeldForInventory(HikingInteractable item)
        {
            if (held != item)
                return false;
            if (heldBody != null)
            {
                heldBody.detectCollisions=heldDetectedCollisions;
                heldBody.isKinematic = heldWasKinematic;
                heldBody.linearVelocity = Vector3.zero;
                heldBody.angularVelocity = Vector3.zero;
            }
            held = null;
            heldBody = null;
            return true;
        }
        /// <summary>Lets the wearable inventory take a desktop-held scene object without duplicating it.</summary>
        public bool ReleaseHeldForInventory(HikingInteractable item)
        {
            if (held != item)
                return false;
            return StowHeldForInventory(item);
        }
        public void Travel(int index)
        {
            if (landmarks == null || index < 0 || index >= landmarks.Length || landmarks[index] == null)
                return;
            HikingDebugHUD.Record("Travel · " + landmarks[index].name);
            Drop();
            lastGrounded = jumpBuffered = -10;
            GetComponent<XRHikingTraversal>()?.ResetMotion();
            Vector3 destination = landmarks[index].position + Vector3.up * .2f;
            if (desktopRig.activeSelf)
            {
                controller.enabled = false;
                desktopRig.transform.position = destination;
                controller.enabled = !Fly;
                vertical = 0;
            }
            else if (origin != null)
            {
                var cc = origin.GetComponent<CharacterController>();
                if (cc != null)
                    cc.enabled = false;
                origin.MoveCameraToWorldLocation(destination + Vector3.up * 1.7f);
                if (cc != null)
                    cc.enabled = true;
            }
        }
        void OnGUI()
        {
            if (GetComponent<HikingHUD>() != null)
                return;
            if (!showHUD && !travelMenu)
                return;
            if (showHUD)
            {
                GUI.Box(new Rect(12, 12, 640, 145), "");
                GUI.Label(
                    new Rect(24, 20, 620, 135),
                    $"GUNUNG ARUNIKA · development\n{ActiveMode} | {fps:F0} FPS / {1000/Mathf.Max(fps,1):F1} ms | {(Fly?"FLY — collision OFF":"Collision ON")}\n{deviceStatus}\nPosition {Position:F1} | approx elevation {Position.y+1150:F0} m | {(environment!=null?environment.CurrentRegion:"")}\nWASD · mouse · Shift fast · E grab · click activate · F3 fly\nF1 HUD · F2 destinations · F6 quality · Esc release mouse\n{interactionText}");
            }
            if (travelMenu)
            {
                GUI.Box(new Rect(12, 165, 350, 40 + landmarks.Length * 27), "Development quick travel");
                for (int i = 0; i < landmarks.Length; i++)
                    if (GUI.Button(new Rect(24, 198 + i * 27, 325, 24), landmarks[i].name))
                        Travel(i);
            }
        }
        void OnDisable()
        {
            Drop();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
