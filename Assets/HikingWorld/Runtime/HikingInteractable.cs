using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HikingWorld
{
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
    public sealed class HikingInteractable : MonoBehaviour
    {
        public string description = "Camping equipment";
        public Light lamp;
        public bool hotbarItem;
        public bool IsOn { get; private set; }
        public string PackingIdentity { get; private set; }
        XRGrabInteractable grab;
        HikingExpedition expedition;
        HikingVitals vitals;
        void Awake()
        {
            PackingIdentity=HikingPackingLayout.HierarchyKey(this);
            grab = GetComponent<XRGrabInteractable>();
            // An authored grip wins. Otherwise keep the contact point picked by
            // the hand rather than snapping every item to its mesh origin.
            if(grab.attachTransform==null)
            {
                grab.useDynamicAttach=true;
                grab.matchAttachPosition=true;
                grab.matchAttachRotation=true;
                grab.snapToColliderVolume=true;
            }
            grab.attachEaseInTime=.12f;
            grab.distanceCalculationMode = XRBaseInteractable.DistanceCalculationMode.ColliderPosition;
            // Register only this Rigidbody's solid colliders; child equipment
            // with its own body must retain independent XR ownership.
            for (int i=grab.colliders.Count-1; i>=0; i--)
                if (grab.colliders[i]==null) grab.colliders.RemoveAt(i);
            var body = GetComponent<Rigidbody>();
                foreach(var collider in GetComponentsInChildren<Collider>(true))
                    if(!collider.isTrigger && collider.attachedRigidbody==body && !grab.colliders.Contains(collider))
                        grab.colliders.Add(collider);
            if(grab.colliders.Count==0)
            {
                // Imported visual-only items still need a physical grab target.
                var target=gameObject.AddComponent<BoxCollider>();
                var renderers=GetComponentsInChildren<Renderer>();
                Bounds bounds=new Bounds(Vector3.zero,Vector3.one*.1f);
                bool first=true;
                foreach(var renderer in renderers)
                {
                    var world=renderer.bounds;
                    for(int corner=0;corner<8;corner++)
                    {
                        var point=transform.InverseTransformPoint(world.center+Vector3.Scale(world.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1)));
                        if(first) { bounds=new Bounds(point,Vector3.zero); first=false; } else bounds.Encapsulate(point);
                    }
                }
                target.center=bounds.center; target.size=Vector3.Max(bounds.size,Vector3.one*.025f);
                grab.colliders.Add(target);
            }
            expedition = FindAnyObjectByType<HikingExpedition>();
            vitals = FindAnyObjectByType<HikingVitals>();
            if (description == "Backpack" && GetComponent<HikingBackpack>() == null)
                gameObject.AddComponent<HikingBackpack>();
            if (description == "Lantern")
            {
                if (lamp != null)
                {
                    lamp.type = LightType.Point;
                    lamp.range = Mathf.Max(lamp.range, 8f);
                    lamp.intensity = Mathf.Max(lamp.intensity, 3.5f);
                    lamp.color = new Color(1f, .68f, .32f);
                    lamp.shadows = LightShadows.None;
                }
                if (GetComponent<HikingDynamicLight>() == null)
                    gameObject.AddComponent<HikingDynamicLight>();
            }
            if ((description == "Backpack" || description == "Lantern" || description == "Water bottle") &&
                GetComponent<HikingWorldPrompt>() == null)
                gameObject.AddComponent<HikingWorldPrompt>();
            if (hotbarItem)
            {
                var legacyLabel = GameObject.Find("Senter table instructions");
                if (legacyLabel != null)
                    legacyLabel.SetActive(false);
            }
        }
        void OnEnable()
        {
            if (grab == null)
                grab = GetComponent<XRGrabInteractable>();
            grab.activated.AddListener(OnActivated);
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnDropped);
            grab.hoverEntered.AddListener(OnHover);
        }
        void OnDisable()
        {
            if (grab != null)
            {
                grab.activated.RemoveListener(OnActivated);
                grab.selectEntered.RemoveListener(OnGrabbed);
                grab.selectExited.RemoveListener(OnDropped);
                grab.hoverEntered.RemoveListener(OnHover);
            }
        }
        float nextHoverPulse;
        void OnHover(HoverEnterEventArgs args)
        {
            if (Time.unscaledTime < nextHoverPulse || grab.isSelected) return;
            nextHoverPulse = Time.unscaledTime + .2f;
            var interactor = args.interactorObject as UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor;
            if (interactor == null) return;
            var node = interactor.handedness == UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.Left
                ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand;
            if (interactor.handedness == UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.None) return;
            var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
            if (device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse)
                device.SendHapticImpulse(0, .12f, .025f);
        }
        void OnGrabbed(SelectEnterEventArgs args)
        {
            GetComponent<HikingAnimatedEquipment>()?.SetEquipped(true);
            HikingDebugHUD.Record("XR grab · " + description);
            // XR keeps its physical object in the controller. The quick slot is a reference only,
            // so releasing the controller can restore a real world drop instead of an invisible item.
            FindAnyObjectByType<HikingHotbar>()?.RegisterXRGrab(this);
        }
        void OnDropped(SelectExitEventArgs args)
        {
            GetComponent<HikingAnimatedEquipment>()?.SetEquipped(false);
            HikingDebugHUD.Record("XR release · " + description);
            FindAnyObjectByType<HikingHotbar>()?.ReleaseForDrop(this);
        }
        void OnActivated(ActivateEventArgs args)
        {
            Activate();
        }
        public void Activate()
        {
            if (Time.timeScale <= 0)
                return;
            var equipment = GetComponent<HikingAnimatedEquipment>();
            if (equipment != null && equipment.Use())
                return;
            HikingDebugHUD.Record("Activate · " + description);
            IsOn = !IsOn;
            if (lamp != null)
                lamp.enabled = IsOn;
            expedition?.RecordEquipment(this);
            if (description == "Water bottle")
                vitals?.Drink();
            if (description == "Compass")
                HikingDiscovery.Notify("Compass · north leads toward the high ridge and summit");
            else if (description == "Trail journal")
                HikingDiscovery.Notify("Journal · " + HikingDiscovery.Discoveries +
                                       " discoveries recorded · F2 opens destinations");
            else if (description == "Water bottle")
                HikingDiscovery.Notify("Water break · take a moment and enjoy the mountain");
            else if (description == "Backpack")
            {
                var backpack = GetComponent<HikingBackpack>();
                var player = FindAnyObjectByType<MountainPlayer>();
                if (!backpack.IsWorn)
                    backpack.Wear();
                else if (player != null && player.desktopRig.activeSelf)
                    HikingDiscovery.Notify("Ransel sudah dipakai · tekan I untuk membuka inventaris");
                else
                    backpack.ToggleInventory();
                IsOn = backpack.IsOpen;
            }
        }

        public void SetLight(bool value)
        {
            IsOn = value;
            if (lamp != null)
                lamp.enabled = value;
        }
    }
}
