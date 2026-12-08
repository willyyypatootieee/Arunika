using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace HikingWorld
{
    /// <summary>Reachable hip holster for the journal. Never moves the tracked rig.</summary>
    public sealed class HikingXRPocketBook : MonoBehaviour
    {
        MountainPlayer player;
        HikingSettingsHUD menu;
        XRGrabInteractable grab;
        Renderer[] visuals;
        Transform hand;
        public Transform HoldingHand => grab != null && grab.isSelected ? hand : null;

        public void Initialize(MountainPlayer owner, HikingSettingsHUD hud, HikingAnimatedEquipment source)
        {
            player = owner; menu = hud;
            var visual = Instantiate(source.model, transform);
            visual.name = "Pocket journal cover";
            visual.SetActive(true);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * .12f;
            foreach (var script in visual.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var animator in visual.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            if (source.openClip != null) source.openClip.SampleAnimation(visual, source.closedPose);
            visuals = visual.GetComponentsInChildren<Renderer>(true);
            var body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true; body.useGravity = false;
            var target = gameObject.AddComponent<BoxCollider>();
            target.size = new Vector3(.16f, .06f, .22f);
            grab = gameObject.AddComponent<XRGrabInteractable>();
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.selectEntered.AddListener(OnGrab);
            grab.selectExited.AddListener(OnRelease);
        }

        void OnGrab(SelectEnterEventArgs args)
        {
            hand = args.interactorObject.GetAttachTransform(grab);
            foreach (var visual in visuals) visual.enabled = false;
            menu.OpenPause();
        }
        void OnRelease(SelectExitEventArgs args)
        {
            hand = null;
            menu.Begin();
            foreach (var visual in visuals) visual.enabled = true;
        }
        void LateUpdate()
        {
            if (player == null || !player.XRActive || grab == null || grab.isSelected) return;
            var eye = player.ActiveCamera.transform;
            var forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = player.transform.forward;
            var rotation = Quaternion.LookRotation(forward, Vector3.up);
            transform.SetPositionAndRotation(eye.position + rotation * new Vector3(-.23f, -.75f, .08f),
                rotation * Quaternion.Euler(75, 0, 0));
        }
    }
}
