using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HikingWorld
{
    /// <summary>Grounded, collision-constrained dragging. All input paths drive the same rigidbody.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(XRSimpleInteractable))]
    public sealed class HikingPushable : MonoBehaviour
    {
        public string displayName = "Heavy trail log";
        public float speed = 1.1f, travelRadius = 3;
        Rigidbody body;
        XRSimpleInteractable interactable;
        IXRSelectInteractor hand;
        Vector3 home, previousHand, desktopDirection;
        float desktopAmount;
        bool desktop;
        public float DistanceMoved => Vector3.Distance(home, transform.position);
        void Awake()
        {
            body = GetComponent<Rigidbody>();
            interactable = GetComponent<XRSimpleInteractable>();
            home = transform.position;
        }
        void OnEnable()
        {
            if (interactable == null)
                interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(Select);
            interactable.selectExited.AddListener(Release);
        }
        void OnDisable()
        {
            interactable.selectEntered.RemoveListener(Select);
            interactable.selectExited.RemoveListener(Release);
            hand = null;
            EndDesktop();
        }
        void Select(SelectEnterEventArgs args)
        {
            if (desktop)
                return;
            hand = args.interactorObject;
            previousHand = hand.transform.position;
            HikingDebugHUD.Record("XR push/pull · " + displayName);
        }
        void Release(SelectExitEventArgs args)
        {
            if (hand == args.interactorObject)
                hand = null;
        }
        public bool BeginDesktop()
        {
            if (interactable.isSelected)
                return false;
            desktop = true;
            HikingDebugHUD.Record("Push/pull · " + displayName);
            return true;
        }
        public void EndDesktop()
        {
            desktop = false;
            desktopAmount = 0;
        }
        public void SetDesktopMotion(Vector3 direction, float amount)
        {
            desktopDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            desktopAmount = Mathf.Clamp(amount, -1, 1);
        }
        void FixedUpdate()
        {
            Vector3 step = desktop ? desktopDirection * (desktopAmount * speed * Time.fixedDeltaTime) : Vector3.zero;
            if (hand != null)
            {
                Vector3 current = hand.transform.position;
                step = Vector3.ProjectOnPlane(current - previousHand, Vector3.up);
                previousHand = current;
                if (Vector3.Distance(current, body.position) > 3.5f)
                {
                    hand = null;
                    return;
                }
            }
            step = Vector3.ClampMagnitude(step, speed * Time.fixedDeltaTime);
            Vector3 target = home + Vector3.ClampMagnitude(
                                        Vector3.ProjectOnPlane(body.position + step - home, Vector3.up), travelRadius);
            if (step.sqrMagnitude < .000001f)
                return;
            if (!Physics.Raycast(target + Vector3.up * 2, Vector3.down, out var ground, 5, 1 << 8,
                                 QueryTriggerInteraction.Ignore) ||
                ground.normal.y < .8f)
                return;
            target.y = ground.point.y + (home.y - InitialGround());
            step = target - body.position;
            if (body.SweepTest(step.normalized, out var hit, step.magnitude + .035f, QueryTriggerInteraction.Ignore) &&
                hit.distance < step.magnitude + .035f)
                return;
            body.MovePosition(target);
        }
        float groundHeight = float.NaN;
        float InitialGround()
        {
            if (float.IsNaN(groundHeight))
                groundHeight = Physics.Raycast(home + Vector3.up * 2, Vector3.down, out var hit, 5, 1 << 8,
                                               QueryTriggerInteraction.Ignore)
                                   ? hit.point.y
                                   : home.y;
            return groundHeight;
        }
    }
}
