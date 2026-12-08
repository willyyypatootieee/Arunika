using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace HikingWorld
{
    /// <summary>
        /// A wearable four-by-three overflow inventory. Hotbar owns slots 1–9; only a worn pack
        /// accepts overflow, and all entries retain references to the original scene objects.
    /// </summary>
    public sealed class HikingBackpack : MonoBehaviour
    {
        public const int Columns = 4;
        public const int Rows = 3;
        public const int SlotCount = Columns * Rows;

        [Range(1, SlotCount)]
        public int capacity = SlotCount;
        [Min(.5f)]
        public float reach = 2.5f;
        public Color panelColor = new Color(.035f, .075f, .06f, .97f);
        public Vector3 desktopWearOffset = new Vector3(.22f, -.72f, .55f);
        public Vector3 xrWearOffset = new Vector3(0, -.36f, -.26f);

        readonly List<HikingInteractable> items = new List<HikingInteractable>();
        readonly List<InventorySlot> slots = new List<InventorySlot>();
        GameObject panel;
        MountainPlayer player;
        Font font;
        Text status;
        Rigidbody body;
        Collider[] colliders;
        bool[] colliderStates;
        bool originalKinematic;
        bool worn;
        int lastToggleFrame = -1;
        bool xrBackpackHeld;
        bool xrCarryHeld;
        Coroutine carryAnimation;
        bool changingCarry;
        bool inspecting;
        RectTransform inventorySheet;

        public int Count => items.Count;
        public bool IsOpen => inspecting;
        HikingPackInterior interior;
        public HikingInteractable StoredItem(int index) => index >= 0 && index < items.Count ? items[index] : null;
        public bool IsWorn => worn;
        public bool IsTransitioning => changingCarry;

        void Awake()
        {
            capacity = SlotCount;
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
            colliderStates = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++)
                colliderStates[i] = colliders[i].enabled;
            originalKinematic = body != null && body.isKinematic;
        }

        public void Toggle()
        {
            if (changingCarry || lastToggleFrame == Time.frameCount)
                return;
            lastToggleFrame = Time.frameCount;
            if (!worn)
            {
                Wear();
                return;
            }

            if (IsOpen)
                Close();
            else
                Open();
        }

        /// <summary>Opens inventory only after the physical pack has already been worn.</summary>
        public void ToggleInventory()
        {
            if (!worn || changingCarry || lastToggleFrame == Time.frameCount)
                return;
            lastToggleFrame = Time.frameCount;
            if (IsOpen)
                Close();
            else
                Open();
        }

        public void Wear()
        {
            if (worn || changingCarry) return;
            player = FindAnyObjectByType<MountainPlayer>();
            if (player == null || player.ActiveCamera == null)
                return;

            // Release XR selection before the carry animation takes ownership.
            var grab = GetComponent<XRGrabInteractable>();
            if (grab != null && grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
            worn = true;
            GetComponent<HikingAnimatedEquipment>()?.SetEquipped(true);
            if (body != null)
                body.isKinematic = true;
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;
            carryAnimation = StartCoroutine(AnimateCarry(true));
            HikingDiscovery.Notify("Ransel dipakai · I untuk melihat dan menata isinya");
            HikingDebugHUD.Record("Ransel dipakai");
        }

        public void Remove()
        {
            if (!worn || changingCarry)
                return;

            Close();
            if (carryAnimation != null) StopCoroutine(carryAnimation);
            changingCarry = false;
            worn = false;
            GetComponent<HikingAnimatedEquipment>()?.SetEquipped(false);
            carryAnimation = StartCoroutine(AnimateCarry(false));
            HikingDiscovery.Notify("Ransel dilepas");
        }

        System.Collections.IEnumerator AnimateCarry(bool equip)
        {
            changingCarry = true;
            if (body != null) body.isKinematic = true;
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            Vector3 start = transform.position;
            Quaternion rotation = transform.rotation;
            float elapsed = 0;
            const float duration = .8f;
            while (elapsed < duration && player != null && player.ActiveCamera != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed / duration));
                var eye = player.ActiveCamera.transform;
                Vector3 forward = Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized;
                if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up,forward);
                Vector3 shoulder = eye.position + right * .48f - Vector3.up * .15f;
                Vector3 target = equip ? WearPosition()
                    : eye.position + forward * .85f + right * .4f - Vector3.up * .85f;
                // Arc around the right shoulder; never move the camera or XR origin.
                Vector3 control = shoulder + Vector3.up * .22f;
                transform.position = (1-t)*(1-t)*start + 2*(1-t)*t*control + t*t*target;
                transform.rotation = Quaternion.Slerp(rotation,Quaternion.LookRotation(equip ? -forward : forward),t);
                yield return null;
            }
            changingCarry = false;
            carryAnimation = null;
            if (equip) { FollowWearPosition(); yield break; }
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = colliderStates[i];
            if (body != null)
            {
                body.isKinematic = originalKinematic;
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }

        }

        void Open()
        {
            if (changingCarry) return;
            player = FindAnyObjectByType<MountainPlayer>();
            if (player == null || player.ActiveCamera == null)
                return;
            if (interior == null) interior = gameObject.AddComponent<HikingPackInterior>();
            inspecting = true;
            // Inspection owns the desktop hands. A lit carried torch must not
            // remain beside/inside the cavity or illuminate it through the wall.
            if(!player.XRActive) player.EmptyHands();
            if(!player.XRActive) player.InventoryOpen=true;
            player.LookIntoPack();
            InspectionPose(true,out xrInspectionPosition,out xrInspectionRotation);
            xrInspectionAnchored=player.XRActive;
            interior.Show(this,player);
            carryAnimation = StartCoroutine(AnimateInspection(true));
            if (!player.desktopRig.activeSelf)
            {
            }
            else
            {
                player.InventoryOpen = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            player.GetComponent<HikingInput>()?.ClearTouch();
            Refresh();
        }

        public void Close()
        {
            bool returnToShoulder = inspecting && worn && isActiveAndEnabled;
            inspecting = false;
            xrInspectionAnchored=false;
            if (interior != null) interior.Hide();
            if (returnToShoulder)
            {
                if (carryAnimation != null) StopCoroutine(carryAnimation);
                carryAnimation = StartCoroutine(AnimateInspection(false));
            }
            if(!returnToShoulder) GetComponent<HikingAnimatedEquipment>()?.SetOpen(false);
            if (panel != null)
                panel.SetActive(false);
            if (player == null)
                return;

            if(!returnToShoulder) player.InventoryOpen = false;
            var input = player.GetComponent<HikingInput>();
            input?.ClearTouch();
            if (player.desktopRig.activeSelf)
            {
                bool cursor = player.TravelMenu || (input != null && input.TouchControls);
                Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = cursor;
            }
        }

        System.Collections.IEnumerator AnimateInspection(bool opening)
        {
            changingCarry = true;
            Vector3 origin = transform.position;
            Quaternion originRotation = transform.rotation;
            // The carry gesture uses the same normalized timeline as the imported lid transition.
            var equipment = GetComponent<HikingAnimatedEquipment>();
            float lidDuration=equipment!=null?Mathf.Max(.1f,equipment.transitionSeconds):.65f;
            if(opening) equipment?.SetOpen(true);
            if(!opening)
            {
                equipment?.SetOpen(false);
                yield return new WaitForSecondsRealtime(lidDuration);
            }
            float duration=.65f;
            float elapsed = 0;
            while (elapsed < duration && player != null && player.ActiveCamera != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration));
                InspectionPose(opening, out var target, out var rotation);
                var eye = player.ActiveCamera.transform;
                Vector3 shoulder = eye.position + eye.right * .48f - Vector3.up * .1f;
                transform.SetPositionAndRotation((1-t)*(1-t)*origin + 2*(1-t)*t*shoulder + t*t*target,
                    Quaternion.Slerp(originRotation,rotation,t));
                yield return null;
            }
            if(opening)
            {
                if(lidDuration>duration) yield return new WaitForSecondsRealtime(lidDuration-duration);
            }
            else
            {
                player.RestorePackLook();
                player.InventoryOpen=false;
            }
            changingCarry = false;
            carryAnimation = null;
        }
        bool xrInspectionAnchored;
        Vector3 xrInspectionPosition;
        Quaternion xrInspectionRotation;
        void InspectionPose(bool front, out Vector3 position, out Quaternion rotation)
        {
            if(front && xrInspectionAnchored) { position=xrInspectionPosition; rotation=xrInspectionRotation; return; }
            var eye = player.ActiveCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            position = front ? (player.XRActive ? eye.TransformPoint(new Vector3(.02f,-.24f,1.05f)) : eye.position+forward*.23f-Vector3.up*.48f) : WearPosition();
            rotation = Quaternion.LookRotation(-forward,Vector3.up);
        }

        public bool Store(HikingInteractable item)
        {
            player = player != null ? player : FindAnyObjectByType<MountainPlayer>();
            if (item == null || item.gameObject == gameObject || items.Count >= capacity || items.Contains(item))
                return false;
            if (!worn || !item.gameObject.activeInHierarchy || item.GetComponent<HikingBackpack>() != null)
                return false;
            if (Vector3.Distance(transform.position, item.transform.position) > reach)
                return false;

            var grab = item.GetComponent<XRGrabInteractable>();
            if (grab != null && grab.isSelected)
                return false;
            if (player != null && player.HeldItem == item)
                player.ReleaseHeldForInventory(item);
            player?.GetComponent<HikingHotbar>()?.ReleaseForDrop(item);

            items.Add(item);
            item.gameObject.SetActive(false);
            HikingDebugHUD.Record("Stored · " + item.description);
            Refresh();
            return true;
        }

        /// <summary>Receives overflow from HikingHotbar without requiring a world-space distance check.</summary>
        public bool StoreFromHotbar(HikingInteractable item)
        {
            if (!worn || item == null || item.gameObject == gameObject || items.Count >= capacity || items.Contains(item) ||
                item.GetComponent<HikingBackpack>() != null)
                return false;
            var selectedGrab=item.GetComponent<XRGrabInteractable>();
            if(selectedGrab!=null && selectedGrab.isSelected) return false;
            player = player != null ? player : FindAnyObjectByType<MountainPlayer>();
            player?.StowHeldForInventory(item);
            player?.GetComponent<HikingHotbar>()?.ReleaseForDrop(item);
            items.Add(item);
            item.gameObject.SetActive(false);
            HikingDebugHUD.Record("Stored overflow · " + item.description);
            Refresh();
            return true;
        }

        public bool Retrieve(int index)
        {
            if (index < 0 || index >= items.Count)
                return false;

            var item = items[index];
            items.RemoveAt(index);
            if (item != null)
            {
                HikingDebugHUD.Record("Retrieved · " + item.description);
                var hotbar = player != null ? player.GetComponent<HikingHotbar>() : null;
                if (hotbar != null && hotbar.AddFromBackpack(item))
                    HikingDiscovery.Notify(item.description + " pindah ke hotbar");
                else
                    DropIntoWorld(item);
            }
            Refresh();
            return true;
        }

        /// <summary>Transfers the original, not its preview, to an empty XR interactor.</summary>
        public bool RetrieveToHand(int index,UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor hand)
        {
            if(index<0 || index>=items.Count || hand==null || !hand.isActiveAndEnabled || hand.hasSelection || hand.interactionManager==null) return false;
            var item=items[index];
            if(item==null) return false;
            var grab=item.GetComponent<XRGrabInteractable>();
            if(grab==null || !grab.enabled) return false;
            Vector3 previousPosition=item.transform.position;
            Quaternion previousRotation=item.transform.rotation;
            item.transform.SetPositionAndRotation(hand.transform.position,hand.transform.rotation);
            item.gameObject.SetActive(true);
            var selectable=(UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab;
            var interactor=(UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)hand;
            if(!hand.interactionManager.CanSelect(interactor,selectable))
            {
                item.gameObject.SetActive(false); item.transform.SetPositionAndRotation(previousPosition,previousRotation); return false;
            }
            items.RemoveAt(index);
            hand.interactionManager.SelectEnter(interactor,selectable);
            if(!grab.isSelected)
            {
                player?.GetComponent<HikingHotbar>()?.ReleaseForDrop(item);
                items.Insert(index,item); item.gameObject.SetActive(false);
                item.transform.SetPositionAndRotation(previousPosition,previousRotation); Refresh(); return false;
            }
            Refresh(); HikingDiscovery.Notify(item.description+" di tangan"); return true;
        }

        public void StoreNearest()
        {
            if (player != null && player.HeldItem != null && Store(player.HeldItem))
                return;
            HikingInteractable nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var item in FindObjectsByType<HikingInteractable>(FindObjectsSortMode.None))
            {
                var grab = item.GetComponent<XRGrabInteractable>();
                if (item.GetComponent<HikingBackpack>() != null || (grab != null && grab.isSelected) ||
                    (player != null && player.HeldItem == item))
                    continue;

                float candidateDistance = Vector3.Distance(transform.position, item.transform.position);
                if (candidateDistance <= reach && candidateDistance < distance)
                {
                    nearest = item;
                    distance = candidateDistance;
                }
            }

            if (!Store(nearest) && status != null)
                status.text = items.Count >= capacity ? "Ransel penuh · keluarkan barang terlebih dahulu"
                                                       : "Dekatkan perlengkapan lepas ke ransel, lalu simpan";
        }

        void Refresh()
        {
            items.RemoveAll(item => item == null);
            if (interior != null && inspecting) interior.Rebuild();
            if (status != null)
                status.text = items.Count + " / " + capacity + " tersimpan  ·  pilih barang untuk mengambil";

            for (int i = 0; i < slots.Count; i++)
            {
                bool occupied = i < items.Count;
                slots[i].icon.sprite = occupied ? PixelFantasySkin.ItemIcon(items[i]) : null;
                slots[i].icon.color = occupied ? Color.white : Color.clear;
                slots[i].label.text = occupied ? items[i].description.ToUpperInvariant() : "—";
                slots[i].frame.sprite = null;
                slots[i].frame.color = new Color(.22f,.29f,.22f,occupied ? .17f : .055f);
                slots[i].button.interactable = occupied;
            }
        }

        void Build()
        {
            font = PixelFantasySkin.Font;
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (EventSystem.current == null)
                new GameObject("Inventory EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            panel = new GameObject("Backpack inventory", typeof(RectTransform), typeof(Canvas));
            var canvas = panel.GetComponent<Canvas>();
            canvas.sortingOrder = 80;
            canvas.worldCamera = player.ActiveCamera;
            bool desktop = player.desktopRig.activeSelf;
            canvas.renderMode = desktop ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
            if (desktop)
            {
                panel.AddComponent<GraphicRaycaster>();
                var scaler = panel.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = Screen.width < Screen.height ? new Vector2(600,1066) : new Vector2(1280,800);
                scaler.matchWidthOrHeight = Screen.width < Screen.height ? 0 : 1;
            }
            else
            {
                panel.AddComponent<TrackedDeviceGraphicRaycaster>();
                panel.GetComponent<RectTransform>().sizeDelta = new Vector2(900, 720);
                panel.transform.localScale = Vector3.one * .00135f;
            }

            var background = Rect("Panel", panel.transform, Vector2.zero, new Vector2(720, 570));
            inventorySheet = background;
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(.94f,.87f,.71f,.98f);
            Label(background, "RANSEL", new Vector2(0, 238), new Vector2(640, 38), 25).fontStyle = FontStyle.Bold;
            Label(background, "PERLENGKAPAN PERJALANAN", new Vector2(0, 204), new Vector2(640, 24), 11);
            status = Label(background, "", new Vector2(0, 169), new Vector2(640, 30), 14);

            const float cellWidth = 145f;
            const float cellHeight = 82f;
            const float gap = 10f;
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int slotIndex = row * Columns + column;
                    float x = (column - (Columns - 1) * .5f) * (cellWidth + gap);
                    float y = 90 - row * (cellHeight + gap);
                    slots.Add(BuildSlot(background, slotIndex, new Vector2(x, y), new Vector2(cellWidth, cellHeight)));
                }
            }

            Button(background, "SIMPAN BARANG TERDEKAT", new Vector2(-162, -180), new Vector2(304, 44), StoreNearest);
            Button(background, "LEPAS RANSEL", new Vector2(0, -238), new Vector2(304, 40), Remove);
            Button(background, "TUTUP · I", new Vector2(162, -180), new Vector2(304, 44), Close);
        }

        InventorySlot BuildSlot(Transform parent, int index, Vector2 position, Vector2 size)
        {
            var rect = Rect("Pack slot " + (index + 1), parent, position, size);
            var frame = rect.gameObject.AddComponent<Image>();
            PixelFantasySkin.Slot(frame);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.onClick.AddListener(() => Retrieve(index));
            var iconRect = Rect("Item icon", rect, new Vector2(0, 9), new Vector2(32, 34));
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            button.transition = Selectable.Transition.None;
            var label = Label(rect, "—", new Vector2(0, -24), new Vector2(size.x - 10, 24), 11);
            return new InventorySlot { frame = frame, button = button, icon = icon, label = label };
        }

        static RectTransform Rect(string title, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        Text Label(Transform parent, string value, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Rect(value, parent, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            PixelFantasySkin.Text(text, fontSize);
            text.color = new Color(.20f,.17f,.12f);
            text.raycastTarget = false;
            return text;
        }

        Text Button(Transform parent, string title, Vector2 position, Vector2 size, UnityAction action)
        {
            var rect = Rect(title, parent, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            image.color = new Color(.13f,.23f,.21f);
            button.onClick.AddListener(action);
            var caption = Label(rect, title, Vector2.zero, size - new Vector2(16, 4), 13);
            caption.color = new Color(.97f,.91f,.77f);
            return caption;
        }

        void DropIntoWorld(HikingInteractable item)
        {
            var eye = player != null && player.ActiveCamera != null ? player.ActiveCamera.transform : transform;
            item.transform.SetPositionAndRotation(eye.TransformPoint(new Vector3(.42f, -.25f, .85f)),
                                                  Quaternion.Euler(0, eye.eulerAngles.y, 0));
            item.gameObject.SetActive(true);
            var itemBody = item.GetComponent<Rigidbody>();
            if (itemBody != null)
            {
                itemBody.isKinematic = false;
                itemBody.linearVelocity = Vector3.zero;
                itemBody.angularVelocity = Vector3.zero;
            }
            HikingDiscovery.Notify("Hotbar penuh · " + item.description + " diletakkan di depanmu");
        }

        void FollowWearPosition()
        {
            if (!worn || player == null || player.ActiveCamera == null)
                return;
            if (inspecting)
            {
                InspectionPose(true,out var front,out var rotation);
                transform.SetPositionAndRotation(front,rotation);
                return;
            }

            var eye = player.XRActive?player.ActiveCamera.transform:player.desktopCamera.transform;
            Vector3 flatForward = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < .01f) flatForward = Vector3.forward;
            float backOffset = player.desktopRig.activeSelf ? .32f : .28f;
            float heightOffset = player.desktopRig.activeSelf ? desktopWearOffset.y : xrWearOffset.y;
            // Both desktop and XR wear the pack behind the shoulders. It never sits in the first-person view.
            transform.SetPositionAndRotation(WearPosition(),
                                              Quaternion.LookRotation(-flatForward, Vector3.up));
        }
        Vector3 WearPosition()
        {
            var eye=player.XRActive?player.ActiveCamera.transform:player.desktopCamera.transform;
            Vector3 forward=Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.01f) forward=player.transform.forward;
            return eye.position-forward*(player.XRActive ? .28f : .23f)+Vector3.up*(player.XRActive ? xrWearOffset.y : -.40f);
        }

        void Update()
        {
            if (inventorySheet != null && panel.activeSelf && player.desktopRig.activeSelf)
            {
                var root = panel.GetComponent<RectTransform>();
                inventorySheet.localScale = Vector3.one * Mathf.Min(1,(root.rect.width-32)/720,(root.rect.height-32)/570);
            }
            if (worn && !changingCarry)
                FollowWearPosition();
            // Refresh the attached contents after the imported lid/collar pose has settled.
            var left=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
            bool backpackHeld=worn && player!=null && player.XRActive && left.isValid &&
                left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out bool secondary) && secondary;
            if(backpackHeld && !xrBackpackHeld && !changingCarry)
            {
                var menu=player.GetComponent<HikingSettingsHUD>();
                if(IsOpen || menu==null || menu.ScreenName=="Trail") ToggleInventory();
            }
            xrBackpackHeld=backpackHeld;
            if (player == null) player = FindAnyObjectByType<MountainPlayer>();
            if (player != null && player.XRActive)
            {
                bool carryHeld = left.isValid && left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary) && primary;
                if (carryHeld && !xrCarryHeld && !changingCarry)
                {
                    var menu = player.GetComponent<HikingSettingsHUD>();
                    if (menu == null || menu.ScreenName == "Trail")
                    {
                        if (worn) Remove();
                        else
                        {
                            var held = GetComponent<XRGrabInteractable>();
                            if (held != null && held.isSelected) Wear();
                        }
                    }
                }
                xrCarryHeld = carryHeld;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (changingCarry) return;
            if (IsOpen && (keyboard.escapeKey.wasPressedThisFrame || HikingBindings.Down(10)))
                Close();
            else if (worn && HikingBindings.Down(10))
                ToggleInventory();
        }

        void OnDisable()
        {
            inspecting = false;
            if (carryAnimation != null) StopCoroutine(carryAnimation);
            carryAnimation = null;
            changingCarry = false;
            Close();
            // A disabled coroutine cannot complete a drop. Restore physics explicitly.
            if (!worn)
            {
                for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = colliderStates[i];
                if (body != null) body.isKinematic = originalKinematic;
            }
        }

        void OnDestroy()
        {
            while (items.Count > 0)
                Retrieve(0);
            if (panel != null)
                Destroy(panel);
        }

        sealed class InventorySlot
        {
            public Image frame;
            public Button button;
            public Image icon;
            public Text label;
        }
    }
}
